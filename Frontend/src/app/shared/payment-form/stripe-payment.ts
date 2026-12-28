import {
  Component,
  computed,
  effect,
  ElementRef,
  ErrorHandler,
  inject,
  input,
  model,
  output,
  resource,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { MatButton } from '@angular/material/button';
import type { Stripe, StripeElements, StripeError } from '@stripe/stripe-js';
import { firstValueFrom } from 'rxjs';
import { LoadingComponent } from '@components/common/loading/loading.component';
import { PageStatusComponent } from '@components/common/page-status/page-status.component';
import { links } from '@constants/links';
import { MoneyPipe } from '@pipes/money.pipe';
import { ToastService } from '@services/toast/toast.service';
import { Order, OrdersApi } from '../../api/orders-api';
import { AppInfo } from '../../core/app-info';
import { toAppError } from '../../core/http/app-error';
import { StripeLoader } from '../../core/stripe-loader';
import { Theme } from '../../core/theme';
import { Notice } from '../notice';
import { SubmitButton } from '../submit-button';
import { LastTry, PaymentAnswers } from './payment-answers';
import { stripeLook } from './stripe-look';

/** What is known of a payment that the shop could not check: Stripe took it, or nobody knows. */
type Unchecked = 'sent' | 'unknown';
type State = 'loading' | 'ready' | 'broken' | 'paying' | Unchecked;
type Refusal = Pick<StripeError, 'type' | 'code' | 'message'>;

const notArrived = 'No payment arrived. You can try again.';
const uncheckedTexts: Record<Unchecked, string> = {
  sent: 'Your payment was sent, but the shop could not check it yet. Please do not pay again.',
  unknown:
    'We could not find out whether your payment arrived. Check your connection, then press "Check again". Do not pay again before that.',
};

/** After these, the payment may have arrived all the same: the answer was lost, or it was paid in another tab. */
function isUnsure({ type, code }: Refusal): boolean {
  return (
    type === 'api_connection_error' ||
    type === 'api_error' ||
    code === 'payment_intent_unexpected_state'
  );
}

/**
 * The form of Stripe. What Stripe answers in the browser is never shown as "paid": after every try, the server asks Stripe
 * itself. A second try uses the same payment at Stripe, which takes the money only once.
 */
@Component({
  selector: 'app-stripe-payment',
  imports: [LoadingComponent, PageStatusComponent, MatButton, MoneyPipe, Notice, SubmitButton],
  providers: [PaymentAnswers],
  templateUrl: './stripe-payment.html',
  styles: `
    :host {
      display: block;
    }
    form,
    .unchecked {
      display: grid;
      gap: 1rem;
    }
    .number {
      white-space: nowrap;
    }
    .unchecked button {
      justify-self: start;
    }
  `,
})
export class StripePayment {
  private readonly orders = inject(OrdersApi);
  private readonly loader = inject(StripeLoader);
  private readonly answers = inject(PaymentAnswers);
  private readonly errors = inject(ErrorHandler);
  private readonly toasts = inject(ToastService);
  private readonly theme = inject(Theme);

  readonly order = input.required<Order>();
  readonly lastTry = input<LastTry>('none');
  readonly busy = model(false);
  readonly changed = output<Order>();

  protected readonly isTest = inject(AppInfo).payments().isTest;
  private readonly frame = viewChild<ElementRef<HTMLElement>>('frame');
  private readonly elements = signal<StripeElements | null>(null);
  private readonly orderId = computed(() => this.order().id);
  protected readonly state = signal<State>('loading');
  protected readonly isChecking = signal(false);

  protected readonly unchecked = computed(() => {
    const state = this.state();
    return state === 'sent' || state === 'unknown' ? uncheckedTexts[state] : null;
  });
  /** The words of this try. Before the first one, those that the order has from the last time. */
  private readonly failure = signal<string | null>(null);
  protected readonly problem = computed(() => {
    const { paymentError } = this.order();
    const before = this.lastTry() === 'failed' ? notArrived : '';
    return this.failure() ?? (paymentError ? `The last try failed: ${paymentError}` : before);
  });

  protected readonly payment = resource({
    params: () => this.orderId(),
    loader: async ({ params }) => {
      const [stripe, { clientSecret }] = await Promise.all([
        this.loader.load(),
        this.start(params),
      ]);
      return { stripe, clientSecret };
    },
  });

  constructor() {
    effect((onCleanup) => {
      const place = this.frame()?.nativeElement;
      if (!place || !this.payment.hasValue()) return;
      const { stripe, clientSecret } = this.payment.value();
      const remove = untracked(() => this.show(stripe, clientSecret, place));
      onCleanup(remove);
    });
    effect(() => {
      const isDark = this.theme.isDark();
      const place = untracked(this.frame)?.nativeElement;
      if (place) untracked(this.elements)?.update({ appearance: stripeLook(place, isDark) });
    });
    effect(() => {
      if (this.lastTry() !== 'unknown') return;
      this.state.set('unknown');
      this.busy.set(true);
    });
  }

  protected async pay(): Promise<void> {
    const elements = this.elements();
    if (this.state() !== 'ready' || !elements || !this.payment.hasValue()) return;
    this.setPaying(true);
    this.failure.set('');
    const refusal = await this.confirm(this.payment.value().stripe, elements);

    // Nothing was sent. Stripe says at the field what is wrong with it.
    if (refusal?.type === 'validation_error') {
      this.setPaying(false);
      return;
    }
    const message = refusal && !isUnsure(refusal) ? refusal.message : undefined;
    const canTryAgain = await this.check();
    if (canTryAgain === null && !message) this.stop(refusal ? 'unknown' : 'sent');
    else this.stop('ready', message ?? notArrived);
  }

  protected async checkAgain(): Promise<void> {
    if (this.isChecking()) return;
    this.isChecking.set(true);
    const canTryAgain = await this.check();
    this.isChecking.set(false);
    if (canTryAgain) this.stop(this.elements() ? 'ready' : 'loading', notArrived);
  }

  protected loadAgain(): void {
    this.state.set('loading');
    this.payment.reload();
  }

  /** Asks the server for the payment, which then belongs to this form. */
  private async start(orderId: string): Promise<{ clientSecret: string }> {
    try {
      return await firstValueFrom(this.orders.startPayment(orderId));
    } catch (error) {
      const isRenewed = await this.answers.renew(this.changed, orderId, error);
      // The page shows a canceled order next, but not why.
      if (isRenewed && toAppError(error).code === 'AmountTooSmall') this.toasts.failed(error);
      throw error;
    }
  }

  /** Puts the form of Stripe into its place. Returns how to take it away. */
  private show(stripe: Stripe, clientSecret: string, place: HTMLElement): () => void {
    const { email, address } = this.order();
    const elements = stripe.elements({
      clientSecret,
      appearance: stripeLook(place, this.theme.isDark()),
    });
    const form = elements.create('payment', {
      layout: { type: 'accordion', defaultCollapsed: false },
      // Stripe's own account would open more fields as soon as a card is typed, and push the button away.
      wallets: { link: 'never' },
      defaultValues: {
        billingDetails: {
          name: `${address.firstName} ${address.lastName}`,
          email,
          address: {
            line1: address.line1,
            line2: address.line2 ?? '',
            city: address.city,
            state: address.state ?? '',
            postal_code: address.postalCode,
            country: address.country,
          },
        },
      },
    });
    form.on('ready', () => this.whileLoading('ready'));
    form.on('loaderror', () => this.whileLoading('broken'));
    form.mount(place);
    this.elements.set(elements);
    return () => {
      this.elements.set(null);
      form.destroy();
    };
  }

  private whileLoading(state: State): void {
    this.state.update((now) => (now === 'loading' ? state : now));
  }

  private async confirm(stripe: Stripe, elements: StripeElements): Promise<Refusal | undefined> {
    try {
      const { error } = await stripe.confirmPayment({
        elements,
        // Some ways to pay leave the shop and come back here.
        confirmParams: { return_url: location.origin + links.order(this.order().id) },
        redirect: 'if_required',
      });
      return error;
    } catch (thrown) {
      // It should never throw. If it does, nobody knows how far it came.
      this.errors.handleError(thrown);
      return { type: 'api_error' };
    }
  }

  /** Lets the server ask Stripe. Says whether the order can still be paid, or null when there is no answer. */
  private async check(): Promise<boolean | null> {
    try {
      const order = await firstValueFrom(this.orders.refreshPayment(this.orderId()));
      this.answers.give(this.changed, order);
      return order.canPay;
    } catch {
      return null;
    }
  }

  private stop(state: State, failure: string | null = null): void {
    this.failure.set(failure);
    this.state.set(state);
    this.answers.ifStillHere(() => this.busy.set(state === 'sent' || state === 'unknown'));
  }

  private setPaying(isPaying: boolean): void {
    this.state.set(isPaying ? 'paying' : 'ready');
    this.answers.ifStillHere(() => this.busy.set(isPaying));
  }
}

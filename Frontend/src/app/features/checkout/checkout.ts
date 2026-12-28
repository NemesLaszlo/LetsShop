import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { firstValueFrom, forkJoin } from 'rxjs';
import { links } from '@constants/links';
import { BasketService } from '@services/basket/basket.service';
import { ToastService } from '@services/toast/toast.service';
import { AddressesApi, PostalAddress } from '../../api/addresses-api';
import { CheckoutApi } from '../../api/checkout-api';
import { AppInfo } from '../../core/app-info';
import { keepDraft, readDraft } from '../../core/drafts';
import { AppError, toAppError } from '../../core/http/app-error';
import { newId } from '../../core/new-id';
import { Session } from '../../core/session';
import { AddressForm, toPostalAddress } from '../../shared/address/address-form';
import type { Step } from './steps';

/** The choice "Another address" */
export const newAddress = 'new';

/** The first step as it is typed. */
export interface Destination {
  email: string;
  /** The id of a saved address, or `newAddress` for the one below. */
  addressId: string;
  address: AddressForm;
  save: boolean;
}

interface Draft {
  /** The server gives one order for it, however often it is sent. */
  checkoutId: string;
  /** What the fields of the first step have, also while something is missing. */
  typed: Destination | null;
  /** What the first step was left with. */
  destination: Destination | null;
  deliveryMethodId: string | null;
}

const draftName = 'checkout';

/**
 * What the steps before the payment know, for one visit of the checkout. Their answers survive a reload.
 *
 * The same order is never placed twice: a request that is sent again, because of a double click or a lost answer, has the same
 * `checkoutId`. As soon as an order came back there is a new one, so whatever comes later is a new checkout.
 */
@Injectable()
export class Checkout {
  private readonly api = inject(CheckoutApi);
  private readonly addressesApi = inject(AddressesApi);
  private readonly basket = inject(BasketService);
  private readonly info = inject(AppInfo);
  private readonly router = inject(Router);
  private readonly toasts = inject(ToastService);
  private readonly page = inject(DestroyRef);
  private readonly userId = inject(Session).userId() ?? '';

  private readonly draft = signal<Draft>({
    checkoutId: newId(),
    typed: null,
    destination: null,
    deliveryMethodId: null,
    ...readDraft<Draft>(draftName, this.userId),
  });

  readonly data = rxResource({ stream: () => this.load() });
  readonly addresses = computed(() => (this.data.hasValue() ? this.data.value().addresses : []));
  readonly methods = computed(() => (this.data.hasValue() ? this.data.value().methods : []));
  readonly content = this.basket.content;

  /** What the fields of the first step start with. */
  readonly typed = computed(() => this.draft().typed);
  readonly email = computed(() => this.draft().destination?.email ?? '');
  /** Where the order goes. Undefined until it is known, and when the shop does not ship there any more. */
  readonly address = computed<PostalAddress | undefined>(() => {
    const { destination } = this.draft();
    if (!destination) return undefined;
    const address =
      destination.addressId === newAddress
        ? toPostalAddress(destination.address)
        : this.addresses().find(({ id }) => id === destination.addressId);
    return address && this.shipsTo(address) ? address : undefined;
  });
  readonly method = computed(() =>
    this.methods().find(({ id }) => id === this.draft().deliveryMethodId),
  );
  /** The server calculates the same, and refuses the order when it comes to another one. */
  private readonly total = computed(
    () => (this.content()?.subtotal ?? 0) + (this.method()?.price ?? 0),
  );

  /** The first step that still needs an answer, or the last one. Nobody can go further. */
  readonly open = computed<Step>(() => {
    if (!this.address()) return 'address';
    return this.method() ? 'review' : 'delivery';
  });
  /** Why there is nothing to order at the moment, whatever the steps say. */
  readonly obstacle = computed(() => {
    const items = this.content()?.items ?? [];
    if (this.info.payments().mode === 'NotConfigured') return 'noPayments';
    if (items.length === 0) return 'emptyBasket';
    return items.some(({ problem }) => problem !== null) ? 'basketProblem' : null;
  });

  shipsTo({ country }: PostalAddress): boolean {
    return this.info.shop().countries.includes(country);
  }

  remember(typed: Destination): void {
    this.change({ typed });
  }

  setDestination(destination: Destination): void {
    this.change({ typed: destination, destination });
  }

  setDeliveryMethod(deliveryMethodId: string): void {
    this.change({ deliveryMethodId });
  }

  /** Orders what is in the basket and leads to the payment. */
  async placeOrder(): Promise<void> {
    const { checkoutId, destination } = this.draft();
    const [address, method] = [this.address(), this.method()];
    if (!destination || !address || !method) return;
    const isNew = destination.addressId === newAddress;
    const request = this.api.placeOrder({
      checkoutId,
      email: destination.email.trim(),
      addressId: isNew ? null : destination.addressId,
      address: isNew ? address : null,
      saveAddress: isNew && destination.save,
      deliveryMethodId: method.id,
      expectedTotal: this.total(),
    });
    const order = await firstValueFrom(request).catch(async (thrown: unknown) => {
      const error = toAppError(thrown);
      await this.refused(error);
      throw error;
    });
    // An address that is saved now must not be saved again with the next order.
    this.setDestination({ ...destination, save: false });
    this.change({ checkoutId: newId() });
    const payment = links.payment(order.id);
    if (this.page.destroyed) {
      this.toasts.done('Your order waits for its payment', {
        label: 'Pay',
        run: () => void this.router.navigateByUrl(payment),
      });
    } else {
      // Back leads to the basket then, and not to a step of a checkout that is over.
      await this.router.navigateByUrl(payment, { replaceUrl: true });
    }
    this.basket.refresh();
  }

  private load() {
    return forkJoin({
      addresses: this.addressesApi.list(),
      methods: this.api.deliveryMethods(),
      basket: this.basket.load(),
    });
  }

  /** The shop said no, so something is not as the page shows it. Loads what may have changed. */
  private async refused(error: AppError): Promise<void> {
    const { kind, code } = error;
    if (code === 'CheckoutUsed') this.change({ checkoutId: newId() });
    if (kind !== 'conflict' && kind !== 'notFound') return;
    try {
      const [fresh] = await Promise.all([firstValueFrom(this.load()), this.info.refresh()]);
      this.data.set(fresh);
    } catch {
      // The old data stays, and the text of the error says enough.
    }
    // The last step is gone, and the error that it would show.
    if (this.obstacle() || this.open() !== 'review') this.toasts.failed(error);
  }

  private change(change: Partial<Draft>): void {
    this.draft.update((draft) => ({ ...draft, ...change }));
    keepDraft(draftName, this.userId, this.draft());
  }
}

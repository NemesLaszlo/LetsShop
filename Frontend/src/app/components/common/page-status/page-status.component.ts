import { booleanAttribute, Component, computed, input, output, Resource } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { LoadingComponent } from '@components/common/loading/loading.component';
import { AppError, toAppError } from '../../../core/http/app-error';

const headings: Partial<Record<AppError['kind'], [string, string]>> = {
  offline: ['No connection to the server', 'offline'],
  notFound: ['Not found', 'search'],
  forbidden: ['No permission', 'error'],
  unavailable: ['Not available at the moment', 'error'],
};

/**
 * What a page shows while it has no data: loading, the error, or that the server cannot be reached.
 *
 *     <app-page-status [of]="orders" />
 *     @if (orders.hasValue()) { ... }
 */
@Component({
  selector: 'app-page-status',
  imports: [EmptyStateComponent, LoadingComponent, MatButton],
  templateUrl: './page-status.component.html',
  styleUrl: './page-status.component.scss',
})
export class PageStatusComponent {
  readonly of = input.required<Resource<unknown> & { reload(): boolean }>();
  /** An older value is still on the page while the next one loads (see `lastValue`). */
  readonly hasOld = input(false, { transform: booleanAttribute });
  /** Somebody pressed "Try again", for whatever else the page has to load once more. */
  readonly retried = output();

  protected readonly isLoading = computed(
    () => this.of().isLoading() && !this.of().hasValue() && !this.hasOld(),
  );
  protected readonly problem = computed(() => {
    const thrown = this.of().error();
    if (!thrown) return null;
    const { kind, text } = toAppError(thrown);
    const [heading, icon] = headings[kind] ?? ['This page could not be loaded', 'error'];
    return {
      heading,
      icon,
      text,
      canRetry: kind !== 'notFound' && kind !== 'forbidden',
    };
  });

  protected retry(): void {
    this.of().reload();
    this.retried.emit();
  }
}

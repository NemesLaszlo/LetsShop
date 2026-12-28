import { Component, inject, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { finalize } from 'rxjs';
import { ToastService } from '@services/toast/toast.service';
import { OwnDataApi } from '../../api/own-data-api';
import { saveFile } from './save-file';

/** Everything that the shop knows about the customer, as a file. */
@Component({
  selector: 'app-own-data-section',
  imports: [MatButton, MatProgressSpinner],
  template: `
    <h2>Your data</h2>
    <p class="muted">One file with your profile, your addresses, your basket and your orders.</p>
    <button
      matButton="outlined"
      type="button"
      [disabled]="loading()"
      disabledInteractive
      [showProgress]="loading()"
      [attr.aria-busy]="loading() || null"
      [attr.aria-label]="loading() ? 'Please wait' : null"
      (click)="download()"
    >
      Download my data
      @if (loading()) {
        <mat-progress-spinner
          progressIndicator
          mode="indeterminate"
          diameter="20"
          aria-hidden="true"
        />
      }
    </button>
  `,
  styles: `
    :host {
      display: grid;
      justify-items: start;
      gap: 0.5rem;
      max-width: 46rem;
    }
    button {
      margin-top: 0.5rem;
    }
  `,
})
export class OwnDataSection {
  private readonly api = inject(OwnDataApi);
  private readonly toasts = inject(ToastService);
  protected readonly loading = signal(false);

  protected download(): void {
    // A button that keeps the focus while it is disabled still reports clicks.
    if (this.loading()) return;
    this.loading.set(true);
    this.api
      .download()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: saveFile,
        error: (error: unknown) => this.toasts.failed(error),
      });
  }
}

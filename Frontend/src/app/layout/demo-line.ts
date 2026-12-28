import { Component, computed, inject } from '@angular/core';
import { AppInfo } from '../core/app-info';

/** At the top of every page while payments are simulated, so that nobody thinks that they bought something. */
@Component({
  selector: 'app-demo-line',
  template: `
    @if (isDemo()) {
      <p class="small">Demo shop: payments are simulated</p>
    }
  `,
  styles: `
    p {
      padding: 0.25rem 1rem;
      background: var(--mat-sys-surface-variant);
      color: var(--mat-sys-on-surface);
      text-align: center;
    }
  `,
})
export class DemoLine {
  private readonly info = inject(AppInfo);
  protected readonly isDemo = computed(() => this.info.payments().mode === 'Demo');
}

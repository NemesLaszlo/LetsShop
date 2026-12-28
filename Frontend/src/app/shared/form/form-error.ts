import { Component, computed, input } from '@angular/core';
import { Notice } from '../notice';

/** An error that belongs to the whole form, such as a wrong password. */
@Component({
  selector: 'app-form-error',
  imports: [Notice],
  template: `
    @if (text()) {
      <app-notice tone="error">{{ text() }}</app-notice>
    }
  `,
  host: { role: 'alert', '[style.display]': 'text() ? null : "none"' },
})
export class FormError {
  readonly form = input.required<() => { errors(): readonly { message?: string }[] }>();
  protected readonly text = computed(() => this.form()().errors()[0]?.message);
}

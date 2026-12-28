import { Component } from '@angular/core';

/** The part of the account page with the saved addresses. Not built yet. */
@Component({
  selector: 'app-addresses-section',
  template: `
    <h2>Addresses</h2>
    <p class="muted">Not built yet. Saved addresses follow here.</p>
  `,
  styles: `
    :host {
      display: grid;
      gap: 0.5rem;
    }
  `,
})
export class AddressesSection {}

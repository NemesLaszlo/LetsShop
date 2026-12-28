import { Component } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { links } from '@constants/links';

/** In place of a page that needs a permission which the signed-in user does not have. */
@Component({
  selector: 'app-forbidden-page',
  imports: [MatButton, RouterLink, EmptyStateComponent],
  template: `
    <h1 class="visually-hidden">No permission</h1>
    <app-empty-state
      icon="error"
      heading="You may not open this"
      text="Ask an administrator of the shop for the permission."
    >
      <a matButton="outlined" [routerLink]="links.shop">Go to the shop</a>
    </app-empty-state>
  `,
})
export class ForbiddenPage {
  protected readonly links = links;
}

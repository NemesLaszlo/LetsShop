import { Component } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { links } from '@constants/links';

@Component({
  selector: 'app-not-found-page',
  imports: [MatButton, RouterLink, EmptyStateComponent],
  template: `
    <h1 class="visually-hidden">Not found</h1>
    <app-empty-state
      icon="search"
      heading="This page does not exist"
      text="The address may be wrong, or the page was removed."
    >
      <a matButton="outlined" [routerLink]="links.shop">Go to the shop</a>
    </app-empty-state>
  `,
})
export class NotFoundPage {
  protected readonly links = links;
}

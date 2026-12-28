import { Component, inject } from '@angular/core';
import { PageTitle } from '../../core/page-title';
import { StatePanel } from './state-panel';

/** Stands at the address of a page that is not built yet. Its heading is the title of the route. */
@Component({
  selector: 'app-stub-page',
  imports: [StatePanel],
  template: `
    <h1>{{ title() }}</h1>
    <app-state-panel heading="Not built yet" text="This page follows." />
  `,
})
export class StubPage {
  protected readonly title = inject(PageTitle).current;
}

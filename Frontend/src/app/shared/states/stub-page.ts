import { Component, inject } from '@angular/core';
import { EmptyStateComponent } from '@components/common/empty-state/empty-state.component';
import { PageTitleService } from '@services/app/page-title.service';

/** Stands at the address of a page that is not built yet. Its heading is the title of the route. */
@Component({
  selector: 'app-stub-page',
  imports: [EmptyStateComponent],
  template: `
    <h1>{{ title() }}</h1>
    <app-empty-state heading="Not built yet" text="This page follows." />
  `,
})
export class StubPage {
  protected readonly title = inject(PageTitleService).current;
}

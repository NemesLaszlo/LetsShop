import { booleanAttribute, Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FilterChoice, toQueryParams } from '@components/shop/shop-filter';
import { links } from '@constants/links';

/**
 * A filter or the order of the list as links, one below the other, or as `pills` next to each other. Each leads to the list
 * with this choice and keeps what else is chosen.
 */
@Component({
  selector: 'app-filter-links',
  imports: [RouterLink],
  templateUrl: './filter-links.component.html',
  styleUrl: './filter-links.component.scss',
  host: { '[class.pills]': 'pills()' },
})
export class FilterLinksComponent {
  readonly label = input.required<string>();
  /** Which part of the query it changes. */
  readonly part = input.required<'brand' | 'type' | 'sort'>();
  readonly choices = input.required<FilterChoice[]>();
  readonly chosen = input.required<string>();
  readonly pills = input(false, { transform: booleanAttribute });

  protected readonly links = links;
  protected readonly headingId = computed(() => `choose-${this.part()}`);
  protected readonly entries = computed(() =>
    this.choices().map(({ value, label }) => ({
      value,
      label,
      queryParams: toQueryParams({ [this.part()]: value }),
      isChosen: value === this.chosen(),
    })),
  );
}

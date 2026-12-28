import { Signal } from '@angular/core';
import { FilterChoices, ShopQuery } from '@components/shop/shop-filter';

/** Signals, because the sheet stays open while its choices change the list behind it. */
export interface FilterSheetData {
  query: Signal<ShopQuery>;
  choices: Signal<FilterChoices>;
  /** How many products there are now. Undefined while they are loading. */
  total: Signal<number | undefined>;
}

import { Page } from '../api/page';

/** "Showing 13 to 18 of 18", for above a list with pages. */
export function showing({ page, pageSize, total }: Omit<Page<unknown>, 'items'>): string {
  const first = (page - 1) * pageSize + 1;
  const last = Math.min(page * pageSize, total);
  // Everything is there, or a page past the end, from which the pager leads away.
  if (total <= pageSize || first > total) return total === 1 ? '1 result' : `${total} results`;
  return `Showing ${first} to ${last} of ${total}`;
}

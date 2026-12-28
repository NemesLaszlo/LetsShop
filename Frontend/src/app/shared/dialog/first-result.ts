import { MatDialogConfig } from '@angular/material/dialog';

/** The configuration belongs to one opened dialog: Material makes a new one each time. */
const closing = new WeakSet<object>();

/**
 * As the `closePredicate` of a dialog: a dialog that is closing keeps its first result. Without it, Escape or a click beside the
 * dialog during the short animation closes it again without a result, and "deleted" becomes "canceled".
 */
export function onlyFirstResult(_result: unknown, config: MatDialogConfig): boolean {
  if (closing.has(config)) return false;
  closing.add(config);
  return true;
}

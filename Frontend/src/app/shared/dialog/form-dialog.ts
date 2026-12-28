import { MatDialogConfig } from '@angular/material/dialog';
import { onlyFirstResult } from './first-result';

/**
 * For a dialog with fields: `dialog.open(RefundDialog, { ...formDialog, data })`. On a phone it fills what the on-screen
 * keyboard leaves free and scrolls, see styles.scss.
 */
export const formDialog: MatDialogConfig = {
  panelClass: 'form-dialog',
  width: '35rem',
  maxWidth: 'calc(100vw - 2rem)',
  closePredicate: onlyFirstResult,
};

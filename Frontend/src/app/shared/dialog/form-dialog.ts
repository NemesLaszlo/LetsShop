import { MatDialogConfig } from '@angular/material/dialog';

/**
 * For a dialog with fields: `dialogs.open(RefundDialog, { ...formDialog, data })`. On a phone it fills what the on-screen
 * keyboard leaves free and scrolls, see styles.scss.
 */
export const formDialog: MatDialogConfig = {
  panelClass: 'form-dialog',
  width: '35rem',
  maxWidth: 'calc(100vw - 2rem)',
};

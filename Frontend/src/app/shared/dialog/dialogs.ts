import { ComponentType } from '@angular/cdk/portal';
import { inject, Injectable } from '@angular/core';
import { MatDialog, MatDialogConfig, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';

/** Opens every dialog of the application. */
@Injectable({ providedIn: 'root' })
export class Dialogs {
  private readonly dialog = inject(MatDialog);

  /**
   * Resolves to the result with which the dialog closes itself, or to nothing after "Cancel", Escape and a click beside it.
   * Only the first of them counts: Material would take a second one, during the closing animation, as the new result.
   */
  open<Result, Data = unknown>(
    component: ComponentType<unknown>,
    config: MatDialogConfig<Data>,
  ): Promise<Result | undefined> {
    let isClosing = false;
    const closePredicate = (result: unknown) => {
      // Material asks `disableClose` only for Escape and a click beside the dialog, not for "Cancel".
      if (isClosing || (dialog.disableClose && !result)) return false;
      isClosing = true;
      return true;
    };
    const dialog: MatDialogRef<unknown, Result> = this.dialog.open<unknown, Data, Result>(
      component,
      { ...config, closePredicate },
    );
    return firstValueFrom(dialog.afterClosed());
  }
}

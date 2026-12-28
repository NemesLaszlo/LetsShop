import { Dialog, DialogRef } from '@angular/cdk/dialog';
import { createGlobalPositionStrategy } from '@angular/cdk/overlay';
import { ComponentType } from '@angular/cdk/portal';
import { Location } from '@angular/common';
import { inject, Injectable, Injector } from '@angular/core';
import { MatDialog, MatDialogConfig, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { ConfirmationDialogData } from '@components/common/confirmation-dialog/confirmation-dialog-data';
import { ConfirmationDialogComponent } from '@components/common/confirmation-dialog/confirmation-dialog.component';

export interface SheetOptions {
  /** What a screen reader calls it. */
  label: string;
  /** The edge of the screen. `bottom` is for filters and choices, the sides are for menus. */
  from: 'left' | 'right' | 'bottom';
  data?: unknown;
}

/** Opens every dialog and every sheet of the application. Their look is in `scss/dialog.scss`. */
@Injectable({ providedIn: 'root' })
export class DialogService {
  private readonly cdkDialog = inject(Dialog);
  private readonly injector = inject(Injector);
  private readonly location = inject(Location);
  private readonly matDialog = inject(MatDialog);

  /**
   * Resolves to the result with which the dialog closes itself, or to nothing after "Cancel", Escape, a click beside it and
   * the back button of the browser.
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
    const dialog: MatDialogRef<unknown, Result> = this.matDialog.open<unknown, Data, Result>(
      component,
      { ...config, closePredicate, closeOnNavigation: false },
    );
    // Material would remove the dialog without asking, also one that saves, and nobody would hear how that ended.
    const back = this.location.subscribe(() => dialog.close());
    return firstValueFrom(dialog.afterClosed()).finally(() => back.unsubscribe());
  }

  /** Asks before something is lost. True when the person confirmed; Escape and a click next to the dialog mean no. */
  async confirm(data: ConfirmationDialogData): Promise<boolean> {
    const answer = await this.open<boolean>(ConfirmationDialogComponent, {
      data,
      role: 'alertdialog',
      width: '26rem',
    });
    return answer ?? false;
  }

  /**
   * Opens a component in a panel that comes from an edge of the screen and covers a part of the page. It has the focus, and
   * Escape or a tap next to it closes it. The component injects `DialogRef` to close itself, and `DIALOG_DATA`.
   */
  openSheet(component: ComponentType<unknown>, { label, from, data }: SheetOptions): DialogRef {
    const place = createGlobalPositionStrategy(this.injector);
    if (from === 'bottom') place.bottom('0').centerHorizontally();
    else place.top('0')[from]('0');
    return this.cdkDialog.open(component, {
      ariaLabel: label,
      data,
      panelClass: ['app-sheet', `from-${from}`],
      positionStrategy: place,
      // The panel itself and not its first link, which would look as if it were chosen.
      autoFocus: 'dialog',
    });
  }
}

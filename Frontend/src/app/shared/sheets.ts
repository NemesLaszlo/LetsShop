import { Dialog, DialogRef } from '@angular/cdk/dialog';
import { createGlobalPositionStrategy } from '@angular/cdk/overlay';
import { ComponentType } from '@angular/cdk/portal';
import { inject, Injectable, Injector } from '@angular/core';

export interface SheetOptions<TData> {
  /** What a screen reader calls it. */
  label: string;
  /** The edge of the screen. `bottom` is for filters and choices, the sides are for menus. */
  from: 'left' | 'right' | 'bottom';
  data?: TData;
}

/**
 * Opens a component in a panel that comes from an edge of the screen and covers a part of the page. It has the focus, and
 * Escape or a tap next to it closes it. The component injects `DialogRef` to close itself, and `DIALOG_DATA`. The look is in
 * styles.scss.
 */
@Injectable({ providedIn: 'root' })
export class Sheets {
  private readonly dialog = inject(Dialog);
  private readonly injector = inject(Injector);

  open<TResult, TData, TComponent>(
    component: ComponentType<TComponent>,
    { label, from, data }: SheetOptions<TData>,
  ): DialogRef<TResult, TComponent> {
    const place = createGlobalPositionStrategy(this.injector);
    if (from === 'bottom') place.bottom('0').centerHorizontally();
    else place.top('0')[from]('0');
    return this.dialog.open<TResult, TData, TComponent>(component, {
      ariaLabel: label,
      data,
      panelClass: ['app-sheet', `from-${from}`],
      positionStrategy: place,
      // The panel itself and not its first link, which would look as if it were chosen.
      autoFocus: 'dialog',
    });
  }
}

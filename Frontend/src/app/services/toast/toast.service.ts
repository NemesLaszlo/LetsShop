import { inject, Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { toAppError } from '../../core/http/app-error';

/** Short messages at the edge of the screen, read aloud by a screen reader. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly snackBar = inject(MatSnackBar);

  /** With an `action` there is a button, and the message stays a little longer. */
  done(text: string, action?: { label: string; run: () => void }): void {
    const shown = this.snackBar.open(text, action?.label, { duration: action ? 6000 : 4000 });
    if (action) shown.onAction().subscribe(action.run);
  }

  /** For an action that failed. An error stays until it is closed. */
  failed(error: unknown): void {
    this.snackBar.open(toAppError(error).text, 'Close', { politeness: 'assertive' });
  }
}

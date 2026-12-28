import { inject, Injectable } from '@angular/core';
import { ToastService } from '@services/toast/toast.service';
import { Session } from '../core/session';

/** What every "Sign out" button does. */
@Injectable({ providedIn: 'root' })
export class SignOut {
  private readonly session = inject(Session);
  private readonly toasts = inject(ToastService);

  run(): void {
    this.session.signOut().catch((error: unknown) => this.toasts.failed(error));
  }
}

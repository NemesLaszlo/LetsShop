import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom, Observable } from 'rxjs';
import { links } from '@constants/links';
import { AccountApi, Credentials, NewAccount, SignedInUser } from '../api/account-api';
import { forgetDrafts } from './drafts';
import { holds, Permission } from './permissions';

/** Who is signed in. The session itself is a cookie that scripts cannot read. */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly api = inject(AccountApi);
  private readonly router = inject(Router);
  private readonly current = signal<SignedInUser | null>(null);
  private loading: Promise<void> | null = null;

  readonly user = this.current.asReadonly();
  /** Changes when somebody else signs in, and is undefined when nobody is. What belongs to one person starts again with it. */
  readonly userId = computed(() => this.current()?.id);

  /** Whether the signed-in user may do this. In a template or `computed`, it follows a change of the user. */
  has(permission: Permission): boolean {
    return holds(this.current(), permission);
  }

  /** Asks the server once who is signed in. After a failure, the next call asks again. */
  async load(): Promise<SignedInUser | null> {
    this.loading ??= firstValueFrom(this.api.me()).then(
      (user) => this.current.set(user),
      (error: unknown) => {
        this.loading = null;
        throw error;
      },
    );
    await this.loading;
    return this.current();
  }

  /** Asks again after something changed that the frame shows, for example the name. */
  async refresh(): Promise<void> {
    try {
      const user = await firstValueFrom(this.api.me());
      // Somebody who signed out in the meantime stays signed out.
      if (!this.current()) return;
      if (user) this.current.set(user);
      else this.ended();
    } catch {
      // The old name stays; the next page says what is wrong.
    }
  }

  signIn(credentials: Credentials): Promise<void> {
    return this.enter(this.api.signIn(credentials));
  }

  register(account: NewAccount): Promise<void> {
    return this.enter(this.api.register(account));
  }

  setUp(account: NewAccount): Promise<void> {
    return this.enter(this.api.setUp(account));
  }

  async signOut(): Promise<void> {
    await firstValueFrom(this.api.signOut(), { defaultValue: undefined });
    forgetDrafts();
    await this.leave(links.shop);
  }

  async deleteAccount(password: string): Promise<void> {
    await firstValueFrom(this.api.deleteAccount(password), { defaultValue: undefined });
    forgetDrafts();
    await this.leave(links.shop);
  }

  /** The server says that nobody is signed in any more. */
  ended(): void {
    if (this.current()) void this.leave(links.login, this.router.url);
  }

  private async enter(request: Observable<SignedInUser>): Promise<void> {
    this.current.set(await firstValueFrom(request));
  }

  /** The only way out: whoever is gone leaves the page of the account, whatever page or dialog was open. */
  private async leave(page: string, returnUrl?: string): Promise<void> {
    this.current.set(null);
    await this.router.navigate([page], { queryParams: { returnUrl } });
  }
}

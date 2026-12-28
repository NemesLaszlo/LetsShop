import { Observable } from 'rxjs';
import { Page } from '@services/api/page';

/** An account, as the page Users shows it. */
export interface UserAccount {
  id: string;
  userName: string;
  displayName: string;
  email: string | null;
  /** What was given to the account, without what that includes. */
  permissions: string[];
  disabled: boolean;
}

export interface PermissionInfo {
  name: string;
  /** All of them, also those that an included one includes. */
  includes: string[];
}

export interface UserQuery {
  search: string;
  page: number;
}

export abstract class UsersApi {
  abstract search(query: UserQuery): Observable<Page<UserAccount>>;
  /** All that exist, in the order of the page. */
  abstract permissions(): Observable<PermissionInfo[]>;
  /** Replaces the list of the account. */
  abstract setPermissions(userId: string, permissions: string[]): Observable<void>;
  abstract setDisabled(userId: string, disabled: boolean): Observable<void>;
  /** A link with which the user can choose a new password. The administrator passes it on. */
  abstract resetLink(userId: string): Observable<string>;
  abstract delete(userId: string): Observable<void>;
}

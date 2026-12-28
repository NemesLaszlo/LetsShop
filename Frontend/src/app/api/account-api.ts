import { Observable } from 'rxjs';

// Nothing in this file knows what the application is about, so that another one can use it as it is.

export type SignInProvider = 'microsoft' | 'google';
export type SignInMethod = 'local' | SignInProvider;

/** What the server offers to somebody who is not signed in. */
export interface SignInOptions {
  methods: SignInMethod[];
  registrationOpen: boolean;
  /** A forgotten password can be reset with an email. */
  passwordResetByMail: boolean;
  /** There is no administrator yet. Until then, the sign-in page only offers to create the first one. */
  setupNeeded: boolean;
}

export interface SignedInUser {
  id: string;
  userName: string;
  displayName: string;
  /** A provider does not always tell it. */
  email: string | null;
  emailConfirmed: boolean;
  /** Everything that the user may do, with what a permission includes. Pages ask `Session.has`. */
  permissions: string[];
}

export interface Credentials {
  userName: string;
  password: string;
}

export interface NewAccount extends Credentials {
  email: string;
}

/** One browser in which the user is signed in. */
export interface SignInSession {
  id: string;
  /** Such as "Chrome on Windows". */
  device: string | null;
  lastSeen: Date;
  /** The one of this page. */
  current: boolean;
}

export abstract class AccountApi {
  abstract options(): Observable<SignInOptions>;
  /** The signed-in user, or null. */
  abstract me(): Observable<SignedInUser | null>;
  abstract signIn(credentials: Credentials): Observable<SignedInUser>;
  /** The browser leaves the page for that of the provider, and comes back to `returnUrl`. */
  abstract startSignIn(provider: SignInProvider, returnUrl: string): void;
  abstract register(account: NewAccount): Observable<SignedInUser>;
  /** Creates the first administrator and signs in with it. */
  abstract setUp(account: NewAccount): Observable<SignedInUser>;
  abstract signOut(): Observable<void>;

  // The answer to these two is the same whether the account exists or not, so that nobody can find out who has one.
  abstract sendConfirmation(userNameOrEmail: string): Observable<void>;
  abstract sendPasswordLink(userNameOrEmail: string): Observable<void>;
  /** With the token of the link in the email. */
  abstract confirmEmail(token: string): Observable<void>;
  abstract resetPassword(token: string, newPassword: string): Observable<void>;

  abstract changeName(displayName: string): Observable<SignedInUser>;
  abstract changeEmail(email: string, password: string): Observable<SignedInUser>;
  abstract changePassword(password: string, newPassword: string): Observable<void>;
  abstract sessions(): Observable<SignInSession[]>;
  abstract endSession(id: string): Observable<void>;
  /** The providers with which the user can sign in as well. */
  abstract linkedProviders(): Observable<SignInProvider[]>;
  /** The browser leaves the page for that of the provider, once the password is right. */
  abstract linkProvider(provider: SignInProvider, password: string): Observable<void>;
  abstract unlinkProvider(provider: SignInProvider): Observable<void>;
  /** Deletes the own account for good and ends the session. */
  abstract deleteAccount(password: string): Observable<void>;
}

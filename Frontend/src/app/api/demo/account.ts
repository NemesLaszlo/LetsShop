import { DOCUMENT, inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  answer,
  answerData,
  changeScenario,
  Kept,
  refusal,
  scenario,
} from '@services/api/demo/data/scenario';
import {
  AccountApi,
  Credentials,
  NewAccount,
  SignedInUser,
  SignInOptions,
  SignInProvider,
  SignInSession,
} from '../account-api';
import { changePerson, me, people, withIncluded } from './people';

const sessions = new Kept<SignInSession[]>('sessions', () => {
  const ago = (hours: number) => new Date(Date.now() - hours * 3_600_000);
  return [
    { id: 's1', device: 'Chrome on Windows', lastSeen: ago(0), current: true },
    { id: 's2', device: 'Safari on iPhone', lastSeen: ago(26), current: false },
    { id: 's3', device: null, lastSeen: ago(200), current: false },
  ];
});
const linked = new Kept<SignInProvider[]>('linked', () => ['google']);

function signedIn(): SignedInUser {
  const user = me();
  if (!user) throw refusal(401, 'LoginRequired');
  const { id, userName, displayName, email } = user;
  return {
    id,
    userName,
    displayName,
    email,
    emailConfirmed: true,
    permissions: withIncluded(user.permissions),
  };
}

/** Everywhere the password "wrong" is wrong, and every other one is right. */
function check(password: string): void {
  if (password === 'wrong') {
    throw refusal(400, 'WrongPassword', { password: 'This password is wrong.' });
  }
}

@Injectable()
export class DemoAccountApi extends AccountApi {
  private readonly document = inject(DOCUMENT);

  options(): Observable<SignInOptions> {
    return answerData(() => ({
      methods: ['local', 'microsoft', 'google'],
      registrationOpen: true,
      passwordResetByMail: true,
      setupNeeded: false,
      ...scenario().options,
    }));
  }

  me(): Observable<SignedInUser | null> {
    return answer(() => (me() ? signedIn() : null));
  }

  signIn({ userName, password }: Credentials): Observable<SignedInUser> {
    return answer(() => {
      // Without the field, because the answer does not tell which of the two is wrong.
      if (password === 'wrong') throw refusal(400, 'WrongPassword');
      return this.enter(userName.trim().toLowerCase());
    });
  }

  startSignIn(_provider: SignInProvider, returnUrl: string): void {
    changeScenario({ user: 'anna' });
    this.document.location.assign(returnUrl);
  }

  register({ userName, email }: NewAccount): Observable<SignedInUser> {
    return answer(() => {
      if (people.value.some((one) => one.userName === userName.toLowerCase())) {
        throw refusal(409, 'UserNameTaken', { userName: 'This user name is taken.' });
      }
      const id = `u${people.value.length + 1}`;
      people.value = [
        ...people.value,
        {
          id,
          userName: userName.toLowerCase(),
          displayName: userName,
          email,
          permissions: [],
          disabled: false,
        },
      ];
      return this.enter(userName.toLowerCase());
    });
  }

  setUp(): Observable<SignedInUser> {
    return answer(() => {
      changeScenario({ options: { setupNeeded: false } });
      return this.enter('mark');
    });
  }

  signOut(): Observable<void> {
    return answer(() => changeScenario({ user: undefined }));
  }

  sendConfirmation(): Observable<void> {
    return answer(() => undefined);
  }

  sendPasswordLink(): Observable<void> {
    return answer(() => undefined);
  }

  confirmEmail(token: string): Observable<void> {
    return answer(() => this.checkToken(token));
  }

  resetPassword(token: string): Observable<void> {
    return answer(() => this.checkToken(token));
  }

  changeName(displayName: string): Observable<SignedInUser> {
    return this.change({ displayName });
  }

  changeEmail(email: string, password: string): Observable<SignedInUser> {
    return this.change({ email }, password);
  }

  changePassword(password: string): Observable<void> {
    return answer(() => check(password));
  }

  sessions(): Observable<SignInSession[]> {
    return answerData(() => sessions.value);
  }

  endSession(id: string): Observable<void> {
    return answer(() => {
      sessions.value = sessions.value.filter((one) => one.id !== id);
    });
  }

  linkedProviders(): Observable<SignInProvider[]> {
    return answerData(() => linked.value);
  }

  linkProvider(provider: SignInProvider, password: string): Observable<void> {
    return answer(() => {
      check(password);
      linked.value = [...linked.value, provider];
    });
  }

  unlinkProvider(provider: SignInProvider): Observable<void> {
    return answer(() => {
      linked.value = linked.value.filter((one) => one !== provider);
    });
  }

  deleteAccount(password: string): Observable<void> {
    return answer(() => {
      check(password);
      changeScenario({ user: undefined });
    });
  }

  /** Somebody without an account of the demo becomes Anna. */
  private enter(userName: string): SignedInUser {
    const known = people.value.some((one) => one.userName === userName);
    changeScenario({ user: known ? userName : 'anna' });
    return signedIn();
  }

  private change(change: { displayName?: string; email?: string }, password = '') {
    return answer(() => {
      check(password);
      changePerson(signedIn().id, change);
      return signedIn();
    });
  }

  private checkToken(token: string): void {
    if (token === 'old') throw refusal(400, 'InvalidToken');
  }
}

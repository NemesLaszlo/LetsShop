import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Observable, of, Subject, throwError } from 'rxjs';
import { AccountApi, SignedInUser } from '../api/account-api';
import { AppError } from './http/app-error';
import { Session } from './session';

const anna: SignedInUser = {
  id: 'u1',
  userName: 'anna',
  displayName: 'Anna',
  email: null,
  emailConfirmed: false,
  permissions: ['AuditReader'],
};

describe('Session', () => {
  const me = vi.fn<() => Observable<SignedInUser | null>>();
  const deleteAccount = vi.fn<() => Observable<void>>();
  let session: Session;
  let navigate: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    me.mockReset().mockReturnValue(of(anna));
    deleteAccount.mockReset().mockReturnValue(of(undefined));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AccountApi, useValue: { me, deleteAccount, signOut: () => of(undefined) } },
      ],
    });
    session = TestBed.inject(Session);
    navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true) as never;
  });
  const led = (page: string, returnUrl?: string) => [[page], { queryParams: { returnUrl } }];

  it('asks the server only once, and again after a failure', async () => {
    me.mockReturnValueOnce(throwError(() => new AppError('offline')));
    await expect(session.load()).rejects.toThrow();
    expect(await session.load()).toEqual(anna);
    expect(await session.load()).toEqual(anna);
    expect(me).toHaveBeenCalledTimes(2);
  });

  it.each([
    ['signOut', () => session.signOut()],
    ['deleteAccount', () => session.deleteAccount('secret')],
  ])('leads to the shop after %s', async (_name, leave) => {
    await session.load();
    await leave();
    expect(session.user()).toBeNull();
    expect(await session.load()).toBeNull();
    expect(navigate).toHaveBeenCalledExactlyOnceWith(...led('/'));
  });

  it('leads to the login and back when the server ends the session, once for many requests', async () => {
    await session.load();
    session.ended();
    session.ended();
    expect(session.user()).toBeNull();
    expect(navigate).toHaveBeenCalledExactlyOnceWith(...led('/login', '/'));
  });

  it('leaves a visitor alone who was never signed in', async () => {
    me.mockReturnValue(of(null));
    await session.load();
    session.ended();
    expect(navigate).not.toHaveBeenCalled();
  });

  it('stays when the account could not be deleted', async () => {
    await session.load();
    deleteAccount.mockReturnValue(throwError(() => new AppError('invalid')));
    await expect(session.deleteAccount('wrong')).rejects.toThrow();
    expect(session.user()).toEqual(anna);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('takes over a new name, but nobody who signed out in the meantime', async () => {
    await session.load();
    me.mockReturnValue(of({ ...anna, displayName: 'Anna B.' }));
    await session.refresh();
    expect(session.user()?.displayName).toBe('Anna B.');

    const late = new Subject<SignedInUser>();
    me.mockReturnValue(late);
    const refreshed = session.refresh();
    await session.signOut();
    late.next(anna);
    await refreshed;
    expect(session.user()).toBeNull();
  });

  it('keeps the user when "refresh" fails', async () => {
    await session.load();
    me.mockReturnValue(throwError(() => new AppError('offline')));
    await session.refresh();
    expect(session.user()).toEqual(anna);
    expect(session.userId()).toBe('u1');
  });

  it('knows what the user may do, and nothing without one', async () => {
    expect(session.has('AuditReader')).toBe(false);
    await session.load();
    expect(session.has('AuditReader')).toBe(true);
    expect(session.has('OrderReader')).toBe(false);
  });
});

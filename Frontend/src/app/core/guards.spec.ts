import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of, throwError } from 'rxjs';
import { AccountApi, SignedInUser, SignInOptions } from '../api/account-api';
import { AppApi } from '../api/app-api';
import { needs, registrationGuard, signedInGuard, signedOutGuard, startGuard } from './guards';
import { AppError } from './http/app-error';

@Component({ template: '' })
class Page {}

const anna: SignedInUser = {
  id: 'u1',
  userName: 'anna',
  displayName: 'Anna',
  email: 'anna@example.com',
  emailConfirmed: true,
  permissions: [],
};
const reader: SignedInUser = { ...anna, permissions: ['OrderReader'] };

interface Server {
  user?: SignedInUser | null | AppError;
  options?: Partial<SignInOptions> | AppError;
  app?: AppError;
}

/** Opens the address and returns the one where the guards lead to. */
async function open(url: string, { user = null, options = {}, app }: Server = {}) {
  const answer = <T>(value: T | AppError) =>
    value instanceof AppError ? throwError(() => value) : of(value);
  const offered = { registrationOpen: true, setupNeeded: false };
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        { path: 'login', component: Page, canActivate: [signedOutGuard] },
        { path: 'register', component: Page, canActivate: [signedOutGuard, registrationGuard] },
        { path: 'orders', component: Page, canActivate: [signedInGuard] },
        {
          path: 'admin',
          component: Page,
          canActivate: [signedInGuard, needs('OrderReader')],
        },
        { path: 'no-permission', component: Page },
        { path: 'server-error', component: Page },
        { path: '', component: Page, canActivate: [startGuard] },
      ]),
      { provide: AppApi, useValue: { details: () => answer(app ?? {}) } },
      {
        provide: AccountApi,
        useValue: {
          me: () => answer(user),
          options: () => answer(options instanceof AppError ? options : { ...offered, ...options }),
        },
      },
    ],
  });
  const harness = await RouterTestingHarness.create();
  await harness.navigateByUrl(url);
  return TestBed.inject(Router).lastSuccessfulNavigation()?.finalUrl?.toString();
}

describe('guards', () => {
  it('let everybody into the shop', async () => {
    expect(await open('/')).toBe('/');
  });

  it.each<[string, Server]>([
    ['the shop', { app: new AppError('offline') }],
    ['the user', { user: new AppError('server') }],
  ])('show the error page when the server does not tell about %s', async (_what, server) => {
    expect(await open('/', server)).toBe('/server-error?returnUrl=%2F');
  });

  it('lead somebody who is not signed in to the login and back', async () => {
    expect(await open('/orders')).toBe('/login?returnUrl=%2Forders');
    TestBed.resetTestingModule();
    expect(await open('/admin')).toBe('/login?returnUrl=%2Fadmin');
  });

  it('let a customer in', async () => {
    expect(await open('/orders', { user: anna })).toBe('/orders');
  });

  it('keep a signed-in customer away from the login', async () => {
    expect(await open('/login', { user: anna })).toBe('/');
  });

  it('let only those in who have the permission', async () => {
    expect(await open('/admin', { user: anna })).toBe('/no-permission');
    TestBed.resetTestingModule();
    expect(await open('/admin', { user: reader })).toBe('/admin');
  });

  it('open the registration when the server offers it', async () => {
    expect(await open('/register')).toBe('/register');
  });

  it.each<[string, Server['options']]>([
    ['is closed', { registrationOpen: false }],
    ['waits for the first administrator', { setupNeeded: true }],
    ['cannot be asked for', new AppError('offline')],
  ])('lead to the login when the registration %s', async (_text, options) => {
    expect(await open('/register', { options })).toBe('/login');
  });
});

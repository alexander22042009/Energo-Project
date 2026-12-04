import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';

import { authGuard, guestGuard, roleGuard } from './auth.guards';
import { SESSION_STORAGE_KEY } from './auth.service';
import { Roles } from './roles';

function signIn(roles: string[]) {
  localStorage.setItem(
    SESSION_STORAGE_KEY,
    JSON.stringify({
      token: 'token',
      expiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
      user: { id: '1', email: 'user@school.bg', fullName: 'Тест Потребител', roles },
    })
  );
}

function run(guard: CanActivateFn, url = '/readings') {
  return TestBed.runInInjectionContext(() =>
    guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot)
  );
}

const asUrl = (result: unknown) => (result as UrlTree).toString();

describe('auth guards', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient()] });
  });

  afterEach(() => localStorage.clear());

  it('authGuard sends anonymous users to login and remembers where they were going', () => {
    expect(asUrl(run(authGuard, '/readings'))).toBe('/login?returnUrl=%2Freadings');
  });

  it('authGuard lets signed-in users through', () => {
    signIn([Roles.Operator]);
    expect(run(authGuard)).toBe(true);
  });

  it('guestGuard sends signed-in users from login to the dashboard', () => {
    signIn([Roles.Operator]);
    expect(asUrl(run(guestGuard))).toBe('/dashboard');
  });

  it('roleGuard allows a user with one of the roles', () => {
    signIn([Roles.Director]);
    expect(run(roleGuard(Roles.Administrator, Roles.Director))).toBe(true);
  });

  it('roleGuard sends a user without the role to the dashboard', () => {
    signIn([Roles.Operator]);
    expect(asUrl(run(roleGuard(Roles.Administrator)))).toBe('/dashboard');
  });
});

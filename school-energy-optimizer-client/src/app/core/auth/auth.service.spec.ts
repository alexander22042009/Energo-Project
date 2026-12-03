import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { AuthService, SESSION_STORAGE_KEY } from './auth.service';

const user = { id: '1', email: 'operator@school.bg', fullName: 'Иван Петров', roles: ['Operator'] };

describe('AuthService', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
  });

  afterEach(() => localStorage.clear());

  it('should store the session after a successful login', () => {
    const auth = TestBed.inject(AuthService);
    const http = TestBed.inject(HttpTestingController);
    const expiresAtUtc = new Date(Date.now() + 3_600_000).toISOString();

    auth.login('operator@school.bg', 'secret-pass').subscribe();
    const request = http.expectOne('/api/auth/login');
    expect(request.request.body).toEqual({ email: 'operator@school.bg', password: 'secret-pass' });
    request.flush({ token: 'jwt-token', expiresAtUtc, user });

    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.user()?.fullName).toBe('Иван Петров');
    expect(auth.token).toBe('jwt-token');
    expect(auth.hasRole('Operator')).toBe(true);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toContain('jwt-token');
  });

  it('should clear the session on logout', () => {
    localStorage.setItem(
      SESSION_STORAGE_KEY,
      JSON.stringify({ token: 'jwt-token', expiresAtUtc: new Date(Date.now() + 60_000).toISOString(), user })
    );
    const auth = TestBed.inject(AuthService);
    expect(auth.isAuthenticated()).toBe(true);

    auth.logout();

    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.token).toBeNull();
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('should ignore an expired stored session', () => {
    localStorage.setItem(
      SESSION_STORAGE_KEY,
      JSON.stringify({ token: 'old-token', expiresAtUtc: new Date(Date.now() - 1_000).toISOString(), user })
    );

    const auth = TestBed.inject(AuthService);

    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });
});

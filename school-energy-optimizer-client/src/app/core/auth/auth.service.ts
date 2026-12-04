import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, map } from 'rxjs';

import { AuthUser, JoinRequest, LoginResponse, StoredSession } from './auth.models';

export const SESSION_STORAGE_KEY = 'energo.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<StoredSession | null>(this.readStoredSession());

  readonly user = computed<AuthUser | null>(() => this.session()?.user ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);

  /** The access token, or null when there is no session or it has expired. */
  get token(): string | null {
    const current = this.session();
    if (!current) {
      return null;
    }
    if (this.isExpired(current)) {
      this.logout();
      return null;
    }
    return current.token;
  }

  login(email: string, password: string): Observable<AuthUser> {
    return this.http.post<LoginResponse>('/api/auth/login', { email, password }).pipe(
      map((response) => {
        const stored: StoredSession = {
          token: response.token,
          expiresAtUtc: response.expiresAtUtc,
          user: response.user,
        };
        localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(stored));
        this.session.set(stored);
        return response.user;
      })
    );
  }

  /** Sends a request to join; the account works only after an administrator approves it. */
  requestToJoin(request: JoinRequest): Observable<string> {
    return this.http
      .post<{ message: string }>('/api/auth/register', request)
      .pipe(map((response) => response.message));
  }

  logout(): void {
    localStorage.removeItem(SESSION_STORAGE_KEY);
    this.session.set(null);
  }

  hasRole(role: string): boolean {
    return this.user()?.roles.includes(role) ?? false;
  }

  private readStoredSession(): StoredSession | null {
    const raw = localStorage.getItem(SESSION_STORAGE_KEY);
    if (!raw) {
      return null;
    }
    try {
      const stored = JSON.parse(raw) as StoredSession;
      if (!stored.token || this.isExpired(stored)) {
        localStorage.removeItem(SESSION_STORAGE_KEY);
        return null;
      }
      return stored;
    } catch {
      localStorage.removeItem(SESSION_STORAGE_KEY);
      return null;
    }
  }

  private isExpired(stored: StoredSession): boolean {
    return new Date(stored.expiresAtUtc).getTime() <= Date.now();
  }
}

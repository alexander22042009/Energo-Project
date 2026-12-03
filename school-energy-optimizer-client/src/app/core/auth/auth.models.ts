export interface AuthUser {
  id: string;
  email: string;
  fullName: string;
  roles: string[];
}

/** Response of POST /api/auth/login. */
export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  user: AuthUser;
}

/** What is kept in localStorage between visits. */
export interface StoredSession {
  token: string;
  expiresAtUtc: string;
  user: AuthUser;
}

import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Role } from '../auth/roles';

export interface AccountRequest {
  id: string;
  email: string;
  fullName: string;
  requestedRole: Role | null;
  createdOn: string;
}

@Injectable({ providedIn: 'root' })
export class AccountRequestsService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/account-requests';

  getPending(): Observable<AccountRequest[]> {
    return this.http.get<AccountRequest[]>(this.url);
  }

  approve(id: string, role: Role): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/approve`, { role });
  }

  reject(id: string): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/reject`, {});
  }
}

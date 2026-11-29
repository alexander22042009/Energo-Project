import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, startWith } from 'rxjs';

import { ApiStatusService } from '../../core/api-status.service';

type ConnectionState = 'checking' | 'connected' | 'no-database' | 'offline';

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  private readonly apiStatus = inject(ApiStatusService);

  protected readonly connection = toSignal(
    this.apiStatus.getStatus().pipe(
      map((status): ConnectionState => (status.databaseAvailable ? 'connected' : 'no-database')),
      catchError(() => of<ConnectionState>('offline')),
      startWith<ConnectionState>('checking')
    ),
    { initialValue: 'checking' as ConnectionState }
  );
}

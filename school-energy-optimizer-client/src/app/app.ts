import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterOutlet } from '@angular/router';
import { catchError, map, of, startWith } from 'rxjs';

import { ApiStatusService } from './core/api-status.service';

type ConnectionState = 'checking' | 'connected' | 'no-database' | 'offline';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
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

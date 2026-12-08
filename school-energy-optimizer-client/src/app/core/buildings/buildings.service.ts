import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export interface Building {
  id: string;
  name: string;
  address: string;
  totalAreaSqM: number;
  description: string | null;
  zoneCount: number;
}

export interface BuildingInput {
  name: string;
  address: string;
  totalAreaSqM: number;
  description: string | null;
}

@Injectable({ providedIn: 'root' })
export class BuildingsService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/buildings';

  getAll(): Observable<Building[]> {
    return this.http.get<Building[]>(this.url);
  }

  getById(id: string): Observable<Building> {
    return this.http.get<Building>(`${this.url}/${id}`);
  }

  create(input: BuildingInput): Observable<Building> {
    return this.http.post<Building>(this.url, input);
  }

  update(id: string, input: BuildingInput): Observable<Building> {
    return this.http.put<Building>(`${this.url}/${id}`, input);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}

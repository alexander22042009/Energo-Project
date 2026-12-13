import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export const ZONE_TYPES = [
  'Classroom',
  'Gym',
  'ComputerLab',
  'Laboratory',
  'Library',
  'Cafeteria',
  'Corridor',
  'Office',
  'Stairs',
  'Other',
] as const;

export type ZoneType = (typeof ZONE_TYPES)[number];

export const ZONE_TYPE_LABELS: Record<ZoneType, string> = {
  Classroom: 'Класна стая',
  Gym: 'Физкултурен салон',
  ComputerLab: 'Компютърен кабинет',
  Laboratory: 'Лаборатория',
  Library: 'Библиотека',
  Cafeteria: 'Столова',
  Corridor: 'Коридор',
  Office: 'Канцелария',
  Stairs: 'Стълбище',
  Other: 'Друго',
};

export interface Zone {
  id: string;
  buildingId: string;
  name: string;
  floor: number;
  areaSqM: number;
  zoneType: ZoneType;
  meterPointCount: number;
}

export interface ZoneInput {
  name: string;
  floor: number;
  areaSqM: number;
  zoneType: ZoneType;
}

@Injectable({ providedIn: 'root' })
export class ZonesService {
  private readonly http = inject(HttpClient);

  getById(id: string): Observable<Zone> {
    return this.http.get<Zone>(`/api/zones/${id}`);
  }

  getByBuilding(buildingId: string): Observable<Zone[]> {
    return this.http.get<Zone[]>(`/api/buildings/${buildingId}/zones`);
  }

  create(buildingId: string, input: ZoneInput): Observable<Zone> {
    return this.http.post<Zone>(`/api/buildings/${buildingId}/zones`, input);
  }

  update(id: string, input: ZoneInput): Observable<Zone> {
    return this.http.put<Zone>(`/api/zones/${id}`, input);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/zones/${id}`);
  }
}

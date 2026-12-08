import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export const ENERGY_TYPES = ['Electricity', 'Heating', 'Water'] as const;

export type EnergyType = (typeof ENERGY_TYPES)[number];

export const ENERGY_TYPE_LABELS: Record<EnergyType, string> = {
  Electricity: 'Електроенергия',
  Heating: 'Отопление',
  Water: 'Вода',
};

export interface MeterPoint {
  id: string;
  zoneId: string;
  zoneName: string;
  buildingId: string;
  buildingName: string;
  name: string;
  serialNumber: string;
  energyType: EnergyType;
  isActive: boolean;
  readingCount: number;
}

export interface MeterPointInput {
  name: string;
  serialNumber: string;
  energyType: EnergyType;
  isActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class MeterPointsService {
  private readonly http = inject(HttpClient);

  getAll(): Observable<MeterPoint[]> {
    return this.http.get<MeterPoint[]>('/api/meter-points');
  }

  getByZone(zoneId: string): Observable<MeterPoint[]> {
    return this.http.get<MeterPoint[]>(`/api/zones/${zoneId}/meter-points`);
  }

  create(zoneId: string, input: MeterPointInput): Observable<MeterPoint> {
    return this.http.post<MeterPoint>(`/api/zones/${zoneId}/meter-points`, input);
  }

  update(id: string, input: MeterPointInput): Observable<MeterPoint> {
    return this.http.put<MeterPoint>(`/api/meter-points/${id}`, input);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/meter-points/${id}`);
  }
}

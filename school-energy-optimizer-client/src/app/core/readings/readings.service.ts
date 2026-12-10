import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { EnergyType } from '../meter-points/meter-points.service';

/** The unit each kind of meter counts in. */
export const ENERGY_UNITS: Record<EnergyType, string> = {
  Electricity: 'kWh',
  Heating: 'kWh',
  Water: 'm³',
};

export interface Reading {
  id: string;
  meterPointId: string;
  meterPointName: string;
  zoneName: string;
  buildingName: string;
  energyType: EnergyType;
  /** Local school time, without a time zone, e.g. "2026-12-08T09:30:00". */
  timestamp: string;
  value: number;
  calculatedCost: number;
  tariffId: string;
  tariffName: string;
  pricePerUnit: number;
  isNightTariff: boolean;
  source: 'Manual' | 'CsvImport';
  recordedBy: string;
}

export interface ReadingInput {
  meterPointId: string;
  /** Value of a datetime-local field, e.g. "2026-12-08T09:30". */
  timestamp: string;
  value: number;
}

/** Every part is optional. Dates are "yyyy-MM-dd" and both ends are included. */
export interface ReadingFilter {
  meterPointId?: string;
  from?: string;
  to?: string;
}

@Injectable({ providedIn: 'root' })
export class ReadingsService {
  private readonly http = inject(HttpClient);

  getAll(filter: ReadingFilter = {}): Observable<Reading[]> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filter)) {
      if (value) {
        params = params.set(key, value);
      }
    }
    return this.http.get<Reading[]>('/api/readings', { params });
  }

  create(input: ReadingInput): Observable<Reading> {
    return this.http.post<Reading>('/api/readings', input);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/readings/${id}`);
  }
}

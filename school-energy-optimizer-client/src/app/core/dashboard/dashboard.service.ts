import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ZoneType } from '../zones/zones.service';

/** A meter that used far more than usual in that hour. */
export interface HourIssue {
  title: string;
  kwh: number;
  usualKwh: number;
  deviationPercentage: number;
  /** Text of the anomaly alert, when there is one. */
  description: string | null;
}

export interface DashboardHour {
  hour: number;
  kwh: number;
  isSchoolTime: boolean;
  isAnomaly: boolean;
  issues: HourIssue[];
}

export interface DashboardSchoolDay {
  date: string;
  hours: DashboardHour[];
}

export interface PlanRoom {
  zoneId: string;
  name: string;
  zoneType: ZoneType;
  /** Position and size in plan units; one unit is 10 px and a floor is 66 × 30 units. */
  x: number;
  y: number;
  width: number;
  height: number;
  /** This month's kWh; null when the room has no electricity or heating meters. */
  kwh: number | null;
  hasCriticalAlert: boolean;
}

export interface DashboardFloor {
  floor: number;
  rooms: PlanRoom[];
}

export interface DashboardNote {
  id: string;
  detectedOn: string;
  title: string;
  description: string | null;
  deviationPercentage: number;
  isCritical: boolean;
}

export interface Dashboard {
  buildingId: string | null;
  buildingName: string | null;
  studentCount: number | null;
  buildings: { id: string; name: string }[];
  monthStart: string;
  today: string;
  monthKwh: number;
  /** kWh of the same days of last month, for a fair comparison. */
  previousMonthKwhToDate: number;
  monthCost: number;
  outsideSchoolPercent: number;
  kwhPerStudent: number | null;
  openAlertCount: number;
  criticalAlertCount: number;
  schoolDay: DashboardSchoolDay | null;
  floors: DashboardFloor[];
  notes: DashboardNote[];
}

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly http = inject(HttpClient);

  get(buildingId?: string): Observable<Dashboard> {
    const params = buildingId ? new HttpParams().set('buildingId', buildingId) : undefined;
    return this.http.get<Dashboard>('/api/dashboard', { params });
  }
}

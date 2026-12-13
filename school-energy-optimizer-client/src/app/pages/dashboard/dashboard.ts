import { DatePipe, DecimalPipe, UpperCasePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import {
  Dashboard as DashboardData,
  DashboardFloor,
  DashboardHour,
  DashboardService,
  PlanRoom,
} from '../../core/dashboard/dashboard.service';

/** Opacity of the teal heat layer for each of the five steps of the legend, low to high. */
export const HEAT_STEPS = [0.08, 0.25, 0.45, 0.65, 0.9] as const;

/** Rooms without electricity or heating meters (corridors, toilets) get the lightest tint. */
const NO_METER_HEAT = 0.07;

/** Rooms with meters are tinted from the least to the most used one on the floor, as in the design. */
const ROOM_HEAT_MIN = 0.2;
const ROOM_HEAT_MAX = 0.7;

/** Tallest bar of the school-day chart, in px. */
const BAR_MAX_HEIGHT = 179;

/** Start page: this month, one school day by hours, the floor plan and the newest notes. */
@Component({
  selector: 'app-dashboard',
  imports: [DatePipe, DecimalPipe, UpperCasePipe, RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  private readonly dashboardService = inject(DashboardService);

  protected readonly heatSteps = HEAT_STEPS;
  protected readonly data = signal<DashboardData | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly selectedFloor = signal<number | null>(null);
  /** Hour of the chart under the mouse or keyboard focus. */
  protected readonly hoveredHour = signal<number | null>(null);

  /** Change of kWh against the same days of last month, in whole percent; null without data last month. */
  protected readonly change = computed(() => {
    const d = this.data();
    if (!d || d.previousMonthKwhToDate === 0) {
      return null;
    }
    return Math.round(((d.monthKwh - d.previousMonthKwhToDate) / d.previousMonthKwhToDate) * 100);
  });

  /** First day of last month, for its name in the comparison. */
  protected readonly previousMonth = computed(() => {
    const d = this.data();
    if (!d) {
      return null;
    }
    const start = new Date(d.monthStart);
    return new Date(start.getFullYear(), start.getMonth() - 1, 1);
  });

  protected readonly hovered = computed(() => {
    const hour = this.hoveredHour();
    return hour === null ? null : (this.data()?.schoolDay?.hours.find((h) => h.hour === hour) ?? null);
  });

  protected readonly maxHourKwh = computed(() =>
    Math.max(0, ...(this.data()?.schoolDay?.hours.map((h) => h.kwh) ?? []))
  );

  protected readonly floor = computed<DashboardFloor | null>(() => {
    const floors = this.data()?.floors ?? [];
    const chosen = this.selectedFloor();
    return (
      floors.find((f) => f.floor === chosen) ??
      floors.find((f) => f.rooms.some((r) => r.hasCriticalAlert)) ??
      floors[0] ??
      null
    );
  });

  /** Lowest and highest kWh of the rooms with meters on the shown floor, leaving out rooms marked as critical. */
  private readonly roomKwhRange = computed(() => {
    const values = (this.floor()?.rooms ?? [])
      .filter((r) => !r.hasCriticalAlert && r.kwh !== null)
      .map((r) => r.kwh as number);
    return values.length ? { min: Math.min(...values), max: Math.max(...values) } : null;
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.dashboardService.get().subscribe({
      next: (data) => {
        this.data.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.loadError.set('Таблото не можа да се зареди. Проверете връзката със сървъра.');
        this.loading.set(false);
      },
    });
  }

  protected floorLabel(floor: number): string {
    if (floor < 0) {
      return floor === -1 ? 'Мазе' : `Мазе ${-floor}`;
    }
    return floor === 0 ? 'Партер' : `Етаж ${floor}`;
  }

  protected barHeight(hour: DashboardHour): number {
    const max = this.maxHourKwh();
    return max === 0 ? 0 : Math.max(2, (hour.kwh / max) * BAR_MAX_HEIGHT);
  }

  protected heat(room: PlanRoom): number {
    const range = this.roomKwhRange();
    if (room.kwh === null || !range) {
      return NO_METER_HEAT;
    }
    const share = range.max === range.min ? 1 : (room.kwh - range.min) / (range.max - range.min);
    return ROOM_HEAT_MIN + share * (ROOM_HEAT_MAX - ROOM_HEAT_MIN);
  }

  protected hourLabel(hour: number): string {
    return `${String(hour).padStart(2, '0')}:00`;
  }

  protected hourRange(hour: number): string {
    return `${this.hourLabel(hour)}–${this.hourLabel((hour + 1) % 24)}`;
  }
}

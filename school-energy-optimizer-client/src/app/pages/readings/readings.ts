import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { AuthService } from '../../core/auth/auth.service';
import { Roles } from '../../core/auth/roles';
import { describeSaveErrors } from '../../core/http-errors';
import { ENERGY_TYPE_LABELS, MeterPoint, MeterPointsService } from '../../core/meter-points/meter-points.service';
import { ENERGY_UNITS, Reading, ReadingFilter, ReadingsService } from '../../core/readings/readings.service';

/** "yyyy-MM-ddTHH:mm" in local time, the format of a datetime-local field. */
function localDateTime(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return (
    `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}` +
    `T${pad(date.getHours())}:${pad(date.getMinutes())}`
  );
}

/** Same limit as ReadingService.MaxListSize on the server. */
const MAX_READINGS = 500;

/** All readings with a filter by meter point and period, and a form for entering a new one. */
@Component({
  selector: 'app-readings',
  imports: [ReactiveFormsModule, DatePipe, DecimalPipe],
  templateUrl: './readings.html',
  host: { class: 'data-page' },
})
export class Readings {
  private readonly readingsService = inject(ReadingsService);
  private readonly meterPointsService = inject(MeterPointsService);
  private readonly auth = inject(AuthService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly energyLabels = ENERGY_TYPE_LABELS;
  protected readonly units = ENERGY_UNITS;
  protected readonly canEnter = computed(() => this.auth.hasRole(Roles.Administrator) || this.auth.hasRole(Roles.Operator));
  protected readonly canDelete = computed(() => this.auth.hasRole(Roles.Administrator));

  protected readonly meterPoints = signal<MeterPoint[]>([]);
  protected readonly activePoints = computed(() => this.meterPoints().filter((m) => m.isActive));
  protected readonly readings = signal<Reading[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly formOpen = signal(false);
  protected readonly saving = signal(false);
  protected readonly formErrors = signal<string[]>([]);
  protected readonly notice = signal<string | null>(null);

  protected readonly totalCost = computed(() => this.readings().reduce((sum, r) => sum + r.calculatedCost, 0));
  /** The API returns at most this many readings, newest first; a full list means older ones are left out. */
  protected readonly isCapped = computed(() => this.readings().length >= MAX_READINGS);

  protected readonly filter = this.fb.group({
    meterPointId: [''],
    from: [''],
    to: [''],
  });

  protected readonly form = this.fb.group({
    meterPointId: ['', [Validators.required]],
    timestamp: ['', [Validators.required]],
    value: [null as number | null, [Validators.required, Validators.min(0), Validators.max(1_000_000)]],
  });

  /** Unit of the meter point chosen in the form, shown next to the value. */
  protected readonly formUnit = signal<string>('');

  constructor() {
    this.meterPointsService.getAll().subscribe({
      next: (points) => this.meterPoints.set(points),
      error: () => this.meterPoints.set([]),
    });
    this.form.controls.meterPointId.valueChanges.subscribe((id) => {
      const point = this.meterPoints().find((m) => m.id === id);
      this.formUnit.set(point ? this.units[point.energyType] : '');
    });
    this.load();
  }

  protected load(): void {
    const { meterPointId, from, to } = this.filter.getRawValue();
    if (from && to && from > to) {
      this.loadError.set('Крайната дата трябва да е след началната.');
      this.readings.set([]);
      this.loading.set(false);
      return;
    }

    const filter: ReadingFilter = { meterPointId, from, to };
    this.loading.set(true);
    this.loadError.set(null);
    this.readingsService.getAll(filter).subscribe({
      next: (readings) => {
        this.readings.set(readings);
        this.loading.set(false);
      },
      error: () => {
        this.loadError.set('Показанията не можаха да се заредят. Проверете връзката със сървъра.');
        this.loading.set(false);
      },
    });
  }

  protected clearFilter(): void {
    this.filter.reset({ meterPointId: '', from: '', to: '' });
    this.load();
  }

  protected get hasFilter(): boolean {
    const { meterPointId, from, to } = this.filter.getRawValue();
    return !!(meterPointId || from || to);
  }

  protected openForm(): void {
    this.form.reset({ meterPointId: this.filter.controls.meterPointId.value, timestamp: localDateTime(new Date()), value: null });
    this.formErrors.set([]);
    this.notice.set(null);
    this.formOpen.set(true);
  }

  protected closeForm(): void {
    this.formOpen.set(false);
  }

  protected showError(control: keyof typeof this.form.controls): boolean {
    const c = this.form.controls[control];
    return c.invalid && c.touched;
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.formErrors.set([]);
    this.readingsService
      .create({ meterPointId: value.meterPointId, timestamp: value.timestamp, value: value.value! })
      .subscribe({
        next: (saved) => {
          this.saving.set(false);
          this.formOpen.set(false);
          this.notice.set(
            `Показанието е записано. Цена: ${this.formatMoney(saved.calculatedCost)} € ` +
              `по тарифа „${saved.tariffName}“ (${this.formatMoney(saved.pricePerUnit)} € за ${this.units[saved.energyType]}).`
          );
          this.load();
        },
        error: (err: unknown) => {
          this.saving.set(false);
          this.formErrors.set(describeSaveErrors(err));
        },
      });
  }

  protected remove(reading: Reading): void {
    if (!confirm(`Да се изтрие ли показанието за „${reading.meterPointName}“?`)) {
      return;
    }

    this.notice.set(null);
    this.readingsService.delete(reading.id).subscribe({
      next: () => {
        this.readings.update((list) => list.filter((r) => r.id !== reading.id));
        this.notice.set('Показанието е изтрито.');
      },
      error: (err: unknown) => this.notice.set(describeSaveErrors(err)[0]),
    });
  }

  private formatMoney(amount: number): string {
    return amount.toLocaleString('bg-BG', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }
}

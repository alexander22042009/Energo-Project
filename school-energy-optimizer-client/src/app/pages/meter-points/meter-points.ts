import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { forkJoin, map, switchMap } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { Roles } from '../../core/auth/roles';
import { BuildingsService } from '../../core/buildings/buildings.service';
import { describeSaveErrors } from '../../core/http-errors';
import {
  ENERGY_TYPES,
  ENERGY_TYPE_LABELS,
  EnergyType,
  MeterPoint,
  MeterPointInput,
  MeterPointsService,
} from '../../core/meter-points/meter-points.service';
import { Zone, ZonesService } from '../../core/zones/zones.service';

type FormMode = { kind: 'closed' } | { kind: 'create' } | { kind: 'edit'; meterPoint: MeterPoint };

/** The meter points of one zone, opened from the zones list. */
@Component({
  selector: 'app-meter-points',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './meter-points.html',
  host: { class: 'data-page' },
})
export class MeterPoints {
  private readonly meterPointsService = inject(MeterPointsService);
  private readonly zonesService = inject(ZonesService);
  private readonly buildingsService = inject(BuildingsService);
  private readonly auth = inject(AuthService);

  /** Comes from the route: /zones/:zoneId/meter-points */
  readonly zoneId = input.required<string>();

  protected readonly energyTypes = ENERGY_TYPES;
  protected readonly energyLabels = ENERGY_TYPE_LABELS;
  protected readonly canEdit = computed(() => this.auth.hasRole(Roles.Administrator));
  protected readonly zone = signal<Zone | null>(null);
  protected readonly buildingName = signal<string | null>(null);
  protected readonly meterPoints = signal<MeterPoint[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly mode = signal<FormMode>({ kind: 'closed' });
  protected readonly saving = signal(false);
  protected readonly formErrors = signal<string[]>([]);
  protected readonly notice = signal<string | null>(null);

  protected readonly activeCount = computed(() => this.meterPoints().filter((m) => m.isActive).length);

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    serialNumber: ['', [Validators.required, Validators.maxLength(100)]],
    energyType: ['Electricity' as EnergyType, [Validators.required]],
    isActive: [true],
  });

  constructor() {
    effect(() => {
      const id = this.zoneId();
      untracked(() => this.load(id));
    });
  }

  protected load(zoneId = this.zoneId()): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.mode.set({ kind: 'closed' });
    this.zonesService
      .getById(zoneId)
      .pipe(
        switchMap((zone) =>
          forkJoin({
            building: this.buildingsService.getById(zone.buildingId),
            meterPoints: this.meterPointsService.getByZone(zoneId),
          }).pipe(map((rest) => ({ zone, ...rest })))
        )
      )
      .subscribe({
        next: ({ zone, building, meterPoints }) => {
          this.zone.set(zone);
          this.buildingName.set(building.name);
          this.meterPoints.set(meterPoints);
          this.loading.set(false);
        },
        error: (err: unknown) => {
          this.zone.set(null);
          this.loadError.set(
            err instanceof HttpErrorResponse && err.status === 404
              ? 'Тази зона не съществува. Може да е била изтрита.'
              : 'Точките не можаха да се заредят. Проверете връзката със сървъра.'
          );
          this.loading.set(false);
        },
      });
  }

  protected openCreate(): void {
    this.form.reset({ name: '', serialNumber: '', energyType: 'Electricity', isActive: true });
    this.formErrors.set([]);
    this.notice.set(null);
    this.mode.set({ kind: 'create' });
  }

  protected openEdit(meterPoint: MeterPoint): void {
    this.form.reset({
      name: meterPoint.name,
      serialNumber: meterPoint.serialNumber,
      energyType: meterPoint.energyType,
      isActive: meterPoint.isActive,
    });
    this.formErrors.set([]);
    this.notice.set(null);
    this.mode.set({ kind: 'edit', meterPoint });
  }

  protected closeForm(): void {
    this.mode.set({ kind: 'closed' });
  }

  protected isEditing(meterPoint: MeterPoint): boolean {
    const current = this.mode();
    return current.kind === 'edit' && current.meterPoint.id === meterPoint.id;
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
    const input: MeterPointInput = {
      name: value.name,
      serialNumber: value.serialNumber,
      energyType: value.energyType,
      isActive: value.isActive,
    };

    const current = this.mode();
    const request =
      current.kind === 'edit'
        ? this.meterPointsService.update(current.meterPoint.id, input)
        : this.meterPointsService.create(this.zoneId(), input);

    this.saving.set(true);
    this.formErrors.set([]);
    request.subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.meterPoints.update((list) =>
          [...list.filter((m) => m.id !== saved.id), saved].sort((a, b) => a.name.localeCompare(b.name, 'bg'))
        );
        this.notice.set(current.kind === 'edit' ? 'Точката е обновена.' : 'Точката е добавена.');
        this.mode.set({ kind: 'closed' });
      },
      error: (err: unknown) => {
        this.saving.set(false);
        this.formErrors.set(describeSaveErrors(err));
      },
    });
  }

  protected remove(meterPoint: MeterPoint): void {
    if (!confirm(`Да се изтрие ли точката „${meterPoint.name}“?`)) {
      return;
    }

    this.notice.set(null);
    this.meterPointsService.delete(meterPoint.id).subscribe({
      next: () => {
        this.meterPoints.update((list) => list.filter((m) => m.id !== meterPoint.id));
        this.notice.set('Точката е изтрита.');
      },
      error: (err: unknown) => {
        this.notice.set(describeSaveErrors(err)[0]);
      },
    });
  }
}

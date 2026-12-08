import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { Roles } from '../../core/auth/roles';
import { Building, BuildingsService } from '../../core/buildings/buildings.service';
import { describeSaveErrors } from '../../core/http-errors';
import { ZONE_TYPES, ZONE_TYPE_LABELS, Zone, ZoneInput, ZoneType, ZonesService } from '../../core/zones/zones.service';

type FormMode = { kind: 'closed' } | { kind: 'create' } | { kind: 'edit'; zone: Zone };

/** The zones (rooms and areas) of one building, opened from the buildings list. */
@Component({
  selector: 'app-zones',
  imports: [ReactiveFormsModule, DecimalPipe, RouterLink],
  templateUrl: './zones.html',
  host: { class: 'data-page' },
})
export class Zones {
  private readonly zonesService = inject(ZonesService);
  private readonly buildingsService = inject(BuildingsService);
  private readonly auth = inject(AuthService);

  /** Comes from the route: /buildings/:buildingId/zones */
  readonly buildingId = input.required<string>();

  protected readonly zoneTypes = ZONE_TYPES;
  protected readonly typeLabels = ZONE_TYPE_LABELS;
  protected readonly canEdit = computed(() => this.auth.hasRole(Roles.Administrator));
  protected readonly building = signal<Building | null>(null);
  protected readonly zones = signal<Zone[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly mode = signal<FormMode>({ kind: 'closed' });
  protected readonly saving = signal(false);
  protected readonly formErrors = signal<string[]>([]);
  protected readonly notice = signal<string | null>(null);

  protected readonly totalArea = computed(() => this.zones().reduce((sum, z) => sum + z.areaSqM, 0));

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    zoneType: ['Classroom' as ZoneType, [Validators.required]],
    floor: [0, [Validators.required, Validators.min(-5), Validators.max(100)]],
    areaSqM: [0, [Validators.required, Validators.min(0), Validators.max(100_000)]],
  });

  constructor() {
    effect(() => {
      const id = this.buildingId();
      untracked(() => this.load(id));
    });
  }

  protected load(buildingId = this.buildingId()): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.mode.set({ kind: 'closed' });
    forkJoin({
      building: this.buildingsService.getById(buildingId),
      zones: this.zonesService.getByBuilding(buildingId),
    }).subscribe({
      next: ({ building, zones }) => {
        this.building.set(building);
        this.zones.set(zones);
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.building.set(null);
        this.loadError.set(
          err instanceof HttpErrorResponse && err.status === 404
            ? 'Тази сграда не съществува. Може да е била изтрита.'
            : 'Зоните не можаха да се заредят. Проверете връзката със сървъра.'
        );
        this.loading.set(false);
      },
    });
  }

  protected openCreate(): void {
    this.form.reset({ name: '', zoneType: 'Classroom', floor: 0, areaSqM: 0 });
    this.formErrors.set([]);
    this.notice.set(null);
    this.mode.set({ kind: 'create' });
  }

  protected openEdit(zone: Zone): void {
    this.form.reset({ name: zone.name, zoneType: zone.zoneType, floor: zone.floor, areaSqM: zone.areaSqM });
    this.formErrors.set([]);
    this.notice.set(null);
    this.mode.set({ kind: 'edit', zone });
  }

  protected closeForm(): void {
    this.mode.set({ kind: 'closed' });
  }

  protected isEditing(zone: Zone): boolean {
    const current = this.mode();
    return current.kind === 'edit' && current.zone.id === zone.id;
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
    const input: ZoneInput = {
      name: value.name,
      zoneType: value.zoneType,
      floor: Number(value.floor),
      areaSqM: Number(value.areaSqM),
    };

    const current = this.mode();
    const request =
      current.kind === 'edit'
        ? this.zonesService.update(current.zone.id, input)
        : this.zonesService.create(this.buildingId(), input);

    this.saving.set(true);
    this.formErrors.set([]);
    request.subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.zones.update((list) =>
          [...list.filter((z) => z.id !== saved.id), saved].sort(
            (a, b) => a.floor - b.floor || a.name.localeCompare(b.name, 'bg')
          )
        );
        this.notice.set(current.kind === 'edit' ? 'Зоната е обновена.' : 'Зоната е добавена.');
        this.mode.set({ kind: 'closed' });
      },
      error: (err: unknown) => {
        this.saving.set(false);
        this.formErrors.set(describeSaveErrors(err));
      },
    });
  }

  protected remove(zone: Zone): void {
    if (!confirm(`Да се изтрие ли зоната „${zone.name}“?`)) {
      return;
    }

    this.notice.set(null);
    this.zonesService.delete(zone.id).subscribe({
      next: () => {
        this.zones.update((list) => list.filter((z) => z.id !== zone.id));
        this.notice.set('Зоната е изтрита.');
      },
      error: (err: unknown) => {
        this.notice.set(describeSaveErrors(err)[0]);
      },
    });
  }
}

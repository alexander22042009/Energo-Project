import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { AuthService } from '../../core/auth/auth.service';
import { Roles } from '../../core/auth/roles';
import { Building, BuildingInput, BuildingsService } from '../../core/buildings/buildings.service';

type FormMode = { kind: 'closed' } | { kind: 'create' } | { kind: 'edit'; building: Building };

@Component({
  selector: 'app-buildings',
  imports: [ReactiveFormsModule, DecimalPipe],
  templateUrl: './buildings.html',
  styleUrl: './buildings.scss',
})
export class Buildings implements OnInit {
  private readonly service = inject(BuildingsService);
  private readonly auth = inject(AuthService);

  protected readonly canEdit = computed(() => this.auth.hasRole(Roles.Administrator));
  protected readonly buildings = signal<Building[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly mode = signal<FormMode>({ kind: 'closed' });
  protected readonly saving = signal(false);
  protected readonly formErrors = signal<string[]>([]);
  protected readonly notice = signal<string | null>(null);

  protected readonly totalArea = computed(() =>
    this.buildings().reduce((sum, b) => sum + b.totalAreaSqM, 0)
  );

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    address: ['', [Validators.required, Validators.maxLength(300)]],
    totalAreaSqM: [0, [Validators.required, Validators.min(0), Validators.max(1_000_000)]],
    description: ['', [Validators.maxLength(2000)]],
  });

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.service.getAll().subscribe({
      next: (buildings) => {
        this.buildings.set(buildings);
        this.loading.set(false);
      },
      error: () => {
        this.loadError.set('Сградите не можаха да се заредят. Проверете връзката със сървъра.');
        this.loading.set(false);
      },
    });
  }

  protected openCreate(): void {
    this.form.reset({ name: '', address: '', totalAreaSqM: 0, description: '' });
    this.formErrors.set([]);
    this.notice.set(null);
    this.mode.set({ kind: 'create' });
  }

  protected openEdit(building: Building): void {
    this.form.reset({
      name: building.name,
      address: building.address,
      totalAreaSqM: building.totalAreaSqM,
      description: building.description ?? '',
    });
    this.formErrors.set([]);
    this.notice.set(null);
    this.mode.set({ kind: 'edit', building });
  }

  protected closeForm(): void {
    this.mode.set({ kind: 'closed' });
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
    const input: BuildingInput = {
      name: value.name,
      address: value.address,
      totalAreaSqM: Number(value.totalAreaSqM),
      description: value.description.trim() || null,
    };

    const current = this.mode();
    const request =
      current.kind === 'edit'
        ? this.service.update(current.building.id, input)
        : this.service.create(input);

    this.saving.set(true);
    this.formErrors.set([]);
    request.subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.buildings.update((list) =>
          [...list.filter((b) => b.id !== saved.id), saved].sort((a, b) => a.name.localeCompare(b.name, 'bg'))
        );
        this.notice.set(current.kind === 'edit' ? 'Сградата е обновена.' : 'Сградата е добавена.');
        this.mode.set({ kind: 'closed' });
      },
      error: (err: unknown) => {
        this.saving.set(false);
        this.formErrors.set(this.describeErrors(err));
      },
    });
  }

  protected remove(building: Building): void {
    if (!confirm(`Да се изтрие ли сградата „${building.name}“?`)) {
      return;
    }

    this.notice.set(null);
    this.service.delete(building.id).subscribe({
      next: () => {
        this.buildings.update((list) => list.filter((b) => b.id !== building.id));
        this.notice.set('Сградата е изтрита.');
      },
      error: (err: unknown) => {
        this.notice.set(this.describeErrors(err)[0]);
      },
    });
  }

  private describeErrors(err: unknown): string[] {
    if (err instanceof HttpErrorResponse) {
      if (err.status === 0 || err.status >= 500) {
        return ['Няма връзка със сървъра. Опитайте отново след малко.'];
      }
      if (err.status === 403) {
        return ['Нямате права за тази промяна.'];
      }
      const body = err.error as { detail?: string; errors?: Record<string, string[]> } | null;
      if (body?.errors) {
        return [...new Set(Object.values(body.errors).flat())];
      }
      if (body?.detail) {
        return [body.detail];
      }
    }
    return ['Промяната не беше записана. Опитайте отново.'];
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';
import { ROLE_LABELS, Role, Roles } from '../../core/auth/roles';

/** Same rules as the API: at least 8 characters with a digit, a lowercase and an uppercase letter. */
const PASSWORD_PATTERN = /^(?=.*\d)(?=.*[a-zа-я])(?=.*[A-ZА-Я]).{8,}$/;

function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const password = group.get('password')?.value;
  const confirm = group.get('confirmPassword')?.value;
  return password && confirm && password !== confirm ? { passwordsDiffer: true } : null;
}

interface RoleOption {
  value: Role;
  label: string;
  description: string;
}

@Component({
  selector: 'app-join',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './join.html',
  styleUrl: './join.scss',
})
export class Join {
  private readonly auth = inject(AuthService);

  protected readonly roles: RoleOption[] = [
    {
      value: Roles.Operator,
      label: ROLE_LABELS.Operator,
      description: 'Въвежда показания от измервателните точки.',
    },
    {
      value: Roles.Analyst,
      label: ROLE_LABELS.Analyst,
      description: 'Анализира консумацията и сравнява периоди.',
    },
    {
      value: Roles.Director,
      label: ROLE_LABELS.Director,
      description: 'Следи разходите и взима решения за сградата.',
    },
  ];

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      firstName: ['', [Validators.required, Validators.maxLength(100)]],
      lastName: ['', [Validators.required, Validators.maxLength(100)]],
      email: ['', [Validators.required, Validators.email]],
      requestedRole: [Roles.Operator as string, [Validators.required]],
      password: ['', [Validators.required, Validators.pattern(PASSWORD_PATTERN)]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: passwordsMatch }
  );

  protected readonly submitting = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly sentMessage = signal<string | null>(null);

  protected roleDescription(): string {
    return this.roles.find((r) => r.value === this.form.controls.requestedRole.value)?.description ?? '';
  }

  protected showError(control: keyof typeof this.form.controls): boolean {
    const c = this.form.controls[control];
    return c.invalid && c.touched;
  }

  protected passwordsDiffer(): boolean {
    return this.form.hasError('passwordsDiffer') && this.form.controls.confirmPassword.touched;
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { confirmPassword: _, ...request } = this.form.getRawValue();
    this.submitting.set(true);
    this.errors.set([]);

    this.auth.requestToJoin(request).subscribe({
      next: (message) => {
        this.submitting.set(false);
        this.sentMessage.set(message);
      },
      error: (err: unknown) => {
        this.submitting.set(false);
        this.errors.set(this.describeErrors(err));
      },
    });
  }

  private describeErrors(err: unknown): string[] {
    if (err instanceof HttpErrorResponse) {
      if (err.status === 0 || err.status >= 500) {
        return ['Няма връзка със сървъра. Опитайте отново след малко.'];
      }
      const fieldErrors = (err.error as { errors?: Record<string, string[]> } | null)?.errors;
      if (fieldErrors) {
        return [...new Set(Object.values(fieldErrors).flat())];
      }
    }
    return ['Заявката не беше изпратена. Проверете данните и опитайте отново.'];
  }
}

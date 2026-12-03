import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';

export interface NavTab {
  number: string;
  label: string;
  path: string;
}

export const NAV_TABS: readonly NavTab[] = [
  { number: '01', label: 'Табло', path: '/dashboard' },
  { number: '02', label: 'Показания', path: '/readings' },
  { number: '03', label: 'Предупреждения', path: '/alerts' },
  { number: '04', label: 'Сгради', path: '/buildings' },
  { number: '05', label: 'Тарифи', path: '/tariffs' },
  { number: '06', label: 'Потребители', path: '/users' },
];

const ROLE_LABELS: Record<string, string> = {
  Administrator: 'Администратор',
  Director: 'Ръководител',
  Analyst: 'Анализатор',
  Operator: 'Оператор',
};

@Component({
  selector: 'app-top-nav',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './top-nav.html',
  styleUrl: './top-nav.scss',
})
export class TopNav {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly tabs = NAV_TABS;
  protected readonly user = this.auth.user;

  protected readonly initials = computed(() =>
    (this.user()?.fullName ?? '')
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0].toUpperCase())
      .join('')
  );

  protected readonly roleLabel = computed(() => {
    const role = this.user()?.roles[0];
    return role ? (ROLE_LABELS[role] ?? role) : '';
  });

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}

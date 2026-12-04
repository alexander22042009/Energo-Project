import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';
import { ROLE_LABELS, Role, Roles } from '../../core/auth/roles';

export interface NavTab {
  number: string;
  label: string;
  path: string;
  /** Roles that may open the tab; empty means every signed-in user. */
  roles: readonly Role[];
}

export const NAV_TABS: readonly NavTab[] = [
  { number: '01', label: 'Табло', path: '/dashboard', roles: [] },
  { number: '02', label: 'Показания', path: '/readings', roles: [] },
  { number: '03', label: 'Предупреждения', path: '/alerts', roles: [] },
  { number: '04', label: 'Сгради', path: '/buildings', roles: [] },
  { number: '05', label: 'Тарифи', path: '/tariffs', roles: [Roles.Administrator, Roles.Director] },
  { number: '06', label: 'Потребители', path: '/users', roles: [Roles.Administrator] },
];

@Component({
  selector: 'app-top-nav',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './top-nav.html',
  styleUrl: './top-nav.scss',
})
export class TopNav {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly user = this.auth.user;

  protected readonly tabs = computed(() => {
    const roles = this.user()?.roles ?? [];
    return NAV_TABS.filter((tab) => tab.roles.length === 0 || tab.roles.some((r) => roles.includes(r)));
  });

  protected readonly initials = computed(() =>
    (this.user()?.fullName ?? '')
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0].toUpperCase())
      .join('')
  );

  protected readonly roleLabel = computed(() => {
    const role = this.user()?.roles[0] as Role | undefined;
    return role ? (ROLE_LABELS[role] ?? role) : '';
  });

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}

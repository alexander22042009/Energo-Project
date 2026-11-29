import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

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

@Component({
  selector: 'app-top-nav',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './top-nav.html',
  styleUrl: './top-nav.scss',
})
export class TopNav {
  protected readonly tabs = NAV_TABS;
}

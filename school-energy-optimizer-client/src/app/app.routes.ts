import { Routes } from '@angular/router';

import { Shell } from './layout/shell/shell';
import { Dashboard } from './pages/dashboard/dashboard';
import { Login } from './pages/login/login';
import { PlaceholderPage } from './pages/placeholder/placeholder-page';

const placeholder = (path: string, number: string, title: string) => ({
  path,
  component: PlaceholderPage,
  title: `${title} · Енерго·Дневник`,
  data: { number, title },
});

export const routes: Routes = [
  { path: 'login', component: Login, title: 'Вход · Енерго·Дневник' },
  {
    path: '',
    component: Shell,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', component: Dashboard, title: 'Табло · Енерго·Дневник' },
      placeholder('readings', '02', 'Показания'),
      placeholder('alerts', '03', 'Предупреждения'),
      placeholder('buildings', '04', 'Сгради'),
      placeholder('tariffs', '05', 'Тарифи'),
      placeholder('users', '06', 'Потребители'),
    ],
  },
  { path: '**', redirectTo: 'dashboard' },
];

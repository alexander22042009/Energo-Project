import { Routes } from '@angular/router';

import { authGuard, guestGuard, roleGuard } from './core/auth/auth.guards';
import { Roles } from './core/auth/roles';
import { Shell } from './layout/shell/shell';
import { Buildings } from './pages/buildings/buildings';
import { Dashboard } from './pages/dashboard/dashboard';
import { Join } from './pages/join/join';
import { Login } from './pages/login/login';
import { MeterPoints } from './pages/meter-points/meter-points';
import { PlaceholderPage } from './pages/placeholder/placeholder-page';
import { Readings } from './pages/readings/readings';
import { Users } from './pages/users/users';
import { Zones } from './pages/zones/zones';

const placeholder = (path: string, number: string, title: string) => ({
  path,
  component: PlaceholderPage,
  title: `${title} · Енерго·Дневник`,
  data: { number, title },
});

export const routes: Routes = [
  {
    path: 'login',
    component: Login,
    title: 'Вход · Енерго·Дневник',
    canActivate: [guestGuard],
  },
  {
    path: 'join',
    component: Join,
    title: 'Заявка за присъединяване · Енерго·Дневник',
    canActivate: [guestGuard],
  },
  {
    path: '',
    component: Shell,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', component: Dashboard, title: 'Табло · Енерго·Дневник' },
      { path: 'readings', component: Readings, title: 'Показания · Енерго·Дневник' },
      placeholder('alerts', '03', 'Предупреждения'),
      { path: 'buildings', component: Buildings, title: 'Сгради · Енерго·Дневник' },
      { path: 'buildings/:buildingId/zones', component: Zones, title: 'Зони · Енерго·Дневник' },
      { path: 'zones/:zoneId/meter-points', component: MeterPoints, title: 'Измервателни точки · Енерго·Дневник' },
      {
        ...placeholder('tariffs', '05', 'Тарифи'),
        canActivate: [roleGuard(Roles.Administrator, Roles.Director)],
      },
      {
        path: 'users',
        component: Users,
        title: 'Потребители · Енерго·Дневник',
        canActivate: [roleGuard(Roles.Administrator)],
      },
    ],
  },
  { path: '**', redirectTo: 'dashboard' },
];

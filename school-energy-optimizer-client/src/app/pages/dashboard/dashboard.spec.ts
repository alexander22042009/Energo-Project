import { registerLocaleData } from '@angular/common';
import localeBg from '@angular/common/locales/bg';
import { LOCALE_ID } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Dashboard as DashboardData } from '../../core/dashboard/dashboard.service';
import { Dashboard } from './dashboard';

registerLocaleData(localeBg);

const hours = Array.from({ length: 24 }, (_, hour) => ({
  hour,
  kwh: hour >= 7 && hour <= 18 ? 40 : hour >= 22 ? 20 : 5,
  isSchoolTime: hour >= 7 && hour <= 18,
  isAnomaly: hour >= 22,
  issues:
    hour >= 22
      ? [{ title: 'Каб. 204', kwh: 16.7, usualKwh: 0.6, deviationPercentage: 2683, description: 'Нощна консумация, вероятно включени компютри.' }]
      : [],
}));

const data: DashboardData = {
  buildingId: 'b1',
  buildingName: 'Основна сграда',
  studentCount: 412,
  buildings: [{ id: 'b1', name: 'Основна сграда' }],
  monthStart: '2026-11-01T00:00:00',
  today: '2026-11-25T00:00:00',
  monthKwh: 12480,
  previousMonthKwhToDate: 13565,
  monthCost: 3245,
  outsideSchoolPercent: 18,
  kwhPerStudent: 14.9,
  openAlertCount: 3,
  criticalAlertCount: 1,
  schoolDay: {
    date: '2026-11-24T00:00:00',
    hours,
  },
  floors: [
    {
      floor: 1,
      rooms: [{ zoneId: 'z0', name: 'Каб. 101', zoneType: 'Classroom', x: 0, y: 0, width: 12, height: 12, kwh: 300, hasCriticalAlert: false }],
    },
    {
      floor: 2,
      rooms: [
        { zoneId: 'z1', name: 'Каб. 201', zoneType: 'Classroom', x: 0, y: 0, width: 12, height: 12, kwh: 512, hasCriticalAlert: false },
        { zoneId: 'z2', name: 'Каб. 204', zoneType: 'ComputerLab', x: 36, y: 0, width: 15, height: 12, kwh: 1402, hasCriticalAlert: true },
        { zoneId: 'z3', name: 'Стълби', zoneType: 'Stairs', x: 25, y: 18, width: 8, height: 12, kwh: null, hasCriticalAlert: false },
      ],
    },
    { floor: -1, rooms: [] },
  ],
  notes: [
    {
      id: 'a1',
      detectedOn: '2026-11-24T22:15:00',
      title: 'Каб. 204',
      description: 'Нощна консумация, вероятно включени компютри.',
      deviationPercentage: 142,
      isCritical: true,
    },
    {
      id: 'a2',
      detectedOn: '2026-11-23T06:40:00',
      title: 'Котел – мазе',
      description: 'Над средното за последните 4 седмици.',
      deviationPercentage: 38,
      isCritical: false,
    },
  ],
};

describe('Dashboard', () => {
  async function render() {
    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: LOCALE_ID, useValue: 'bg' }],
    }).compileComponents();
    const fixture = TestBed.createComponent(Dashboard);
    fixture.detectChanges();
    return { fixture, http: TestBed.inject(HttpTestingController) };
  }

  async function renderWith(value: DashboardData) {
    const { fixture, http } = await render();
    http.expectOne('/api/dashboard').flush(value);
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  it('shows the month in kWh, the change against last month and the ledger', async () => {
    const element = (await renderWith(data)).nativeElement as HTMLElement;

    expect(element.querySelector('.overline')?.textContent).toContain('НОЕМВРИ 2026');
    expect(element.querySelector('.big')?.textContent?.replace(/\s/g, '')).toBe('12480');
    expect(element.querySelector('.headline .chip')?.textContent).toContain('−8% спрямо октомври');
    expect(element.querySelector('.hand-note')?.textContent).toContain('по-добре от октомври! ↓');
    expect(element.querySelector('.outside')?.textContent).toContain('18%');
    expect(element.textContent).toContain('1 критично');
    expect(element.textContent).toContain('412 ученици');
  });

  it('draws 24 hourly bars with the unusual hours in red', async () => {
    const element = (await renderWith(data)).nativeElement as HTMLElement;

    expect(element.querySelectorAll('.bar').length).toBe(24);
    expect(element.querySelectorAll('.bar.anomaly').length).toBe(2);
    expect(element.querySelectorAll('.bar.outside').length).toBe(10);
    expect(element.querySelector('.annotation')).toBeNull();
    expect(element.querySelector('.day-chart .overline, .overline.small')?.textContent).toContain('ВТОРНИК, 24.11.2026');
  });

  it('lifts the hovered bar and shows its kWh, with the reason for a red bar', async () => {
    const fixture = await renderWith(data);
    const element = fixture.nativeElement as HTMLElement;
    const slots = element.querySelectorAll<HTMLElement>('.slot');

    slots[9].dispatchEvent(new Event('mouseenter'));
    fixture.detectChanges();
    expect(slots[9].querySelector('.bar')?.classList).toContain('active');
    expect(slots[8].querySelector('.bar')?.classList).toContain('dimmed');
    let tooltip = element.querySelector('.tooltip')!;
    expect(tooltip.textContent).toContain('09:00–10:00 · в учебно време');
    expect(tooltip.textContent).toContain('40 kWh');
    expect(tooltip.textContent).not.toContain('Аномалия');

    slots[9].dispatchEvent(new Event('mouseleave'));
    slots[22].dispatchEvent(new Event('mouseenter'));
    fixture.detectChanges();
    tooltip = element.querySelector('.tooltip')!;
    expect(tooltip.textContent).toContain('Аномалия');
    expect(tooltip.textContent).toContain('Каб. 204');
    expect(tooltip.textContent).toContain('вместо обичайните');
    expect(tooltip.textContent).toContain('Нощна консумация, вероятно включени компютри.');

    slots[22].dispatchEvent(new Event('mouseleave'));
    fixture.detectChanges();
    expect(element.querySelector('.tooltip')).toBeNull();
  });

  it('opens the floor with the critical room and switches floors', async () => {
    const fixture = await renderWith(data);
    const element = fixture.nativeElement as HTMLElement;

    const chips = Array.from(element.querySelectorAll<HTMLButtonElement>('.plan-head .chip'));
    expect(chips.map((c) => c.textContent!.trim())).toEqual(['Етаж 1', 'Етаж 2', 'Мазе']);
    expect(chips[1].classList).toContain('info');
    expect(element.querySelector('.room.critical')?.textContent?.replace(/\s/g, ' ')).toContain('1 402 kWh');
    expect(element.querySelector('.room.stairs .heat')).toBeNull();

    chips[0].click();
    fixture.detectChanges();
    expect(element.querySelector('.plan')?.textContent).toContain('Каб. 101');
  });

  it('lists the notes with their deviation', async () => {
    const element = (await renderWith(data)).nativeElement as HTMLElement;

    expect(element.querySelector('.notes-head .chip')?.textContent).toContain('3 нови');
    const deltas = Array.from(element.querySelectorAll('.note-delta')).map((d) => d.textContent!.trim());
    expect(deltas).toEqual(['+142%', '+38%']);
    expect(element.querySelector('.note-delta')?.classList).toContain('critical');
  });

  it('shows a message when the server cannot be reached', async () => {
    const { fixture, http } = await render();

    http.expectOne('/api/dashboard').error(new ProgressEvent('error'));
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('.error')?.textContent).toContain('не можа да се зареди');
  });
});

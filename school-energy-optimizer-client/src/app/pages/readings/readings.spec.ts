import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { MeterPoint } from '../../core/meter-points/meter-points.service';
import { Reading } from '../../core/readings/readings.service';
import { Readings } from './readings';

const point: MeterPoint = {
  id: 'm1',
  zoneId: 'z1',
  zoneName: 'Кабинет 204',
  buildingId: 'b1',
  buildingName: 'Основна сграда',
  name: 'Електромер – табло 2',
  serialNumber: 'EM-2041',
  energyType: 'Electricity',
  isActive: true,
  readingCount: 1,
};

const reading: Reading = {
  id: 'r1',
  meterPointId: 'm1',
  meterPointName: 'Електромер – табло 2',
  zoneName: 'Кабинет 204',
  buildingName: 'Основна сграда',
  energyType: 'Electricity',
  timestamp: '2026-12-06T23:15:00',
  value: 100,
  calculatedCost: 15,
  tariffId: 't1',
  tariffName: 'Нощна',
  pricePerUnit: 0.15,
  isNightTariff: true,
  source: 'Manual',
  recordedBy: 'Иван Петров',
};

function signIn(roles: string[]) {
  localStorage.setItem(
    SESSION_STORAGE_KEY,
    JSON.stringify({
      token: 'token',
      expiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
      user: { id: '1', email: 'u@school.bg', fullName: 'Тест', roles },
    })
  );
}

describe('Readings', () => {
  afterEach(() => localStorage.clear());

  async function render(readings: Reading[]) {
    await TestBed.configureTestingModule({
      imports: [Readings],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    const fixture = TestBed.createComponent(Readings);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/meter-points').flush([point]);
    http.expectOne('/api/readings').flush(readings);
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  it('lists readings with unit, tariff and cost, read-only for an analyst', async () => {
    signIn(['Analyst']);

    const element = (await render([reading])).nativeElement as HTMLElement;

    expect(element.textContent).toContain('06.12.2026 23:15');
    expect(element.textContent).toContain('Електромер – табло 2');
    expect(element.textContent).toContain('kWh');
    expect(element.textContent).toContain('нощна');
    expect(element.textContent).toContain('Иван Петров');
    expect(element.textContent).not.toContain('+ Ново показание');
    expect(element.textContent).not.toContain('Изтрий');
  });

  it('sends the chosen point and period as the filter', async () => {
    signIn(['Operator']);
    const fixture = await render([]);
    const element = fixture.nativeElement as HTMLElement;

    const select = element.querySelector<HTMLSelectElement>('.filters select')!;
    select.value = 'm1';
    select.dispatchEvent(new Event('change'));
    const [from, to] = Array.from(element.querySelectorAll<HTMLInputElement>('.filters input[type="date"]'));
    from.value = '2026-12-01';
    from.dispatchEvent(new Event('input'));
    to.value = '2026-12-07';
    to.dispatchEvent(new Event('input'));
    element.querySelector<HTMLFormElement>('.filters')!.dispatchEvent(new Event('submit'));

    const request = TestBed.inject(HttpTestingController).expectOne((r) => r.url === '/api/readings');
    expect(request.request.params.get('meterPointId')).toBe('m1');
    expect(request.request.params.get('from')).toBe('2026-12-01');
    expect(request.request.params.get('to')).toBe('2026-12-07');
  });

  it('shows the server message when there is no tariff', async () => {
    signIn(['Operator']);
    const fixture = await render([]);
    const element = fixture.nativeElement as HTMLElement;

    element.querySelector<HTMLButtonElement>('.page-head .btn-primary')!.click();
    fixture.detectChanges();
    const form = element.querySelector<HTMLFormElement>('form.form')!;
    const select = form.querySelector<HTMLSelectElement>('select')!;
    select.value = 'm1';
    select.dispatchEvent(new Event('change'));
    const value = form.querySelector<HTMLInputElement>('input[type="number"]')!;
    value.value = '120.5';
    value.dispatchEvent(new Event('input'));
    form.dispatchEvent(new Event('submit'));

    const request = TestBed.inject(HttpTestingController).expectOne({ method: 'POST', url: '/api/readings' });
    expect(request.request.body.meterPointId).toBe('m1');
    expect(request.request.body.value).toBe(120.5);
    expect(request.request.body.timestamp).toMatch(/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/);
    request.flush(
      { detail: 'За този вид енергия няма тарифа, валидна към избрания момент.' },
      { status: 409, statusText: 'Conflict' }
    );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.textContent).toContain('няма тарифа');
  });
});

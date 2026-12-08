import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { MeterPoint } from '../../core/meter-points/meter-points.service';
import { Zone } from '../../core/zones/zones.service';
import { MeterPoints } from './meter-points';

const zone: Zone = {
  id: 'z1',
  buildingId: 'b1',
  name: 'Кабинет 204',
  floor: 2,
  areaSqM: 54,
  zoneType: 'ComputerLab',
  meterPointCount: 1,
};

const meterPoint: MeterPoint = {
  id: 'm1',
  zoneId: 'z1',
  zoneName: 'Кабинет 204',
  buildingId: 'b1',
  buildingName: 'Основна сграда',
  name: 'Електромер – табло 2',
  serialNumber: 'EM-2041',
  energyType: 'Electricity',
  isActive: false,
  readingCount: 3,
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

describe('MeterPoints', () => {
  afterEach(() => localStorage.clear());

  async function render(points: MeterPoint[]) {
    await TestBed.configureTestingModule({
      imports: [MeterPoints],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    const fixture = TestBed.createComponent(MeterPoints);
    fixture.componentRef.setInput('zoneId', 'z1');
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/zones/z1').flush(zone);
    http.expectOne('/api/buildings/b1').flush({ id: 'b1', name: 'Основна сграда' });
    http.expectOne('/api/zones/z1/meter-points').flush(points);
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  it('lists the points of the zone with energy type and state', async () => {
    signIn(['Operator']);

    const element = (await render([meterPoint])).nativeElement as HTMLElement;

    expect(element.textContent).toContain('Електромер – табло 2');
    expect(element.textContent).toContain('Електроенергия');
    expect(element.textContent).toContain('неактивна');
    expect(element.textContent).toContain('← Зони в Основна сграда');
    expect(element.textContent).not.toContain('+ Нова точка');
  });

  it('shows the server message when the serial number is taken', async () => {
    signIn(['Administrator']);
    const fixture = await render([]);
    const element = fixture.nativeElement as HTMLElement;

    element.querySelector<HTMLButtonElement>('.page-head .btn-primary')!.click();
    fixture.detectChanges();
    for (const [control, value] of [['name', 'Водомер'], ['serialNumber', 'EM-2041']]) {
      const field = element.querySelector<HTMLInputElement>(`input[formControlName="${control}"]`)!;
      field.value = value;
      field.dispatchEvent(new Event('input'));
    }
    element.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    const request = TestBed.inject(HttpTestingController).expectOne('/api/zones/z1/meter-points');
    expect(request.request.body).toEqual({
      name: 'Водомер',
      serialNumber: 'EM-2041',
      energyType: 'Electricity',
      isActive: true,
    });
    request.flush(
      { detail: 'Вече има измервателна точка с този сериен номер.' },
      { status: 409, statusText: 'Conflict' }
    );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.textContent).toContain('Вече има измервателна точка с този сериен номер.');
  });
});

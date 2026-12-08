import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { Building } from '../../core/buildings/buildings.service';
import { Zone } from '../../core/zones/zones.service';
import { Zones } from './zones';

const building: Building = {
  id: 'b1',
  name: 'Основна сграда',
  address: 'ул. Училищна 1',
  totalAreaSqM: 2400,
  description: null,
  zoneCount: 1,
};

const zone: Zone = {
  id: 'z1',
  buildingId: 'b1',
  name: 'Кабинет 204',
  floor: 2,
  areaSqM: 54,
  zoneType: 'ComputerLab',
  meterPointCount: 2,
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

describe('Zones', () => {
  afterEach(() => localStorage.clear());

  async function render() {
    await TestBed.configureTestingModule({
      imports: [Zones],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    const fixture = TestBed.createComponent(Zones);
    fixture.componentRef.setInput('buildingId', 'b1');
    fixture.detectChanges();
    return fixture;
  }

  it('shows the zones of the building with Bulgarian type names', async () => {
    signIn(['Operator']);
    const fixture = await render();
    const http = TestBed.inject(HttpTestingController);

    http.expectOne('/api/buildings/b1').flush(building);
    http.expectOne('/api/buildings/b1/zones').flush([zone]);
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Основна сграда');
    expect(element.textContent).toContain('Кабинет 204');
    expect(element.textContent).toContain('Компютърен кабинет');
    expect(element.textContent).not.toContain('+ Нова зона');
  });

  it('lets an administrator add a zone', async () => {
    signIn(['Administrator']);
    const fixture = await render();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/buildings/b1').flush(building);
    http.expectOne('/api/buildings/b1/zones').flush([]);
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLButtonElement>('.page-head .btn-primary')!.click();
    fixture.detectChanges();
    const name = element.querySelector<HTMLInputElement>('input[formControlName="name"]')!;
    name.value = 'Кабинет 204';
    name.dispatchEvent(new Event('input'));
    element.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne('/api/buildings/b1/zones');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ name: 'Кабинет 204', zoneType: 'Classroom', floor: 0, areaSqM: 0 });
    request.flush({ ...zone, zoneType: 'Classroom' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.textContent).toContain('Зоната е добавена.');
    expect(element.querySelectorAll('tbody tr').length).toBe(1);
  });

  it('explains when the building does not exist', async () => {
    signIn(['Operator']);
    const fixture = await render();
    const http = TestBed.inject(HttpTestingController);

    http.expectOne('/api/buildings/b1').flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Тази сграда не съществува');
  });
});

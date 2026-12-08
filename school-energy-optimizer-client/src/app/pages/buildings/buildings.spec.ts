import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { Building } from '../../core/buildings/buildings.service';
import { Buildings } from './buildings';

const building: Building = {
  id: 'b1',
  name: 'Основна сграда',
  address: 'ул. Училищна 1',
  totalAreaSqM: 2400,
  description: 'Главен корпус',
  zoneCount: 5,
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

describe('Buildings', () => {
  afterEach(() => localStorage.clear());

  async function render(list: Building[]) {
    await TestBed.configureTestingModule({
      imports: [Buildings],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    const fixture = TestBed.createComponent(Buildings);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne('/api/buildings').flush(list);
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  it('lists the buildings with their zone count', async () => {
    signIn(['Operator']);

    const element = (await render([building])).nativeElement as HTMLElement;

    expect(element.textContent).toContain('Основна сграда');
    expect(element.textContent).toContain('ул. Училищна 1');
    expect(element.querySelectorAll('tbody tr').length).toBe(1);
  });

  it('does not let an operator add, edit or delete', async () => {
    signIn(['Operator']);

    const element = (await render([building])).nativeElement as HTMLElement;

    expect(element.textContent).not.toContain('+ Нова сграда');
    expect(element.querySelector('.link')).toBeNull();
  });

  it('lets an administrator create a building', async () => {
    signIn(['Administrator']);
    const fixture = await render([]);
    const element = fixture.nativeElement as HTMLElement;

    (element.querySelector('.page-head .btn-primary') as HTMLButtonElement).click();
    fixture.detectChanges();
    const set = (name: string, value: string) => {
      const input = element.querySelector<HTMLInputElement>(`[formControlName="${name}"]`)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    set('name', 'Физкултурен салон');
    set('address', 'ул. Училищна 1');
    set('totalAreaSqM', '540');
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = TestBed.inject(HttpTestingController).expectOne('/api/buildings');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      name: 'Физкултурен салон',
      address: 'ул. Училищна 1',
      totalAreaSqM: 540,
      description: null,
    });
    request.flush({ ...building, id: 'b2', name: 'Физкултурен салон', zoneCount: 0 });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.textContent).toContain('Сградата е добавена.');
    expect(element.textContent).toContain('Физкултурен салон');
  });

  it('shows an empty state when there are no buildings', async () => {
    signIn(['Administrator']);

    const element = (await render([])).nativeElement as HTMLElement;

    expect(element.querySelector('.empty')?.textContent).toContain('още няма сгради');
  });
});

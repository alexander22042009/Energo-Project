import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { AccountRequest } from '../../core/users/account-requests.service';
import { Users } from './users';

const request: AccountRequest = {
  id: 'u1',
  email: 'maria@school.bg',
  fullName: 'Мария Петрова',
  requestedRole: 'Analyst',
  createdOn: '2026-12-08T10:00:00Z',
};

describe('Users', () => {
  async function render(list: AccountRequest[]) {
    await TestBed.configureTestingModule({
      imports: [Users],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    const fixture = TestBed.createComponent(Users);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne('/api/account-requests').flush(list);
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  it('shows an empty state when nobody waits', async () => {
    const element = (await render([])).nativeElement as HTMLElement;

    expect(element.textContent).toContain('няма нови заявки');
  });

  it('approves a request with the role the person asked for', async () => {
    const fixture = await render([request]);
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('select')!.value).toBe('Analyst');

    element.querySelector<HTMLButtonElement>('.actions .link')!.click();
    const call = TestBed.inject(HttpTestingController).expectOne('/api/account-requests/u1/approve');
    expect(call.request.body).toEqual({ role: 'Analyst' });
    call.flush(null);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.textContent).toContain('Мария Петрова вече може да влиза като Анализатор.');
    expect(element.querySelectorAll('tbody tr').length).toBe(0);
  });

  it('lets the administrator give a different role', async () => {
    const fixture = await render([request]);
    const element = fixture.nativeElement as HTMLElement;
    const select = element.querySelector('select')!;
    select.value = 'Director';
    select.dispatchEvent(new Event('change'));

    element.querySelector<HTMLButtonElement>('.actions .link')!.click();

    const call = TestBed.inject(HttpTestingController).expectOne('/api/account-requests/u1/approve');
    expect(call.request.body).toEqual({ role: 'Director' });
  });
});

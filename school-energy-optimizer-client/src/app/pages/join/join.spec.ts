import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Join } from './join';

describe('Join', () => {
  async function render() {
    await TestBed.configureTestingModule({
      imports: [Join],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    const fixture = TestBed.createComponent(Join);
    await fixture.whenStable();
    return fixture;
  }

  function fill(element: HTMLElement, values: Record<string, string>) {
    for (const [name, value] of Object.entries(values)) {
      const input = element.querySelector<HTMLInputElement>(`[formControlName="${name}"]`)!;
      input.value = value;
      input.dispatchEvent(new Event(input.tagName === 'SELECT' ? 'change' : 'input'));
    }
  }

  const valid = {
    firstName: 'Иван',
    lastName: 'Петров',
    email: 'ivan@school.bg',
    requestedRole: 'Analyst',
    password: 'Parola2026',
    confirmPassword: 'Parola2026',
  };

  it('sends the request without the repeated password and shows the confirmation', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;
    fill(element, valid);

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    const request = TestBed.inject(HttpTestingController).expectOne('/api/auth/register');
    expect(request.request.body).toEqual({
      firstName: 'Иван',
      lastName: 'Петров',
      email: 'ivan@school.bg',
      requestedRole: 'Analyst',
      password: 'Parola2026',
    });
    request.flush({ message: 'Заявката е изпратена.' }, { status: 202, statusText: 'Accepted' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.querySelector('.success')?.textContent).toContain('Заявката е изпратена.');
  });

  it('does not send the request when the passwords differ', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;
    fill(element, { ...valid, confirmPassword: 'Different2026' });

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    fixture.detectChanges();

    TestBed.inject(HttpTestingController).expectNone('/api/auth/register');
    expect(element.textContent).toContain('Паролите не съвпадат.');
  });

  it('shows the errors the API returns', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;
    fill(element, valid);

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    TestBed.inject(HttpTestingController)
      .expectOne('/api/auth/register')
      .flush(
        { errors: { '': ['Вече има акаунт или заявка с този имейл.'] } },
        { status: 400, statusText: 'Bad Request' }
      );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.querySelector('.error-list')?.textContent).toContain('Вече има акаунт');
  });
});

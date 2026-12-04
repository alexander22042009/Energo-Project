import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { TopNav } from './top-nav';

function signIn(fullName: string, roles: string[]) {
  localStorage.setItem(
    SESSION_STORAGE_KEY,
    JSON.stringify({
      token: 'token',
      expiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
      user: { id: '1', email: 'user@school.bg', fullName, roles },
    })
  );
}

describe('TopNav', () => {
  afterEach(() => localStorage.clear());

  async function render() {
    await TestBed.configureTestingModule({
      imports: [TopNav],
      providers: [provideRouter([]), provideHttpClient()],
    }).compileComponents();
    const fixture = TestBed.createComponent(TopNav);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  const tabLabels = (element: HTMLElement) =>
    Array.from(element.querySelectorAll('.tab-label')).map((t) => t.textContent?.trim());

  it('should show all six numbered tabs to an administrator', async () => {
    signIn('Системен Администратор', ['Administrator']);

    const element = await render();

    const tabs = element.querySelectorAll('.tab');
    expect(tabs.length).toBe(6);
    expect(tabs[0].textContent).toContain('01');
    expect(tabs[0].textContent).toContain('Табло');
  });

  it('should hide tariffs and users from an operator', async () => {
    signIn('Иван Петров', ['Operator']);

    const element = await render();

    expect(tabLabels(element)).toEqual(['Табло', 'Показания', 'Предупреждения', 'Сгради']);
  });

  it('should show tariffs but not users to a director', async () => {
    signIn('Мария Петрова', ['Director']);

    const element = await render();

    expect(tabLabels(element)).toContain('Тарифи');
    expect(tabLabels(element)).not.toContain('Потребители');
  });

  it('should show the signed-in user with initials and role', async () => {
    signIn('Мария Петрова', ['Director']);

    const element = await render();

    expect(element.querySelector('.who-name')?.textContent).toContain('Мария Петрова');
    expect(element.querySelector('.who-role')?.textContent).toContain('Ръководител');
    expect(element.querySelector('.avatar')?.textContent?.trim()).toBe('МП');
  });

  it('should show a login link when nobody is signed in', async () => {
    const element = await render();

    expect(element.querySelector('.login-link')?.textContent).toContain('Вход');
    expect(element.querySelector('.logout')).toBeNull();
  });
});

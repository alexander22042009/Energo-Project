import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should render the top navigation with six numbered tabs', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    const tabs = (fixture.nativeElement as HTMLElement).querySelectorAll('.tab');
    expect(tabs.length).toBe(6);
    expect(tabs[0].textContent).toContain('01');
    expect(tabs[0].textContent).toContain('Табло');
  });
});

import { Component, input } from '@angular/core';

/** Temporary page for sections that are not implemented yet. */
@Component({
  selector: 'app-placeholder-page',
  template: `
    <section class="page-intro">
      <span class="mono">Раздел {{ number() }}</span>
      <h1>{{ title() }}</h1>
      <p class="hand">тук предстои работа…</p>
    </section>
  `,
  styles: `
    h1 {
      font-size: 2.5rem;
      margin: 0.5rem 0 0.75rem;
    }

    .hand {
      margin: 0;
      font-size: 1.75rem;
    }
  `,
})
export class PlaceholderPage {
  /** Bound from the route data. */
  readonly title = input.required<string>();
  readonly number = input.required<string>();
}

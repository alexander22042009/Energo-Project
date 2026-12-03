import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { TopNav } from '../top-nav/top-nav';

/** Layout for the pages after login: top navigation and the page content. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, TopNav],
  template: `
    <app-top-nav />
    <main class="page">
      <router-outlet />
    </main>
  `,
  styles: `
    .page {
      padding: 44px 56px 56px 120px;
    }

    @media (max-width: 900px) {
      .page {
        padding: 24px 16px;
      }
    }
  `,
})
export class Shell {}

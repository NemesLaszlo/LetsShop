import { Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { links } from '@constants/links';
import { Brand } from './brand';
import { DemoLine } from './demo-line';
import { Footer } from './footer';

/** The frame of the pages around the login: one narrow panel, and nothing that leads away except the name of the shop. */
@Component({
  selector: 'app-account-layout',
  imports: [Brand, DemoLine, Footer, RouterLink, RouterOutlet],
  template: `
    <header>
      <app-demo-line />
      <a class="home" [routerLink]="links.shop"><app-brand /></a>
    </header>
    <main id="main" tabindex="-1"><router-outlet /></main>
    <app-footer />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      min-height: 100dvh;
    }
    .home {
      display: flex;
      align-items: center;
      width: fit-content;
      min-height: 44px;
      margin: 1.25rem auto 0.75rem;
      border-radius: 6px;
      text-decoration: none;
    }
    main {
      flex: 1;
      width: 100%;
      max-width: 30rem;
      margin: 0 auto;
      padding: 0 1rem 2.5rem;
    }
    @media (min-width: 720px) {
      .home {
        margin-top: 3rem;
      }
    }
  `,
})
export class AccountLayout {
  protected readonly links = links;
}

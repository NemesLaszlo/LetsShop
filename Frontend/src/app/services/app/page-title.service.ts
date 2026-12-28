import { effect, inject, Injectable, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { AppInfo } from '../../core/app-info';

/** "Basket · LetsShop" from the title of the route. A route without a title belongs to a page that calls `set` itself. */
@Injectable({ providedIn: 'root' })
export class PageTitleService extends TitleStrategy {
  private readonly page = signal('');
  /** The name of the page alone. It is also the last part of the breadcrumbs. */
  readonly current = this.page.asReadonly();

  constructor() {
    super();
    const title = inject(Title);
    const { name } = inject(AppInfo);
    effect(() => title.setTitle(this.page() ? `${this.page()} · ${name()}` : name()));
  }

  /** Also called when only a tab or a filter in the address changes, which must not take the name of a product away. */
  override updateTitle(snapshot: RouterStateSnapshot): void {
    const title = this.buildTitle(snapshot);
    if (title) this.set(title);
  }

  set(page: string): void {
    this.page.set(page);
  }
}

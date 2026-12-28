import { Component, computed, inject } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { links } from '@constants/links';
import { BasketService } from '@services/basket/basket.service';
import { DialogService } from '@services/dialog/dialog.service';
import { PageFocusService } from '@services/page-focus/page-focus.service';
import { ScreenService } from '@services/screen/screen.service';
import { AppInfo } from '../core/app-info';
import { CurrentPage } from '../core/current-page';
import { Badge } from '../shared/badge';
import { Breadcrumbs } from '../shared/breadcrumbs';
import { ConnectionStatus } from '../shared/connection-status';
import { Brand } from './brand';
import { DemoLine } from './demo-line';
import { Drawer } from './drawer';
import { Footer } from './footer';
import { pageOrBelow, samePage, shopNavigation } from './navigation';
import { ProductSearch } from './product-search';
import { UserMenu } from './user-menu';

/** The frame of the shop: the bar at the top, the page, the footer. */
@Component({
  selector: 'app-shell',
  imports: [
    Badge,
    Brand,
    Breadcrumbs,
    ConnectionStatus,
    DemoLine,
    Footer,
    MatIcon,
    MatIconButton,
    ProductSearch,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    UserMenu,
  ],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
  host: { '[class.admin]': 'isAdmin()' },
})
export class Shell {
  private readonly page = inject(CurrentPage);
  private readonly pageFocus = inject(PageFocusService);
  private readonly dialogService = inject(DialogService);
  protected readonly basket = inject(BasketService);
  protected readonly info = inject(AppInfo);
  protected readonly screen = inject(ScreenService);

  protected readonly links = links;
  protected readonly navigation = shopNavigation;
  protected readonly samePage = samePage;
  protected readonly pageOrBelow = pageOrBelow;
  protected readonly isAdmin = computed(() => this.page.data().admin ?? false);
  protected readonly hasSearch = computed(() => !this.isAdmin() && !this.page.data().noSearch);
  protected readonly basketName = computed(() => {
    const count = this.basket.count();
    if (count === 0) return 'Basket, empty';
    return count === 1 ? 'Basket, 1 item' : `Basket, ${count} items`;
  });

  protected openMenu(): void {
    this.dialogService.openSheet(Drawer, { label: 'Menu', from: 'right' });
  }

  protected skip(event: Event): void {
    event.preventDefault();
    this.pageFocus.focusPage();
  }
}

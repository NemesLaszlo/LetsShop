import { EnvironmentProviders, inject, provideEnvironmentInitializer } from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';
import add from '@material-symbols/svg-400/outlined/add.svg';
import addToBasket from '@material-symbols/svg-400/outlined/add_shopping_cart.svg';
import back from '@material-symbols/svg-400/outlined/arrow_back.svg';
import previous from '@material-symbols/svg-400/outlined/chevron_left.svg';
import next from '@material-symbols/svg-400/outlined/chevron_right.svg';
import close from '@material-symbols/svg-400/outlined/close.svg';
import offline from '@material-symbols/svg-400/outlined/cloud_off.svg';
import remove from '@material-symbols/svg-400/outlined/delete.svg';
import error from '@material-symbols/svg-400/outlined/error.svg';
import open from '@material-symbols/svg-400/outlined/keyboard_arrow_down.svg';
import signOut from '@material-symbols/svg-400/outlined/logout.svg';
import account from '@material-symbols/svg-400/outlined/manage_accounts.svg';
import menu from '@material-symbols/svg-400/outlined/menu.svg';
import person from '@material-symbols/svg-400/outlined/person.svg';
import orders from '@material-symbols/svg-400/outlined/receipt_long.svg';
import refresh from '@material-symbols/svg-400/outlined/refresh.svg';
import less from '@material-symbols/svg-400/outlined/remove.svg';
import search from '@material-symbols/svg-400/outlined/search.svg';
import basket from '@material-symbols/svg-400/outlined/shopping_cart.svg';
import shop from '@material-symbols/svg-400/outlined/storefront.svg';
import filter from '@material-symbols/svg-400/outlined/tune.svg';
import admin from '@material-symbols/svg-400/outlined/settings.svg';
import show from '@material-symbols/svg-400/outlined/visibility.svg';
import hide from '@material-symbols/svg-400/outlined/visibility_off.svg';

const common = {
  account,
  add,
  'add-to-basket': addToBasket,
  admin,
  back,
  basket,
  close,
  error,
  filter,
  hide,
  less,
  menu,
  next,
  offline,
  open,
  orders,
  person,
  previous,
  refresh,
  remove,
  search,
  shop,
  show,
  'sign-out': signOut,
};

/**
 * Makes icons available as `<mat-icon svgIcon="name" />`. They are part of the application, nothing is loaded. The ones above
 * are for the frame and the shared parts; what only one feature uses is in the providers of its routes (`provideIcons`).
 */
export function registerIcons(icons: Record<string, string> = common): void {
  const registry = inject(MatIconRegistry);
  const sanitizer = inject(DomSanitizer);
  for (const [name, svg] of Object.entries(icons)) {
    registry.addSvgIconLiteral(name, sanitizer.bypassSecurityTrustHtml(svg));
  }
}

/** For the `providers` of a feature in its routes.ts: `provideIcons({ copy, send })`. */
export function provideIcons(icons: Record<string, string>): EnvironmentProviders {
  return provideEnvironmentInitializer(() => registerIcons(icons));
}

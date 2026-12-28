import { Routes } from '@angular/router';
import { PageData } from '../../../core/current-page';
import { needs } from '../../../core/guards';
import { links } from '../../../core/links';
import { StubPage } from '../../../shared/states/stub-page';

const canActivate = [needs('CatalogAdmin')];
const data: PageData = { parents: [{ label: 'Products', link: links.adminProducts }] };

export default [
  { path: 'products', title: 'Products', canActivate, component: StubPage },
  // Before the address with an id, which would take "new" for one
  { path: 'products/new', title: 'New product', canActivate, component: StubPage, data },
  { path: 'products/:id', title: 'Product', canActivate, component: StubPage, data },
] satisfies Routes;

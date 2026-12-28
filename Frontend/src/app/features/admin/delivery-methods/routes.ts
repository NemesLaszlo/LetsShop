import { Routes } from '@angular/router';
import { needs } from '../../../core/guards';
import { StubPage } from '../../../shared/states/stub-page';

export default [
  {
    path: 'delivery-methods',
    title: 'Delivery methods',
    canActivate: [needs('CatalogAdmin')],
    component: StubPage,
  },
] satisfies Routes;

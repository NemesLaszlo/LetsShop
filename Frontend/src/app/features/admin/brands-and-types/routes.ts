import { Routes } from '@angular/router';
import { needs } from '../../../core/guards';
import { StubPage } from '../../../shared/states/stub-page';

const canActivate = [needs('CatalogAdmin')];

export default [
  { path: 'brands', title: 'Brands', canActivate, component: StubPage },
  { path: 'types', title: 'Types', canActivate, component: StubPage },
] satisfies Routes;

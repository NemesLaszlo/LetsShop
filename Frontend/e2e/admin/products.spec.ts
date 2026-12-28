import { administrator } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'admin-products', path: '/admin/products', heading: 'Products', scenario: administrator },
  {
    name: 'admin-product-new',
    path: '/admin/products/new',
    heading: 'New product',
    scenario: administrator,
  },
  {
    name: 'admin-product',
    path: '/admin/products/p1',
    heading: 'Product',
    scenario: administrator,
  },
]);

import { administrator } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'admin-orders', path: '/admin/orders', heading: 'Orders', scenario: administrator },
  { name: 'admin-order', path: '/admin/orders/o2', heading: 'Order', scenario: administrator },
]);

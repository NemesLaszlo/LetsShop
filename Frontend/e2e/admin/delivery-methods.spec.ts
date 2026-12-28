import { administrator } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  {
    name: 'admin-delivery-methods',
    path: '/admin/delivery-methods',
    heading: 'Delivery methods',
    scenario: administrator,
  },
]);

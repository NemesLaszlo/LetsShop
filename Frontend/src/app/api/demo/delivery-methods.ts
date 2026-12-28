import { Kept } from '@services/api/demo/data/scenario';
import { AdminDeliveryMethod } from '../admin/delivery-methods-api';

/** For the checkout and for the administration. */
export const deliveryMethods = new Kept<AdminDeliveryMethod[]>('delivery-methods', () =>
  [
    ['Express', '1 to 2 days', 'The fastest way. Order before noon.', 1000],
    ['Standard', '3 to 5 days', 'With a tracking number.', 500],
    ['Economy', '5 to 10 days', 'Slower, for things that can wait.', 200],
    ['Free', '1 to 2 weeks', 'When there is room in the truck.', 0],
  ].map(([name, deliveryTime, description, price], index) => ({
    id: `d${index + 1}`,
    name: String(name),
    deliveryTime: String(deliveryTime),
    description: String(description),
    price: Number(price),
    isActive: true,
    position: index + 1,
  })),
);

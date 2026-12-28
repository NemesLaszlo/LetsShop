/**
 * The address of every page that others lead to. Emails of the server link to `/orders/…`, `/admin/orders/…`,
 * `/confirm-email` and `/reset-password`, so these four never change.
 */
export const links = {
  shop: '/',
  product: (id: string) => `/products/${id}`,
  basket: '/basket',
  checkout: '/checkout',
  checkoutStep: (step: string) => `/checkout/${step}`,
  payment: (orderId: string) => `/checkout/payment/${orderId}`,
  orders: '/orders',
  order: (id: string) => `/orders/${id}`,

  login: '/login',
  register: '/register',
  forgotPassword: '/forgot-password',
  resetPassword: '/reset-password',
  confirmEmail: '/confirm-email',
  account: '/account',

  admin: '/admin',
  adminOrders: '/admin/orders',
  adminOrder: (id: string) => `/admin/orders/${id}`,
  adminProducts: '/admin/products',
  adminProduct: (id: string) => `/admin/products/${id}`,

  forbidden: '/no-permission',
  serverError: '/server-error',
} as const;

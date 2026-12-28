import { Routes } from '@angular/router';
import apiErrors from '@material-symbols/svg-400/outlined/bug_report.svg';
import types from '@material-symbols/svg-400/outlined/category.svg';
import refunds from '@material-symbols/svg-400/outlined/currency_exchange.svg';
import overview from '@material-symbols/svg-400/outlined/dashboard.svg';
import logFiles from '@material-symbols/svg-400/outlined/description.svg';
import disputes from '@material-symbols/svg-400/outlined/gavel.svg';
import users from '@material-symbols/svg-400/outlined/group.svg';
import audit from '@material-symbols/svg-400/outlined/history.svg';
import products from '@material-symbols/svg-400/outlined/inventory_2.svg';
import delivery from '@material-symbols/svg-400/outlined/local_shipping.svg';
import status from '@material-symbols/svg-400/outlined/monitor_heart.svg';
import brands from '@material-symbols/svg-400/outlined/sell.svg';
import { provideAdminApis } from '../../api/admin/providers';
import { AdminLayout } from '../../layout/admin-layout';
import { provideIcons } from '../../shared/icons';
import administrationRoutes from './administration/routes';
import brandsAndTypesRoutes from './brands-and-types/routes';
import deliveryMethodsRoutes from './delivery-methods/routes';
import moneyRoutes from './money/routes';
import ordersRoutes from './orders/routes';
import overviewRoutes from './overview/routes';
import productsRoutes from './products/routes';
import usersRoutes from './users/routes';

/** The pages of the administration. Each folder has its own list, so that several people can work side by side. */
export default [
  {
    path: '',
    component: AdminLayout,
    providers: [
      provideAdminApis(),
      provideIcons({
        'api-errors': apiErrors,
        'log-files': logFiles,
        audit,
        brands,
        delivery,
        disputes,
        overview,
        products,
        refunds,
        status,
        types,
        users,
      }),
    ],
    children: [
      ...overviewRoutes,
      ...ordersRoutes,
      ...moneyRoutes,
      ...productsRoutes,
      ...brandsAndTypesRoutes,
      ...deliveryMethodsRoutes,
      ...usersRoutes,
      ...administrationRoutes,
    ],
  },
] satisfies Routes;

import { Observable } from 'rxjs';

export type SellingStep = 'Payments' | 'Products' | 'DeliveryMethods' | 'Mail' | 'Links';

/** A line of "Before you can sell". */
export interface SellingRequirement {
  step: SellingStep;
  done: boolean;
  /** Without it, nobody can order. The others are recommended. */
  required: boolean;
}

export interface ShopOverview {
  toShip: number;
  waitingForPayment: number;
  lowStock: number;
  needAttention: number;
  openDisputes: number;
  beforeSelling: SellingRequirement[];
}

export abstract class OverviewApi {
  abstract overview(): Observable<ShopOverview>;
}

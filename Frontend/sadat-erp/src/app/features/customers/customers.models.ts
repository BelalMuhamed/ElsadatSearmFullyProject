import { FilterOption } from '../../shared/ui/filters/filters';

/** What kind of customer (`CustomerType`): «موزّع», «وكيل», «تاجر». */
export type CustomerType = 'Distributor' | 'Agent' | 'Merchant';

/** Whether they can buy and sign in (one status with the users screen, D157). */
export type CustomerStatus = 'Active' | 'Suspended';

/** A row of the customers list (`GET /api/customers`, contract M5 §2.1). */
export interface CustomerListItem {
  readonly id: number;
  readonly name: string;
  readonly type: CustomerType;
  readonly phone: string;
  readonly cityName: string | null;
  /** Above zero they owe us («عليه»), below it we owe them («ليه»); null without `Sales.Customers.ViewBalance`. */
  readonly balance: number | null;
  readonly points: number;
  readonly status: CustomerStatus;
}

/** One of the three discounts, in percent. */
export interface CustomerDiscount {
  /** 1, 2 or 3. */
  readonly order: number;
  /** The customer's own; null = the general one applies, 0 = no discount (D158). */
  readonly special: number | null;
  /** What an invoice starts with. */
  readonly effective: number;
}

/** `GET /api/customers/{id}` (screen 27). */
export interface CustomerDetails {
  readonly id: number;
  readonly name: string;
  readonly type: CustomerType;
  readonly phone: string;
  readonly governorateId: number | null;
  readonly governorateName: string | null;
  readonly cityId: number | null;
  readonly cityName: string | null;
  readonly address: string | null;
  readonly discounts: readonly CustomerDiscount[];
  readonly balance: number | null;
  readonly points: number;
  readonly status: CustomerStatus;
  readonly suspendedReason: string | null;
  readonly lastLoginAt: string | null;
  readonly createdAt: string;
  readonly createdBy: string | null;
}

/** What `POST` and `PUT /api/customers` take. */
export interface SaveCustomer {
  readonly name: string;
  readonly phone: string;
  readonly type: CustomerType;
  readonly cityId: number | null;
  readonly address: string | null;
  readonly firstDiscount: number | null;
  readonly secondDiscount: number | null;
  readonly thirdDiscount: number | null;
}

/** Who already has a phone; both null when it is an account that isn't a customer. */
export interface PhoneOwner {
  readonly name: string | null;
  readonly customerId: number | null;
}

/** The discounts of a customer without their own (`GET /api/lookups/general-discounts`). */
export interface GeneralDiscounts {
  readonly first: number;
  readonly second: number;
  readonly third: number;
}

/** A governorate and its cities to pick from (`GET /api/lookups/regions`). */
export interface RegionChoice {
  readonly id: number;
  readonly name: string;
  readonly cities: readonly { readonly id: number; readonly name: string }[];
}

/** Server answers shown under the phone instead of on top. */
export const CustomerErrors = {
  phoneTaken: 'Customer.PhoneTaken',
  phoneInUse: 'Party.PhoneInUse',
  phoneInvalid: 'Party.InvalidPhone',
} as const;

export const customerTypeNames: Readonly<Record<CustomerType, string>> = {
  Distributor: $localize`:@@customers.type.distributor:موزّع`,
  Agent: $localize`:@@customers.type.agent:وكيل`,
  Merchant: $localize`:@@customers.type.merchant:تاجر`,
};

/** The three kinds in the design's order, for the form and the list's filter. */
export const customerTypes: readonly (FilterOption & { readonly value: CustomerType })[] = [
  { value: 'Distributor', label: customerTypeNames.Distributor },
  { value: 'Agent', label: customerTypeNames.Agent },
  { value: 'Merchant', label: customerTypeNames.Merchant },
];

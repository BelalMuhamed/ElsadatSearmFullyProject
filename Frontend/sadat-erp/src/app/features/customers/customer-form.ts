import { SchemaPath, SchemaPathTree, maxLength, pattern, required, validate } from '@angular/forms/signals';
import { NAME_MAX_LENGTH } from '../../shared/forms/names';
import { cleanNumber } from '../../shared/text/numbers';
import { isMobile, normalizePhone } from '../../shared/text/phone';
import { CustomerDetails, CustomerType, SaveCustomer } from './customers.models';

/** The drawer's fields as they are typed. */
export interface CustomerForm {
  name: string;
  phone: string;
  type: CustomerType | null;
  /** Ids as text; '' = not picked. The governorate only narrows the cities, it isn't saved. */
  governorateId: string;
  cityId: string;
  address: string;
  /** Percent; '' = the general discount, 0 = none (D158). */
  firstDiscount: string;
  secondDiscount: string;
  thirdDiscount: string;
}

/** The server's limit (`SaveCustomerRequest`). */
const ADDRESS_MAX_LENGTH = 500;
const MAX_PERCENT = 100;
const percentPattern = /^\d{1,3}(\.\d{1,2})?$/;

/** An empty form, or a saved customer's details. */
export function toCustomerForm(customer?: CustomerDetails | null): CustomerForm {
  const discount = (order: number) => customer?.discounts.find((item) => item.order === order)?.special?.toString() ?? '';
  return {
    name: customer?.name ?? '',
    phone: customer?.phone ?? '',
    type: customer?.type ?? null,
    governorateId: customer?.governorateId?.toString() ?? '',
    cityId: customer?.cityId?.toString() ?? '',
    address: customer?.address ?? '',
    firstDiscount: discount(1),
    secondDiscount: discount(2),
    thirdDiscount: discount(3),
  };
}

/** The fields as the server takes them; only for a valid form. */
export function toSaveCustomer(form: CustomerForm): SaveCustomer {
  return {
    name: form.name.trim(),
    phone: normalizePhone(form.phone),
    type: form.type!,
    cityId: form.cityId ? Number(form.cityId) : null,
    address: form.address.trim() || null,
    firstDiscount: percentOf(form.firstDiscount) ?? null,
    secondDiscount: percentOf(form.secondDiscount) ?? null,
    thirdDiscount: percentOf(form.thirdDiscount) ?? null,
  };
}

/** A typed percent from 0 to 100; null when empty, undefined when it isn't one. */
export function percentOf(text: string): number | null | undefined {
  const typed = cleanNumber(text).replace(/[%٪]$/, '');
  if (!typed) {
    return null;
  }
  return percentPattern.test(typed) && Number(typed) <= MAX_PERCENT ? Number(typed) : undefined;
}

/** The server's rules, so a mistake shows before sending. */
export function customerRules(path: SchemaPathTree<CustomerForm>): void {
  const nameRequired = { message: $localize`:@@customer.nameRequired:اكتب اسم العميل.` };
  required(path.name, nameRequired);
  pattern(path.name, /\S/, nameRequired); // spaces only
  maxLength(path.name, NAME_MAX_LENGTH, { message: $localize`:@@names.tooLong:طويل أوي: ${NAME_MAX_LENGTH}:max: حرف بالكتير.` });

  validate(path.phone, ({ value }) =>
    isMobile(normalizePhone(value()))
      ? undefined
      : { kind: 'phone', message: $localize`:@@customer.phoneInvalid:الموبايل لازم ١١ رقم ويبدأ بـ 010 أو 011 أو 012 أو 015.` },
  );
  validate(path.type, ({ value }) =>
    value() ? undefined : { kind: 'type', message: $localize`:@@customer.typeRequired:اختار النوع.` },
  );
  validate(path.cityId, ({ value, valueOf }) =>
    valueOf(path.governorateId) && !value()
      ? { kind: 'city', message: $localize`:@@customer.cityRequired:اختار المدينة كمان، المحافظة لوحدها مش بتتسجل.` }
      : undefined,
  );
  maxLength(path.address, ADDRESS_MAX_LENGTH, { message: $localize`:@@names.tooLong:طويل أوي: ${ADDRESS_MAX_LENGTH}:max: حرف بالكتير.` });
  percentRule(path.firstDiscount);
  percentRule(path.secondDiscount);
  percentRule(path.thirdDiscount);
}

function percentRule(path: SchemaPath<string>): void {
  validate(path, ({ value }) =>
    percentOf(value()) === undefined ? { kind: 'percent', message: $localize`:@@customer.discountInvalid:من ٠ لـ ١٠٠.` } : undefined,
  );
}

import { SchemaPathTree, maxLength, pattern, required, validate } from '@angular/forms/signals';
import { NAME_MAX_LENGTH } from '../../shared/forms/names';
import { isMobileOrLandline, normalizePhone } from '../../shared/text/phone';
import { SaveSupplier, SupplierDetails } from './suppliers.models';

/** The drawer's fields as they are typed. */
export interface SupplierForm {
  name: string;
  phone: string;
  /** Ids as text; '' = not picked. The governorate only narrows the cities, it isn't saved. */
  governorateId: string;
  cityId: string;
  address: string;
}

/** The server's limit (`SaveSupplierRequest`). */
const ADDRESS_MAX_LENGTH = 500;

/** An empty form, or a saved supplier's details. */
export function toSupplierForm(supplier?: SupplierDetails | null): SupplierForm {
  return {
    name: supplier?.name ?? '',
    phone: supplier?.phone ?? '',
    governorateId: supplier?.governorateId?.toString() ?? '',
    cityId: supplier?.cityId?.toString() ?? '',
    address: supplier?.address ?? '',
  };
}

/** The fields as the server takes them; only for a valid form. */
export function toSaveSupplier(form: SupplierForm): SaveSupplier {
  return {
    name: form.name.trim(),
    phone: normalizePhone(form.phone),
    cityId: form.cityId ? Number(form.cityId) : null,
    address: form.address.trim() || null,
  };
}

/** The server's rules, so a mistake shows before sending. */
export function supplierRules(path: SchemaPathTree<SupplierForm>): void {
  const nameRequired = { message: $localize`:@@supplier.nameRequired:اكتب اسم المورد.` };
  required(path.name, nameRequired);
  pattern(path.name, /\S/, nameRequired); // spaces only
  maxLength(path.name, NAME_MAX_LENGTH, { message: $localize`:@@names.tooLong:طويل أوي: ${NAME_MAX_LENGTH}:max: حرف بالكتير.` });

  validate(path.phone, ({ value }) =>
    isMobileOrLandline(normalizePhone(value()))
      ? undefined
      : { kind: 'phone', message: $localize`:@@supplier.phoneInvalid:اكتب موبايل ١١ رقم، أو أرضي بكود المحافظة.` },
  );
  validate(path.cityId, ({ value, valueOf }) =>
    valueOf(path.governorateId) && !value()
      ? { kind: 'city', message: $localize`:@@customer.cityRequired:اختار المدينة كمان، المحافظة لوحدها مش بتتسجل.` }
      : undefined,
  );
  maxLength(path.address, ADDRESS_MAX_LENGTH, { message: $localize`:@@names.tooLong:طويل أوي: ${ADDRESS_MAX_LENGTH}:max: حرف بالكتير.` });
}

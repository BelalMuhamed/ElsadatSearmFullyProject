import { SchemaPathTree, maxLength, pattern, required, validate } from '@angular/forms/signals';
import { NAME_MAX_LENGTH } from '../../shared/forms/names';
import { isMobile, normalizePhone } from '../../shared/text/phone';
import { PlumberDetails, SavePlumber } from './plumbers.models';

/** The drawer's fields as they are typed. */
export interface PlumberForm {
  name: string;
  phone: string;
  /** Ids as text; '' = not picked. The governorate only narrows the cities, it isn't saved. */
  governorateId: string;
  cityId: string;
  address: string;
  specialty: string;
  licenseNumber: string;
}

/** The server's limits (`SavePlumberRequest`). */
const ADDRESS_MAX_LENGTH = 500;
const SPECIALTY_MAX_LENGTH = 100;
const LICENSE_MAX_LENGTH = 50;

/** An empty form, or a saved plumber's details. */
export function toPlumberForm(plumber?: PlumberDetails | null): PlumberForm {
  return {
    name: plumber?.name ?? '',
    phone: plumber?.phone ?? '',
    governorateId: plumber?.governorateId?.toString() ?? '',
    cityId: plumber?.cityId?.toString() ?? '',
    address: plumber?.address ?? '',
    specialty: plumber?.specialty ?? '',
    licenseNumber: plumber?.licenseNumber ?? '',
  };
}

/** The fields as the server takes them; only for a valid form. */
export function toSavePlumber(form: PlumberForm): SavePlumber {
  return {
    name: form.name.trim(),
    phone: normalizePhone(form.phone),
    cityId: form.cityId ? Number(form.cityId) : null,
    address: form.address.trim() || null,
    specialty: form.specialty.trim() || null,
    licenseNumber: form.licenseNumber.trim() || null,
  };
}

/** The server's rules, so a mistake shows before sending. */
export function plumberRules(path: SchemaPathTree<PlumberForm>): void {
  const nameRequired = { message: $localize`:@@plumber.nameRequired:اكتب اسم السبّاك.` };
  required(path.name, nameRequired);
  pattern(path.name, /\S/, nameRequired); // spaces only
  maxLength(path.name, NAME_MAX_LENGTH, { message: $localize`:@@names.tooLong:طويل أوي: ${NAME_MAX_LENGTH}:max: حرف بالكتير.` });

  validate(path.phone, ({ value }) =>
    isMobile(normalizePhone(value()))
      ? undefined
      : { kind: 'phone', message: $localize`:@@customer.phoneInvalid:الموبايل لازم ١١ رقم ويبدأ بـ 010 أو 011 أو 012 أو 015.` },
  );
  validate(path.cityId, ({ value, valueOf }) =>
    valueOf(path.governorateId) && !value()
      ? { kind: 'city', message: $localize`:@@customer.cityRequired:اختار المدينة كمان، المحافظة لوحدها مش بتتسجل.` }
      : undefined,
  );
  maxLength(path.address, ADDRESS_MAX_LENGTH, { message: $localize`:@@names.tooLong:طويل أوي: ${ADDRESS_MAX_LENGTH}:max: حرف بالكتير.` });
  maxLength(path.specialty, SPECIALTY_MAX_LENGTH, { message: $localize`:@@names.tooLong:طويل أوي: ${SPECIALTY_MAX_LENGTH}:max: حرف بالكتير.` });
  maxLength(path.licenseNumber, LICENSE_MAX_LENGTH, { message: $localize`:@@names.tooLong:طويل أوي: ${LICENSE_MAX_LENGTH}:max: حرف بالكتير.` });
}

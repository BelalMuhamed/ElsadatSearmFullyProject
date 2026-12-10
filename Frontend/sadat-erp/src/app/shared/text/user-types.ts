import { UserType } from '../../core/auth/auth.models';

/** The word for each kind of account. */
export const userTypeLabels: Readonly<Record<UserType, string>> = {
  Employee: $localize`:@@userType.employee:موظف`,
  Representative: $localize`:@@userType.representative:مندوب`,
  Customer: $localize`:@@userType.customer:عميل`,
  Plumber: $localize`:@@userType.plumber:سبّاك`,
};

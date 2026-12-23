/** The forms a counted noun takes; each gets the number already in the reader's digits. */
export interface CountForms {
  readonly zero: string;
  readonly one: string;
  readonly two: string;
  /** 3 to 10. */
  readonly few: (count: string) => string;
  readonly other: (count: string) => string;
}

/** A number and its noun as they are said: «مستخدم واحد», «٧ مستخدمين», «١٢ مستخدم». */
export function counted(locale: string, count: number, forms: CountForms): string {
  if (count === 0) {
    return forms.zero;
  }
  const text = new Intl.NumberFormat(locale).format(count);
  if (count === 1) {
    return forms.one;
  }
  if (count === 2) {
    return forms.two;
  }
  return count <= 10 ? forms.few(text) : forms.other(text);
}

/** «هاني وسمير»: names as a sentence lists them. */
export function joined(locale: string, names: readonly string[]): string {
  return new Intl.ListFormat(locale, { type: 'conjunction' }).format(names);
}

/** «٧ مستخدمين». */
export function countUsers(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.users.zero:مفيش مستخدمين`,
    one: $localize`:@@count.users.one:مستخدم واحد`,
    two: $localize`:@@count.users.two:مستخدمين اتنين`,
    few: (n) => $localize`:@@count.users.few:${n}:count: مستخدمين`,
    other: (n) => $localize`:@@count.users.other:${n}:count: مستخدم`,
  });
}

/** «٣٤ صلاحية». */
export function countPermissions(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.permissions.zero:مفيش صلاحيات`,
    one: $localize`:@@count.permissions.one:صلاحية واحدة`,
    two: $localize`:@@count.permissions.two:صلاحيتين`,
    few: (n) => $localize`:@@count.permissions.few:${n}:count: صلاحيات`,
    other: (n) => $localize`:@@count.permissions.other:${n}:count: صلاحية`,
  });
}

/** «٣ طلبات». */
export function countRequests(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.requests.zero:مفيش طلبات`,
    one: $localize`:@@count.requests.one:طلب واحد`,
    two: $localize`:@@count.requests.two:طلبين`,
    few: (n) => $localize`:@@count.requests.few:${n}:count: طلبات`,
    other: (n) => $localize`:@@count.requests.other:${n}:count: طلب`,
  });
}

/** «٦ مدن». */
export function countCities(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.cities.zero:مفيش مدن`,
    one: $localize`:@@count.cities.one:مدينة واحدة`,
    two: $localize`:@@count.cities.two:مدينتين`,
    few: (n) => $localize`:@@count.cities.few:${n}:count: مدن`,
    other: (n) => $localize`:@@count.cities.other:${n}:count: مدينة`,
  });
}

/** «١٢ منتج». */
export function countProducts(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.products.zero:مفيش منتجات`,
    one: $localize`:@@count.products.one:منتج واحد`,
    two: $localize`:@@count.products.two:منتجين`,
    few: (n) => $localize`:@@count.products.few:${n}:count: منتجات`,
    other: (n) => $localize`:@@count.products.other:${n}:count: منتج`,
  });
}

/** «١٩ عميل». */
export function countCustomers(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.customers.zero:مفيش عملاء`,
    one: $localize`:@@count.customers.one:عميل واحد`,
    two: $localize`:@@count.customers.two:عميلين`,
    few: (n) => $localize`:@@count.customers.few:${n}:count: عملاء`,
    other: (n) => $localize`:@@count.customers.other:${n}:count: عميل`,
  });
}

/** «١٤ مورد». */
export function countSuppliers(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.suppliers.zero:مفيش موردين`,
    one: $localize`:@@count.suppliers.one:مورد واحد`,
    two: $localize`:@@count.suppliers.two:موردين اتنين`,
    few: (n) => $localize`:@@count.suppliers.few:${n}:count: موردين`,
    other: (n) => $localize`:@@count.suppliers.other:${n}:count: مورد`,
  });
}

/** «١٩٥ سبّاك». */
export function countPlumbers(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.plumbers.zero:مفيش سبّاكين`,
    one: $localize`:@@count.plumbers.one:سبّاك واحد`,
    two: $localize`:@@count.plumbers.two:سبّاكين اتنين`,
    few: (n) => $localize`:@@count.plumbers.few:${n}:count: سبّاكين`,
    other: (n) => $localize`:@@count.plumbers.other:${n}:count: سبّاك`,
  });
}

/** «٣ أصناف». */
export function countItems(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.items.zero:مفيش أصناف`,
    one: $localize`:@@count.items.one:صنف واحد`,
    two: $localize`:@@count.items.two:صنفين`,
    few: (n) => $localize`:@@count.items.few:${n}:count: أصناف`,
    other: (n) => $localize`:@@count.items.other:${n}:count: صنف`,
  });
}

/** «٣ سطور»: an invoice's lines; the same product may be on two. */
export function countLines(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.lines.zero:مفيش سطور`,
    one: $localize`:@@count.lines.one:سطر واحد`,
    two: $localize`:@@count.lines.two:سطرين`,
    few: (n) => $localize`:@@count.lines.few:${n}:count: سطور`,
    other: (n) => $localize`:@@count.lines.other:${n}:count: سطر`,
  });
}

/** «٦٠ قطعة»; a quantity may have decimals. */
export function countUnits(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.units.zero:ولا قطعة`,
    one: $localize`:@@count.units.one:قطعة واحدة`,
    two: $localize`:@@count.units.two:قطعتين`,
    few: (n) => $localize`:@@count.units.few:${n}:count: قطع`,
    other: (n) => $localize`:@@count.units.other:${n}:count: قطعة`,
  });
}

/** «٤ مخازن». */
export function countWarehouses(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.warehouses.zero:مفيش مخازن`,
    one: $localize`:@@count.warehouses.one:مخزن واحد`,
    two: $localize`:@@count.warehouses.two:مخزنين`,
    few: (n) => $localize`:@@count.warehouses.few:${n}:count: مخازن`,
    other: (n) => $localize`:@@count.warehouses.other:${n}:count: مخزن`,
  });
}

/** «٣ أيام». */
export function countDays(locale: string, count: number): string {
  return counted(locale, count, {
    zero: $localize`:@@count.days.zero:ولا يوم`,
    one: $localize`:@@count.days.one:يوم واحد`,
    two: $localize`:@@count.days.two:يومين`,
    few: (n) => $localize`:@@count.days.few:${n}:count: أيام`,
    other: (n) => $localize`:@@count.days.other:${n}:count: يوم`,
  });
}

/** The company's details as the server keeps them (`GET /api/company-profile`, contract M2 §2.2). */
export interface CompanyProfile {
  readonly nameAr: string;
  readonly nameEn: string;
  readonly commercialRegister: string | null;
  readonly taxCard: string | null;
  readonly address: string | null;
  readonly phone: string | null;
  readonly phone2: string | null;
  /** «البضاعة المباعة لا ترد إلا بإذن مرتجع رسمي». */
  readonly invoiceFooter: string | null;
  /** False = the original logo prints. */
  readonly hasCustomLogo: boolean;
  /** The VAT rate every new invoice starts with, 0–100 (D10, contract M3 §1.7); not printed. */
  readonly vatRate: number;
  readonly rowVersion: string;
  readonly updatedByName: string | null;
  readonly updatedAt: string | null;
}

/** What is saved and previewed: every field but the logo and the version. */
export type CompanyDetails = Pick<
  CompanyProfile,
  'nameAr' | 'nameEn' | 'commercialRegister' | 'taxCard' | 'address' | 'phone' | 'phone2' | 'invoiceFooter'
>;

/** The details as they are typed (empty instead of null), and the VAT rate, which is saved but not printed. */
export type CompanyForm = { -readonly [K in keyof CompanyDetails]: string } & { vatRate: string };

/** The paper sizes the header is previewed on. */
export type Paper = 'A4' | 'A5';

/** The server's limits (`CompanyProfile.*MaxLength`) and phone rule (`CompanyProfileRequest`). */
export const CompanyLimits = {
  name: 200,
  register: 50,
  line: 300,
  phone: /^[\d\s+-]{5,20}$/,
  /** 0 to 100 with at most two decimals (`CompanyProfile.IsValidVatRate`). */
  vatRate: /^\s*(100(\.0{1,2})?|\d{1,2}(\.\d{1,2})?)\s*$/,
} as const;

/** A save over someone else's. */
export const conflictCode = 'Common.ConcurrencyConflict';

/** The fields from the saved details. */
export function toCompanyForm(details: CompanyDetails & { readonly vatRate?: number }): CompanyForm {
  return {
    nameAr: details.nameAr,
    nameEn: details.nameEn,
    commercialRegister: details.commercialRegister ?? '',
    taxCard: details.taxCard ?? '',
    address: details.address ?? '',
    phone: details.phone ?? '',
    phone2: details.phone2 ?? '',
    invoiceFooter: details.invoiceFooter ?? '',
    vatRate: details.vatRate === undefined ? '' : String(details.vatRate),
  };
}

/** The fields as the server takes them: trimmed, null when empty. */
export function toCompanyDetails(form: CompanyForm): CompanyDetails {
  const optional = (value: string) => value.trim() || null;
  return {
    nameAr: form.nameAr.trim(),
    nameEn: form.nameEn.trim(),
    commercialRegister: optional(form.commercialRegister),
    taxCard: optional(form.taxCard),
    address: optional(form.address),
    phone: optional(form.phone),
    phone2: optional(form.phone2),
    invoiceFooter: optional(form.invoiceFooter),
  };
}

/** The typed VAT rate as the server takes it. */
export function toVatRate(form: CompanyForm): number {
  return Number(form.vatRate.trim());
}

/** A city under its governorate (`GET /api/regions`, contract M2 §2.1). */
export interface City {
  readonly id: number;
  /** In the interface language. */
  readonly name: string;
  readonly nameAr: string;
  readonly nameEn: string | null;
  readonly isActive: boolean;
  readonly customers: number;
  readonly representatives: number;
  /** False = customers, sales reps or suppliers are on it: it can only be stopped. */
  readonly canDelete: boolean;
}

/** A governorate and all its cities, stopped ones too. */
export interface Governorate {
  readonly id: number;
  readonly name: string;
  readonly nameAr: string;
  readonly nameEn: string | null;
  readonly isActive: boolean;
  readonly cities: readonly City[];
}

/** The server's answer when the name is already used; shown under the Arabic name. */
export const RegionErrors = {
  governorateNameTaken: 'Region.GovernorateNameTaken',
  cityNameTaken: 'Region.CityNameTaken',
} as const;

/** A governorate and its cities to pick from (`GET /api/lookups/regions`). */
export interface RegionChoice {
  readonly id: number;
  readonly name: string;
  readonly cities: readonly { readonly id: number; readonly name: string }[];
}

/** A row of `GET /api/permission-categories` (contract M1 §2.5). */
export interface CategoryListItem {
  readonly id: number;
  /** In the interface language. */
  readonly name: string;
  readonly description: string | null;
  /** The accounts on it, suspended ones too. */
  readonly userCount: number;
  /** Beyond the ones everyone has. */
  readonly permissionCount: number;
  /** New accounts of some type start in it: it can't be deleted. */
  readonly forNewAccounts: boolean;
}

/** What a category is called. */
export interface CategoryNames {
  readonly nameAr: string;
  readonly nameEn: string | null;
  readonly description: string | null;
}

/** `GET /api/permission-categories/{id}`. */
export interface CategoryDetails extends CategoryNames {
  readonly id: number;
  readonly permissionIds: readonly number[];
  readonly userCount: number;
  /** The permissions I may put in it or take out (D65); none when I may not change it at all. */
  readonly editable: readonly number[];
  /** The category's version; a save with an old one is refused (409). */
  readonly rowVersion: string;
}

/** A category as it is saved: everything, replacing what was there. */
export interface CategorySave extends CategoryNames {
  readonly permissionIds: readonly number[];
}

/** The longest texts the server takes. */
export const nameMaxLength = 200;
export const descriptionMaxLength = 300;

/** The server's answer to a name another category has. */
export const nameTakenCode = 'Category.NameTaken';

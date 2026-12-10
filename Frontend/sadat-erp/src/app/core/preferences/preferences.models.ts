/** `theme` of `GET /api/me/preferences`. */
export type AccountTheme = 'Dark' | 'Light' | 'System';

/** `digits`: Arabic-Indic (٠١٢٣) or Latin (0123). */
export type AccountDigits = 'Arabic' | 'Latin';

/** Paper a print comes out on. */
export type Paper = 'A4' | 'A5';

/** What the user picks on the profile screen (screen 7). */
export interface PreferenceChoices {
  readonly language: 'ar' | 'en';
  readonly theme: AccountTheme;
  readonly digits: AccountDigits;
  readonly defaultPaper: Paper;
}

/** `GET/PUT /api/me/preferences` (contract M1 §2.2). */
export interface MyPreferences extends PreferenceChoices {
  /** False until the first save: the values are defaults, not the user's choice (D83). */
  readonly isSaved: boolean;
}

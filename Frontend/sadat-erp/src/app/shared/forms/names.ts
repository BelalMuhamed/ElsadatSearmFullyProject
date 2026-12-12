import { SchemaPath, maxLength, pattern, required, schema } from '@angular/forms/signals';

/** The longest name the server keeps (`ILocalizedName.MaxLength`). */
export const NAME_MAX_LENGTH = 200;

/** A name in both languages as the server takes it and returns it (`ReferenceNameRequest`). */
export interface Names {
  readonly nameAr: string;
  /** Empty shows the Arabic name in the English interface. */
  readonly nameEn: string | null;
}

/** The two names as they are typed. */
export interface NamesForm {
  nameAr: string;
  nameEn: string;
}

/** The form's start: the saved names, or empty. */
export function toNamesForm(names?: Names | null): NamesForm {
  return { nameAr: names?.nameAr ?? '', nameEn: names?.nameEn ?? '' };
}

/** The names as the server takes them: trimmed, the English one null when empty. */
export function toNames({ nameAr, nameEn }: NamesForm): Names {
  return { nameAr: nameAr.trim(), nameEn: nameEn.trim() || null };
}

/** The server's rules for the two names: Arabic required, both at most `NAME_MAX_LENGTH`. */
export function nameRules(nameAr: SchemaPath<string>, nameEn: SchemaPath<string>): void {
  const arabicRequired = { message: $localize`:@@names.arRequired:اكتب الاسم بالعربي.` };
  required(nameAr, arabicRequired);
  pattern(nameAr, /\S/, arabicRequired); // spaces only
  const tooLong = { message: $localize`:@@names.tooLong:طويل أوي: ${NAME_MAX_LENGTH}:max: حرف بالكتير.` };
  maxLength(nameAr, NAME_MAX_LENGTH, tooLong);
  maxLength(nameEn, NAME_MAX_LENGTH, tooLong);
}

/** `nameRules` on a form that is only the two names. */
export const namesSchema = schema<NamesForm>((form) => nameRules(form.nameAr, form.nameEn));

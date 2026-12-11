import { SchemaPath, maxLength, pattern, required, schema } from '@angular/forms/signals';
import { CategoryNames, descriptionMaxLength, nameMaxLength } from './categories.models';

/** A category's names as they are typed. */
export interface CategoryForm {
  nameAr: string;
  nameEn: string;
  description: string;
}

/** The form's start: the saved names, or empty. */
export function toForm(names?: CategoryNames): CategoryForm {
  return { nameAr: names?.nameAr ?? '', nameEn: names?.nameEn ?? '', description: names?.description ?? '' };
}

/** The names as the server takes them: trimmed, null when empty. */
export function toNames({ nameAr, nameEn, description }: CategoryForm): CategoryNames {
  return { nameAr: nameAr.trim(), nameEn: nameEn.trim() || null, description: description.trim() || null };
}

/** The same rules as the server's `PermissionCategoryRequest`. */
export const categorySchema = schema<CategoryForm>((form) => {
  const nameRequired = { message: $localize`:@@categories.nameRequired:اكتب اسم الفئة.` };
  required(form.nameAr, nameRequired);
  pattern(form.nameAr, /\S/, nameRequired); // spaces only
  atMost(form.nameAr, nameMaxLength);
  atMost(form.nameEn, nameMaxLength);
  atMost(form.description, descriptionMaxLength);
});

function atMost(field: SchemaPath<string>, length: number): void {
  maxLength(field, length, { message: $localize`:@@categories.tooLong:طويل أوي: ${length}:max: حرف بالكتير.` });
}

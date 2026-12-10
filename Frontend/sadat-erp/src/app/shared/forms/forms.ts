import { FieldTree, ValidationError } from '@angular/forms/signals';
import { ApiError } from '../../core/api/api.models';

/** What `errorOf` reads from a field: its state, whatever the field's value type. */
type AnyField = () => {
  touched(): boolean;
  errors(): readonly { readonly message?: string }[];
};

/**
 * The error text to show under a field (`<sr-field [error]="errorOf(form.phone)">`, D84): the first
 * one, only after the user left the field or tried to submit.
 */
export function errorOf(field: AnyField): string {
  const state = field();
  return state.touched() ? (state.errors().find((error) => error.message)?.message ?? '') : '';
}

/**
 * The server's field errors (`ApiError.fieldErrors`) as Signal Forms errors: return them from the
 * form's submit action and each shows under its field until the user edits it. Errors of fields
 * this form doesn't have are left out; the screen shows `ApiError.message` for those.
 */
export function serverErrors<T extends object>(form: FieldTree<T>, error: ApiError): ValidationError.WithFieldTree[] {
  const fields = form as unknown as Record<string, FieldTree<unknown> | undefined>;
  return Object.entries(error.fieldErrors).flatMap(([name, messages]) => {
    const field = fields[name];
    return field && messages.length > 0 ? [{ kind: 'server', message: messages.join(' '), fieldTree: field }] : [];
  });
}

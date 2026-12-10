import { inject } from '@angular/core';
import { CanDeactivateFn } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../ui/dialog/confirm';

/** A page that can be left with work not saved yet. */
export interface HasUnsavedChanges {
  hasUnsavedChanges(): boolean;
}

/**
 * Asks before leaving a page with unsaved changes. A session that ended leaves without asking:
 * there is nothing to save any more.
 */
export const unsavedChangesGuard: CanDeactivateFn<HasUnsavedChanges> = (page) => {
  if (!page?.hasUnsavedChanges() || !inject(AuthService).user()) {
    return true;
  }
  return inject(ConfirmService).ask({
    title: $localize`:@@unsaved.title:تخرج من غير ما تحفظ؟`,
    message: $localize`:@@unsaved.text:فيه تعديلات لسه متحفظتش. لو خرجت دلوقتي هتروح.`,
    confirmLabel: $localize`:@@unsaved.leave:اخرج من غير حفظ`,
    cancelLabel: $localize`:@@unsaved.stay:كمّل تعديل`,
    danger: true,
  });
};

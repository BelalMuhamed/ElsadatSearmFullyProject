import { afterNextRender, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';

/**
 * Opens a list's add form when the page is reached with `?new=1` («+ مستخدم جديد» on the users screen, D67).
 * The parameter leaves the URL first, so a refresh doesn't open the form again. Call it in the constructor.
 */
export function openNewOnArrival(open: () => unknown): void {
  const router = inject(Router);
  if (!inject(ActivatedRoute).snapshot.queryParamMap.has('new')) {
    return;
  }
  afterNextRender(() => {
    void router.navigate([], { queryParams: { new: null }, queryParamsHandling: 'merge', replaceUrl: true }).then(() => open());
  });
}

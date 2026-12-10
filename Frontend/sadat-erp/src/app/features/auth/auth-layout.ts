import { ChangeDetectionStrategy, Component, booleanAttribute, computed, inject, input } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';

/**
 * The two-panel frame of the signed-out screens (1 and 2): the brand with the emblem at the start
 * side, the form at the end side; on tablets and phones the form alone. The screen projects its
 * parts: `authBrandTop`, `authHero`, `authBrandFoot`, `authTop`, `authFoot`, and the form itself.
 * The projected parts are styled by `auth-page.scss`.
 */
@Component({
  selector: 'sr-auth-layout',
  templateUrl: './auth-layout.html',
  styleUrl: './auth-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuthLayout {
  private readonly language = inject(LanguageService);

  /** The smaller emblem without the inner ring (screen 2). */
  readonly plain = input(false, { transform: booleanAttribute });

  /** The current year in the chosen digits, without grouping (٢٠٢٦, not ٢٬٠٢٦). */
  protected readonly year = computed(() =>
    new Intl.NumberFormat(this.language.intlLocale(), { useGrouping: false }).format(new Date().getFullYear()),
  );
}

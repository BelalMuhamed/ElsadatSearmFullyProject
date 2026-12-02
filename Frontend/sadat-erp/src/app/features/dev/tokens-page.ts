import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Digits, LanguageService } from '../../core/i18n/language.service';
import { ThemePreference, ThemeService } from '../../core/theme/theme.service';
import { SrDatePipe, SrMoneyPipe, SrNumberPipe } from '../../shared/pipes/format.pipes';

/** One colour sample: the token name and whether it is a text colour or a fill. */
interface Swatch {
  readonly token: string;
  readonly kind: 'text' | 'fill';
}

/**
 * Development-only page (FE-S1) to check the design tokens against `Docs/design/preview/DesignSystem.html`:
 * both themes, both languages, digits, fonts and the status colours. Not part of the product; the
 * route exists only in development builds.
 */
@Component({
  selector: 'sr-tokens-page',
  imports: [SrNumberPipe, SrMoneyPipe, SrDatePipe],
  templateUrl: './tokens-page.html',
  styleUrl: './tokens-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TokensPage {
  protected readonly theme = inject(ThemeService);
  protected readonly language = inject(LanguageService);

  protected readonly themes: readonly ThemePreference[] = ['dark', 'light', 'system'];
  protected readonly digitsOptions: readonly Digits[] = ['arab', 'latn'];

  protected readonly textSwatches: readonly Swatch[] = [
    'text', 'text-soft', 'text-dim', 'text-muted', 'text-faint', 'gold',
  ].map((token) => ({ token, kind: 'text' as const }));

  protected readonly statuses: readonly string[] = ['ok', 'warn', 'bad', 'info', 'pts', 'neu'];

  protected readonly sample = {
    net: 121859,
    price: 1450.5,
    points: 1164,
    confirmedAt: '2026-10-18T08:05:00Z',
  };

  protected themeLabel(theme: ThemePreference): string {
    switch (theme) {
      case 'dark':
        return $localize`:@@devTokens.theme.dark:داكن`;
      case 'light':
        return $localize`:@@devTokens.theme.light:فاتح`;
      case 'system':
        return $localize`:@@devTokens.theme.system:حسب الجهاز`;
    }
  }

  protected digitsLabel(digits: Digits): string {
    return digits === 'arab' ? '٠١٢٣' : '0123';
  }

  protected statusLabel(status: string): string {
    switch (status) {
      case 'ok':
        return $localize`:@@devTokens.status.ok:مؤكدة`;
      case 'warn':
        return $localize`:@@devTokens.status.warn:معلّق`;
      case 'bad':
        return $localize`:@@devTokens.status.bad:ملغاة`;
      case 'info':
        return $localize`:@@devTokens.status.info:معلومة`;
      case 'pts':
        return $localize`:@@devTokens.status.pts:نقاط`;
      default:
        return $localize`:@@devTokens.status.neu:مسودة`;
    }
  }

  protected switchLanguage(): void {
    this.language.switchTo(this.language.language === 'ar' ? 'en' : 'ar');
  }
}

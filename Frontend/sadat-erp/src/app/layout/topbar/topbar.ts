import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Language, LanguageService } from '../../core/i18n/language.service';
import { Theme, ThemeService } from '../../core/theme/theme.service';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import { TopCounts } from './top-counts.service';

/**
 * The Topbar (FE-S2, `Topbar.dc.html`): search (disabled until M14), «مستني موافقتك» with its
 * count, the bell with the unread count, theme and language. Messages stay hidden until M13.
 * On tablets and phones it also opens the Sidebar drawer.
 */
@Component({
  selector: 'sr-topbar',
  imports: [RouterLink, SrNumberPipe],
  templateUrl: './topbar.html',
  styleUrl: './topbar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Topbar {
  protected readonly counts = inject(TopCounts);
  protected readonly theme = inject(ThemeService);
  protected readonly language = inject(LanguageService);

  /** Shows the menu button (the Sidebar is a drawer). */
  readonly drawerMode = input(false);
  /** The user asked for the Sidebar drawer. */
  readonly menuOpened = output<void>();

  protected readonly themes: readonly { readonly id: Theme; readonly label: string }[] = [
    { id: 'dark', label: $localize`:@@topbar.dark:داكن` },
    { id: 'light', label: $localize`:@@topbar.light:فاتح` },
  ];
  protected readonly languages: readonly { readonly id: Language; readonly label: string; readonly name: string }[] = [
    { id: 'ar', label: 'ع', name: 'العربية' },
    { id: 'en', label: 'EN', name: 'English' },
  ];

  protected bellLabel(count: number): string {
    return count > 0
      ? $localize`:@@topbar.bellCount:الإشعارات، ${count}:count: جديدة`
      : $localize`:@@topbar.bell:الإشعارات`;
  }
}

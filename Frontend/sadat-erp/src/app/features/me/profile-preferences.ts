import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, finalize, forkJoin, of, switchMap } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { AccountDigits, AccountTheme, Paper, PreferenceChoices } from '../../core/preferences/preferences.models';
import { PreferencesService } from '../../core/preferences/preferences.service';
import { Button } from '../../shared/ui/button/button';
import { Card } from '../../shared/ui/card/card';
import { Note } from '../../shared/ui/note/note';
import { Seg, SegOption } from '../../shared/ui/seg/seg';
import { Skeleton } from '../../shared/ui/skeleton/skeleton';
import { State } from '../../shared/ui/state/state';
import { Switch } from '../../shared/ui/switch/switch';
import { ToastService } from '../../shared/ui/toast/toast';
import { NotificationPreference, NotificationType } from './me.models';
import { MeService } from './me.service';

/** One notification the user can turn off. */
interface NotificationRow {
  readonly type: NotificationType;
  readonly label: string;
  readonly hint: string;
}

/**
 * The profile screen's «التفضيلات» tab (screen 7): language, theme, paper, digits and which
 * notifications to get. Theme and digits show at once; everything is kept on «احفظ التفضيلات», and
 * leaving without it puts the theme and digits back. A new language loads its own build (D48).
 */
@Component({
  selector: 'sr-profile-preferences',
  imports: [Button, Card, Note, Seg, Skeleton, State, Switch],
  templateUrl: './profile-preferences.html',
  styleUrl: './profile-preferences.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProfilePreferences {
  private readonly me = inject(MeService);
  private readonly preferences = inject(PreferencesService);
  private readonly toast = inject(ToastService);
  private readonly destroyed = inject(DestroyRef);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly loadError = signal<ApiError | null>(null);
  protected readonly saveError = signal<ApiError | null>(null);

  /** Picked here and not saved yet; the theme and digits picked show live, so they aren't kept here. */
  private readonly picked = signal<Partial<Pick<PreferenceChoices, 'language' | 'defaultPaper'>>>({});
  protected readonly choices = computed<PreferenceChoices>(() => ({ ...this.preferences.choices(), ...this.picked() }));

  /** The theme and digits before the first pick, to put back on leaving without saving. */
  private before: Pick<PreferenceChoices, 'theme' | 'digits'> | null = null;

  private readonly savedNotifications = signal<readonly NotificationPreference[]>([]);
  private readonly changedNotifications = signal<ReadonlyMap<NotificationType, boolean>>(new Map());

  protected readonly languages: readonly SegOption<PreferenceChoices['language']>[] = [
    { value: 'ar', label: 'العربية' },
    { value: 'en', label: 'English' },
  ];
  protected readonly themes: readonly SegOption<AccountTheme>[] = [
    { value: 'Dark', label: $localize`:@@login.themeDark:داكن` },
    { value: 'Light', label: $localize`:@@login.themeLight:فاتح` },
    { value: 'System', label: $localize`:@@preferences.themeSystem:حسب الجهاز` },
  ];
  protected readonly papers: readonly SegOption<Paper>[] = [
    { value: 'A4', label: 'A4' },
    { value: 'A5', label: 'A5' },
  ];
  protected readonly digitStyles: readonly SegOption<AccountDigits>[] = [
    { value: 'Arabic', label: '٠١٢٣' },
    { value: 'Latin', label: '0123' },
  ];

  protected readonly rows: readonly NotificationRow[] = [
    {
      type: NotificationType.stockLow,
      label: $localize`:@@preferences.stockLow:نقص المخزون`,
      hint: $localize`:@@preferences.stockLowHint:أي صنف ينزل تحت الحد الأدنى`,
    },
    {
      type: NotificationType.stockTransferReceived,
      label: $localize`:@@preferences.transfer:تحويل وصل مخزنك`,
      hint: $localize`:@@preferences.transferHint:بضاعة اتحوّلت لمخزن إنت أمينه`,
    },
    {
      type: NotificationType.purchaseReceived,
      label: $localize`:@@preferences.purchase:بضاعة مشتريات وصلت مخزنك`,
      hint: $localize`:@@preferences.purchaseHint:فاتورة شراء اتأكدت على مخزن إنت أمينه`,
    },
    {
      type: NotificationType.stockCountReady,
      label: $localize`:@@preferences.count:جرد مستني الاعتماد`,
      hint: $localize`:@@preferences.countHint:كل أصناف الجرد اتعدّت`,
    },
    {
      type: NotificationType.invoiceConfirmed,
      label: $localize`:@@preferences.invoice:فاتورة اتأكدت`,
      hint: $localize`:@@preferences.invoiceHint:كل فاتورة بيع أو شراء`,
    },
    {
      type: NotificationType.inspection,
      label: $localize`:@@preferences.inspection:المعاينات`,
      hint: $localize`:@@preferences.inspectionHint:معاينة اتقبلت أو اتغيّرت حالتها`,
    },
    {
      type: NotificationType.exportReady,
      label: $localize`:@@preferences.export:التصدير جاهز`,
      hint: $localize`:@@preferences.exportHint:لما ملف كبير يخلص في الخلفية`,
    },
    {
      type: NotificationType.message,
      label: $localize`:@@preferences.message:الرسايل الداخلية`,
      hint: $localize`:@@preferences.messageHint:رسالة جديدة من زميل`,
    },
    {
      type: NotificationType.offer,
      label: $localize`:@@preferences.offer:العروض`,
      hint: $localize`:@@preferences.offerHint:عروض جديدة من الإدارة`,
    },
  ];
  protected readonly approvalsLabel = $localize`:@@preferences.approvals:طلبات الموافقة`;
  protected readonly languageLabel = $localize`:@@preferences.language:لغة الواجهة`;
  protected readonly themeLabel = $localize`:@@preferences.theme:الثيم`;
  protected readonly paperLabel = $localize`:@@preferences.paper:ورق الطباعة الافتراضي`;
  protected readonly digitsLabel = $localize`:@@preferences.digits:الأرقام`;

  constructor() {
    this.load();
    this.destroyed.onDestroy(() => this.revert());
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    forkJoin([this.preferences.load(), this.me.notifications()])
      .pipe(
        takeUntilDestroyed(this.destroyed),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: ([, notifications]) => this.savedNotifications.set(notifications),
        error: (error: ApiError) => this.loadError.set(error),
      });
  }

  protected pickLanguage(language: PreferenceChoices['language'] | null): void {
    if (language) this.picked.update((picked) => ({ ...picked, language }));
  }

  protected pickPaper(defaultPaper: Paper | null): void {
    if (defaultPaper) this.picked.update((picked) => ({ ...picked, defaultPaper }));
  }

  protected pickTheme(theme: AccountTheme | null): void {
    if (theme) this.preview({ theme });
  }

  protected pickDigits(digits: AccountDigits | null): void {
    if (digits) this.preview({ digits });
  }

  protected isOn(type: NotificationType): boolean {
    return this.changedNotifications().get(type) ?? this.savedOn(type);
  }

  protected setOn(type: NotificationType, enabled: boolean): void {
    this.changedNotifications.update((changed) => {
      const next = new Map(changed);
      if (enabled === this.savedOn(type)) {
        next.delete(type);
      } else {
        next.set(type, enabled);
      }
      return next;
    });
  }

  /** Notifications first: saving the language reloads the page. */
  protected save(): void {
    this.saving.set(true);
    this.saveError.set(null);
    const { language, theme, digits, defaultPaper } = this.choices();
    this.saveNotifications()
      .pipe(
        switchMap((notifications) => {
          this.savedNotifications.set(notifications);
          this.changedNotifications.set(new Map());
          return this.preferences.save({ language, theme, digits, defaultPaper });
        }),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: () => {
          this.picked.set({});
          this.before = null;
          this.toast.success($localize`:@@preferences.saved:التفضيلات اتحفظت.`);
        },
        error: (error: ApiError) => this.saveError.set(error),
      });
  }

  private saveNotifications(): Observable<readonly NotificationPreference[]> {
    const changes = [...this.changedNotifications()].map(([type, enabled]) => ({ type, enabled }));
    return changes.length > 0 ? this.me.saveNotifications(changes) : of(this.savedNotifications());
  }

  private savedOn(type: NotificationType): boolean {
    return this.savedNotifications().find((row) => row.type === type)?.enabled ?? true;
  }

  private preview(change: Partial<Pick<PreferenceChoices, 'theme' | 'digits'>>): void {
    const { theme, digits } = this.choices();
    this.before ??= { theme, digits };
    this.preferences.preview({ theme, digits, ...change });
  }

  private revert(): void {
    if (this.before) {
      // The account's, if they were saved meanwhile from the Topbar.
      const account = this.preferences.current();
      this.preferences.preview(account?.isSaved ? account : this.before);
    }
  }
}

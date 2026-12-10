import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { ApiError } from '../../core/api/api.models';
import { UserType } from '../../core/auth/auth.models';
import { LanguageService } from '../../core/i18n/language.service';
import { formatDate } from '../../shared/pipes/format.pipes';
import { initials } from '../../shared/text/initials';
import { Card } from '../../shared/ui/card/card';
import { Chip } from '../../shared/ui/chip/chip';
import { Skeleton } from '../../shared/ui/skeleton/skeleton';
import { State } from '../../shared/ui/state/state';
import { TabItem, Tabs } from '../../shared/ui/tabs/tabs';
import { ToastService } from '../../shared/ui/toast/toast';
import { MyProfile } from './me.models';
import { MeService } from './me.service';
import { PasswordForm } from './password-form';
import { ProfileDetails } from './profile-details';
import { ProfilePreferences } from './profile-preferences';

type ProfileTab = 'details' | 'password' | 'preferences';

const userTypeLabels: Readonly<Record<UserType, string>> = {
  Employee: $localize`:@@userType.employee:موظف`,
  Representative: $localize`:@@userType.representative:مندوب`,
  Customer: $localize`:@@userType.customer:عميل`,
  Plumber: $localize`:@@userType.plumber:سبّاك`,
};

/**
 * Screen 7 — my profile and preferences (M1-S5): who I am, and three tabs: what I sign in with, my
 * password, and my settings. The tab lives in the URL (`?tab=password`), so a link can open it.
 */
@Component({
  selector: 'sr-profile-page',
  imports: [Card, Chip, PasswordForm, ProfileDetails, ProfilePreferences, Skeleton, State, Tabs],
  templateUrl: './profile-page.html',
  styleUrl: './profile-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProfilePage {
  private readonly me = inject(MeService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly language = inject(LanguageService);
  private readonly destroyed = inject(DestroyRef);

  /** The tab, from the URL's query. */
  readonly tab = input<string>();

  protected readonly tabs: readonly TabItem<ProfileTab>[] = [
    { id: 'details', label: $localize`:@@profile.tabDetails:البيانات` },
    { id: 'password', label: $localize`:@@profile.tabPassword:كلمة المرور` },
    { id: 'preferences', label: $localize`:@@profile.tabPreferences:التفضيلات` },
  ];
  protected readonly tabsLabel = $localize`:@@profile.tabs:ملفي`;
  protected readonly section = computed<ProfileTab>(() => this.tabs.find((tab) => tab.id === this.tab())?.id ?? 'details');

  protected readonly profile = signal<MyProfile | null>(null);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly initials = computed(() => initials(this.profile()?.fullName));

  /** The department, or what kind of user it is. */
  protected readonly place = computed(() => {
    const profile = this.profile();
    return profile ? profile.department || userTypeLabels[profile.userType] : '';
  });

  /** «آخر دخول النهارده ٨:٣١ ص», or with the date on another day. */
  protected readonly lastLogin = computed(() => {
    const at = this.profile()?.lastLoginAt;
    if (!at) {
      return '';
    }
    const locale = this.language.intlLocale();
    if (formatDate(locale, at) === formatDate(locale, new Date())) {
      return $localize`:@@profile.lastLoginToday:آخر دخول النهارده ${formatDate(locale, at, 'time')}:time:`;
    }
    return $localize`:@@profile.lastLogin:آخر دخول ${formatDate(locale, at, 'dateTime')}:date:`;
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.error.set(null);
    this.me
      .profile()
      .pipe(takeUntilDestroyed(this.destroyed))
      .subscribe({ next: (profile) => this.profile.set(profile), error: (error: ApiError) => this.error.set(error) });
  }

  protected open(tab: ProfileTab): void {
    void this.router.navigate([], { queryParams: { tab }, queryParamsHandling: 'merge', replaceUrl: true });
  }

  protected passwordChanged(): void {
    this.toast.success($localize`:@@password.changed:كلمة المرور اتغيرت.`);
  }
}

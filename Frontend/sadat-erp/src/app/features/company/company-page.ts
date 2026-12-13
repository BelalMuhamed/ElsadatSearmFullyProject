import { ChangeDetectionStrategy, Component, computed, effect, inject, linkedSignal, signal } from '@angular/core';
import { rxResource, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, TreeValidationResult, form, maxLength, pattern, readonly, required } from '@angular/forms/signals';
import { EMPTY, catchError, debounceTime, distinctUntilChanged, filter, firstValueFrom, forkJoin, map, switchMap } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { AdminPermissions } from '../../core/permissions/permission-codes';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { SrWhenPipe } from '../../shared/pipes/format.pipes';
import { Button, Card, ConfirmService, Crumb, Field, InputControl, Note, PageHeader, Skeleton, State, ToastService } from '../../shared/ui';
import { CompanyDetails, CompanyForm, CompanyLimits, CompanyProfile, conflictCode, toCompanyDetails, toCompanyForm, toVatRate } from './company.models';
import { CompanyService } from './company.service';

/** The pictures the server takes for a logo, and how big (same as attachments, F10). */
const logoTypes = ['image/png', 'image/jpeg', 'image/webp'];
const logoMaxBytes = 10 * 1024 * 1024;

/** How long after the last key the preview is drawn again (contract M2 §2.2). */
const previewDelay = 600;

const emptyForm: CompanyForm = toCompanyForm({
  nameAr: '',
  nameEn: '',
  commercialRegister: null,
  taxCard: null,
  address: null,
  phone: null,
  phone2: null,
  invoiceFooter: null,
});

const sameForm = (a: CompanyForm | null, b: CompanyForm | null) => JSON.stringify(a) === JSON.stringify(b);

/** Two previews of the same page. */
interface Previews {
  readonly a4: string;
  readonly a5: string;
}

/**
 * Screen 75 — the company's details for printing (M2-S3): what heads every invoice, receipt and
 * warranty. The two previews on the side are drawn by the server from what is typed, before saving.
 */
@Component({
  selector: 'sr-company-page',
  imports: [Button, Card, Field, FormField, FormRoot, InputControl, Note, PageHeader, Skeleton, SrWhenPipe, State],
  templateUrl: './company-page.html',
  styleUrl: './company-page.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CompanyPage implements HasUnsavedChanges {
  private readonly company = inject(CompanyService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  protected readonly title = $localize`:@@company.title:بيانات الشركة للطباعة`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.admin:الإدارة` }, { label: $localize`:@@nav.admin.company:بيانات الشركة` }];

  protected readonly canUpdate = computed(() => this.auth.can(AdminPermissions.companyProfileUpdate));

  // ---- What is on the server -----------------------------------------------------------------

  private readonly loaded = rxResource({ stream: () => this.company.get() });
  protected readonly loadError = computed(() => resourceError(this.loaded.error()));
  /** The saved details; a logo change only moves their version. */
  protected readonly profile = linkedSignal<CompanyProfile | null>(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  private readonly saved = computed(() => {
    const profile = this.profile();
    return profile ? toCompanyForm(profile) : null;
  }, { equal: sameForm });

  // ---- The form ------------------------------------------------------------------------------

  private readonly model = linkedSignal<CompanyForm>(() => this.saved() ?? emptyForm);
  protected readonly dirty = computed(() => this.saved() !== null && !sameForm(this.model(), this.saved()));
  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);

  protected readonly form = form(
    this.model,
    (path) => {
      const nameAr = { message: $localize`:@@company.nameArRequired:اكتب اسم الشركة بالعربي.` };
      required(path.nameAr, nameAr);
      pattern(path.nameAr, /\S/, nameAr);
      const nameEn = { message: $localize`:@@company.nameEnRequired:اكتب اسم الشركة بالإنجليزي.` };
      required(path.nameEn, nameEn);
      pattern(path.nameEn, /\S/, nameEn);
      const tooLong = (max: number) => ({ message: $localize`:@@company.tooLong:طويل أوي: ${max}:max: حرف بالكتير.` });
      maxLength(path.nameAr, CompanyLimits.name, tooLong(CompanyLimits.name));
      maxLength(path.nameEn, CompanyLimits.name, tooLong(CompanyLimits.name));
      maxLength(path.commercialRegister, CompanyLimits.register, tooLong(CompanyLimits.register));
      maxLength(path.taxCard, CompanyLimits.register, tooLong(CompanyLimits.register));
      maxLength(path.address, CompanyLimits.line, tooLong(CompanyLimits.line));
      maxLength(path.invoiceFooter, CompanyLimits.line, tooLong(CompanyLimits.line));
      const phone = { message: $localize`:@@company.phoneInvalid:أرقام ومسافات و + و - بس، من ٥ لـ ٢٠.` };
      pattern(path.phone, CompanyLimits.phone, phone);
      pattern(path.phone2, CompanyLimits.phone, phone);
      const vatRate = { message: $localize`:@@company.vatRateInvalid:رقم من ٠ لـ ١٠٠، ورقمين بعد العلامة بالكتير.` };
      required(path.vatRate, vatRate);
      pattern(path.vatRate, CompanyLimits.vatRate, vatRate);
      readonly(path, () => !this.canUpdate());
    },
    { submission: { action: () => this.save() } },
  );

  // ---- The logo ------------------------------------------------------------------------------

  /** Moves on every logo change, to read the picture and draw the previews again. */
  private readonly logoVersion = signal(0);
  private readonly logo = rxResource({ params: () => this.logoVersion(), stream: () => this.company.logo() });
  protected readonly logoUrl = computed(() => (this.logo.hasValue() ? URL.createObjectURL(this.logo.value()) : null));
  protected readonly logoBusy = signal(false);

  // ---- The previews --------------------------------------------------------------------------

  /** What to draw: the typed details once they are valid. */
  private readonly toPreview = computed(() => ({
    details: this.form().valid() ? toCompanyDetails(this.model()) : null,
    logo: this.logoVersion(),
  }));
  protected readonly previews = toSignal(
    toObservable(this.toPreview).pipe(
      filter((next): next is { details: CompanyDetails; logo: number } => next.details !== null),
      debounceTime(previewDelay),
      distinctUntilChanged((a, b) => a.logo === b.logo && JSON.stringify(a.details) === JSON.stringify(b.details)),
      switchMap(({ details }) =>
        forkJoin({ a4: this.company.preview(details, 'A4'), a5: this.company.preview(details, 'A5') }).pipe(
          map(({ a4, a5 }): Previews => ({ a4: URL.createObjectURL(a4), a5: URL.createObjectURL(a5) })),
          catchError(() => EMPTY), // the last good preview stays
        ),
      ),
    ),
    { initialValue: null },
  );

  constructor() {
    // A picture's address is freed once another replaces it.
    effect((onCleanup) => {
      const url = this.logoUrl();
      onCleanup(() => url && URL.revokeObjectURL(url));
    });
    effect((onCleanup) => {
      const previews = this.previews();
      onCleanup(() => previews && [previews.a4, previews.a5].forEach((url) => URL.revokeObjectURL(url)));
    });
  }

  hasUnsavedChanges(): boolean {
    return this.dirty();
  }

  /** The browser's own question before closing the tab. */
  protected warnOnClose(event: BeforeUnloadEvent): void {
    if (this.dirty() && this.auth.user()) {
      event.preventDefault();
    }
  }

  protected reload(): void {
    this.loaded.reload();
  }

  private async save(): Promise<TreeValidationResult> {
    const profile = this.profile();
    if (!profile) {
      return undefined;
    }
    this.error.set(null);
    try {
      this.profile.set(await firstValueFrom(this.company.update(toCompanyDetails(this.model()), toVatRate(this.model()), profile.rowVersion)));
      this.toast.success($localize`:@@company.saved:بيانات الشركة اتحفظت، وأول طباعة جاية هتطلع بيها.`);
      return undefined;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      if (error.code === conflictCode) {
        await this.conflict();
        return undefined;
      }
      const fieldErrors = serverErrors(this.form, error);
      if (fieldErrors.length === 0) {
        this.error.set(error);
      }
      return fieldErrors;
    }
  }

  protected async pickLogo(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = ''; // the same file can be picked again
    if (!file) {
      return;
    }
    if (!logoTypes.includes(file.type)) {
      this.toast.error($localize`:@@company.logoType:اللوجو لازم صورة PNG أو JPEG أو WEBP.`);
      return;
    }
    if (file.size > logoMaxBytes) {
      this.toast.error($localize`:@@company.logoSize:الصورة أكبر من ١٠ ميجا.`);
      return;
    }
    await this.changeLogo(this.company.setLogo(file), $localize`:@@company.logoSaved:اللوجو اتغيّر.`);
  }

  protected async removeLogo(): Promise<void> {
    await this.changeLogo(this.company.removeLogo(), $localize`:@@company.logoRemoved:اللوجو الأصلي رجع.`);
  }

  private async changeLogo(call: ReturnType<CompanyService['setLogo']>, done: string): Promise<void> {
    this.logoBusy.set(true);
    try {
      const fresh = await firstValueFrom(call);
      // Only the version moves: what is typed and not saved yet stays.
      this.profile.update((profile) => profile && { ...profile, hasCustomLogo: fresh.hasCustomLogo, rowVersion: fresh.rowVersion, updatedByName: fresh.updatedByName, updatedAt: fresh.updatedAt });
      this.logoVersion.update((version) => version + 1);
      this.toast.success(done);
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.toast.error(error.message);
    } finally {
      this.logoBusy.set(false);
    }
  }

  private async conflict(): Promise<void> {
    const sure = await this.confirm.ask({
      title: $localize`:@@company.conflictTitle:حد تاني عدّل بيانات الشركة`,
      message: $localize`:@@userPermissions.conflictText:اتعدّل بعد ما فتحت الصفحة. حمّل النسخة الجديدة وعدّل عليها؛ تعديلاتك اللي متحفظتش هتروح.`,
      confirmLabel: $localize`:@@userPermissions.conflictReload:حمّل النسخة الجديدة`,
    });
    if (sure) {
      this.loaded.reload();
    }
  }
}

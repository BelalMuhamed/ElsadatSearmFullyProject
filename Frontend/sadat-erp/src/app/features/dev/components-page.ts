import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { delay, of } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { LanguageService } from '../../core/i18n/language.service';
import { ThemePreference, ThemeService } from '../../core/theme/theme.service';
import {
  Button,
  Card,
  Chip,
  Combobox,
  ComboboxOption,
  ConfirmService,
  DateInput,
  DialogBody,
  DialogFooter,
  DialogHeader,
  DrawerService,
  Field,
  InputControl,
  Kpi,
  ModalService,
  Note,
  Seg,
  SegOption,
  Skeleton,
  State,
  Switch,
  TabItem,
  Tabs,
  ToastService,
  Toasts,
} from '../../shared/ui';

/** Sample drawer: the «منتج جديد» form of Products.dc.html, opened by DrawerService. */
const demoAccounts: readonly ComboboxOption[] = [
  { id: 7, code: '1.1.1.1', label: 'الخزنة الرئيسية' },
  { id: 8, code: '1.1.2.1', label: 'البنك الأهلي' },
  { id: 57, code: '5.4.2', label: 'مصروفات نقل وشحن' },
  { id: 58, code: '5.4.3', label: 'صيانة عربيات' },
];

@Component({
  selector: 'sr-demo-product-drawer',
  imports: [DialogHeader, DialogBody, DialogFooter, Field, InputControl, Button, Note],
  template: `
    <sr-dialog-header heading="منتج جديد" />
    <sr-dialog-body>
      <sr-field label="الاسم بالعربي" required>
        <input srInput cdkFocusInitial [value]="data.name" />
      </sr-field>
      <sr-field label="الاسم بالإنجليزي" hint="لو فاضي، الواجهة الإنجليزي هتعرض الاسم العربي">
        <input srInput ltr value="Noor Floor Drain 10×10" />
      </sr-field>
      <sr-field label="الكود" required>
        <input srInput ltr value="NR-010" />
      </sr-field>
      <sr-field label="سعر البيع" required [error]="price() <= 0 ? 'السعر لازم يبقى أكبر من صفر' : ''">
        <input srInput inputmode="decimal" [value]="price()" (input)="price.set(+$any($event.target).value)" />
      </sr-field>
      <sr-note tone="info">هيظهر كده في الفاتورة والمعاينة والموبايل.</sr-note>
    </sr-dialog-body>
    <sr-dialog-footer>
      <button srButton variant="primary" type="button" [disabledReason]="price() <= 0 ? 'صلّح السعر الأول' : ''" (click)="ref.close('saved')">احفظ المنتج</button>
      <button srButton type="button" (click)="ref.close()">إلغاء</button>
    </sr-dialog-footer>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class DemoProductDrawer {
  protected readonly ref = inject<DialogRef<string>>(DialogRef);
  protected readonly data = inject<{ name: string }>(DIALOG_DATA);
  protected readonly price = signal(180);
}

/** Sample modal: a short form opened by ModalService. */
@Component({
  selector: 'sr-demo-warehouse-modal',
  imports: [DialogHeader, DialogBody, DialogFooter, Field, InputControl, Button, Switch],
  template: `
    <sr-dialog-header heading="مخزن جديد"><span>هيظهر في التحويلات والجرد</span></sr-dialog-header>
    <sr-dialog-body>
      <sr-field label="اسم المخزن" required><input srInput cdkFocusInitial value="مخزن طنطا" /></sr-field>
      <sr-switch [(checked)]="isDefault">المخزن الافتراضي للفواتير</sr-switch>
    </sr-dialog-body>
    <sr-dialog-footer>
      <button srButton type="button" (click)="ref.close()">رجوع</button>
      <button srButton variant="primary" type="button" (click)="ref.close('saved')">احفظ المخزن</button>
    </sr-dialog-footer>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class DemoWarehouseModal {
  protected readonly ref = inject<DialogRef<string>>(DialogRef);
  protected readonly isDefault = signal(false);
}

/**
 * Development-only gallery (FE-S3) of every shared component in every variant, to compare with
 * `Docs/design/screenshots/DesignSystem.png`, `States.png`, `Products.png` and `Users.png` in both
 * themes and languages. The samples are data, so they are not translated.
 */
@Component({
  selector: 'sr-components-page',
  imports: [Button, Card, Chip, Combobox, DateInput, Kpi, Note, Field, InputControl, Seg, Tabs, Switch, Skeleton, State, Toasts],
  templateUrl: './components-page.html',
  styleUrl: './components-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ComponentsPage {
  protected readonly theme = inject(ThemeService);
  protected readonly language = inject(LanguageService);
  private readonly drawer = inject(DrawerService);
  private readonly modal = inject(ModalService);
  private readonly confirm = inject(ConfirmService);
  private readonly toasts = inject(ToastService);

  protected readonly themes: readonly SegOption<ThemePreference>[] = [
    { value: 'dark', label: 'داكن' },
    { value: 'light', label: 'فاتح' },
    { value: 'system', label: 'حسب الجهاز' },
  ];

  protected readonly loading = signal(false);
  protected readonly printSize = signal<'a4' | 'a5' | 'none' | null>('a4');
  protected readonly printSizes: readonly SegOption<'a4' | 'a5' | 'none'>[] = [
    { value: 'a4', label: 'A4' },
    { value: 'a5', label: 'A5' },
    { value: 'none', label: 'من غير طباعة' },
  ];
  protected readonly section = signal<'data' | 'invoices' | 'statement'>('data');
  protected readonly sections: readonly TabItem<'data' | 'invoices' | 'statement'>[] = [
    { id: 'data', label: 'البيانات' },
    { id: 'invoices', label: 'الفواتير', count: '٤' },
    { id: 'statement', label: 'كشف الحساب' },
  ];
  protected readonly invoiceAlerts = signal(true);
  protected readonly quantity = signal('٠');
  /** `sr-date` (D104): a required day, and an optional one limited to this year. */
  protected readonly invoiceDay = signal<string | null>('2026-03-20');
  protected readonly dueDay = signal<string | null>(null);
  /** `sr-combobox` (D118): a server search, faked here with a short wait. */
  protected readonly account = signal<ComboboxOption | null>(null);
  protected readonly searchAccounts = (term: string) =>
    of(demoAccounts.filter((option) => `${option.code} ${option.label}`.includes(term))).pipe(delay(300));

  protected readonly offline = new ApiError(0, 'Client.Offline', '');
  protected readonly serverDown = new ApiError(503, 'Common.ServiceUnavailable', 'الخدمة مش متاحة دلوقتي، جرّب كمان شوية.', '00-4bf92f3577b34da6a3ce929d0e0e4736-00');

  protected readonly lastResult = signal('');

  protected save(): void {
    this.loading.set(true);
    setTimeout(() => {
      this.loading.set(false);
      this.toasts.success('اتحفظت المسودة INV-1043');
    }, 1200);
  }

  protected openDrawer(): void {
    this.drawer
      .open<string, { name: string }>(DemoProductDrawer, { data: { name: 'صفاية أرضية «نور» ١٠×١٠' } })
      .closed.subscribe((result) => this.lastResult.set(`drawer: ${result ?? 'closed'}`));
  }

  protected openModal(): void {
    this.modal.open<string>(DemoWarehouseModal).closed.subscribe((result) => this.lastResult.set(`modal: ${result ?? 'closed'}`));
  }

  protected async askCancel(): Promise<void> {
    const yes = await this.confirm.ask({
      title: 'تطلب إلغاء الفاتورة INV-1040؟',
      message: 'الطلب هيروح لمركز الموافقات، ولما يتوافق عليه:',
      consequences: ['قيد عكسي بـ ١٢١٬٨٥٩ ج.م', 'البضاعة ترجع مخزن القاهرة', '١٬١٦٤ نقطة تتخصم من رصيد العميل'],
      confirmLabel: 'اطلب إلغاء',
      danger: true,
    });
    this.lastResult.set(`confirm: ${yes}`);
  }

  protected async askSuspend(): Promise<void> {
    const reason = await this.confirm.askReason({
      title: 'توقف حساب يوسف هاني؟',
      message: 'هيطلع من كل الأجهزة فورًا ومش هيقدر يدخل لحد ما ترجّع الحساب. البيانات اللي عملها هتفضل زي ما هي.',
      confirmLabel: 'أوقف الحساب',
      reasonHint: 'بيتسجل في سجل التغييرات',
      danger: true,
    });
    this.lastResult.set(`reason: ${reason ?? 'none'}`);
  }

  protected toastError(): void {
    this.toasts.error('مقدرناش نحفظ، جرّب تاني');
  }

  protected switchLanguage(): void {
    this.language.switchTo(this.language.language === 'ar' ? 'en' : 'ar');
  }
}

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ImportFlow } from '../../shared/import';
import { countCustomers } from '../../shared/text/counts';
import { Crumb, Note, PageHeader } from '../../shared/ui';
import { CustomersService } from './customers.service';

/** «استيراد ▾ ← ارفع ملف عملاء» on screen 26: adds customers from Excel, each with their login and account. */
@Component({
  selector: 'sr-customers-import-page',
  imports: [ImportFlow, Note, PageHeader],
  template: `
    <sr-page-header
      [crumbs]="crumbs"
      [heading]="title"
      i18n-sub="@@customersImport.sub"
      sub="كل عميل بيتضاف بحسابه في الشجرة ودخوله على التطبيق: الموبايل، وكلمة المرور الأولى الموبايل وبعده أول حرف من اسمه."
    />
    <sr-note i18n="@@customersImport.note">المدينة لازم تكون موجودة في شاشة المناطق، والموبايل المتسجل قبل كده صفه بيبقى غلط. الملف الكبير ممكن ياخد كام دقيقة، فسيب الصفحة مفتوحة.</sr-note>
    <sr-import-flow [source]="customers.import" [count]="count" (finished)="back()" />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 16px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomersImportPage {
  protected readonly customers = inject(CustomersService);
  private readonly router = inject(Router);

  protected readonly title = $localize`:@@customersImport.title:استيراد عملاء من Excel`;
  protected readonly crumbs: readonly Crumb[] = [
    { label: $localize`:@@nav.sales:المبيعات` },
    { label: $localize`:@@nav.sales.customers:العملاء`, link: '/sales/customers' },
    { label: $localize`:@@regionsImport.crumb:استيراد` },
  ];
  protected readonly count = countCustomers;

  protected back(): void {
    void this.router.navigate(['/sales/customers']);
  }
}

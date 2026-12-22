import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ImportFlow } from '../../shared/import';
import { countSuppliers } from '../../shared/text/counts';
import { Crumb, Note, PageHeader } from '../../shared/ui';
import { SuppliersService } from './suppliers.service';

/** «استيراد ▾ ← ارفع ملف موردين» on screen 28: adds suppliers from Excel, each with their account. */
@Component({
  selector: 'sr-suppliers-import-page',
  imports: [ImportFlow, Note, PageHeader],
  template: `
    <sr-page-header
      [crumbs]="crumbs"
      [heading]="title"
      i18n-sub="@@suppliersImport.sub"
      sub="كل مورد بيتضاف بحسابه في الشجرة. الأرصدة بتترفع بعدها من ملف تاني."
    />
    <sr-note i18n="@@suppliersImport.note">المدينة لازم تكون موجودة في شاشة المناطق، والرقم المتسجل لمورد قبل كده صفه بيبقى غلط. الموبايل أو الأرضي بكود المحافظة الاتنين ينفعوا.</sr-note>
    <sr-import-flow [source]="suppliers.import" [count]="count" (finished)="back()" />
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
export class SuppliersImportPage {
  protected readonly suppliers = inject(SuppliersService);
  private readonly router = inject(Router);

  protected readonly title = $localize`:@@suppliersImport.title:استيراد موردين من Excel`;
  protected readonly crumbs: readonly Crumb[] = [
    { label: $localize`:@@nav.purchases:المشتريات` },
    { label: $localize`:@@nav.purchases.suppliers:الموردين`, link: '/purchases/suppliers' },
    { label: $localize`:@@regionsImport.crumb:استيراد` },
  ];
  protected readonly count = countSuppliers;

  protected back(): void {
    void this.router.navigate(['/purchases/suppliers']);
  }
}

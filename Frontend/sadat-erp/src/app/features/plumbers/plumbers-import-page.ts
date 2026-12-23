import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ImportFlow } from '../../shared/import';
import { countPlumbers } from '../../shared/text/counts';
import { Crumb, Note, PageHeader } from '../../shared/ui';
import { PlumbersService } from './plumbers.service';

/** «استيراد» on the plumbers list: adds plumbers from Excel, without logins. */
@Component({
  selector: 'sr-plumbers-import-page',
  imports: [ImportFlow, Note, PageHeader],
  template: `
    <sr-page-header
      [crumbs]="crumbs"
      [heading]="title"
      i18n-sub="@@plumbersImport.sub"
      sub="السبّاكين بيتضافوا من غير حسابات. بعدها حددهم من القايمة ودوس «اعملهم حسابات»."
    />
    <sr-note i18n="@@plumbersImport.note">المدينة لازم تكون موجودة في شاشة المناطق، والموبايل أو رقم الرخصة المتسجل لسبّاك قبل كده صفه بيبقى غلط.</sr-note>
    <sr-import-flow [source]="plumbers.import" [count]="count" (finished)="back()" />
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
export class PlumbersImportPage {
  protected readonly plumbers = inject(PlumbersService);
  private readonly router = inject(Router);

  protected readonly title = $localize`:@@plumbersImport.title:استيراد سبّاكين من Excel`;
  protected readonly crumbs: readonly Crumb[] = [
    { label: $localize`:@@nav.loyalty:المعاينات والولاء` },
    { label: $localize`:@@nav.loyalty.plumbers:السبّاكين`, link: '/loyalty/plumbers' },
    { label: $localize`:@@regionsImport.crumb:استيراد` },
  ];
  protected readonly count = countPlumbers;

  protected back(): void {
    void this.router.navigate(['/loyalty/plumbers']);
  }
}

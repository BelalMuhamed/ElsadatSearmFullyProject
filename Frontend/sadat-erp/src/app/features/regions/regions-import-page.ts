import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ImportFlow, ImportSource } from '../../shared/import';
import { countCities } from '../../shared/text/counts';
import { Crumb, Note, PageHeader } from '../../shared/ui';
import { RegionsService } from './regions.service';

/**
 * «استيراد ▾ ← ارفع ملف مدن» on screen 76 (D103): cities from Excel, under governorates that
 * already exist (an unknown governorate is a row error, D102).
 */
@Component({
  selector: 'sr-regions-import-page',
  imports: [ImportFlow, Note, PageHeader],
  template: `
    <sr-page-header [crumbs]="crumbs" [heading]="title" i18n-sub="@@regionsImport.sub" sub="المدن بتتضاف تحت محافظات موجودة. اكتب المحافظة بالعربي أو بالإنجليزي." />
    <sr-note i18n="@@regionsImport.note">محافظة مش موجودة يبقى الصف غلط: ضيفها من شاشة المناطق الأول. ومدينة موجودة قبل كده متتضافش تاني.</sr-note>
    <sr-import-flow [source]="source" [count]="countCities" (finished)="back()" />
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
export class RegionsImportPage {
  private readonly regions = inject(RegionsService);
  private readonly router = inject(Router);

  protected readonly title = $localize`:@@regionsImport.title:استيراد مدن من Excel`;
  protected readonly crumbs: readonly Crumb[] = [
    { label: $localize`:@@nav.admin:الإدارة` },
    { label: $localize`:@@nav.admin.regions:المناطق`, link: '/admin/regions' },
    { label: $localize`:@@regionsImport.crumb:استيراد` },
  ];
  protected readonly countCities = countCities;
  protected readonly source: ImportSource = {
    template: () => this.regions.importTemplate(),
    preview: (file) => this.regions.importPreview(file),
    import: (file) => this.regions.importFile(file),
    errors: (file) => this.regions.importErrors(file),
  };

  protected back(): void {
    void this.router.navigate(['/admin/regions']);
  }
}

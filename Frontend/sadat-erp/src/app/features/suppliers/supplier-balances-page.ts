import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { PurchasesPermissions } from '../../core/permissions/permission-codes';
import { ImportFlow, ImportSource } from '../../shared/import';
import { SrMoneyPipe } from '../../shared/pipes/format.pipes';
import { countSuppliers } from '../../shared/text/counts';
import { Crumb, Kpi, Note, PageHeader, State } from '../../shared/ui';
import { SupplierBalancePreview, SuppliersService } from './suppliers.service';

/**
 * «استيراد ▾ ← أرصدة أول التشغيل» on screen 28 (D154): what we owe each supplier, or they owe us,
 * posted in one journal entry. A wrong file is hard to undo, so the review shows what the valid rows
 * add up to before confirming (contract M5 §1.8).
 */
@Component({
  selector: 'sr-supplier-balances-page',
  imports: [ImportFlow, Kpi, Note, PageHeader, SrMoneyPipe, State],
  template: `
    <sr-page-header
      [crumbs]="crumbs"
      [heading]="title"
      i18n-sub="@@supplierBalances.sub"
      sub="الملف فيه موبايل المورد، والمبلغ، وعلينا ولا لينا."
    />
    @if (allowed()) {
      <sr-note tone="warn" i18n="@@supplierBalances.note">المورد لازم يكون متضاف، ومعليهوش قيود قبل كده. الأرصدة بتتسجل بتاريخ النهارده في قيد واحد، فراجع الإجمالي كويس قبل ما تأكد.</sr-note>
      <sr-import-flow [source]="source" [count]="count" [doneNote]="doneNote()" (finished)="back()">
        @if (totals(); as sums) {
          <div srImportReview class="sr-kpis">
            <sr-kpi i18n-label="@@supplierBalances.payable" label="إجمالي علينا ليهم (ج.م)">{{ sums.totalCredit | srMoney }}</sr-kpi>
            <sr-kpi i18n-label="@@supplierBalances.receivable" label="إجمالي لينا عندهم (ج.م)">{{ sums.totalOwes | srMoney }}</sr-kpi>
          </div>
        }
      </sr-import-flow>
    } @else {
      <sr-state kind="forbidden" />
    }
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
export class SupplierBalancesPage {
  private readonly suppliers = inject(SuppliersService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** The route asks for the import permission; the money needs the balance one too. */
  protected readonly allowed = computed(() => this.auth.can(PurchasesPermissions.suppliersViewBalance));

  protected readonly title = $localize`:@@supplierBalances.title:أرصدة الموردين أول التشغيل`;
  protected readonly crumbs: readonly Crumb[] = [
    { label: $localize`:@@nav.purchases:المشتريات` },
    { label: $localize`:@@nav.purchases.suppliers:الموردين`, link: '/purchases/suppliers' },
    { label: this.title },
  ];
  protected readonly count = countSuppliers;
  protected readonly totals = signal<SupplierBalancePreview | null>(null);
  protected readonly doneNote = signal('');
  protected readonly source: ImportSource = {
    ...this.suppliers.openingBalances,
    preview: (file) => this.suppliers.openingBalances.preview(file).pipe(tap((preview) => this.totals.set(preview))),
    import: (file) =>
      this.suppliers.openingBalances.import(file).pipe(
        tap(({ journalEntryNumber }) =>
          this.doneNote.set(journalEntryNumber ? $localize`:@@openingBalances.entry:اتسجلت الأرصدة بالقيد ${journalEntryNumber}:number:.` : ''),
        ),
      ),
  };

  protected back(): void {
    void this.router.navigate(['/purchases/suppliers']);
  }
}

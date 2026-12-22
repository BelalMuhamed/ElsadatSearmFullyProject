import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { SalesPermissions } from '../../core/permissions/permission-codes';
import { ImportFlow, ImportSource } from '../../shared/import';
import { SrMoneyPipe, SrNumberPipe } from '../../shared/pipes/format.pipes';
import { countCustomers } from '../../shared/text/counts';
import { Crumb, Kpi, Note, PageHeader, State } from '../../shared/ui';
import { CustomersService, OpeningBalancePreview } from './customers.service';

/**
 * «استيراد ▾ ← أرصدة ونقاط أول التشغيل» on screen 26 (D154): what each customer owes or is owed, and
 * their points, posted in one journal entry. A wrong file is hard to undo, so the review shows what
 * the valid rows add up to before confirming (contract M5 §1.8).
 */
@Component({
  selector: 'sr-opening-balances-page',
  imports: [ImportFlow, Kpi, Note, PageHeader, SrMoneyPipe, SrNumberPipe, State],
  template: `
    <sr-page-header
      [crumbs]="crumbs"
      [heading]="title"
      i18n-sub="@@openingBalances.sub"
      sub="الملف فيه موبايل العميل، والمبلغ وعليه ولا ليه، ونقاطه."
    />
    @if (allowed()) {
      <sr-note tone="warn" i18n="@@openingBalances.note">العميل لازم يكون متضاف، ومعليهوش قيود ولا حركة نقاط قبل كده. الأرصدة بتتسجل بتاريخ النهارده. راجع الإجمالي كويس: عكس القيد بيرجّع الفلوس بس، والنقاط بتفضل.</sr-note>
      <sr-import-flow [source]="source" [count]="count" [doneNote]="doneNote()" (finished)="back()">
        @if (totals(); as sums) {
          <div srImportReview class="sr-kpis">
            <sr-kpi i18n-label="@@openingBalances.owes" label="إجمالي عليهم (ج.م)">{{ sums.totalOwes | srMoney }}</sr-kpi>
            <sr-kpi i18n-label="@@openingBalances.credit" label="إجمالي ليهم (ج.م)">{{ sums.totalCredit | srMoney }}</sr-kpi>
            <sr-kpi i18n-label="@@openingBalances.points" label="إجمالي النقاط">{{ sums.totalPoints | srNumber }}</sr-kpi>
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
export class OpeningBalancesPage {
  private readonly customers = inject(CustomersService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** The route asks for the import permission; the money needs the balance one too. */
  protected readonly allowed = computed(() => this.auth.can(SalesPermissions.customersViewBalance));

  protected readonly title = $localize`:@@openingBalances.title:أرصدة ونقاط أول التشغيل`;
  protected readonly crumbs: readonly Crumb[] = [
    { label: $localize`:@@nav.sales:المبيعات` },
    { label: $localize`:@@nav.sales.customers:العملاء`, link: '/sales/customers' },
    { label: this.title },
  ];
  protected readonly count = countCustomers;
  protected readonly totals = signal<OpeningBalancePreview | null>(null);
  protected readonly doneNote = signal('');
  protected readonly source: ImportSource = {
    ...this.customers.openingBalances,
    preview: (file) => this.customers.openingBalances.preview(file).pipe(tap((preview) => this.totals.set(preview))),
    import: (file) =>
      this.customers.openingBalances.import(file).pipe(
        tap(({ journalEntryNumber }) =>
          this.doneNote.set(
            journalEntryNumber
              ? $localize`:@@openingBalances.entry:اتسجلت الأرصدة بالقيد ${journalEntryNumber}:number:.`
              : $localize`:@@openingBalances.pointsOnly:اتسجلت النقاط. الملف مفيهوش مبالغ، فمفيش قيد.`,
          ),
        ),
      ),
  };

  protected back(): void {
    void this.router.navigate(['/sales/customers']);
  }
}

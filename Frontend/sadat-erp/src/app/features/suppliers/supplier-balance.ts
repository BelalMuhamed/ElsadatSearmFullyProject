import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';
import { formatMoney } from '../../shared/pipes/format.pipes';

/** A supplier's balance in words: «علينا ٢١٤٬٨٠٠» (we owe them), «لينا ٣٬٤٠٠» (they owe us, green), «صفر». */
@Component({
  selector: 'sr-supplier-balance',
  template: `{{ text() }}`,
  host: { '[class.ok]': 'value() < 0', '[class.faint]': 'value() === 0' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SupplierBalance {
  private readonly language = inject(LanguageService);

  /** Credit less debit. */
  readonly value = input.required<number>();

  protected readonly text = computed(() => {
    const value = this.value();
    if (value === 0) {
      return $localize`:@@customers.zero:صفر`;
    }
    const amount = formatMoney(this.language.intlLocale(), Math.abs(value));
    return value > 0 ? $localize`:@@suppliers.payable:علينا ${amount}:amount:` : $localize`:@@suppliers.receivable:لينا ${amount}:amount:`;
  });
}

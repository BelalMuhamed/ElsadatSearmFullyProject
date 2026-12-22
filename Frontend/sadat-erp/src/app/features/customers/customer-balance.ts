import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';
import { formatMoney } from '../../shared/pipes/format.pipes';

/** A customer's balance in words: «عليه ٦٤٬٢٠٠» (they owe us), «ليه ٣٬٤٠٠» (we owe them, green), «صفر». */
@Component({
  selector: 'sr-customer-balance',
  template: `{{ text() }}`,
  host: { '[class.ok]': 'value() < 0', '[class.faint]': 'value() === 0' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomerBalance {
  private readonly language = inject(LanguageService);

  /** Debit less credit. */
  readonly value = input.required<number>();

  protected readonly text = computed(() => {
    const value = this.value();
    if (value === 0) {
      return $localize`:@@customers.zero:صفر`;
    }
    const amount = formatMoney(this.language.intlLocale(), Math.abs(value));
    return value > 0 ? $localize`:@@customers.owes:عليه ${amount}:amount:` : $localize`:@@customers.credit:ليه ${amount}:amount:`;
  });
}

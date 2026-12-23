import { ChangeDetectionStrategy, Component, booleanAttribute, computed, inject, input, numberAttribute, output, signal } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';
import { formatNumber } from '../pipes/format.pipes';
import { Button } from '../ui';
import { IMPORT_MAX_BYTES, IMPORT_MAX_ROWS } from './import.models';

const XLSX_TYPE = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';

/**
 * Step 1 of an import (screen 74 «رفع»): drop an Excel file or pick one, and get the empty template
 * with the right columns. Only `.xlsx` up to 10 MB passes; anything else is refused here, in words,
 * before it reaches the server. Also used for «ارفع ملف متصلّح» (`compact`: the button only).
 *
 * ```html
 * <sr-import-upload [busy]="reading()" (picked)="read($event)" (template)="downloadTemplate()" />
 * ```
 */
@Component({
  selector: 'sr-import-upload',
  imports: [Button],
  template: `
    @if (compact()) {
      <button srButton type="button" [loading]="busy()" (click)="input.click()">{{ label() || defaultFixedLabel }}</button>
    } @else {
      <div class="zone" [class.over]="over()" (dragover)="dragOver($event)" (dragleave)="over.set(false)" (drop)="dropped($event)">
        <svg width="28" height="28" viewBox="0 0 24 24" aria-hidden="true"><path d="M12 16V4m0 0-4 4m4-4 4 4M5 20h14" /></svg>
        <p class="title" i18n="@@import.dropTitle">اسحب ملف Excel هنا</p>
        <p class="rules" i18n="@@import.rules">ملف .xlsx بس · {{ maxMb() }} ميجا بالكتير · {{ maxRowsText() }} صف بالكتير</p>
        <div class="actions">
          <button srButton variant="primary" type="button" [loading]="busy()" (click)="input.click()" i18n="@@import.pick">
            اختار ملف
          </button>
          <button srButton variant="ghost" type="button" (click)="template.emit()" i18n="@@import.template">حمّل نموذج الملف</button>
        </div>
      </div>
    }
    <input #input class="sr-only" type="file" accept=".xlsx,{{ xlsxType }}" tabindex="-1" aria-hidden="true" (change)="chosen($event)" />
    @if (error()) {
      <p class="error" role="alert">{{ error() }}</p>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 8px;
    }
    .zone {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 6px;
      padding: 32px 20px;
      border-radius: var(--sr-radius-card);
      border: 1.5px dashed var(--sr-line-strong);
      background: var(--sr-control-bg);
      color: var(--sr-text-dim);
      text-align: center;
    }
    .zone.over {
      border-color: var(--sr-gold-border);
      background: var(--sr-gold-bg);
    }
    .title {
      margin: 4px 0 0;
      color: var(--sr-text);
      font-weight: 700;
    }
    .rules {
      margin: 0 0 8px;
      font-size: var(--sr-fs-sm);
      color: var(--sr-text-muted);
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      justify-content: center;
      gap: 8px;
    }
    .error {
      margin: 0;
      color: var(--sr-bad);
      font-size: var(--sr-fs-sm);
    }
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 1.8;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportUpload {
  /** The button only («ارفع ملف متصلّح»). */
  readonly compact = input(false, { transform: booleanAttribute });
  /** The compact button's text. */
  readonly label = input('');
  /** The most rows the module takes from one file (an invoice's lines: 500). */
  readonly maxRows = input(IMPORT_MAX_ROWS, { transform: numberAttribute });
  /** The file is being read on the server. */
  readonly busy = input(false, { transform: booleanAttribute });

  /** An `.xlsx` within the size limit. */
  readonly picked = output<File>();
  /** «حمّل نموذج الملف». */
  readonly template = output<void>();

  private readonly language = inject(LanguageService);
  protected readonly xlsxType = XLSX_TYPE;
  protected readonly maxMb = computed(() => formatNumber(this.language.intlLocale(), IMPORT_MAX_BYTES / 1024 / 1024, 0));
  protected readonly maxRowsText = computed(() => formatNumber(this.language.intlLocale(), this.maxRows(), 0));
  protected readonly defaultFixedLabel = $localize`:@@import.uploadFixed:ارفع ملف متصلّح`;
  protected readonly over = signal(false);
  protected readonly error = signal('');

  protected dragOver(event: DragEvent): void {
    event.preventDefault();
    this.over.set(true);
  }

  protected dropped(event: DragEvent): void {
    event.preventDefault();
    this.over.set(false);
    const file = event.dataTransfer?.files[0];
    if (file) {
      this.take(file);
    }
  }

  protected chosen(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    // Picking the same file again (after fixing it) must fire `change` again.
    input.value = '';
    if (file) {
      this.take(file);
    }
  }

  private take(file: File): void {
    if (!file.name.toLowerCase().endsWith('.xlsx')) {
      this.error.set($localize`:@@import.notXlsx:الملف لازم يكون Excel بامتداد .xlsx.`);
      return;
    }
    if (file.size > IMPORT_MAX_BYTES) {
      const max = this.maxMb();
      this.error.set($localize`:@@import.tooBig:الملف أكبر من ${max}:max: ميجا. قسّمه على أكتر من ملف.`);
      return;
    }
    this.error.set('');
    this.picked.emit(file);
  }
}

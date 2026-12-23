import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DOCUMENT, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { saveFile } from '../../core/api/api-client';
import { ImportReview, ImportUpload } from '../../shared/import';
import { DialogBody, DialogHeader, ToastService } from '../../shared/ui';
import { ImportedPurchaseLine, MAX_PURCHASE_LINES, PurchaseLinesPreview } from './purchase-invoices.models';
import { PurchaseInvoicesService } from './purchase-invoices.service';

export interface LinesImportData {
  /** How many more lines the invoice takes. */
  readonly room: number;
}

/**
 * «استيراد سطور من Excel» on screen 23 (contract M6 §2.6): upload, then the usual review. The server
 * only reads the file; «ضيف السليمين» closes with the valid rows and the form adds them to its lines.
 */
@Component({
  selector: 'sr-purchase-lines-import',
  imports: [DialogBody, DialogHeader, ImportReview, ImportUpload],
  template: `
    <sr-dialog-header i18n-heading="@@purchase.importTitle" heading="استيراد سطور من Excel">
      <span i18n="@@purchase.importSub">السطور بتتضاف على الفاتورة اللي قدامك، ومفيش حاجة بتتحفظ غير لما تحفظ المسودة.</span>
    </sr-dialog-header>
    <sr-dialog-body>
      @if (preview(); as read) {
        <sr-import-review [preview]="read" [errorsFile]="false" [reading]="reading()" (add)="add(read)" (uploadFixed)="readFile($event)" />
      } @else {
        <sr-import-upload [maxRows]="maxRows" [busy]="reading()" (picked)="readFile($event)" (template)="downloadTemplate()" />
      }
    </sr-dialog-body>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LinesImportDialog {
  private readonly invoices = inject(PurchaseInvoicesService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  private readonly ref = inject<DialogRef<readonly ImportedPurchaseLine[]>>(DialogRef);
  private readonly data = inject<LinesImportData>(DIALOG_DATA);

  protected readonly maxRows = MAX_PURCHASE_LINES;
  protected readonly reading = signal(false);
  protected readonly preview = signal<PurchaseLinesPreview | null>(null);

  protected async readFile(file: File): Promise<void> {
    this.reading.set(true);
    try {
      this.preview.set(await firstValueFrom(this.invoices.readLines(file)));
    } catch (error: unknown) {
      this.failed(error);
    } finally {
      this.reading.set(false);
    }
  }

  protected add(read: PurchaseLinesPreview): void {
    if (read.lines.length > this.data.room) {
      this.toast.error($localize`:@@purchase.maxLines:الفاتورة بتاخد ${MAX_PURCHASE_LINES}:max: سطر بالكتير.`);
      return;
    }
    this.ref.close(read.lines);
  }

  protected downloadTemplate(): void {
    this.invoices.linesTemplate().subscribe({
      next: (file) => saveFile(file, this.document),
      error: (error: unknown) => this.failed(error),
    });
  }

  private failed(error: unknown): void {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.toast.error(error.message);
  }
}

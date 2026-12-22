import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { DownloadedFile, saveFile } from '../../core/api/api-client';
import { ApiError } from '../../core/api/api.models';
import { LanguageService } from '../../core/i18n/language.service';
import { counted } from '../text/counts';
import { Button, Note, Stepper, ToastService } from '../ui';
import { ImportPreview, ImportResult } from './import.models';
import { ImportReview } from './import-review';
import { ImportUpload } from './import-upload';

/** A module's import endpoints (D60–D62): `{path}/import/template`, `/preview`, `/import`, `/errors`. */
export interface ImportSource {
  template(): Observable<DownloadedFile>;
  /** Reads the file; nothing is saved. */
  preview(file: File): Observable<ImportPreview>;
  /** Adds the valid rows of the same file, sent again (D61). */
  import(file: File): Observable<ImportResult>;
  /** The file's rows with errors. */
  errors(file: File): Observable<DownloadedFile>;
}

/**
 * The three steps of an import (screen 74): upload, review, done. The screen gives its endpoints
 * (`source`) and how its rows are counted («١٢ مدينة»); this keeps the file between the steps and
 * sends it again for each call, since the server keeps nothing (D61). What is marked
 * `srImportReview` shows above the review (an opening-balances file's totals).
 *
 * ```html
 * <sr-import-flow [source]="source" [count]="countCities" (finished)="back()" />
 * ```
 */
@Component({
  selector: 'sr-import-flow',
  imports: [Button, ImportReview, ImportUpload, Note, Stepper],
  template: `
    <div class="head">
      @if (preview(); as file) {
        <p class="sub"><bdi>{{ file.fileName }}</bdi></p>
      }
      <sr-stepper [steps]="steps" [current]="step()" />
    </div>

    @switch (step()) {
      @case (1) {
        <sr-import-upload [busy]="reading()" (picked)="read($event)" (template)="downloadTemplate()" />
      }
      @case (2) {
        @if (preview(); as file) {
          <ng-content select="[srImportReview]" />
          <sr-import-review
            [preview]="file"
            [adding]="adding()"
            [reading]="reading()"
            (add)="add()"
            (downloadErrors)="downloadErrors()"
            (uploadFixed)="read($event)"
          />
        }
      }
      @default {
        @if (result(); as done) {
          <div class="done">
            <sr-note [tone]="done.added ? 'ok' : 'warn'" role="status">{{ addedText() }}</sr-note>
            @if (done.added && doneNote(); as note) {
              <sr-note>{{ note }}</sr-note>
            }
            @if (done.skipped.length) {
              <sr-note tone="warn">{{ skippedText() }}</sr-note>
            }
            <div class="actions">
              @if (done.skipped.length) {
                <button srButton type="button" (click)="downloadErrors()" i18n="@@import.errorsFile">حمّل ملف الأخطاء</button>
              }
              <button srButton type="button" (click)="restart()" i18n="@@import.another">استيراد ملف تاني</button>
              <button srButton variant="primary" type="button" (click)="finished.emit()" i18n="@@import.finish">خلصت</button>
            </div>
          </div>
        }
      }
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 16px;
    }
    .head {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
    }
    .done {
      display: flex;
      flex-direction: column;
      gap: 12px;
      max-inline-size: 640px;
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportFlow {
  private readonly language = inject(LanguageService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);

  readonly source = input.required<ImportSource>();
  /** «١٢ مدينة»: the module's rows counted in words. */
  readonly count = input.required<(locale: string, count: number) => string>();
  /** What else adding the rows did («القيد JE-0003 اتسجل»); '' = nothing to say. */
  readonly doneNote = input('');
  /** «خلصت» after the rows were added. */
  readonly finished = output<void>();

  protected readonly steps = [
    $localize`:@@import.stepUpload:رفع`,
    $localize`:@@import.stepReview:مراجعة`,
    $localize`:@@import.stepDone:تأكيد`,
  ];
  protected readonly step = signal(1);
  protected readonly reading = signal(false);
  protected readonly adding = signal(false);
  private readonly file = signal<File | null>(null);
  protected readonly preview = signal<ImportPreview | null>(null);
  protected readonly result = signal<ImportResult | null>(null);

  protected readonly addedText = computed(() => {
    const added = this.result()?.added ?? 0;
    return added
      ? $localize`:@@import.added:اتضاف ${this.count()(this.language.intlLocale(), added)}:rows:.`
      : $localize`:@@import.addedNone:متضافش حاجة.`;
  });
  protected readonly skippedText = computed(() => {
    const skipped = this.result()?.skipped.length ?? 0;
    const rows = counted(this.language.intlLocale(), skipped, {
      zero: '',
      one: $localize`:@@count.rows.one:صف واحد`,
      two: $localize`:@@count.rows.two:صفين`,
      few: (n) => $localize`:@@count.rows.few:${n}:count: صفوف`,
      other: (n) => $localize`:@@count.rows.other:${n}:count: صف`,
    });
    return $localize`:@@import.skipped:${rows}:rows: متضافوش لأن فيهم أخطاء. حمّل ملف الأخطاء، صلّحه، وارفعه تاني.`;
  });

  protected async read(file: File): Promise<void> {
    this.reading.set(true);
    try {
      const preview = await firstValueFrom(this.source().preview(file));
      this.file.set(file);
      this.preview.set(preview);
      this.step.set(2);
    } catch (error: unknown) {
      this.failed(error);
    } finally {
      this.reading.set(false);
    }
  }

  protected async add(): Promise<void> {
    const file = this.file();
    if (!file || this.adding()) {
      return;
    }
    this.adding.set(true);
    try {
      this.result.set(await firstValueFrom(this.source().import(file)));
      this.step.set(3);
    } catch (error: unknown) {
      this.failed(error);
    } finally {
      this.adding.set(false);
    }
  }

  protected downloadTemplate(): void {
    this.source().template().subscribe({ next: (file) => saveFile(file, this.document), error: (error: unknown) => this.failed(error) });
  }

  protected downloadErrors(): void {
    const file = this.file();
    if (file) {
      this.source().errors(file).subscribe({ next: (errors) => saveFile(errors, this.document), error: (error: unknown) => this.failed(error) });
    }
  }

  protected restart(): void {
    this.file.set(null);
    this.preview.set(null);
    this.result.set(null);
    this.step.set(1);
  }

  private failed(error: unknown): void {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.toast.error(error.message);
  }
}

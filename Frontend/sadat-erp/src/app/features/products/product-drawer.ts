import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, signal, viewChild } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, TreeValidationResult, form, readonly, submit } from '@angular/forms/signals';
import { filter, firstValueFrom, merge } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { LanguageService } from '../../core/i18n/language.service';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { SrMoneyPipe, SrNumberPipe } from '../../shared/pipes/format.pipes';
import { ProductImages } from '../../shared/products/product-images';
import { shrinkImage } from '../../shared/products/shrink-image';
import { Button, ConfirmService, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note, ToastService } from '../../shared/ui';
import { productRules, toProductForm, toSaveProduct, typedNumber } from './product-form';
import { ProductDetails, ProductErrors } from './products.models';
import { ProductsService } from './products.service';

/** The product to edit; none = a new one. */
export interface ProductDrawerData {
  readonly product?: ProductDetails;
}

/** The pictures the server takes. */
const imageTypes = ['image/png', 'image/jpeg', 'image/webp'];

/** A picture picked and not uploaded yet. */
interface PickedImage {
  readonly file: File;
  readonly url: string;
}

/**
 * Screen 31's side panel: adds a product or edits one. The image is made small in the browser and
 * sent after the product is saved (D138). Closes with true when anything was saved; «احفظ وضيف تاني»
 * keeps it open on an empty form with the same category. Open it with `dismissible: false`: it asks
 * by itself before dropping what is typed.
 */
@Component({
  selector: 'sr-product-drawer',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, Field, FormField, FormRoot, InputControl, Note, SrMoneyPipe, SrNumberPipe],
  templateUrl: './product-drawer.html',
  styleUrl: './product-drawer.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductDrawer {
  private readonly products = inject(ProductsService);
  private readonly images = inject(ProductImages);
  private readonly language = inject(LanguageService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  private readonly ref = inject<DialogRef<boolean>>(DialogRef);
  protected readonly product = inject<ProductDrawerData | null>(DIALOG_DATA, { optional: true })?.product ?? null;

  protected readonly heading = this.product ? $localize`:@@product.editTitle:تعديل المنتج` : $localize`:@@product.newTitle:منتج جديد`;
  protected readonly codeHint = this.product?.codeLocked
    ? $localize`:@@product.codeLocked:الكود اتقفل: المنتج عليه حركة أو فاتورة، والكود مطبوع عليها.`
    : '';

  // ---- The form ------------------------------------------------------------------------------

  private readonly start = signal(toProductForm(this.product));
  private readonly model = signal(this.start());
  protected readonly form = form(
    this.model,
    (path) => {
      productRules(path);
      readonly(path.code, () => !!this.product?.codeLocked);
    },
    { submission: { action: () => this.save(false) } },
  );
  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  /** Something was added before this form («احفظ وضيف تاني»): the list must be read again. */
  private savedAny = false;

  private readonly categories = rxResource({ stream: () => this.products.categories() });
  protected readonly categoriesError = computed(() => resourceError(this.categories.error()));
  /** The active ones, and the product's own even when it is stopped. */
  protected readonly categoryOptions = computed(() =>
    this.categories.hasValue() ? this.categories.value().filter((category) => category.isActive || category.id === this.product?.categoryId) : [],
  );
  protected readonly noCategories = computed(() => this.categories.hasValue() && this.categoryOptions().length === 0);

  /** «هيظهر كده في الفاتورة»: what is typed, as far as it makes sense. */
  protected readonly preview = computed(() => {
    const typed = this.model();
    const nameAr = typed.nameAr.trim();
    return {
      name: this.language.language === 'en' ? typed.nameEn.trim() || nameAr : nameAr,
      code: typed.code.trim().toUpperCase(),
      price: typedNumber(typed.sellingPrice, 'price'),
      points: typedNumber(typed.pointsPerUnit, 'whole'),
    };
  });

  // ---- The image -----------------------------------------------------------------------------

  private readonly picked = signal<PickedImage | null>(null);
  private readonly removed = signal(false);
  private readonly savedImage = signal<string | null>(null);
  protected readonly imageUrl = computed(() => this.picked()?.url ?? (this.removed() ? null : this.savedImage()));
  protected readonly reading = signal(false);

  private readonly dirty = computed(
    () => JSON.stringify(this.model()) !== JSON.stringify(this.start()) || this.picked() !== null || this.removed(),
  );
  private readonly nameInput = viewChild.required<ElementRef<HTMLInputElement>>('nameInput');

  constructor() {
    if (this.product?.hasImage) {
      void this.images.url(this.product.id).then((url) => this.savedImage.set(url));
    }
    // A picked picture's address is freed once it is replaced, uploaded or dropped.
    effect((onCleanup) => {
      const url = this.picked()?.url;
      onCleanup(() => url && URL.revokeObjectURL(url));
    });
    merge(this.ref.backdropClick, this.ref.keydownEvents.pipe(filter((event) => event.key === 'Escape')))
      .pipe(takeUntilDestroyed())
      .subscribe(() => void this.leave());
  }

  /** «إلغاء», ×, Esc and a click outside. */
  protected readonly leave = async (): Promise<void> => {
    if (this.form().submitting()) {
      return;
    }
    if (
      this.dirty() &&
      !(await this.confirm.ask({
        title: $localize`:@@product.leaveTitle:تقفل من غير ما تحفظ؟`,
        message: $localize`:@@product.leaveText:اللي كتبته في المنتج ده هيروح.`,
        confirmLabel: $localize`:@@product.leaveConfirm:اقفل من غير حفظ`,
        cancelLabel: $localize`:@@unsaved.stay:كمّل تعديل`,
        danger: true,
      }))
    ) {
      return;
    }
    this.ref.close(this.savedAny);
  };

  protected async pickImage(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = ''; // the same file can be picked again
    if (!file) {
      return;
    }
    if (!imageTypes.includes(file.type)) {
      this.toast.error($localize`:@@product.imageType:الصورة لازم تبقى PNG أو JPEG أو WEBP.`);
      return;
    }
    this.reading.set(true);
    try {
      const small = await shrinkImage(file, this.document);
      this.picked.set({ file: small, url: URL.createObjectURL(small) });
      this.removed.set(false);
    } catch {
      this.toast.error($localize`:@@product.imageUnreadable:مقدرناش نقرا الصورة دي. جرّب صورة تانية.`);
    } finally {
      this.reading.set(false);
    }
  }

  protected dropImage(): void {
    this.picked.set(null);
    this.removed.set(!!this.product?.hasImage);
  }

  protected async saveAndAdd(): Promise<void> {
    await submit(this.form, () => this.save(true));
  }

  private async save(addAnother: boolean): Promise<TreeValidationResult> {
    this.error.set(null);
    const body = toSaveProduct(this.model());
    let id: number;
    try {
      id = await firstValueFrom(this.product ? this.products.update(this.product.id, body) : this.products.add(body));
    } catch (error: unknown) {
      return this.refused(error);
    }
    this.savedAny = true;
    const imageError = await this.saveImage(id);
    if (imageError) {
      this.toast.error($localize`:@@product.imageFailed:المنتج اتحفظ، بس الصورة لأ: ${imageError}:reason:`);
    } else {
      this.toast.success($localize`:@@product.saved:المنتج «${body.nameAr}:name:» اتحفظ.`);
    }
    if (!addAnother) {
      this.ref.close(true);
      return undefined;
    }
    this.start.set(toProductForm(null, this.model().categoryId));
    this.model.set(this.start());
    this.picked.set(null);
    this.form().reset();
    this.nameInput().nativeElement.focus();
    return undefined;
  }

  /** Uploads or removes the image; answers why it failed, or ''. The product itself is already saved. */
  private async saveImage(id: number): Promise<string> {
    const picked = this.picked();
    if (!picked && !this.removed()) {
      return '';
    }
    try {
      await firstValueFrom(picked ? this.products.setImage(id, picked.file) : this.products.removeImage(id));
      return '';
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      return error.message;
    }
  }

  /** The server said no: under the field it is about, else on top. */
  private refused(error: unknown): TreeValidationResult {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    const at = (fieldTree: typeof this.form.code) => ({ kind: 'server', message: error.message, fieldTree });
    switch (error.code) {
      case ProductErrors.nameTaken:
        return at(this.form.nameAr);
      case ProductErrors.codeTaken:
      case ProductErrors.codeInvalid:
      case ProductErrors.codeLocked:
        return at(this.form.code);
      case ProductErrors.categoryMissing:
      case ProductErrors.categoryStopped:
        this.categories.reload();
        return at(this.form.categoryId);
      default: {
        const fieldErrors = serverErrors(this.form, error);
        if (fieldErrors.length === 0) {
          this.error.set(error);
        }
        return fieldErrors;
      }
    }
  }
}

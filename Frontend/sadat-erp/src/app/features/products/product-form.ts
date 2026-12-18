import { SchemaPathTree, maxLength, required, validate } from '@angular/forms/signals';
import { nameRules, toNames } from '../../shared/forms/names';
import { cleanNumber } from '../../shared/text/numbers';
import { ProductDetails, SaveProduct } from './products.models';

/** The drawer's fields as they are typed. */
export interface ProductForm {
  nameAr: string;
  nameEn: string;
  code: string;
  /** The category's id; '' = not picked. */
  categoryId: string;
  sellingPrice: string;
  pointsPerUnit: string;
  /** Empty = no minimum. */
  minStockPerWarehouse: string;
}

/** The server's limits (`SaveProductRequest`, `Products.CodeMaxLength`). */
export const ProductLimits = { code: 50, number: 999_999_999 } as const;

const codePattern = /^[A-Za-z0-9-]+$/;
const pricePattern = /^\d+(\.\d{1,2})?$/;
const wholePattern = /^\d+$/;
const quantityPattern = /^\d+(\.\d{1,3})?$/;

/** An empty form, or a saved product's details. A new product may start on the last one's category. */
export function toProductForm(product?: ProductDetails | null, categoryId = ''): ProductForm {
  return product
    ? {
        nameAr: product.nameAr,
        nameEn: product.nameEn ?? '',
        code: product.code,
        categoryId: String(product.categoryId),
        sellingPrice: String(product.sellingPrice),
        pointsPerUnit: String(product.pointsPerUnit),
        minStockPerWarehouse: product.minStockPerWarehouse ? String(product.minStockPerWarehouse) : '',
      }
    : { nameAr: '', nameEn: '', code: '', categoryId, sellingPrice: '', pointsPerUnit: '', minStockPerWarehouse: '' };
}

/** The fields as the server takes them; only for a valid form. */
export function toSaveProduct(form: ProductForm): SaveProduct {
  return {
    ...toNames(form),
    code: form.code.trim().toUpperCase(),
    categoryId: Number(form.categoryId),
    sellingPrice: Number(cleanNumber(form.sellingPrice)),
    pointsPerUnit: Number(cleanNumber(form.pointsPerUnit)),
    minStockPerWarehouse: Number(cleanNumber(form.minStockPerWarehouse) || 0),
  };
}

/** A typed number that fits `pattern` and the server's limit, or null. */
export function typedNumber(text: string, pattern: 'price' | 'whole' | 'quantity'): number | null {
  const clean = cleanNumber(text);
  const patterns = { price: pricePattern, whole: wholePattern, quantity: quantityPattern };
  const value = Number(clean);
  return patterns[pattern].test(clean) && value <= ProductLimits.number ? value : null;
}

/** The server's rules, so a mistake shows before sending. */
export function productRules(path: SchemaPathTree<ProductForm>): void {
  nameRules(path.nameAr, path.nameEn);

  required(path.code, { message: $localize`:@@product.codeRequired:اكتب كود المنتج.` });
  validate(path.code, ({ value }) => {
    const code = value().trim();
    return value() && !codePattern.test(code) ? { kind: 'code', message: $localize`:@@product.codeInvalid:حروف إنجليزي وأرقام و«-» بس.` } : undefined;
  });
  maxLength(path.code, ProductLimits.code, { message: $localize`:@@product.codeTooLong:طويل أوي: ${ProductLimits.code}:max: حرف بالكتير.` });

  required(path.categoryId, { message: $localize`:@@product.categoryRequired:اختار التصنيف.` });

  validate(path.sellingPrice, ({ value }) =>
    typedNumber(value(), 'price') === null ? { kind: 'price', message: $localize`:@@product.priceInvalid:اكتب سعر، ورقمين بعد العلامة بالكتير.` } : undefined,
  );
  validate(path.pointsPerUnit, ({ value }) =>
    typedNumber(value(), 'whole') === null ? { kind: 'points', message: $localize`:@@product.pointsInvalid:اكتب رقم صحيح، أو ٠ لو ملوش نقاط.` } : undefined,
  );
  validate(path.minStockPerWarehouse, ({ value }) =>
    cleanNumber(value()) && typedNumber(value(), 'quantity') === null
      ? { kind: 'minimum', message: $localize`:@@product.minInvalid:اكتب رقم، و٣ أرقام بعد العلامة بالكتير.` }
      : undefined,
  );
}

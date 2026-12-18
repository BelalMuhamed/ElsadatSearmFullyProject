/** The longest side of a stored product image, in pixels (D138). */
export const IMAGE_MAX_SIDE = 800;

const QUALITY = 0.85;

/** The size that fits `max` on the longest side, same shape; never bigger than it was. */
export function fitInside(width: number, height: number, max = IMAGE_MAX_SIDE): { readonly width: number; readonly height: number } {
  const scale = Math.min(1, max / Math.max(width, height));
  return { width: Math.max(1, Math.round(width * scale)), height: Math.max(1, Math.round(height * scale)) };
}

/**
 * A picked picture made small before it is uploaded (D138), so a list of them stays light: at most
 * 800px on the longest side, as WEBP (PNG in a browser that can't write WEBP). Rejects when the
 * file isn't a picture the browser can read.
 */
export async function shrinkImage(file: File, document: Document): Promise<File> {
  const bitmap = await createImageBitmap(file);
  try {
    const { width, height } = fitInside(bitmap.width, bitmap.height);
    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;
    canvas.getContext('2d')?.drawImage(bitmap, 0, 0, width, height);
    const blob = await new Promise<Blob | null>((done) => canvas.toBlob(done, 'image/webp', QUALITY));
    if (!blob) {
      throw new Error('The browser could not write the image.');
    }
    return new File([blob], `product.${blob.type === 'image/webp' ? 'webp' : 'png'}`, { type: blob.type });
  } finally {
    bitmap.close();
  }
}

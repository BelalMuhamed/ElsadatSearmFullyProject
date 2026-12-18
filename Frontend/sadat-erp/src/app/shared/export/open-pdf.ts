import { Observable, firstValueFrom } from 'rxjs';
import { DownloadedFile } from '../../core/api/api-client';

/** How long the PDF's address stays valid for the new tab to read it, in milliseconds. */
const URL_LIFETIME = 60_000;

/**
 * Opens a PDF the API makes in a new tab, ready for the browser's print. Call it straight from the
 * click: the tab opens before the wait, so the browser doesn't block it as a popup. A failure
 * closes the tab and is thrown to the caller.
 */
export async function openPdf(document: Document, call: Observable<DownloadedFile>): Promise<void> {
  const tab = document.defaultView?.open('', '_blank');
  try {
    const url = URL.createObjectURL((await firstValueFrom(call)).blob);
    if (tab) {
      tab.location.href = url;
    }
    setTimeout(() => URL.revokeObjectURL(url), URL_LIFETIME);
  } catch (failure: unknown) {
    tab?.close();
    throw failure;
  }
}

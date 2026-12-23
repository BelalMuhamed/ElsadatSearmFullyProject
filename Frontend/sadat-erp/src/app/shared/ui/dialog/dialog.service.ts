import { Dialog, DialogConfig, DialogRef } from '@angular/cdk/dialog';
import { createGlobalPositionStrategy } from '@angular/cdk/overlay';
import { ComponentType } from '@angular/cdk/portal';
import { Injectable, Injector, inject } from '@angular/core';

/** What a screen passes when it opens a drawer or a modal. */
export interface DialogOptions<D> {
  /** Read in the opened component with `inject(DIALOG_DATA)`. */
  data?: D;
  /**
   * false = Esc and a click outside don't close it (e.g. a form with unsaved input decides itself);
   * the component closes it through `DialogRef.close`.
   */
  dismissible?: boolean;
}

export interface ModalOptions<D> extends DialogOptions<D> {
  /** 960px instead of 500px: a modal with a table in it (the review of an invoice's lines file). */
  wide?: boolean;
}

let nextTitleId = 0;

/** Shared setup of drawers and modals: backdrop, Esc, focus kept inside and given back, page scroll locked. */
function baseConfig<R, D, C>(options: DialogOptions<D>): DialogConfig<D, DialogRef<R, C>> {
  return {
    data: options.data,
    hasBackdrop: true,
    backdropClass: 'sr-backdrop',
    disableClose: options.dismissible === false,
    // The `sr-dialog-header` inside the component renders its title with this id.
    ariaLabelledBy: `sr-dialog-title-${nextTitleId++}`,
    ariaModal: true,
    // The first element marked `cdkFocusInitial`, else the first focusable one.
    autoFocus: 'first-tabbable',
    restoreFocus: true,
    closeOnNavigation: true,
  };
}

/**
 * Opens a component as a drawer: full height from the end side (left in Arabic), 460px, the whole
 * width on a phone (D53). The component builds its content from `sr-dialog-header`,
 * `sr-dialog-body` and `sr-dialog-footer`, and closes itself with `inject(DialogRef).close(result)`.
 *
 * ```ts
 * const ref = this.drawer.open<Product, ProductFormData>(ProductFormDrawer, { data: { product } });
 * ref.closed.subscribe((saved) => saved && this.reload());
 * ```
 */
@Injectable({ providedIn: 'root' })
export class DrawerService {
  private readonly dialog = inject(Dialog);
  private readonly injector = inject(Injector);

  open<R = unknown, D = unknown, C = unknown>(component: ComponentType<C>, options: DialogOptions<D> = {}): DialogRef<R, C> {
    return this.dialog.open<R, D, C>(component, {
      ...baseConfig<R, D, C>(options),
      panelClass: 'sr-drawer-panel',
      width: '460px',
      maxWidth: '100vw',
      height: '100%',
      positionStrategy: createGlobalPositionStrategy(this.injector).end('0').top('0'),
    });
  }
}

/**
 * Opens a component as a modal in the middle of the screen, 500px (D53). Same parts and closing as
 * a drawer. For a plain «are you sure?» use `ConfirmService` instead.
 */
@Injectable({ providedIn: 'root' })
export class ModalService {
  private readonly dialog = inject(Dialog);

  open<R = unknown, D = unknown, C = unknown>(component: ComponentType<C>, options: ModalOptions<D> = {}): DialogRef<R, C> {
    return this.dialog.open<R, D, C>(component, {
      ...baseConfig<R, D, C>(options),
      panelClass: 'sr-modal-panel',
      width: options.wide ? '960px' : '500px',
      maxWidth: 'calc(100vw - 32px)',
      maxHeight: 'calc(100vh - 32px)',
    });
  }
}

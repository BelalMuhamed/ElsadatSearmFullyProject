import { ChangeDetectionStrategy, Component, DestroyRef, Injectable, inject, signal } from '@angular/core';

export type ToastKind = 'success' | 'error';

export interface Toast {
  id: number;
  kind: ToastKind;
  text: string;
}

/** How long a toast stays, unless the pointer or the keyboard is on it. */
const TOAST_MS = 4000;
/** More than this and the oldest goes. */
const MAX_TOASTS = 3;

/**
 * Short messages at the bottom of the screen that go away by themselves (D54, screen 14:
 * «اتحفظت المسودة INV-1043»). For a result the user doesn't have to act on; errors that need
 * action stay on the screen (`sr-state`, `sr-note`, field errors).
 */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly items = signal<readonly Toast[]>([]);
  private readonly timers = new Map<number, ReturnType<typeof setTimeout>>();
  private nextId = 0;

  /** The toasts on screen, oldest first. */
  readonly toasts = this.items.asReadonly();

  success(text: string): void {
    this.show('success', text);
  }

  error(text: string): void {
    this.show('error', text);
  }

  dismiss(id: number): void {
    this.pause(id);
    this.items.update((list) => list.filter((t) => t.id !== id));
  }

  /** Stops the countdown (pointer or focus on the toast). */
  pause(id: number): void {
    clearTimeout(this.timers.get(id));
    this.timers.delete(id);
  }

  /** Starts the countdown again from the full time. */
  resume(id: number): void {
    if (!this.items().some((t) => t.id === id)) return;
    this.pause(id);
    this.timers.set(
      id,
      setTimeout(() => this.dismiss(id), TOAST_MS),
    );
  }

  private show(kind: ToastKind, text: string): void {
    const toast: Toast = { id: this.nextId++, kind, text };
    const list = [...this.items(), toast];
    list.slice(0, Math.max(0, list.length - MAX_TOASTS)).forEach((old) => this.pause(old.id));
    this.items.set(list.slice(-MAX_TOASTS));
    this.resume(toast.id);
  }
}

/**
 * Where the toasts show: one host in the shell. The region is always in the page so screen readers
 * announce each new message.
 */
@Component({
  selector: 'sr-toasts',
  template: `
    <div class="stack" role="status" aria-live="polite">
      @for (toast of service.toasts(); track toast.id) {
        <div
          class="toast"
          [class.error]="toast.kind === 'error'"
          (mouseenter)="service.pause(toast.id)"
          (mouseleave)="service.resume(toast.id)"
          (focusin)="service.pause(toast.id)"
          (focusout)="service.resume(toast.id)"
        >
          <svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true">
            @if (toast.kind === 'error') {
              <path d="M12 3a9 9 0 1 1 0 18 9 9 0 0 1 0-18zM12 8v5M12 16h.01" />
            } @else {
              <path d="M20 6 9 17l-5-5" />
            }
          </svg>
          <span class="text">{{ toast.text }}</span>
          <button type="button" class="close" i18n-aria-label="@@toast.close" aria-label="اقفل الرسالة" (click)="service.dismiss(toast.id)">
            <svg width="14" height="14" viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18" /></svg>
          </button>
        </div>
      }
    </div>
  `,
  styles: `
    .stack {
      position: fixed;
      inset-block-end: 20px;
      inset-inline: 16px;
      z-index: 1100;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 8px;
      pointer-events: none;
    }
    .toast {
      display: flex;
      align-items: center;
      gap: 10px;
      max-inline-size: min(480px, 100%);
      padding-block: 10px;
      padding-inline: 14px 8px;
      border-radius: 14px;
      border: 1px solid var(--sr-ok-border);
      background: var(--sr-toast-bg);
      box-shadow: var(--sr-toast-shadow);
      color: var(--sr-text);
      font-size: 13px;
      pointer-events: auto;
      animation: rise 0.18s ease-out;
    }
    .toast.error {
      border-color: var(--sr-bad-border);
    }
    svg {
      flex: 0 0 auto;
      fill: none;
      stroke: var(--sr-ok);
      stroke-width: 2;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
    .error > svg {
      stroke: var(--sr-bad);
    }
    .text {
      min-inline-size: 0;
    }
    .close {
      display: inline-grid;
      place-items: center;
      inline-size: 28px;
      block-size: 28px;
      border: 0;
      border-radius: 8px;
      background: transparent;
      cursor: pointer;
    }
    .close svg {
      stroke: var(--sr-text-muted);
    }
    @keyframes rise {
      from {
        opacity: 0;
        transform: translateY(8px);
      }
    }
    @media (prefers-reduced-motion: reduce) {
      .toast {
        animation: none;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Toasts {
  protected readonly service = inject(ToastService);

  constructor() {
    // Leaving the shell (logout) drops what's still on screen.
    inject(DestroyRef).onDestroy(() => this.service.toasts().forEach((t) => this.service.dismiss(t.id)));
  }
}

import { ChangeDetectionStrategy, Component, computed, input, numberAttribute, output } from '@angular/core';
import { ApiError } from '../../../core/api/api.models';
import { Button } from '../button/button';

/**
 * Which state (screen 14). They look different on purpose so nobody mixes them up:
 * empty = nothing here yet, done = nothing waiting (good news), error = the data didn't come,
 * forbidden = no permission, notFound = no such page.
 */
export type StateKind = 'empty' | 'done' | 'error' | 'forbidden' | 'notFound';

const timeFormat = new Intl.DateTimeFormat('en-GB', {
  timeZone: 'Africa/Cairo',
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
  hourCycle: 'h23',
});

/**
 * The empty, error, forbidden and missing states, in place of a page's content. Each kind has a
 * default title and text; `heading` / `message` set the screen's own words («مقدرناش نجيب فواتير
 * البيع»). Extra actions (links, «رجوع للرئيسية») are projected under the text.
 *
 * `error` reads an `ApiError`: when the server didn't answer it says the user's data is safe, and
 * it shows `ERR-<status> · time` and the trace id for support (D22). «حاول تاني» emits `retry`.
 *
 * ```html
 * @if (error(); as e) {
 *   <sr-state kind="error" i18n-heading heading="مقدرناش نجيب فواتير البيع" [error]="e" (retry)="reload()" />
 * }
 * ```
 */
@Component({
  selector: 'sr-state',
  imports: [Button],
  template: `
    <span class="badge" aria-hidden="true">
      <svg width="24" height="24" viewBox="0 0 24 24">
        @switch (kind()) {
          @case ('done') {
            <path d="M20 6 9 17l-5-5" />
          }
          @case ('error') {
            <path d="M12 3 2 20h20L12 3zM12 10v4M12 17h.01" />
          }
          @case ('forbidden') {
            <path d="M6 11V8a6 6 0 1 1 12 0v3M5 11h14v10H5zM12 15v2" />
          }
          @case ('notFound') {
            <path d="M11 4a7 7 0 1 1 0 14 7 7 0 0 1 0-14zM20 20l-3.5-3.5M8.5 11h5" />
          }
          @default {
            <path d="M3 13h5l1.5 3h5L16 13h5M5 5h14l2 8v6H3v-6z" />
          }
        }
      </svg>
    </span>

    <p class="title" role="heading" [attr.aria-level]="level()">
      @if (heading()) {
        {{ heading() }}
      } @else {
        @switch (kind()) {
          @case ('done') {
            <ng-container i18n="@@state.doneTitle">مفيش حاجة مستنياك</ng-container>
          }
          @case ('error') {
            <ng-container i18n="@@state.errorTitle">مقدرناش نجيب البيانات</ng-container>
          }
          @case ('forbidden') {
            @if (page()) {
              <ng-container i18n="@@state.forbiddenPageTitle">الصفحة دي محتاجة صلاحية «{{ page() }}»</ng-container>
            } @else {
              <ng-container i18n="@@state.forbiddenTitle">الصفحة دي محتاجة صلاحية</ng-container>
            }
          }
          @case ('notFound') {
            <ng-container i18n="@@state.notFoundTitle">الصفحة دي مش موجودة</ng-container>
          }
          @default {
            <ng-container i18n="@@state.emptyTitle">مفيش حاجة هنا لسه</ng-container>
          }
        }
      }
    </p>

    @if (message()) {
      <p class="text">{{ message() }}</p>
    } @else {
      @switch (kind()) {
        @case ('error') {
          @if (error()?.offline) {
            <p class="text" i18n="@@state.offlineText">البيانات بتاعتك سليمة — الاتصال بالسيرفر وقع. جرّب تاني.</p>
          } @else if (error()?.message) {
            <p class="text">{{ error()?.message }}</p>
          }
        }
        @case ('forbidden') {
          <p class="text" i18n="@@state.forbiddenText">مش معاك الصلاحية دي. لو محتاجها في شغلك، كلّم مسؤول النظام في شركتك.</p>
        }
        @case ('notFound') {
          <p class="text" i18n="@@state.notFoundText">يمكن اللينك اتكتب غلط أو الصفحة اتنقلت. ابدأ من الرئيسية أو من القائمة.</p>
        }
      }
    }

    @if (kind() === 'error' && retryable()) {
      <button srButton variant="primary" type="button" (click)="retry.emit()" i18n="@@state.retry">حاول تاني</button>
    }
    <ng-content />

    @if (kind() === 'error' && errorCode()) {
      <p class="code">
        <span i18n="@@state.errorCodeHint">لو اتكررت، ابعت الكود ده لمسؤول النظام:</span>
        <bdi class="mono">{{ errorCode() }}</bdi>
      </p>
      @if (error()?.traceId) {
        <bdi class="mono trace">{{ error()?.traceId }}</bdi>
      }
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 10px;
      padding: 36px 24px;
      text-align: center;
    }
    .badge {
      display: grid;
      place-items: center;
      inline-size: 52px;
      block-size: 52px;
      margin-block-end: 6px;
      border-radius: 16px;
      border: 1px solid var(--sr-neu-border);
      background: var(--sr-neu-bg);
      color: var(--sr-neu);
    }
    :host(.done) .badge { border-color: var(--sr-ok-border); background: var(--sr-ok-bg); color: var(--sr-ok); }
    :host(.error) .badge { border-color: var(--sr-bad-border); background: var(--sr-bad-bg); color: var(--sr-bad); }
    :host(.forbidden) .badge { border-color: var(--sr-gold-border); background: var(--sr-gold-bg); color: var(--sr-gold); }
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 1.8;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
    .title {
      margin: 0;
      font-size: 17px;
      font-weight: 700;
      line-height: 1.5;
    }
    .text {
      max-inline-size: 460px;
      margin: 0 0 6px;
      line-height: 1.8;
      color: var(--sr-text-dim);
    }
    .code {
      display: flex;
      flex-wrap: wrap;
      justify-content: center;
      gap: 6px;
      margin: 6px 0 0;
      font-size: var(--sr-fs-sm);
      color: var(--sr-text-muted);
    }
    .trace {
      max-inline-size: 100%;
      overflow-wrap: anywhere;
      font-size: 11px;
      color: var(--sr-text-faint);
    }
  `,
  host: { '[class]': 'kind()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class State {
  readonly kind = input.required<StateKind>();
  /** The screen's own title; empty = the kind's default. */
  readonly heading = input('');
  /** The screen's own text; empty = the kind's default (for an error: the server's message). */
  readonly message = input('');
  /** The failure behind an `error` state. */
  readonly error = input<ApiError | null>(null);
  /** The page the user tried to open (`forbidden`). */
  readonly page = input('');
  /** Show «حاول تاني» on an error. */
  readonly retryable = input(true);
  /** Heading level of the title: 1 when the state is the whole page. */
  readonly level = input(2, { transform: numberAttribute });

  readonly retry = output<void>();

  /** `ERR-503 · 11:42:07` — the status and the time the failure was shown (Cairo time). */
  protected readonly errorCode = computed(() => {
    const failure = this.error();
    return failure ? `ERR-${failure.offline ? 'OFFLINE' : failure.status} · ${timeFormat.format(new Date())}` : '';
  });
}

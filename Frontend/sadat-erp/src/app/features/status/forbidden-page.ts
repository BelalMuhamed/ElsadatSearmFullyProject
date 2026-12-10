import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, form, maxLength, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { catchError, firstValueFrom, map, of } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { ApiError } from '../../core/api/api.models';
import { AuthService, safeReturnUrl } from '../../core/auth/auth.service';
import { permissionActionLabels } from '../../core/permissions/permission-catalog';
import { errorOf } from '../../shared/forms/forms';
import { Button, Card, Field, InputControl, Note, State } from '../../shared/ui';
import { MeService } from '../me/me.service';

/** The longest reason the server takes. */
const reasonMaxLength = 500;
const alreadyPendingCode = 'Approval.AlreadyPending';
const alreadyHeldCode = 'Permission.AlreadyHeld';

interface RequestAnswer {
  readonly tone: 'ok' | 'warn';
  readonly text: string;
}

/**
 * Screen 14's «ممنوع» state: the page that was refused, and a request for its permission (M1-S6).
 * The query says which page (`page`), what it needs (`permission`) and where it was (`url`); see
 * `permissionGuard`. The request goes to the approvals center.
 */
@Component({
  selector: 'sr-forbidden-page',
  imports: [Button, Card, Field, FormField, FormRoot, InputControl, Note, RouterLink, State],
  template: `
    <sr-card>
      <sr-state kind="forbidden" [page]="needed()" [message]="text()" level="1">
        @if (answer(); as sent) {
          <sr-note class="sent" [tone]="sent.tone" role="status">{{ sent.text }}</sr-note>
        } @else if (permission()) {
          <form [formRoot]="form">
            @if (error(); as failure) {
              <sr-note class="alert" tone="bad" role="alert">{{ failure.message }}</sr-note>
            }
            <sr-field i18n-label="@@forbidden.reason" label="محتاجها في إيه؟" required [error]="errorOf(form.reason)">
              <textarea srInput rows="3" [formField]="form.reason"></textarea>
            </sr-field>
            <button srButton class="ask" type="submit" variant="primary" block [loading]="form().submitting()" i18n="@@forbidden.ask">اطلب الصلاحية</button>
          </form>
        }
        <div class="actions">
          @if (permission()) {
            <button srButton class="again" type="button" [loading]="checking()" (click)="tryAgain()" i18n="@@forbidden.again">جرّب تاني</button>
          }
          <a srButton routerLink="/" i18n="@@status.home">رجوع للرئيسية</a>
        </div>
        @if (stillNot()) {
          <p class="still muted" role="status" i18n="@@forbidden.stillNot">لسه الصلاحية مش معاك.</p>
        }
      </sr-state>
    </sr-card>
  `,
  styles: `
    :host {
      display: grid;
      place-items: center;
      min-block-size: 60vh;
    }
    sr-card {
      inline-size: 100%;
      max-inline-size: 520px;
    }
    form,
    .sent {
      inline-size: 100%;
      text-align: start;
    }
    form {
      display: flex;
      flex-direction: column;
      gap: 14px;
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      justify-content: center;
      gap: 10px;
    }
    .still {
      margin: 0;
      font-size: 12.5px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForbiddenPage {
  private readonly api = inject(ApiClient);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** The name of the page the user tried to open. */
  readonly page = input<string>('');
  /** The code it needs; without it there is nothing to ask for. */
  readonly permission = input<string>('');
  /** Where it was. */
  readonly url = input<string>('');

  /** «فواتير الشراء · عرض». */
  protected readonly needed = computed(() => {
    const action = permissionActionLabels[this.permission()?.split('.').at(-1) ?? ''];
    return [this.page(), action].filter(Boolean).join(' · ');
  });

  private readonly category = toSignal(
    inject(MeService)
      .profile()
      .pipe(
        map((profile) => profile.categoryName),
        catchError(() => of(null)),
      ),
    { initialValue: null },
  );
  protected readonly text = computed(() => {
    if (!this.permission()) {
      return '';
    }
    const how = $localize`:@@forbidden.how:اطلبها والطلب هيروح لمركز الموافقات، ويجيلك إشعار لما يتردّ عليه.`;
    const category = this.category();
    return category
      ? $localize`:@@forbidden.category:إنت على فئة «${category}:category:»، والصلاحية دي مش معاك. ${how}:how:`
      : $localize`:@@forbidden.noCategory:الصلاحية دي مش معاك. ${how}:how:`;
  });

  protected readonly errorOf = errorOf;
  protected readonly checking = signal(false);

  // Another refused page reuses this one: everything starts over with its permission.
  protected readonly error = linkedSignal<string, ApiError | null>({ source: this.permission, computation: () => null });
  /** What happened to the request, once there is one. */
  protected readonly answer = linkedSignal<string, RequestAnswer | null>({ source: this.permission, computation: () => null });
  protected readonly stillNot = linkedSignal<string, boolean>({ source: this.permission, computation: () => false });
  private readonly model = linkedSignal({ source: this.permission, computation: () => ({ reason: '' }) });

  protected readonly form = form(
    this.model,
    (path) => {
      const missing = $localize`:@@forbidden.reasonRequired:اكتب محتاجها في إيه، علشان اللي هيوافق يعرف.`;
      validate(path.reason, ({ value }) => (value().trim() ? null : { kind: 'required', message: missing }));
      maxLength(path.reason, reasonMaxLength, { message: $localize`:@@forbidden.reasonLong:السبب طويل، اختصره شوية.` });
    },
    { submission: { action: () => this.ask() } },
  );

  private async ask(): Promise<void> {
    this.error.set(null);
    try {
      await firstValueFrom(
        this.api.post('permission-requests', { permissionCode: this.permission(), reason: this.model().reason.trim() }),
      );
      this.answer.set({ tone: 'ok', text: $localize`:@@forbidden.sent:طلبك اتبعت لمركز الموافقات. هيجيلك إشعار لما يتردّ عليه.` });
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      if (error.code === alreadyHeldCode) {
        await this.tryAgain();
      } else if (error.code === alreadyPendingCode) {
        this.answer.set({ tone: 'warn', text: $localize`:@@forbidden.pending:إنت طلبتها قبل كده والطلب لسه مستني رد.` });
      } else {
        this.error.set(error);
      }
    }
  }

  /** Reads my permissions again, and opens the page when it is allowed now (D90). */
  protected async tryAgain(): Promise<void> {
    this.checking.set(true);
    this.stillNot.set(false);
    try {
      await firstValueFrom(this.auth.reloadAccess(), { defaultValue: undefined });
    } catch {
      // No answer: the old permissions stand.
    } finally {
      this.checking.set(false);
    }
    if (this.auth.can(this.permission())) {
      await this.router.navigateByUrl(safeReturnUrl(this.url()), { replaceUrl: true });
    } else {
      this.stillNot.set(true);
    }
  }
}

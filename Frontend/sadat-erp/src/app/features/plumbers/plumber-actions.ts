import { Injectable, inject } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { LanguageService } from '../../core/i18n/language.service';
import { countPlumbers } from '../../shared/text/counts';
import { ConfirmService, DrawerService, ToastService } from '../../shared/ui';
import { PlumberDrawer, PlumberDrawerData } from './plumber-drawer';
import { PlumberAccountResult, PlumberDetails } from './plumbers.models';
import { PlumbersService } from './plumbers.service';

/** The longest suspension reason the server takes. */
const REASON_MAX_LENGTH = 500;

/** The first password (D17), said before an account is made. */
const firstPassword = () =>
  $localize`:@@plumbers.firstPassword:الدخول بالموبايل، وكلمة المرور الأولى الموبايل وبعده أول حرف من الاسم، ولازم تتغير أول مرة.`;

/** What the plumbers list and the plumber file both do. */
@Injectable({ providedIn: 'root' })
export class PlumberActions {
  private readonly plumbers = inject(PlumbersService);
  private readonly drawer = inject(DrawerService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly language = inject(LanguageService);

  /** Answers the new plumber's id, or null when nothing was saved. */
  add(): Promise<number | null> {
    return this.open({});
  }

  /** Reads the plumber first, so the form never starts from an old row. True when saved, as in the rest. */
  async edit(id: number): Promise<boolean> {
    let plumber: PlumberDetails;
    try {
      plumber = await firstValueFrom(this.plumbers.get(id));
    } catch (error: unknown) {
      return this.failed(error);
    }
    return (await this.open({ plumber })) !== null;
  }

  /** «اعمله حساب» (D162). */
  async createAccount(id: number, name: string): Promise<boolean> {
    const sure = await this.confirm.ask({
      title: $localize`:@@plumbers.accountTitle:تعمل حساب للسبّاك «${name}:name:»؟`,
      message: firstPassword(),
      confirmLabel: $localize`:@@plumbers.createAccount:اعمله حساب`,
    });
    return sure && this.done(this.plumbers.createAccount(id), $localize`:@@plumbers.accountCreated:السبّاك «${name}:name:» بقى ليه حساب.`);
  }

  /** «اعملهم حسابات» (D163): what happened to each, or null when it was dropped or failed as a whole. */
  async createAccounts(ids: readonly number[]): Promise<readonly PlumberAccountResult[] | null> {
    const count = countPlumbers(this.language.intlLocale(), ids.length);
    const sure = await this.confirm.ask({
      title: $localize`:@@plumbers.accountsTitle:تعمل حسابات للمتحددين (${count}:count:)؟`,
      message: firstPassword(),
      consequences: [$localize`:@@plumbers.accountsSkipped:اللي ليه حساب أو موقوف أو رقمه عليه حساب تاني مش هيتعمله، والباقي هيكمّل.`],
      confirmLabel: $localize`:@@plumbers.createAccounts:اعملهم حسابات`,
    });
    if (!sure) {
      return null;
    }
    try {
      return await firstValueFrom(this.plumbers.createAccounts(ids));
    } catch (error: unknown) {
      this.failed(error);
      return null;
    }
  }

  /** With a login, it closes too and the server wants a reason; without one there is nothing to explain. */
  async deactivate(id: number, name: string, hasAccount: boolean): Promise<boolean> {
    const title = $localize`:@@plumbers.deactivateTitle:توقف السبّاك «${name}:name:»؟`;
    const confirmLabel = $localize`:@@plumbers.deactivate:أوقف السبّاك`;
    let reason: string | null = null;
    if (hasAccount) {
      reason = await this.confirm.askReason({
        title,
        message: $localize`:@@plumbers.deactivateLoginText:مش هيظهر في معاينة جديدة، وهيطلع من التطبيق ومش هيقدر يدخل. نقاطه بتفضل.`,
        reasonHint: $localize`:@@users.suspendHint:بيتسجل في سجل التغييرات`,
        reasonMaxLength: REASON_MAX_LENGTH,
        confirmLabel,
        danger: true,
      });
      if (reason === null) {
        return false;
      }
    } else if (
      !(await this.confirm.ask({
        title,
        message: $localize`:@@plumbers.deactivateText:مش هيظهر في معاينة جديدة. نقاطه بتفضل.`,
        confirmLabel,
        danger: true,
      }))
    ) {
      return false;
    }
    return this.done(this.plumbers.deactivate(id, reason), $localize`:@@plumbers.deactivated:السبّاك «${name}:name:» اتوقف.`);
  }

  async activate(id: number, name: string, hasAccount: boolean): Promise<boolean> {
    const sure = await this.confirm.ask({
      title: $localize`:@@plumbers.activateTitle:ترجّع السبّاك «${name}:name:»؟`,
      message: hasAccount
        ? $localize`:@@plumbers.activateLoginText:هيظهر في المعاينات الجديدة، ويقدر يدخل التطبيق بنفس كلمة المرور.`
        : $localize`:@@plumbers.activateText:هيظهر في المعاينات الجديدة.`,
      confirmLabel: $localize`:@@plumbers.activate:رجّع السبّاك`,
    });
    return sure && this.done(this.plumbers.activate(id), $localize`:@@plumbers.activated:السبّاك «${name}:name:» رجع.`);
  }

  private async open(data: PlumberDrawerData): Promise<number | null> {
    const ref = this.drawer.open<number, PlumberDrawerData>(PlumberDrawer, { data, dismissible: false });
    return (await firstValueFrom(ref.closed)) ?? null;
  }

  private async done(call: Observable<unknown>, text: string): Promise<boolean> {
    try {
      await firstValueFrom(call);
    } catch (error: unknown) {
      return this.failed(error);
    }
    this.toast.success(text);
    return true;
  }

  private failed(error: unknown): false {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.toast.error(error.message);
    return false;
  }
}

import { Pipe, PipeTransform, inject } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';
import { counted } from './counts';

const minuteMs = 60_000;
const hourMs = 60 * minuteMs;
const dayMs = 24 * hourMs;

/** How long something has waited: «دلوقتي», «من ٥ دقايق», «من ساعتين», «من ٣ أيام»; '' for no value. */
export function formatAgo(locale: string, value: string | null | undefined, now = Date.now()): string {
  const at = value ? Date.parse(value) : NaN;
  if (Number.isNaN(at)) {
    return '';
  }
  const waited = Math.max(0, now - at);
  const zero = $localize`:@@ago.now:دلوقتي`;
  if (waited < hourMs) {
    return counted(locale, Math.floor(waited / minuteMs), {
      zero,
      one: $localize`:@@ago.minutes.one:من دقيقة`,
      two: $localize`:@@ago.minutes.two:من دقيقتين`,
      few: (n) => $localize`:@@ago.minutes.few:من ${n}:count: دقايق`,
      other: (n) => $localize`:@@ago.minutes.other:من ${n}:count: دقيقة`,
    });
  }
  if (waited < dayMs) {
    return counted(locale, Math.floor(waited / hourMs), {
      zero,
      one: $localize`:@@ago.hours.one:من ساعة`,
      two: $localize`:@@ago.hours.two:من ساعتين`,
      few: (n) => $localize`:@@ago.hours.few:من ${n}:count: ساعات`,
      other: (n) => $localize`:@@ago.hours.other:من ${n}:count: ساعة`,
    });
  }
  return counted(locale, Math.floor(waited / dayMs), {
    zero,
    one: $localize`:@@ago.days.one:من يوم`,
    two: $localize`:@@ago.days.two:من يومين`,
    few: (n) => $localize`:@@ago.days.few:من ${n}:count: أيام`,
    other: (n) => $localize`:@@ago.days.other:من ${n}:count: يوم`,
  });
}

/** `formatAgo` in a template: `row.requestedAt | srAgo`. */
@Pipe({ name: 'srAgo', pure: false })
export class SrAgoPipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  transform(value: string | null | undefined): string {
    return formatAgo(this.language.intlLocale(), value);
  }
}

import { CdkConnectedOverlay, ConnectedPosition } from '@angular/cdk/overlay';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  booleanAttribute,
  computed,
  effect,
  inject,
  input,
  model,
  numberAttribute,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormValueControl } from '@angular/forms/signals';
import { Observable, Subject, catchError, debounce, map, of, switchMap, timer } from 'rxjs';
import { Field } from '../field/field';

/** One choice of a combobox: an account, a customer, a product… */
export interface ComboboxOption {
  readonly id: number | string;
  /** Shown before the label in Latin mono (an account's `5.4.2`, a product's SKU); optional. */
  readonly code?: string | null;
  readonly label: string;
  /**
   * Shown but can't be picked, with why next to it (rule 5): a parent account above the accounts
   * under it (D122). The arrows pass over it.
   */
  readonly lockedReason?: string | null;
}

/** Looks up the choices whose code or name holds the typed text (the server limits how many). */
export type ComboboxSearch = (term: string) => Observable<readonly ComboboxOption[]>;

/** Wait after the last key before asking the server, in milliseconds. */
const SEARCH_DELAY = 250;
/** The gap between the box and the list, in pixels. */
const GAP = 4;

type Results =
  | { readonly state: 'idle' }
  | { readonly state: 'loading' }
  | { readonly state: 'ready'; readonly options: readonly ComboboxOption[] }
  | { readonly state: 'failed' };

let nextComboboxId = 0;

/**
 * A box to type in that looks the choices up on the server while you type (D118): accounts on
 * screen 38 now, customers, suppliers and products in M5–M7. Its value is the picked option (id +
 * code + label, so the box can show it without asking again) or null. Works with Signal Forms
 * (`[formField]`) or alone with `[(value)]`; inside an `sr-field` it takes the label and the error.
 *
 * Opening (focus, typing, ↓) asks `search` with the text in the box; an empty box asks with ''
 * (the first choices). Keyboard: ↓/↑ move, Enter picks, Esc closes and puts the picked label
 * back; leaving the box without picking does the same. A box that isn't `required` has «✕».
 *
 * ```html
 * <sr-field label="الحساب" required [error]="errorOf(line.account)">
 *   <sr-combobox [formField]="line.account" [search]="searchAccounts" />
 * </sr-field>
 * ```
 */
@Component({
  selector: 'sr-combobox',
  imports: [CdkConnectedOverlay],
  templateUrl: './combobox.html',
  styleUrl: './combobox.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Combobox implements FormValueControl<ComboboxOption | null> {
  private readonly injector = inject(Injector);
  protected readonly field = inject(Field, { optional: true });

  /** The picked choice; null = none. */
  readonly value = model<ComboboxOption | null>(null);
  readonly search = input.required<ComboboxSearch>();
  readonly disabled = input(false, { transform: booleanAttribute });
  /** Without it the box has «✕» to empty it. */
  readonly required = input(false, { transform: booleanAttribute });
  /** Red without a field (e.g. in a table row with its own error text). */
  readonly invalid = input(false, { transform: booleanAttribute });
  readonly placeholder = input($localize`:@@combobox.placeholder:اكتب للبحث`);
  /** The box's name for screen readers when it isn't inside an `sr-field`. */
  readonly ariaLabel = input('');
  /** The filter bar's height (36px) instead of a form field's. */
  readonly compact = input(false, { transform: booleanAttribute });
  /** Milliseconds after the last key before asking; 0 in tests. */
  readonly delay = input(SEARCH_DELAY, { transform: numberAttribute });

  /** The user left the box (Signal Forms marks the field touched). */
  readonly touch = output<void>();

  private readonly input = viewChild.required<ElementRef<HTMLInputElement>>('box');
  private readonly listbox = viewChild<ElementRef<HTMLElement>>('list');

  private readonly ownId = `sr-combobox-${nextComboboxId++}`;
  protected readonly controlId = this.field?.connect('') ?? this.ownId;
  protected readonly listId = `${this.ownId}-list`;
  protected readonly isInvalid = computed(() => (this.field ? !!this.field.error() : this.invalid()));

  /** What is typed in the box; the picked label when not typing. */
  protected readonly text = signal('');
  protected readonly open = signal(false);
  protected readonly results = signal<Results>({ state: 'idle' });
  /** The highlighted option's index; -1 = none. */
  protected readonly active = signal(-1);

  protected readonly options = computed(() => {
    const results = this.results();
    return results.state === 'ready' ? results.options : [];
  });
  protected readonly activeId = computed(() => (this.open() && this.active() >= 0 ? this.optionId(this.active()) : null));
  protected readonly canClear = computed(() => !this.required() && !this.disabled() && !!this.value());

  protected readonly positions: ConnectedPosition[] = [
    { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: GAP },
    { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -GAP },
  ];

  protected readonly clearLabel = $localize`:@@combobox.clear:امسح الاختيار`;

  private readonly terms = new Subject<{ readonly term: string; readonly now: boolean }>();
  /** True from typing until the box is left or a choice is picked. */
  private typing = false;
  /** The box gets the focus back after a pick: that focus must not open the list again. */
  private refocusing = false;

  constructor() {
    // The box shows the picked label whenever the user isn't typing (a value set from outside too).
    effect(() => {
      const picked = this.value();
      untracked(() => {
        if (!this.typing) {
          this.text.set(this.labelOf(picked));
        }
      });
    });

    this.terms
      .pipe(
        debounce(({ now }) => (now || this.delay() <= 0 ? of(0) : timer(this.delay()))),
        switchMap(({ term }) => {
          this.results.set({ state: 'loading' });
          return this.search()(term).pipe(
            map((options): Results => ({ state: 'ready', options })),
            catchError(() => of<Results>({ state: 'failed' })),
          );
        }),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe((results) => {
        this.results.set(results);
        this.active.set(results.state === 'ready' && results.options.length ? this.pickedIndex(results.options) : -1);
      });
  }

  /** Called by Signal Forms when the field is focused (e.g. the first invalid one after a submit). */
  focus(options?: FocusOptions): void {
    this.input().nativeElement.focus(options);
  }

  protected optionId(index: number): string {
    return `${this.ownId}-option-${index}`;
  }

  protected isPicked(option: ComboboxOption): boolean {
    return this.value()?.id === option.id;
  }

  protected focused(): void {
    if (!this.disabled() && !this.open() && !this.refocusing) {
      this.show(true);
    }
  }

  protected typed(text: string): void {
    this.typing = true;
    this.text.set(text);
    this.open.set(true);
    this.terms.next({ term: text.trim(), now: false });
  }

  protected keydown(event: KeyboardEvent): void {
    const count = this.options().length;
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        if (!this.open()) {
          this.show(true);
        } else if (count) {
          this.moveTo(this.nextOpen(this.active(), 1));
        }
        break;
      case 'ArrowUp':
        event.preventDefault();
        if (this.open() && count) {
          this.moveTo(this.nextOpen(this.active(), -1));
        }
        break;
      case 'Enter':
        if (this.open() && this.active() >= 0 && this.active() < count) {
          event.preventDefault();
          this.pick(this.options()[this.active()]);
        }
        break;
      case 'Escape':
        if (this.open()) {
          event.preventDefault();
          event.stopPropagation();
          this.close();
        }
        break;
    }
  }

  protected pick(option: ComboboxOption): void {
    if (option.lockedReason) {
      return;
    }
    this.typing = false;
    this.value.set(option);
    this.text.set(this.labelOf(option));
    this.open.set(false);
    this.focusBack();
  }

  protected clear(): void {
    this.typing = false;
    this.value.set(null);
    this.text.set('');
    this.touch.emit();
    this.focusBack();
  }

  private focusBack(): void {
    this.refocusing = true;
    this.focus();
    this.refocusing = false;
  }

  /** Leaving the box (Tab, a click elsewhere) without picking keeps the old choice. */
  protected blurred(event: FocusEvent): void {
    if (this.listbox()?.nativeElement.contains(event.relatedTarget as Node | null)) {
      return;
    }
    this.close();
    this.touch.emit();
  }

  /** A click outside the box and the list closes it. */
  protected clickedOutside(event: MouseEvent): void {
    if (!this.input().nativeElement.contains(event.target as Node)) {
      this.close();
    }
  }

  /** Esc inside the overlay or a scroll that moved the box away. */
  protected detached(): void {
    if (this.open()) {
      this.close();
    }
  }

  private show(now: boolean): void {
    this.open.set(true);
    // Opening on a picked choice shows the first choices, not only the one with its name.
    this.terms.next({ term: this.typing ? this.text().trim() : '', now });
  }

  private close(): void {
    this.typing = false;
    this.open.set(false);
    this.text.set(this.labelOf(this.value()));
  }

  /** The next option that can be picked from `from` in `step`'s direction, going round; `from` when none. */
  private nextOpen(from: number, step: 1 | -1): number {
    const options = this.options();
    for (let turn = 1; turn <= options.length; turn++) {
      const index = (((from + step * turn) % options.length) + options.length) % options.length;
      if (!options[index].lockedReason) {
        return index;
      }
    }
    return from;
  }

  private moveTo(index: number): void {
    this.active.set(index);
    afterNextRender(() => this.listbox()?.nativeElement.querySelector(`#${this.optionId(index)}`)?.scrollIntoView({ block: 'nearest' }), {
      injector: this.injector,
    });
  }

  private pickedIndex(options: readonly ComboboxOption[]): number {
    const index = options.findIndex((option) => this.isPicked(option));
    return index >= 0 ? index : options.findIndex((option) => !option.lockedReason);
  }

  private labelOf(option: ComboboxOption | null): string {
    return option ? (option.code ? `${option.code} ${option.label}` : option.label) : '';
  }
}

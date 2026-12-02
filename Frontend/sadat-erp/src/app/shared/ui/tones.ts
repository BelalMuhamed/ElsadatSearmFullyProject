/**
 * The colour meanings shared by chips and notes (Docs/docs/ui/README.md §2.4):
 * ok = done/accepted, warn = pending (always orange), bad = rejected/cancelled, info = scheduled,
 * neu = draft/neutral, pts = points and coupons (always teal), gold = highlighted (scarce).
 */
export type Tone = 'ok' | 'warn' | 'bad' | 'info' | 'neu' | 'pts' | 'gold';

/** Notes don't use the points or gold colours. */
export type NoteTone = 'ok' | 'warn' | 'bad' | 'info' | 'neu';

import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { JournalEntryDetail, SaveJournalEntry, SavedJournalEntry } from './journal.models';

/** The entries list's endpoint, read by `createListQuery`. */
export const JOURNAL_ENTRIES_PATH = 'journal-entries';

/** The API calls of screen 38 (contract M3 §2.3); the list is read by `createListQuery`. */
@Injectable({ providedIn: 'root' })
export class JournalService {
  private readonly api = inject(ApiClient);

  detail(id: number): Observable<JournalEntryDetail> {
    return this.api.get<JournalEntryDetail>(`${JOURNAL_ENTRIES_PATH}/${id}`);
  }

  /** A new draft, or a new posted entry when `post` is true. */
  add(body: SaveJournalEntry): Observable<SavedJournalEntry> {
    return this.api.post<SavedJournalEntry>(JOURNAL_ENTRIES_PATH, body);
  }

  /** Replaces a draft (all its lines); 409 when someone changed it since `rowVersion`. */
  update(id: number, body: SaveJournalEntry, rowVersion: string): Observable<SavedJournalEntry> {
    return this.api.put<SavedJournalEntry>(`${JOURNAL_ENTRIES_PATH}/${id}`, { ...body, rowVersion });
  }

  /** Deletes a draft for good. */
  remove(id: number): Observable<unknown> {
    return this.api.delete(`${JOURNAL_ENTRIES_PATH}/${id}`);
  }

  /** Posts a saved draft as it is. */
  post(id: number, rowVersion: string): Observable<SavedJournalEntry> {
    return this.api.post<SavedJournalEntry>(`${JOURNAL_ENTRIES_PATH}/${id}/post`, { rowVersion });
  }

  /** Makes the reversing entry, dated today (D37, D110); answers the new entry. */
  reverse(id: number, reason: string): Observable<SavedJournalEntry> {
    return this.api.post<SavedJournalEntry>(`${JOURNAL_ENTRIES_PATH}/${id}/reverse`, { reason });
  }
}

import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { HolidayRequest, HolidayYear, LeaveType, LeaveTypeRequest } from './leave-types.models';

const leaveTypes = 'leave-types';
const holidays = 'holidays';

/** The API calls of screen 77: leave types and public holidays (contract M2 §2.3). */
@Injectable({ providedIn: 'root' })
export class LeaveTypesService {
  private readonly api = inject(ApiClient);

  /** Every leave type, stopped ones too. */
  list(): Observable<readonly LeaveType[]> {
    return this.api.get<readonly LeaveType[]>(leaveTypes);
  }

  /** Answers the new type's id. */
  add(body: LeaveTypeRequest): Observable<number> {
    return this.api.post<{ id: number }>(leaveTypes, body).pipe(map(({ id }) => id));
  }

  update(id: number, body: LeaveTypeRequest): Observable<unknown> {
    return this.api.put(`${leaveTypes}/${id}`, body);
  }

  /** Stops a type (not offered for new requests) or brings it back. */
  setActive(id: number, active: boolean): Observable<unknown> {
    return this.api.post(`${leaveTypes}/${id}/${active ? 'activate' : 'deactivate'}`);
  }

  remove(id: number): Observable<unknown> {
    return this.api.delete(`${leaveTypes}/${id}`);
  }

  /** The holidays with a day in `year`; without one, this year's in Cairo. */
  holidays(year?: number): Observable<HolidayYear> {
    return this.api.get<HolidayYear>(holidays, { year });
  }

  /** Answers the new holiday's id. */
  addHoliday(body: HolidayRequest): Observable<number> {
    return this.api.post<{ id: number }>(holidays, body).pipe(map(({ id }) => id));
  }

  updateHoliday(id: number, body: HolidayRequest): Observable<unknown> {
    return this.api.put(`${holidays}/${id}`, body);
  }

  removeHoliday(id: number): Observable<unknown> {
    return this.api.delete(`${holidays}/${id}`);
  }
}

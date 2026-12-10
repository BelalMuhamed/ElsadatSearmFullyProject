import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { MyProfile, MyProfileUpdate, MyProfileUpdated, NotificationPreference } from './me.models';

/** The API calls of the profile screen (screen 7). The look-and-feel settings are `PreferencesService`'s. */
@Injectable({ providedIn: 'root' })
export class MeService {
  private readonly api = inject(ApiClient);

  profile(): Observable<MyProfile> {
    return this.api.get<MyProfile>('me');
  }

  update(profile: MyProfileUpdate): Observable<MyProfileUpdated> {
    return this.api.put<MyProfileUpdated>('me', profile);
  }

  notifications(): Observable<readonly NotificationPreference[]> {
    return this.api.get<readonly NotificationPreference[]>('notifications/preferences');
  }

  saveNotifications(items: readonly Pick<NotificationPreference, 'type' | 'enabled'>[]): Observable<readonly NotificationPreference[]> {
    return this.api.put<readonly NotificationPreference[]>('notifications/preferences', { items });
  }
}

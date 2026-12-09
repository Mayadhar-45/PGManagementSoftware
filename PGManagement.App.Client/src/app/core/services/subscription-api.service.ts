import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ChangePlanPayload,
  CurrentSubscription,
  OwnerNotification,
  RenewSubscriptionPayload,
  SubscriptionPlan,
  SubscriptionTransaction,
} from '../models/subscription.models';

@Injectable({ providedIn: 'root' })
export class SubscriptionApiService {
  private readonly http = inject(HttpClient);
  private readonly subBase = `${environment.apiBaseUrl}/subscriptions`;
  private readonly notifBase = `${environment.apiBaseUrl}/notifications`;

  private readonly _current = signal<CurrentSubscription | null>(null);
  private readonly _notifications = signal<OwnerNotification[]>([]);

  readonly currentSubscription = this._current.asReadonly();
  readonly notifications = this._notifications.asReadonly();
  readonly unreadNotificationCount = computed(
    () => this._notifications().filter((n) => !n.isRead).length,
  );

  getAvailablePlans(): Observable<SubscriptionPlan[]> {
    return this.http.get<SubscriptionPlan[]>(`${this.subBase}/plans`);
  }

  getCurrent(): Observable<CurrentSubscription> {
    return this.http
      .get<CurrentSubscription>(`${this.subBase}/current`)
      .pipe(tap((sub) => this._current.set(sub)));
  }

  refreshCurrent(): void {
    this.getCurrent().subscribe({ error: () => {} });
  }

  getTransactions(): Observable<SubscriptionTransaction[]> {
    return this.http.get<SubscriptionTransaction[]>(`${this.subBase}/transactions`);
  }

  requestUpgrade(payload: ChangePlanPayload): Observable<SubscriptionTransaction> {
    return this.http.post<SubscriptionTransaction>(`${this.subBase}/request-upgrade`, payload);
  }

  requestRenewal(payload: RenewSubscriptionPayload): Observable<SubscriptionTransaction> {
    return this.http.post<SubscriptionTransaction>(`${this.subBase}/request-renewal`, payload);
  }

  getNotifications(): Observable<OwnerNotification[]> {
    return this.http
      .get<OwnerNotification[]>(this.notifBase)
      .pipe(tap((items) => this._notifications.set(items)));
  }

  refreshNotifications(): void {
    this.getNotifications().subscribe({ error: () => {} });
  }

  markNotificationRead(id: string): Observable<void> {
    return this.http.post<void>(`${this.notifBase}/${id}/read`, {}).pipe(
      tap(() => {
        this._notifications.update((list) =>
          list.map((item) => (item.id === id ? { ...item, isRead: true } : item)),
        );
      }),
    );
  }

  hasFeature(featureKey: string): boolean {
    const sub = this._current();
    if (!sub) {
      return true;
    }
    if (!sub.isWritable && !featureKey.startsWith('Core.')) {
      return false;
    }
    return sub.features[featureKey] ?? false;
  }

  clear(): void {
    this._current.set(null);
    this._notifications.set([]);
  }
}

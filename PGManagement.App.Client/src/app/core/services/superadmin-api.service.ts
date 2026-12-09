import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SubscriptionPlan } from '../models/subscription.models';
import {
  ActivateSubscriptionPayload,
  ExtendSubscriptionPayload,
  SuperAdminOverview,
  SuperAdminOwner,
  SuperAdminProperty,
  SuperAdminSubscription,
  SuperAdminTransaction,
  UpdateSubscriptionPlanPayload,
  UpdateSubscriptionStatusPayload,
} from '../models/superadmin.models';

@Injectable({ providedIn: 'root' })
export class SuperAdminApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/superadmin`;

  getOverview(): Observable<SuperAdminOverview> {
    return this.http.get<SuperAdminOverview>(`${this.baseUrl}/overview`);
  }

  getOwners(): Observable<SuperAdminOwner[]> {
    return this.http.get<SuperAdminOwner[]>(`${this.baseUrl}/owners`);
  }

  getProperties(): Observable<SuperAdminProperty[]> {
    return this.http.get<SuperAdminProperty[]>(`${this.baseUrl}/properties`);
  }

  getSubscriptions(status?: number): Observable<SuperAdminSubscription[]> {
    let params = new HttpParams();
    if (status) {
      params = params.set('status', status);
    }
    return this.http.get<SuperAdminSubscription[]>(`${this.baseUrl}/subscriptions`, { params });
  }

  activateSubscription(
    organizationId: string,
    payload: ActivateSubscriptionPayload,
  ): Observable<SuperAdminSubscription> {
    return this.http.post<SuperAdminSubscription>(
      `${this.baseUrl}/subscriptions/${organizationId}/activate`,
      payload,
    );
  }

  extendSubscription(
    organizationId: string,
    payload: ExtendSubscriptionPayload,
  ): Observable<SuperAdminSubscription> {
    return this.http.post<SuperAdminSubscription>(
      `${this.baseUrl}/subscriptions/${organizationId}/extend-trial`,
      payload,
    );
  }

  updateSubscriptionStatus(
    organizationId: string,
    payload: UpdateSubscriptionStatusPayload,
  ): Observable<SuperAdminSubscription> {
    return this.http.put<SuperAdminSubscription>(
      `${this.baseUrl}/subscriptions/${organizationId}/status`,
      payload,
    );
  }

  getPlans(): Observable<SubscriptionPlan[]> {
    return this.http.get<SubscriptionPlan[]>(`${this.baseUrl}/plans`);
  }

  updatePlan(
    planId: string,
    payload: UpdateSubscriptionPlanPayload,
  ): Observable<SubscriptionPlan> {
    return this.http.put<SubscriptionPlan>(`${this.baseUrl}/plans/${planId}`, payload);
  }

  getDefaultTrialDays(): Observable<{ defaultTrialDays: number }> {
    return this.http.get<{ defaultTrialDays: number }>(`${this.baseUrl}/settings/trial`);
  }

  updateDefaultTrialDays(defaultTrialDays: number): Observable<{ defaultTrialDays: number }> {
    return this.http.put<{ defaultTrialDays: number }>(`${this.baseUrl}/settings/trial`, {
      defaultTrialDays,
    });
  }

  getTransactions(): Observable<SuperAdminTransaction[]> {
    return this.http.get<SuperAdminTransaction[]>(`${this.baseUrl}/transactions`);
  }
}

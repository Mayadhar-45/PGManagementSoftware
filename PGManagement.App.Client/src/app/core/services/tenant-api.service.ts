import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateTenantPayload,
  TenantDetailDto,
  TenantSummaryDto,
  UpdateTenantPayload,
} from '../models/tenant.models';

@Injectable({ providedIn: 'root' })
export class TenantApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/tenants`;

  getAll(propertyId?: string, status?: number): Observable<TenantSummaryDto[]> {
    let params = new HttpParams();
    if (propertyId) {
      params = params.set('propertyId', propertyId);
    }
    if (status !== undefined) {
      params = params.set('status', status);
    }
    return this.http.get<TenantSummaryDto[]>(this.baseUrl, { params });
  }

  getById(id: string): Observable<TenantDetailDto> {
    return this.http.get<TenantDetailDto>(`${this.baseUrl}/${id}`);
  }

  create(payload: CreateTenantPayload): Observable<TenantDetailDto> {
    return this.http.post<TenantDetailDto>(this.baseUrl, payload);
  }

  update(id: string, payload: UpdateTenantPayload): Observable<TenantDetailDto> {
    return this.http.put<TenantDetailDto>(`${this.baseUrl}/${id}`, payload);
  }

  vacate(id: string, vacatingDate: string): Observable<TenantDetailDto> {
    return this.http.post<TenantDetailDto>(`${this.baseUrl}/${id}/vacate`, { vacatingDate });
  }
}

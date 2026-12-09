import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  MonthlyFinancialPointDto,
  PendingRentItemDto,
  PropertyOccupancyReportDto,
} from '../models/finance.models';

@Injectable({ providedIn: 'root' })
export class ReportApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/reports`;

  getMonthlyOverview(year: number, propertyId?: string): Observable<MonthlyFinancialPointDto[]> {
    let params = new HttpParams().set('year', year);
    if (propertyId) params = params.set('propertyId', propertyId);
    return this.http.get<MonthlyFinancialPointDto[]>(`${this.baseUrl}/monthly-overview`, { params });
  }

  getOccupancy(propertyId?: string): Observable<PropertyOccupancyReportDto[]> {
    let params = new HttpParams();
    if (propertyId) params = params.set('propertyId', propertyId);
    return this.http.get<PropertyOccupancyReportDto[]>(`${this.baseUrl}/occupancy`, { params });
  }

  getPendingRent(propertyId?: string): Observable<PendingRentItemDto[]> {
    let params = new HttpParams();
    if (propertyId) params = params.set('propertyId', propertyId);
    return this.http.get<PendingRentItemDto[]>(`${this.baseUrl}/pending-rent`, { params });
  }

  exportOrganizationData(): Observable<unknown> {
    return this.http.get<unknown>(`${this.baseUrl}/export`);
  }
}

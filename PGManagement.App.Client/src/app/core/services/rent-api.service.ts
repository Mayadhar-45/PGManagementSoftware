import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  GenerateMonthlyRentResponse,
  RecordRentPaymentPayload,
  RentCollectionSummaryDto,
  RentPaymentDto,
  RentRecordDto,
} from '../models/finance.models';

@Injectable({ providedIn: 'root' })
export class RentApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/rent`;

  generateMonthly(billingYear: number, billingMonth: number, propertyId?: string): Observable<GenerateMonthlyRentResponse> {
    return this.http.post<GenerateMonthlyRentResponse>(`${this.baseUrl}/generate`, {
      propertyId: propertyId || null,
      billingYear,
      billingMonth,
    });
  }

  recordPayment(payload: RecordRentPaymentPayload): Observable<RentPaymentDto> {
    return this.http.post<RentPaymentDto>(`${this.baseUrl}/payments`, payload);
  }

  getRecords(propertyId?: string, year?: number, month?: number): Observable<RentRecordDto[]> {
    let params = new HttpParams();
    if (propertyId) params = params.set('propertyId', propertyId);
    if (year) params = params.set('year', year);
    if (month) params = params.set('month', month);
    return this.http.get<RentRecordDto[]>(`${this.baseUrl}/records`, { params });
  }

  getPayments(propertyId?: string, year?: number, month?: number): Observable<RentPaymentDto[]> {
    let params = new HttpParams();
    if (propertyId) params = params.set('propertyId', propertyId);
    if (year) params = params.set('year', year);
    if (month) params = params.set('month', month);
    return this.http.get<RentPaymentDto[]>(`${this.baseUrl}/payments`, { params });
  }

  getSummary(year: number, month: number, propertyId?: string): Observable<RentCollectionSummaryDto> {
    let params = new HttpParams().set('year', year).set('month', month);
    if (propertyId) params = params.set('propertyId', propertyId);
    return this.http.get<RentCollectionSummaryDto>(`${this.baseUrl}/summary`, { params });
  }
}

import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreateExpensePayload, ExpenseDto } from '../models/finance.models';

@Injectable({ providedIn: 'root' })
export class ExpenseApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/expenses`;

  getAll(propertyId?: string, category?: number, year?: number, month?: number): Observable<ExpenseDto[]> {
    let params = new HttpParams();
    if (propertyId) params = params.set('propertyId', propertyId);
    if (category) params = params.set('category', category);
    if (year) params = params.set('year', year);
    if (month) params = params.set('month', month);
    return this.http.get<ExpenseDto[]>(this.baseUrl, { params });
  }

  create(payload: CreateExpensePayload): Observable<ExpenseDto> {
    return this.http.post<ExpenseDto>(this.baseUrl, payload);
  }

  update(id: string, payload: CreateExpensePayload): Observable<ExpenseDto> {
    return this.http.put<ExpenseDto>(`${this.baseUrl}/${id}`, payload);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}

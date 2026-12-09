import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ApproveRegistrationPayload,
  CreateRegistrationLinkPayload,
  CreateRegistrationLinkResponse,
  PublicRegistrationContextDto,
  RegistrationDetailDto,
  RegistrationSummaryDto,
  SubmitPublicRegistrationPayload,
  TenantDetailDto,
  TenantDocumentDto,
} from '../models/tenant.models';

@Injectable({ providedIn: 'root' })
export class RegistrationApiService {
  private readonly http = inject(HttpClient);
  private readonly ownerUrl = `${environment.apiBaseUrl}/registrations`;
  private readonly publicUrl = `${environment.apiBaseUrl}/public/registrations`;
  private readonly documentsUrl = `${environment.apiBaseUrl}/documents`;

  createLink(payload: CreateRegistrationLinkPayload): Observable<CreateRegistrationLinkResponse> {
    return this.http.post<CreateRegistrationLinkResponse>(`${this.ownerUrl}/links`, payload);
  }

  getAll(propertyId?: string): Observable<RegistrationSummaryDto[]> {
    let params = new HttpParams();
    if (propertyId) {
      params = params.set('propertyId', propertyId);
    }
    return this.http.get<RegistrationSummaryDto[]>(this.ownerUrl, { params });
  }

  getById(id: string): Observable<RegistrationDetailDto> {
    return this.http.get<RegistrationDetailDto>(`${this.ownerUrl}/${id}`);
  }

  revoke(id: string): Observable<void> {
    return this.http.post<void>(`${this.ownerUrl}/${id}/revoke`, {});
  }

  approve(id: string, payload: ApproveRegistrationPayload): Observable<TenantDetailDto> {
    return this.http.post<TenantDetailDto>(`${this.ownerUrl}/${id}/approve`, payload);
  }

  reject(id: string, reason: string): Observable<void> {
    return this.http.post<void>(`${this.ownerUrl}/${id}/reject`, { reason });
  }

  downloadDocument(documentId: string): Observable<Blob> {
    return this.http.get(`${this.documentsUrl}/${documentId}`, { responseType: 'blob' });
  }

  // Public endpoints (no login)
  getPublicContext(token: string): Observable<PublicRegistrationContextDto> {
    return this.http.get<PublicRegistrationContextDto>(`${this.publicUrl}/${encodeURIComponent(token)}`);
  }

  uploadPublicDocument(token: string, documentType: number, file: File): Observable<TenantDocumentDto> {
    const formData = new FormData();
    formData.append('documentType', String(documentType));
    formData.append('file', file, file.name);
    return this.http.post<TenantDocumentDto>(
      `${this.publicUrl}/${encodeURIComponent(token)}/documents`,
      formData,
    );
  }

  submitPublic(token: string, payload: SubmitPublicRegistrationPayload): Observable<void> {
    return this.http.post<void>(`${this.publicUrl}/${encodeURIComponent(token)}/submit`, payload);
  }
}

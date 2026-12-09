import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreatePropertyPayload, PropertyDto, UpdatePropertyPayload } from '../models/pg.models';

@Injectable({ providedIn: 'root' })
export class PropertyApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/properties`;

  getAll(): Observable<PropertyDto[]> {
    return this.http.get<PropertyDto[]>(this.baseUrl);
  }

  getById(id: string): Observable<PropertyDto> {
    return this.http.get<PropertyDto>(`${this.baseUrl}/${id}`);
  }

  create(payload: CreatePropertyPayload): Observable<PropertyDto> {
    return this.http.post<PropertyDto>(this.baseUrl, payload);
  }

  update(id: string, payload: UpdatePropertyPayload): Observable<PropertyDto> {
    return this.http.put<PropertyDto>(`${this.baseUrl}/${id}`, payload);
  }
}

import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreateRoomPayload, RoomDto, UpdateRoomPayload } from '../models/pg.models';

@Injectable({ providedIn: 'root' })
export class RoomApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/rooms`;

  getAll(propertyId?: string): Observable<RoomDto[]> {
    let params = new HttpParams();
    if (propertyId) {
      params = params.set('propertyId', propertyId);
    }
    return this.http.get<RoomDto[]>(this.baseUrl, { params });
  }

  getById(id: string): Observable<RoomDto> {
    return this.http.get<RoomDto>(`${this.baseUrl}/${id}`);
  }

  create(payload: CreateRoomPayload): Observable<RoomDto> {
    return this.http.post<RoomDto>(this.baseUrl, payload);
  }

  update(id: string, payload: UpdateRoomPayload): Observable<RoomDto> {
    return this.http.put<RoomDto>(`${this.baseUrl}/${id}`, payload);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}

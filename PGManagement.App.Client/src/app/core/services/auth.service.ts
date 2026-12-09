import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { extractInitials } from '../utils/initials.util';
import {
  AuthResponse,
  ChangePasswordPayload,
  LoginPayload,
  OwnerProfile,
  RegisterOwnerPayload,
  UpdateOwnerProfilePayload,
} from '../models/auth.models';

const TOKEN_KEY = 'pg_manager_token';
const EXPIRES_KEY = 'pg_manager_expires_at';
const USER_KEY = 'pg_manager_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly baseUrl = `${environment.apiBaseUrl}/auth`;

  private readonly _user = signal<OwnerProfile | null>(this.loadStoredUser());

  readonly currentUser = this._user.asReadonly();
  readonly isAuthenticated = computed(() => this._user() !== null && this.hasValidToken());
  readonly isSuperAdmin = computed(() => this._user()?.role === 'SuperAdmin');
  readonly organizationName = computed(() => this._user()?.organizationName ?? 'My PG Workspace');
  readonly organizationInitials = computed(() => extractInitials(this.organizationName(), 'PG'));

  register(payload: RegisterOwnerPayload): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${this.baseUrl}/register`, payload)
      .pipe(tap((res) => this.persistSession(res)));
  }

  login(payload: LoginPayload): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${this.baseUrl}/login`, payload)
      .pipe(tap((res) => this.persistSession(res)));
  }

  refreshProfile(): Observable<OwnerProfile> {
    return this.http.get<OwnerProfile>(`${this.baseUrl}/me`).pipe(
      tap((profile) => {
        localStorage.setItem(USER_KEY, JSON.stringify(profile));
        this._user.set(profile);
      }),
    );
  }

  updateProfile(payload: UpdateOwnerProfilePayload): Observable<OwnerProfile> {
    return this.http.put<OwnerProfile>(`${this.baseUrl}/profile`, payload).pipe(
      tap((profile) => {
        localStorage.setItem(USER_KEY, JSON.stringify(profile));
        this._user.set(profile);
      }),
    );
  }

  changePassword(payload: ChangePasswordPayload): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/change-password`, payload);
  }

  logout(callApi = true): void {
    const token = this.getToken();
    if (callApi && token) {
      this.http.post<void>(`${this.baseUrl}/logout`, {}).subscribe({ error: () => {} });
    }
    this.clearSession();
    void this.router.navigate(['/login']);
  }

  getToken(): string | null {
    return this.hasValidToken() ? localStorage.getItem(TOKEN_KEY) : null;
  }

  clearSession(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(EXPIRES_KEY);
    localStorage.removeItem(USER_KEY);
    this._user.set(null);
  }

  private persistSession(res: AuthResponse): void {
    localStorage.setItem(TOKEN_KEY, res.accessToken);
    localStorage.setItem(EXPIRES_KEY, res.expiresAtUtc);
    localStorage.setItem(USER_KEY, JSON.stringify(res.user));
    this._user.set(res.user);
  }

  private hasValidToken(): boolean {
    const token = localStorage.getItem(TOKEN_KEY);
    const expiresRaw = localStorage.getItem(EXPIRES_KEY);
    if (!token || !expiresRaw) {
      return false;
    }

    const expiresMs = Date.parse(expiresRaw);
    if (Number.isNaN(expiresMs) || Date.now() >= expiresMs) {
      return false;
    }

    return true;
  }

  private loadStoredUser(): OwnerProfile | null {
    if (!this.hasValidToken()) {
      return null;
    }

    const raw = localStorage.getItem(USER_KEY);
    if (!raw) {
      return null;
    }

    try {
      return JSON.parse(raw) as OwnerProfile;
    } catch {
      return null;
    }
  }
}

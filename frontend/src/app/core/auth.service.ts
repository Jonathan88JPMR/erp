import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';

export interface LoginResponse {
  token: string;
  refreshToken: string;
  user: { id: string; username: string; email: string };
  tenants: string[];
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly _token = signal<string | null>(localStorage.getItem('erp.token'));
  readonly isLoggedIn = computed(() => !!this._token());
  readonly payload = computed<Record<string, unknown> | null>(() => {
    const token = this._token();
    if (!token) return null;
    try {
      return JSON.parse(atob(token.split('.')[1]));
    } catch {
      return null;
    }
  });

  /** Permisos del JWT: "*" o lista de códigos "modulo.entidad.accion". */
  readonly permissions = computed<string[]>(() => {
    const claim = this.payload()?.['permission'];
    if (Array.isArray(claim)) return claim as string[];
    if (typeof claim === 'string') return [claim];
    return [];
  });

  get token(): string | null {
    return this._token();
  }

  get refreshToken(): string | null {
    return localStorage.getItem('erp.refresh');
  }

  /** Acceso a un módulo: permiso global "*" o cualquier permiso del prefijo "modulo.". */
  hasModule(module: string): boolean {
    const perms = this.permissions();
    return perms.includes('*') || perms.some((p) => p.startsWith(`${module}.`));
  }

  login(username: string, password: string) {
    return this.http
      .post<LoginResponse>('/identity/api/auth/login', { username, password })
      .pipe(tap((res) => this.storeTokens(res.token, res.refreshToken)));
  }

  refresh() {
    const refreshToken = this.refreshToken;
    return this.http
      .post<LoginResponse>('/identity/api/auth/refresh', { refreshToken })
      .pipe(tap((res) => this.storeTokens(res.token, res.refreshToken)));
  }

  logout(): void {
    const refreshToken = this.refreshToken;
    if (refreshToken) {
      this.http.post('/identity/api/auth/logout', { refreshToken }).subscribe();
    }
    localStorage.removeItem('erp.token');
    localStorage.removeItem('erp.refresh');
    localStorage.removeItem('erp.tenant');
    this._token.set(null);
    this.router.navigate(['/login']);
  }

  private storeTokens(token: string, refreshToken: string): void {
    localStorage.setItem('erp.token', token);
    localStorage.setItem('erp.refresh', refreshToken);
    this._token.set(token);
  }
}

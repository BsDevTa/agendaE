import { HttpClient } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, map, of, switchMap, tap, throwError } from 'rxjs';
import { AuthContextResponse, AuthSession, LoginRequest, LoginResponse } from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly accessTokenKey = 'agendae.accessToken';
  private readonly sessionKey = 'agendae.session';

  readonly user = signal<AuthContextResponse | null>(null);
  readonly session = signal<AuthSession | null>(this.readSession());

  constructor(private readonly http: HttpClient, private readonly router: Router) {}

  login(credentials: LoginRequest): Observable<AuthContextResponse> {
    return this.http.post<LoginResponse>('/api/v1/auth/login', credentials).pipe(
      tap(response => {
        localStorage.setItem(this.accessTokenKey, response.accessToken);
        localStorage.setItem(this.sessionKey, JSON.stringify({ email: credentials.email, tenantId: credentials.tenantId } satisfies AuthSession));
        this.session.set({ email: credentials.email, tenantId: credentials.tenantId });
      }),
      switchMap(() => this.loadCurrentUser()),
      catchError(error => {
        this.clearSession(false);
        return throwError(() => error);
      })
    );
  }

  loadCurrentUser(): Observable<AuthContextResponse> {
    return this.http.get<AuthContextResponse>('/api/v1/auth/me').pipe(
      tap(context => this.user.set(context)),
      catchError(error => {
        this.user.set(null);
        return throwError(() => error);
      })
    );
  }

  ensureSession(): Observable<boolean> {
    if (!this.getAccessToken()) {
      return of(false);
    }

    if (this.user()?.autenticado) {
      return of(true);
    }

    return this.loadCurrentUser().pipe(
      map(context => context.autenticado),
      catchError(() => of(false))
    );
  }

  getAccessToken(): string | null {
    return localStorage.getItem(this.accessTokenKey);
  }

  handleUnauthorized(): void {
    this.clearSession(false);
    if (this.router.url !== '/login') {
      void this.router.navigate(['/login'], { queryParams: { expired: '1' } });
    }
  }

  logout(): void {
    this.clearSession(false);
    void this.router.navigate(['/login']);
  }

  private clearSession(redirect: boolean): void {
    localStorage.removeItem(this.accessTokenKey);
    localStorage.removeItem(this.sessionKey);
    this.session.set(null);
    this.user.set(null);
    if (redirect) {
      void this.router.navigate(['/login']);
    }
  }

  private readSession(): AuthSession | null {
    try {
      const value = localStorage.getItem(this.sessionKey);
      return value ? JSON.parse(value) as AuthSession : null;
    } catch {
      return null;
    }
  }
}

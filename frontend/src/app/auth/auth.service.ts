import { HttpClient } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, map, of, shareReplay, switchMap, tap, throwError } from 'rxjs';
import { AuthContextResponse, AuthSession, LoginRequest, LoginResponse, RefreshTokenRequest } from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly accessTokenKey = 'agendae.accessToken';
  private readonly refreshTokenKey = 'agendae.refreshToken';
  private readonly sessionKey = 'agendae.session';
  private refreshRequest$: Observable<string> | null = null;
  private sessionVersion = 0;

  readonly user = signal<AuthContextResponse | null>(null);
  readonly session = signal<AuthSession | null>(this.readSession());

  constructor(private readonly http: HttpClient, private readonly router: Router) {}

  login(credentials: LoginRequest): Observable<AuthContextResponse> {
    const version = ++this.sessionVersion;
    this.user.set(null);
    return this.http.post<LoginResponse>('/api/v1/auth/login', credentials).pipe(
      tap(response => {
        if (version !== this.sessionVersion) return;
        this.persistirTokens(response);
        localStorage.setItem(this.sessionKey, JSON.stringify({ email: credentials.email, tenantId: credentials.tenantId } satisfies AuthSession));
        this.session.set({ email: credentials.email, tenantId: credentials.tenantId });
      }),
      switchMap(() => version === this.sessionVersion
        ? this.loadCurrentUser()
        : throwError(() => new Error('A sessão foi substituída.'))),
      catchError(error => {
        if (version === this.sessionVersion) this.clearSession(false);
        return throwError(() => error);
      })
    );
  }

  loadCurrentUser(): Observable<AuthContextResponse> {
    const version = this.sessionVersion;
    return this.http.get<AuthContextResponse>('/api/v1/auth/me').pipe(
      tap(context => {
        if (version === this.sessionVersion && this.getAccessToken()) this.user.set(context);
      }),
      catchError(error => {
        if (version === this.sessionVersion) this.user.set(null);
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

  renovarSessao(tokenUsado: string | null): Observable<string> {
    const accessTokenAtual = this.getAccessToken();
    if (tokenUsado && accessTokenAtual && accessTokenAtual !== tokenUsado) {
      return of(accessTokenAtual);
    }
    if (this.refreshRequest$) return this.refreshRequest$;

    const refreshToken = localStorage.getItem(this.refreshTokenKey);
    if (!refreshToken) {
      this.handleUnauthorized();
      return throwError(() => new Error('Refresh token indisponível.'));
    }

    const request: RefreshTokenRequest = { refreshToken };
    this.refreshRequest$ = this.http.post<LoginResponse>('/api/v1/auth/refresh', request).pipe(
      tap(response => this.persistirTokens(response)),
      map(response => response.accessToken),
      catchError(error => {
        this.handleUnauthorized();
        return throwError(() => error);
      }),
      finalize(() => { this.refreshRequest$ = null; }),
      shareReplay({ bufferSize: 1, refCount: false })
    );
    return this.refreshRequest$;
  }

  getCurrentProfile(): string | null {
    const token = this.getAccessToken();
    const payloadPart = token?.split('.')[1];
    if (!payloadPart) return null;

    try {
      const base64 = payloadPart.replace(/-/g, '+').replace(/_/g, '/');
      const padded = base64.padEnd(Math.ceil(base64.length / 4) * 4, '=');
      const payload = JSON.parse(atob(padded)) as { perfil?: unknown };
      return typeof payload.perfil === 'string' ? payload.perfil : null;
    } catch {
      return null;
    }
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
    this.sessionVersion++;
    localStorage.removeItem(this.accessTokenKey);
    localStorage.removeItem(this.refreshTokenKey);
    localStorage.removeItem(this.sessionKey);
    this.session.set(null);
    this.user.set(null);
    if (redirect) {
      void this.router.navigate(['/login']);
    }
  }

  private persistirTokens(tokens: LoginResponse): void {
    localStorage.setItem(this.accessTokenKey, tokens.accessToken);
    localStorage.setItem(this.refreshTokenKey, tokens.refreshToken);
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

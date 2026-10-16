import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const token = auth.getAccessToken();
  const isLoginRequest = request.url.endsWith('/api/v1/auth/login');
  const isRefreshRequest = request.url.endsWith('/api/v1/auth/refresh');
  const isRevokeRequest = request.url.endsWith('/api/v1/auth/revoke');

  const authorizedRequest = token && !isLoginRequest && !isRefreshRequest
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorizedRequest).pipe(
    catchError(error => {
      if (error.status !== 401 || isLoginRequest || isRefreshRequest || isRevokeRequest) {
        return throwError(() => error);
      }

      return auth.renovarSessao(token).pipe(
        switchMap(accessToken => next(request.clone({ setHeaders: { Authorization: `Bearer ${accessToken}` } })).pipe(
          catchError(retryError => {
            if (retryError.status === 401) auth.handleUnauthorized();
            return throwError(() => retryError);
          })
        ))
      );
    })
  );
};

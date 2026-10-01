import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const token = auth.getAccessToken();
  const isLoginRequest = request.url.endsWith('/api/v1/auth/login');

  const authorizedRequest = token && !isLoginRequest
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorizedRequest).pipe(
    catchError(error => {
      if (error.status === 401 && !isLoginRequest) {
        auth.handleUnauthorized();
      }
      return throwError(() => error);
    })
  );
};

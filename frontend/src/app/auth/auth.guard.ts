import { inject } from '@angular/core';
import { CanActivateFn, Router, RouterStateSnapshot } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from './auth.service';

export const authGuard: CanActivateFn = (_route, state: RouterStateSnapshot) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.ensureSession().pipe(
    map(isAuthenticated => {
      if (!isAuthenticated) return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
      return auth.getCurrentProfile() === 'Cliente' ? router.createUrlTree(['/cliente/agenda']) : true;
    })
  );
};

export const clienteGuard: CanActivateFn = (_route, state: RouterStateSnapshot) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.ensureSession().pipe(
    map(isAuthenticated => {
      if (!isAuthenticated) return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
      return auth.getCurrentProfile() === 'Cliente' ? true : router.createUrlTree(['/admin']);
    })
  );
};

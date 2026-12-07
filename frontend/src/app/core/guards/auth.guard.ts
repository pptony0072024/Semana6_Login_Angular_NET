import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';

export const authGuard: CanActivateFn = (_route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return authService.verificarSesionActiva().pipe(
    map((autenticado) => {
      if (autenticado) {
        return true;
      }
      return router.createUrlTree(['/login'], {
        queryParams: { returnUrl: state.url }
      });
    })
  );
};

export const guestGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return authService.verificarSesionActiva().pipe(
    map((autenticado) => {
      if (autenticado) {
        return router.createUrlTree(['/dashboard']);
      }
      return true;
    })
  );
};

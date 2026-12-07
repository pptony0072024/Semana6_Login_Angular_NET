import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

const MUTATING_METHODS = new Set(['POST', 'PUT', 'PATCH', 'DELETE']);

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  let headers = req.headers;

  // Adjuntar cabecera CSRF/XSRF en peticiones mutables leyendo la cookie XSRF-TOKEN
  if (MUTATING_METHODS.has(req.method.toUpperCase())) {
    const xsrfToken = authService.leerCookie('XSRF-TOKEN');
    if (xsrfToken) {
      headers = headers.set('X-XSRF-TOKEN', xsrfToken);
    }
  }

  // Enviar siempre cookies de sesión y antiforgery (withCredentials: true)
  const clonedRequest = req.clone({
    withCredentials: true,
    headers
  });

  return next(clonedRequest).pipe(
    catchError((error: HttpErrorResponse) => {
      const esLogin = req.url.includes('/auth/login');
      const esCheckSesion = req.url.includes('/auth/session');

      if (error.status === 401 && !esLogin && !esCheckSesion) {
        authService.limpiarSesionLocal();
        router.navigate(['/login'], { queryParams: { expired: '1' } });
      }

      return throwError(() => error);
    })
  );
};

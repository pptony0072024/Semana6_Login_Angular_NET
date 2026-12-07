import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService, LOCAL_STORAGE_USER_NAME_KEY } from '../../core/services/auth.service';
import { ApiError } from '../../core/models/auth.models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.css'
})
export class DashboardComponent implements OnInit {
  readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly claveLocalStorage = LOCAL_STORAGE_USER_NAME_KEY;
  readonly cookieNombre = signal<string | null>(null);
  readonly xsrfCookiePresente = signal(false);
  readonly resultadoAccion = signal<string | null>(null);
  readonly tipoResultado = signal<'ok' | 'error' | 'warning'>('ok');
  readonly cerrandoSesion = signal(false);

  ngOnInit(): void {
    this.actualizarLecturaCliente();
  }

  actualizarLecturaCliente(): void {
    this.cookieNombre.set(this.authService.leerCookie('usuario_nombre'));
    this.xsrfCookiePresente.set(Boolean(this.authService.leerCookie('XSRF-TOKEN')));
  }

  validarSesionBackend(): void {
    this.authService.obtenerPerfilProtegido().subscribe({
      next: (res) => {
        this.actualizarLecturaCliente();
        this.tipoResultado.set('ok');
        this.resultadoAccion.set(
          `[200 OK] ${res.mensaje} Usuario: ${res.usuario.nombre} (${res.usuario.rol}). Sesión válida hasta: ${new Date(res.sesionExpiraUtc).toLocaleTimeString()}.`
        );
      },
      error: (err: HttpErrorResponse) => {
        const apiError = err.error as ApiError | undefined;
        this.tipoResultado.set('error');
        this.resultadoAccion.set(`[${err.status}] ${apiError?.message || 'Sesión rechazada por el backend.'}`);
      }
    });
  }

  probarRutaAdmin(): void {
    this.authService.obtenerPanelAdmin().subscribe({
      next: (res) => {
        this.tipoResultado.set('ok');
        this.resultadoAccion.set(`[200 OK] ${res.mensaje} (Rol verificado: ${res.rolVerificado})`);
      },
      error: (err: HttpErrorResponse) => {
        const apiError = err.error as ApiError | undefined;
        this.tipoResultado.set('error');
        this.resultadoAccion.set(`[${err.status}] ${apiError?.message || 'Acceso denegado.'}`);
      }
    });
  }

  simularExpiracionServidor(): void {
    this.authService.simularExpiracionEnServidor().subscribe({
      next: (res) => {
        this.tipoResultado.set('warning');
        this.resultadoAccion.set(
          `${res.mensaje} Observa que localStorage aún contiene "${this.authService.leerNombreLocalStorage()}", pero al pulsar "Validar sesión en backend" el servidor devolverá 401 y te expulsará automáticamente.`
        );
      },
      error: () => {
        this.tipoResultado.set('error');
        this.resultadoAccion.set('No se pudo simular la expiración en el servidor.');
      }
    });
  }

  cerrarSesion(): void {
    this.cerrandoSesion.set(true);
    this.authService.logout().subscribe({
      next: () => {
        this.cerrandoSesion.set(false);
        this.router.navigate(['/login']);
      },
      error: () => {
        this.cerrandoSesion.set(false);
        this.router.navigate(['/login']);
      }
    });
  }
}

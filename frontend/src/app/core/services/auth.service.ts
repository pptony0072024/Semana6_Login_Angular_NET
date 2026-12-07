import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, map, of, switchMap, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AdminPanelResponse,
  LoginRequest,
  LoginResponse,
  PerfilResponse,
  SessionStatusResponse,
  Usuario
} from '../models/auth.models';

export const LOCAL_STORAGE_USER_NAME_KEY = 'usuario_nombre';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = environment.apiUrl;

  // Estado centralizado con Angular Signals
  private readonly _usuario = signal<Usuario | null>(null);
  private readonly _nombreLocal = signal<string | null>(this.leerNombreLocalStorage());
  private readonly _expiraEnUtc = signal<string | null>(null);

  readonly usuario = this._usuario.asReadonly();
  readonly nombreLocal = this._nombreLocal.asReadonly();
  readonly expiraEnUtc = this._expiraEnUtc.asReadonly();
  readonly estaAutenticado = computed(() => this._usuario() !== null);

  obtenerCsrfToken(): Observable<{ token: string }> {
    return this.http.get<{ token: string }>(`${this.apiUrl}/auth/csrf`);
  }

  login(credenciales: LoginRequest): Observable<LoginResponse> {
    // Asegurar token CSRF antes de enviar POST /login
    return this.obtenerCsrfToken().pipe(
      switchMap(() => this.http.post<LoginResponse>(`${this.apiUrl}/auth/login`, credenciales)),
      tap((respuesta) => {
        if (respuesta.autenticado && respuesta.usuario) {
          this.establecerSesionLocal(respuesta.usuario, respuesta.expiraEnUtc);
        }
      })
    );
  }

  /**
   * Valida la sesión real en el backend (.NET Session + SessionRegistry).
   * Si el servidor indica que expiró o no existe, limpia el localStorage.
   */
  validarSesionEnBackend(): Observable<SessionStatusResponse | null> {
    return this.http.get<SessionStatusResponse>(`${this.apiUrl}/auth/session`).pipe(
      tap((estado) => {
        if (estado.autenticado && estado.usuario) {
          this.establecerSesionLocal(estado.usuario, estado.expiraEnUtc ?? null);
        }
      }),
      catchError(() => {
        this.limpiarSesionLocal();
        return of(null);
      })
    );
  }

  verificarSesionActiva(): Observable<boolean> {
    return this.validarSesionEnBackend().pipe(
      map((estado) => estado !== null && estado.autenticado)
    );
  }

  obtenerPerfilProtegido(): Observable<PerfilResponse> {
    return this.http.get<PerfilResponse>(`${this.apiUrl}/perfil`);
  }

  obtenerPanelAdmin(): Observable<AdminPanelResponse> {
    return this.http.get<AdminPanelResponse>(`${this.apiUrl}/perfil/admin`);
  }

  simularExpiracionEnServidor(): Observable<{ mensaje: string }> {
    return this.obtenerCsrfToken().pipe(
      switchMap(() => this.http.post<{ mensaje: string }>(`${this.apiUrl}/auth/expirar-demo`, {}))
    );
  }

  logout(): Observable<{ mensaje: string }> {
    return this.obtenerCsrfToken().pipe(
      switchMap(() => this.http.post<{ mensaje: string }>(`${this.apiUrl}/auth/logout`, {})),
      tap(() => this.limpiarSesionLocal()),
      catchError(() => {
        this.limpiarSesionLocal();
        return of({ mensaje: 'Sesión local limpiada.' });
      })
    );
  }

  establecerSesionLocal(usuario: Usuario, expiraEnUtc: string | null): void {
    this._usuario.set(usuario);
    this._expiraEnUtc.set(expiraEnUtc);
    localStorage.setItem(LOCAL_STORAGE_USER_NAME_KEY, usuario.nombre);
    this._nombreLocal.set(usuario.nombre);
  }

  limpiarSesionLocal(): void {
    this._usuario.set(null);
    this._expiraEnUtc.set(null);
    localStorage.removeItem(LOCAL_STORAGE_USER_NAME_KEY);
    this._nombreLocal.set(null);
  }

  leerNombreLocalStorage(): string | null {
    return localStorage.getItem(LOCAL_STORAGE_USER_NAME_KEY);
  }

  leerCookie(nombre: string): string | null {
    const coincidencias = document.cookie
      .split('; ')
      .find((row) => row.startsWith(`${nombre}=`));
    return coincidencias ? decodeURIComponent(coincidencias.substring(nombre.length + 1)) : null;
  }
}

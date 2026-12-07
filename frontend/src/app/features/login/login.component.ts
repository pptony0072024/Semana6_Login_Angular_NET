import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../core/services/auth.service';
import { ApiError } from '../../core/models/auth.models';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.css'
})
export class LoginComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly cargando = signal(false);
  readonly mostrarClave = signal(false);
  readonly errorMensaje = signal<string | null>(null);
  readonly intentosRestantes = signal<number | null>(null);
  readonly avisoExpiracion = signal(false);

  private returnUrl = '/dashboard';

  readonly formulario = this.fb.nonNullable.group({
    correo: ['', [Validators.required, Validators.email]],
    clave: ['', [Validators.required, Validators.minLength(6)]]
  });

  ngOnInit(): void {
    this.returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') || '/dashboard';
    this.avisoExpiracion.set(this.route.snapshot.queryParamMap.get('expired') === '1');

    // Precargar cookie XSRF-TOKEN al entrar a la vista de login
    this.authService.obtenerCsrfToken().subscribe({ error: () => {} });
  }

  get correoControl() {
    return this.formulario.controls.correo;
  }

  get claveControl() {
    return this.formulario.controls.clave;
  }

  alternarVisibilidadClave(): void {
    this.mostrarClave.update((actual) => !actual);
  }

  cargarCredencialesDemo(tipo: 'admin' | 'estudiante'): void {
    if (tipo === 'admin') {
      this.formulario.setValue({
        correo: 'admin@uniandes.edu.ec',
        clave: 'Admin123!'
      });
    } else {
      this.formulario.setValue({
        correo: 'estudiante@uniandes.edu.ec',
        clave: 'Clave123!'
      });
    }
    this.errorMensaje.set(null);
  }

  onSubmit(): void {
    if (this.formulario.invalid || this.cargando()) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.cargando.set(true);
    this.errorMensaje.set(null);
    this.intentosRestantes.set(null);
    this.avisoExpiracion.set(false);

    this.authService.login(this.formulario.getRawValue()).subscribe({
      next: () => {
        this.cargando.set(false);
        this.router.navigateByUrl(this.returnUrl);
      },
      error: (err: HttpErrorResponse) => {
        this.cargando.set(false);
        const apiError = err.error as ApiError | undefined;

        if (err.status === 0) {
          this.errorMensaje.set('No se pudo conectar con el backend .NET. Verifica que esté ejecutándose en http://localhost:5000.');
        } else if (apiError?.message) {
          this.errorMensaje.set(apiError.message);
          if (typeof apiError.remainingAttempts === 'number') {
            this.intentosRestantes.set(apiError.remainingAttempts);
          }
        } else {
          this.errorMensaje.set('No se pudo iniciar sesión. Intenta nuevamente.');
        }
      }
    });
  }
}

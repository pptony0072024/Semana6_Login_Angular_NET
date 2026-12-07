export interface Usuario {
  id: number;
  nombre: string;
  correo: string;
  rol: string;
}

export interface LoginRequest {
  correo: string;
  clave: string;
}

export interface LoginResponse {
  autenticado: boolean;
  mensaje: string;
  usuario: Usuario;
  expiraEnUtc: string;
}

export interface SessionStatusResponse {
  autenticado: boolean;
  usuario: Usuario;
  cookieNombre?: string;
  iniciadaEnUtc?: string;
  expiraEnUtc?: string;
  mensaje: string;
}

export interface PerfilResponse {
  mensaje: string;
  usuario: Usuario;
  cookieNombre?: string;
  sesionIniciadaUtc: string;
  sesionExpiraUtc: string;
}

export interface AdminPanelResponse {
  mensaje: string;
  rolVerificado: string;
  fechaServidorUtc: string;
}

export interface ApiError {
  code: string;
  message: string;
  remainingAttempts?: number;
  errors?: Record<string, string[]>;
}

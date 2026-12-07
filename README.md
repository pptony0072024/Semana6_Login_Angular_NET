# Login Seguro con Angular y ASP.NET Core (.NET)

Proyecto académico para la asignatura **Aplicaciones Web** (Sexto Nivel – Carrera de Ingeniería de Software, **UNIANDES** – Semana 6, Tarea 1).

Implementa un flujo completo de autenticación (*end-to-end*) con **Angular** en el frontend y **ASP.NET Core Web API (.NET)** en el backend, almacenando el nombre del usuario en **`localStorage`** (y en una cookie no sensible `usuario_nombre`) mientras la **sesión real se valida estrictamente desde el backend** mediante cookies de sesión `HttpOnly`, protección **CSRF/XSRF** y regeneración de identificador de sesión tras el inicio de sesión.

---

## Arquitectura y Seguridad Implementada

### Backend (ASP.NET Core 8 Web API)
- **Arquitectura en capas con Inyección de Dependencias (DI):** `Models`, `DTOs`, `Repositories`, `Services`, `Filters`, `Middleware` y `Controllers`.
- **Variables de sesión en servidor (`HttpContext.Session`)** + registro activo (`ISessionRegistry`) que impide reutilizar sesiones cerradas o sustituidas.
- **Regeneración de sesión tras login:** Al autenticarse, se limpia cualquier sesión previa, se invalida el token de sesión anterior y se genera un nuevo identificador criptográfico (`RandomNumberGenerator`).
- **Cookies seguras:**
  - `.LoginApp.Session`: `HttpOnly = true`, `SameSite = Lax`, `IsEssential = true`, política `Secure` configurable (`SameAsRequest` en desarrollo / `Always` en producción).
  - `usuario_nombre`: cookie auxiliar con el nombre del usuario autenticado (se elimina en el logout).
  - `XSRF-TOKEN` + `.LoginApp.Antiforgery`: protección contra ataques **CSRF/XSRF** validada mediante cabecera `X-XSRF-TOKEN` en operaciones `POST`.
- **Contraseñas cifradas:** Hashing seguro con `PasswordHasher<Usuario>` (PBKDF2) sin almacenar contraseñas en texto plano.
- **Control de reintentos:** Bloqueo temporal tras 5 intentos fallidos consecutivos (`429 Too Many Requests`).
- **Códigos HTTP estandarizados:** `200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `429 Too Many Requests` y manejo global de excepciones (`500`).

### Frontend (Angular Standalone)
- **Estado centralizado** con Angular Signals en `AuthService`.
- **Persistencia controlada:** Guarda el nombre del usuario en `localStorage` (`usuario_nombre`) y lo sincroniza con el estado de sesión del backend.
- **Interceptor HTTP (`authInterceptor`):** Adjunta `withCredentials: true` y la cabecera `X-XSRF-TOKEN` en peticiones mutables; intercepta errores `401` por expiración de sesión, limpia `localStorage` y redirige a `/login?expired=1`.
- **Guards de ruta (`authGuard` y `guestGuard`):** Validan la sesión real contra `GET /api/auth/session` antes de permitir el ingreso a rutas protegidas (`/dashboard`).
- **Formulario Reactivo y UX accesible:** Validaciones en tiempo real, botón de envío deshabilitado mientras el formulario es inválido o está cargando, etiquetas `<label>`, atributos `aria-*` y navegación post-login.
- **Proxy de desarrollo (`proxy.conf.json`):** Enruta `/api` hacia `http://localhost:5000`, garantizando el envío correcto de cookies `SameSite=Lax` y `HttpOnly` en local.

---

## Estructura del Repositorio

```text
Semana6_Login_Angular_NET/
├── .env.example
├── .gitignore
├── README.md
├── backend/
│   ├── LoginApp.sln
│   ├── LoginApp.Api/
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs
│   │   │   └── PerfilController.cs
│   │   ├── DTOs/
│   │   ├── Filters/
│   │   │   ├── RequireRoleAttribute.cs
│   │   │   ├── RequireSessionAttribute.cs
│   │   │   └── ValidateXsrfAttribute.cs
│   │   ├── Middleware/
│   │   │   └── GlobalExceptionMiddleware.cs
│   │   ├── Models/
│   │   ├── Repositories/
│   │   ├── Services/
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   ├── LoginApp.Api.csproj
│   │   └── LoginApp.Api.http
│   └── LoginApp.Tests/
│       ├── AuthServiceTests.cs
│       ├── LoginAttemptServiceTests.cs
│       └── LoginApp.Tests.csproj
├── database/
│   └── login_db.sql
├── docs/
│   └── postman_collection.json
└── frontend/
    ├── angular.json
    ├── package.json
    ├── proxy.conf.json
    ├── tsconfig.json
    ├── tsconfig.app.json
    └── src/
        ├── index.html
        ├── main.ts
        ├── styles.css
        ├── environments/
        └── app/
            ├── app.component.ts
            ├── app.config.ts
            ├── app.routes.ts
            ├── core/
            │   ├── guards/auth.guard.ts
            │   ├── interceptors/auth.interceptor.ts
            │   ├── models/auth.models.ts
            │   └── services/auth.service.ts
            └── features/
                ├── login/
                └── dashboard/
```

---

## Credenciales de Prueba

El backend inicia con dos usuarios precargados (con contraseñas cifradas en memoria mediante `PasswordHasher<Usuario>`):

| Usuario / Correo | Contraseña | Nombre mostrado | Rol | Uso sugerido |
| :--- | :--- | :--- | :--- | :--- |
| `admin@uniandes.edu.ec` | `Admin123!` | `José Antonio Correa` | `admin` | Acceso completo (incluye ruta `GET /api/perfil/admin` -> `200 OK`) |
| `estudiante@uniandes.edu.ec` | `Clave123!` | `Ana Pérez` | `estudiante` | Acceso a `/dashboard`, recibe `403 Forbidden` en ruta de administrador |

*(También se incluye el script `database/login_db.sql` con la estructura de la tabla `usuarios` como referencia para persistencia en MySQL).*

---

## Requisitos Previos

- **.NET SDK 8.0** (o superior; verificar con `dotnet --list-sdks`)
- **Node.js 20+** y **npm 10+** (verificar con `node -v` y `npm -v`)
- **Visual Studio Code** (opcional: extensión *REST Client* para ejecutar `LoginApp.Api.http`)

> **Nota sobre versiones de .NET:** El proyecto apunta a `net8.0`. Si tu equipo solo tiene instalado un SDK superior (por ejemplo `.NET 10`), puedes cambiar `<TargetFramework>net8.0</TargetFramework>` en `LoginApp.Api.csproj` y `LoginApp.Tests.csproj` por tu versión instalada (ej. `net10.0`).

---

## Paso a Paso para Ejecutar el Proyecto

### 1. Ejecutar el Backend (.NET)

Abre una terminal en la carpeta `backend`:

```bash
cd backend
dotnet restore
dotnet run --project LoginApp.Api
```

- La API quedará disponible en: `http://localhost:5000`
- Documentación Swagger UI: `http://localhost:5000/swagger`

### 2. Ejecutar las Pruebas Unitarias (.NET xUnit)

En la carpeta `backend`:

```bash
dotnet test
```

Se ejecutarán las pruebas de autenticación, validación de contraseñas cifradas, control de intentos fallidos y bloqueo temporal.

### 3. Ejecutar el Frontend (Angular)

Abre una **segunda terminal** en la carpeta `frontend`:

```bash
cd frontend
npm install
npm start
```

> Si PowerShell bloquea scripts `npm.ps1` en Windows, ejecuta en esa terminal:
> `Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass`
> y vuelve a correr `npm install` y `npm start`.

- La aplicación abrirá en: `http://localhost:4200`
- Todas las llamadas a `/api/*` se redirigen automáticamente al backend (`http://localhost:5000`) gracias a `proxy.conf.json`.

---

## Cómo Probar Todas las Funcionalidades

1. **Acceso sin sesión:** Intenta entrar directamente a `http://localhost:4200/dashboard`. El `authGuard` consultará al backend (`401`) y te redirigirá a `/login`.
2. **Validación de formulario:** Deja campos vacíos o escribe un correo inválido; el botón **Iniciar sesión** permanecerá deshabilitado con mensajes claros.
3. **Credenciales inválidas y reintentos:** Ingresa una contraseña incorrecta para observar el mensaje `401 Unauthorized` y el contador de intentos restantes (al 5.º intento devuelve `429 Too Many Requests`).
4. **Login exitoso:** Ingresa con `admin@uniandes.edu.ec` / `Admin123!`.
   - En **DevTools > Application > Local Storage**, verifica la clave `usuario_nombre`.
   - En **DevTools > Application > Cookies**, verifica `.LoginApp.Session` (`HttpOnly`), `usuario_nombre` y `XSRF-TOKEN`.
5. **Validación desde el backend y autorización por rol:**
   - En el Dashboard, pulsa **Validar sesión en backend** (`GET /api/auth/session` -> `200 OK`).
   - Pulsa **Probar ruta solo Admin** (`GET /api/perfil/admin` -> `200 OK` con `admin`, `403 Forbidden` con `estudiante`).
   - Pulsa **Simular expiración en servidor** para destruir la sesión solo en .NET mientras `localStorage` sigue intacto; al volver a validar, el backend responderá `401`, el interceptor limpiará `localStorage` y te devolverá a `/login` con aviso de sesión expirada.
6. **Logout:** Pulsa **Cerrar sesión** (`POST /api/auth/logout`). Se limpia `localStorage`, la sesión del servidor y las cookies.

---

## Pruebas con Postman y Archivo `.http`

- **Postman:** Importa `docs/postman_collection.json`. Ejecuta primero la petición `1. Obtener Token CSRF`, que guarda automáticamente la variable `xsrfToken` para los endpoints `POST`.
- **VS Code REST Client:** Abre `backend/LoginApp.Api/LoginApp.Api.http` y ejecuta las solicitudes en orden.

---

## Demo Breve (GIF / Video)

Para completar el artefacto visual de la rúbrica, puedes grabar un clip corto de 20–30 segundos (por ejemplo con **ScreenToGif** o `Win + Alt + R` en Windows) mostrando:
1. Login fallido (`401`) y login exitoso (`200`).
2. Inspección de `localStorage` (`usuario_nombre`) y cookies (`HttpOnly`) en DevTools.
3. Validación de sesión desde el backend y cierre de sesión (`Logout`).

Guarda el archivo en `docs/demo.gif` y se mostrará automáticamente aquí:

![Demo del Login Angular + .NET](docs/demo.gif)

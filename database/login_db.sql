-- Script SQL de referencia (MySQL 8+) para persistencia de usuarios y auditoría de sesiones
CREATE DATABASE IF NOT EXISTS login_uniandes
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;

USE login_uniandes;

CREATE TABLE IF NOT EXISTS usuarios (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    correo      VARCHAR(120) NOT NULL UNIQUE,
    nombre      VARCHAR(100) NOT NULL,
    clave_hash  VARCHAR(255) NOT NULL,
    rol         ENUM('admin', 'estudiante') NOT NULL DEFAULT 'estudiante',
    activo      BOOLEAN NOT NULL DEFAULT TRUE,
    creado_en   DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

-- Nota: Las contraseñas nunca se almacenan en texto plano; el backend .NET utiliza
-- Microsoft.AspNetCore.Identity.PasswordHasher<Usuario> (PBKDF2 con salt aleatorio).

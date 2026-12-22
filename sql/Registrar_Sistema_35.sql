-- SQL Server 2008 R2
-- Base: SQLFATSA.Sistemas_GlobalDB
-- Alta del sistema 35 (Aportes).
-- SOLO DML: INSERT y UPDATE. Lo ejecuta el usuario en SSMS.
-- Aportes solo simula: ningún rol escribe en AfiliacionesDB.

USE Sistemas_GlobalDB;
GO


PRINT '--- 0.a  ¿Ya existe el sistema 35? ---';
SELECT SistemaID, Nombre, Activo
FROM   dbo.Sistemas
WHERE  SistemaID = 35;

PRINT '--- 0.b  Sistemas ya registrados ---';
SELECT s.SistemaID, s.Nombre, s.Activo, COUNT(p.UsuarioID) AS UsuariosConAcceso
FROM   dbo.Sistemas s
LEFT   JOIN dbo.Permisos p ON p.SistemaID = s.SistemaID
GROUP  BY s.SistemaID, s.Nombre, s.Activo
ORDER  BY s.SistemaID;

PRINT '--- 0.c  Buscar tu usuario (EDITAR el CUIL) ---';
DECLARE @MiCuil varchar(11) = '20123456789';   -- <<< PONER TU CUIL

SELECT u.UsuarioID, u.CUIL, u.Username, u.NombreCompleto, u.Activo
FROM   dbo.Usuarios u
WHERE  u.CUIL = @MiCuil;
GO


IF NOT EXISTS (SELECT 1 FROM dbo.Sistemas WHERE SistemaID = 35)
BEGIN
    SET IDENTITY_INSERT dbo.Sistemas ON;

    INSERT INTO dbo.Sistemas (SistemaID, Nombre, Activo)
    VALUES (35, 'Aportes', 1);

    SET IDENTITY_INSERT dbo.Sistemas OFF;

    PRINT 'Sistema 35 creado.';
END
ELSE
BEGIN
    UPDATE dbo.Sistemas
    SET    Nombre = 'Aportes',
           Activo = 1
    WHERE  SistemaID = 35;

    PRINT 'Sistema 35 ya existía. Estado verificado.';
END
GO


IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE NombreRol = 'CONSULTA')
BEGIN
    INSERT INTO dbo.Roles (NombreRol) VALUES ('CONSULTA');
    PRINT 'Rol CONSULTA creado.';
END

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE NombreRol = 'OPERADOR')
BEGIN
    INSERT INTO dbo.Roles (NombreRol) VALUES ('OPERADOR');
    PRINT 'Rol OPERADOR creado.';
END

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE NombreRol = 'ADMIN')
BEGIN
    INSERT INTO dbo.Roles (NombreRol) VALUES ('ADMIN');
    PRINT 'Rol ADMIN creado.';
END
GO


DECLARE @MiCuil varchar(11) = '20123456789';   -- <<< PONER TU CUIL
DECLARE @UsuarioID int;
DECLARE @RolAdmin  int;

SELECT @UsuarioID = UsuarioID FROM dbo.Usuarios WHERE CUIL = @MiCuil AND Activo = 1;
SELECT @RolAdmin  = RolID     FROM dbo.Roles    WHERE NombreRol = 'ADMIN';

IF @UsuarioID IS NULL
BEGIN
    PRINT '*** No se encontró un usuario activo con ese CUIL. Revisar el PASO 0.c. ***';
END
ELSE IF @RolAdmin IS NULL
BEGIN
    PRINT '*** No existe el rol ADMIN. ***';
END
ELSE IF EXISTS (SELECT 1 FROM dbo.Permisos WHERE UsuarioID = @UsuarioID AND SistemaID = 35)
BEGIN
    UPDATE dbo.Permisos
    SET    RolID = @RolAdmin
    WHERE  UsuarioID = @UsuarioID AND SistemaID = 35;

    PRINT 'Ya tenías permiso en el sistema 35: rol actualizado a ADMIN.';
END
ELSE
BEGIN
    INSERT INTO dbo.Permisos (UsuarioID, SistemaID, RolID)
    VALUES (@UsuarioID, 35, @RolAdmin);

    PRINT 'Permiso creado: ADMIN en el sistema 35.';
END
GO


PRINT '--- Sistema ---';
SELECT SistemaID, Nombre, Activo
FROM   dbo.Sistemas
WHERE  SistemaID = 35;

PRINT '--- Usuarios con acceso ---';
SELECT u.UsuarioID, u.CUIL, u.Username, u.NombreCompleto,
       r.NombreRol AS Rol, u.Activo
FROM   dbo.Permisos p
INNER  JOIN dbo.Usuarios u ON u.UsuarioID = p.UsuarioID
INNER  JOIN dbo.Roles    r ON r.RolID     = p.RolID
WHERE  p.SistemaID = 35
ORDER  BY r.NombreRol, u.CUIL;
GO

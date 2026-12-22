-- Tablas de reemplazo de archivos locales (TpTemp, UltRegistro, logs).
-- SQL Server 2008 R2: sin DROP IF EXISTS, FORMAT, CONCAT, STRING_AGG, CREATE OR ALTER.

IF OBJECT_ID(N'dbo.TpTemp', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TpTemp (
        nCuil               decimal(11, 0) NOT NULL,
        nCuit               decimal(11, 0) NOT NULL,
        nSucursal           smallint       NOT NULL,
        nCentro             smallint       NULL,
        nFilial             smallint       NULL,
        sPrimario           char(1)        NULL,
        nClase              tinyint        NULL,
        sUltAporte          char(6)        NULL,
        dFechaIngreso_DATE  datetime       NULL,
        sCodUsuario         varchar(20)    NULL,
        sCodSistProceso     char(6)        NULL
    )
END
GO

IF OBJECT_ID(N'dbo.UltRegistro', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UltRegistro (
        Id      int            NOT NULL,
        TpCuil  decimal(11, 0) NULL,
        TpCuit  decimal(11, 0) NULL,
        DgiCuil decimal(11, 0) NULL,
        DgiCuit decimal(11, 0) NULL,
        CONSTRAINT PK_UltRegistro PRIMARY KEY (Id)
    )
END
GO

IF OBJECT_ID(N'dbo.LogProcesoAportes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LogProcesoAportes (
        Id           int            NOT NULL IDENTITY(1, 1),
        dFecha       datetime       NOT NULL,
        sCodProceso  char(6)        NULL,
        nCuil        decimal(11, 0) NULL,
        nSituacion   smallint       NULL,
        sPeriodo     char(6)        NULL,
        sTexto       varchar(500)   NULL
    )
END
GO

IF OBJECT_ID(N'dbo.BajasDesempleados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BajasDesempleados (
        nCuil      decimal(11, 0) NOT NULL,
        nOrden     smallint       NOT NULL,
        nTipoDoc   smallint       NULL,
        nNroDoc    decimal(11, 0) NULL,
        dFechaBaja datetime       NULL
    )
END
GO

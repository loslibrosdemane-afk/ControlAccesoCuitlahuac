-- ============================================================================
-- SCRIPT T-SQL PARA MICROSOFT SQL SERVER
-- ============================================================================
IF DB_ID('BachilleratoCuitlahuacDB') IS NULL
BEGIN
    CREATE DATABASE BachilleratoCuitlahuacDB;
END
GO

USE BachilleratoCuitlahuacDB;
GO

IF OBJECT_ID('dbo.Departamentos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Departamentos (
        DepartamentoId INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(100) NOT NULL,
        Edificio NVARCHAR(100) NOT NULL
    );

    INSERT INTO dbo.Departamentos (Nombre, Edificio) VALUES
    ('Ciencias Exactas', 'Edificio A'),
    ('Humanidades y Artes', 'Edificio B'),
    ('Dirección y Control Escolar', 'Edificio Administrativo');
END
GO

IF OBJECT_ID('dbo.Personas', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Personas (
        PersonaId INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(150) NOT NULL,
        MatriculaOCurp NVARCHAR(50) NOT NULL UNIQUE,
        TipoPersona NVARCHAR(50) NOT NULL,
        DatoEspecifico NVARCHAR(100) NOT NULL,
        DepartamentoId INT NOT NULL,
        CONSTRAINT FK_Personas_Departamentos FOREIGN KEY (DepartamentoId)
            REFERENCES dbo.Departamentos(DepartamentoId) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID('dbo.RegistrosAcceso', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegistrosAcceso (
        RegistroId INT IDENTITY(1,1) PRIMARY KEY,
        PersonaId INT NOT NULL,
        FechaHora DATETIME2 NOT NULL,
        TipoMovimiento NVARCHAR(30) NOT NULL,
        Observaciones NVARCHAR(250) NULL,
        CONSTRAINT FK_RegistrosAcceso_Personas FOREIGN KEY (PersonaId)
            REFERENCES dbo.Personas(PersonaId) ON DELETE CASCADE
    );
END
GO

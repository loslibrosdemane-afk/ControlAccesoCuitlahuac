-- ============================================================================
-- SCRIPT SQLITE (Motor Local)
-- ============================================================================
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Departamentos (
    DepartamentoId INTEGER PRIMARY KEY AUTOINCREMENT,
    Nombre TEXT NOT NULL,
    Edificio TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Personas (
    PersonaId INTEGER PRIMARY KEY AUTOINCREMENT,
    Nombre TEXT NOT NULL,
    MatriculaOCurp TEXT NOT NULL UNIQUE,
    TipoPersona TEXT NOT NULL,
    DatoEspecifico TEXT NOT NULL,
    DepartamentoId INTEGER NOT NULL,
    FOREIGN KEY (DepartamentoId) REFERENCES Departamentos(DepartamentoId) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS RegistrosAcceso (
    RegistroId INTEGER PRIMARY KEY AUTOINCREMENT,
    PersonaId INTEGER NOT NULL,
    FechaHora DATETIME NOT NULL,
    TipoMovimiento TEXT NOT NULL,
    Observaciones TEXT,
    FOREIGN KEY (PersonaId) REFERENCES Personas(PersonaId) ON DELETE CASCADE
);

INSERT OR IGNORE INTO Departamentos (DepartamentoId, Nombre, Edificio) VALUES 
(1, 'Ciencias Exactas', 'Edificio A'),
(2, 'Humanidades y Artes', 'Edificio B'),
(3, 'Dirección y Control Escolar', 'Edificio Administrativo');

using System.Data.Common;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using ControlAccesoCuitlahuac.Models;

namespace ControlAccesoCuitlahuac.Services;

public enum MotorBaseDatos
{
    SQLite,
    SqlServer
}

public class DatabaseService
{
    private string _sqliteConnectionString = string.Empty;
    private string _sqlServerConnectionString = string.Empty;
    private MotorBaseDatos _motorActual = MotorBaseDatos.SQLite;
    private bool _configCargada = false;
    private bool _sqliteInicializado = false;
    private bool _sqlServerInicializado = false;

    public MotorBaseDatos MotorActual => _motorActual;
    public string SqlServerConnectionString => _sqlServerConnectionString;

    private async Task CargarConfiguracionAsync()
    {
        if (_configCargada) return;

        using var stream = await FileSystem.OpenAppPackageFileAsync("appsettings.json");
        using var reader = new StreamReader(stream);
        var jsonContent = await reader.ReadToEndAsync();

        using var doc = JsonDocument.Parse(jsonContent);
        var dbConfig = doc.RootElement.GetProperty("DatabaseConfig");

        var dbFileName = dbConfig.TryGetProperty("DbFileName", out var fProp)
            ? fProp.GetString() ?? "bachillerato_cuitlahuac.db3"
            : "bachillerato_cuitlahuac.db3";

        var dbPath = Path.Combine(FileSystem.AppDataDirectory, dbFileName);
        _sqliteConnectionString = $"Data Source={dbPath}";

        // Leer cadena de SQL Server guardada en Preferences o tomar la de appsettings.json
        var defaultSqlServer = dbConfig.TryGetProperty("SqlServerConnectionString", out var sProp)
            ? sProp.GetString() ?? "Server=localhost;Database=BachilleratoCuitlahuacDB;Trusted_Connection=True;TrustServerCertificate=True;"
            : "Server=localhost;Database=BachilleratoCuitlahuacDB;Trusted_Connection=True;TrustServerCertificate=True;";

        _sqlServerConnectionString = Preferences.Default.Get("SqlServerConnStr", defaultSqlServer);

        var savedProvider = Preferences.Default.Get("DbProvider",
            dbConfig.TryGetProperty("Provider", out var pProp) ? pProp.GetString() ?? "SQLite" : "SQLite");

        _motorActual = savedProvider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase)
            ? MotorBaseDatos.SqlServer
            : MotorBaseDatos.SQLite;

        _configCargada = true;
    }

    public async Task ConfigurarConexionAsync(MotorBaseDatos nuevoMotor, string? nuevaCadenaSqlServer = null)
    {
        await CargarConfiguracionAsync();

        if (!string.IsNullOrWhiteSpace(nuevaCadenaSqlServer))
        {
            _sqlServerConnectionString = nuevaCadenaSqlServer.Trim();
            Preferences.Default.Set("SqlServerConnStr", _sqlServerConnectionString);
            _sqlServerInicializado = false;
        }

        _motorActual = nuevoMotor;
        Preferences.Default.Set("DbProvider", nuevoMotor.ToString());

        await InicializarAsync();
    }

    public async Task<(bool Exito, string Mensaje)> ProbarYCrearSqlServerAsync(string connectionString)
    {
        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString);
            string targetDb = string.IsNullOrWhiteSpace(builder.InitialCatalog)
                ? "BachilleratoCuitlahuacDB"
                : builder.InitialCatalog;

            // Conectar primero a 'master' para crear la BD si no existe
            var masterBuilder = new SqlConnectionStringBuilder(connectionString)
            {
                InitialCatalog = "master"
            };

            using (var masterConn = new SqlConnection(masterBuilder.ConnectionString))
            {
                await masterConn.OpenAsync();
                using var createDbCmd = masterConn.CreateCommand();
                createDbCmd.CommandText = $@"
                    IF DB_ID(N'{targetDb.Replace("'", "''")}') IS NULL
                    BEGIN
                        CREATE DATABASE [{targetDb.Replace("]", "]]")}];
                    END";
                await createDbCmd.ExecuteNonQueryAsync();
            }

            // Conectar a la BD destino y crear tablas + datos semilla
            builder.InitialCatalog = targetDb;
            await InicializarEsquemaSqlServerAsync(builder.ConnectionString);

            return (true, $"Conexión exitosa a SQL Server ({builder.DataSource} / {targetDb}). Tablas verificadas.");
        }
        catch (Exception ex)
        {
            return (false, $"Error conectando a SQL Server: {ex.Message}");
        }
    }

    private async Task InicializarEsquemaSqlServerAsync(string connStr)
    {
        using var connection = new SqlConnection(connStr);
        await connection.OpenAsync();

        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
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
            END";
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task InicializarAsync()
    {
        await CargarConfiguracionAsync();

        if (_motorActual == MotorBaseDatos.SQLite)
        {
            if (_sqliteInicializado) return;

            using var connection = new SqliteConnection(_sqliteConnectionString);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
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
                    FechaHora TEXT NOT NULL,
                    TipoMovimiento TEXT NOT NULL,
                    Observaciones TEXT,
                    FOREIGN KEY (PersonaId) REFERENCES Personas(PersonaId) ON DELETE CASCADE
                );
                INSERT OR IGNORE INTO Departamentos (DepartamentoId, Nombre, Edificio) VALUES 
                (1, 'Ciencias Exactas', 'Edificio A'),
                (2, 'Humanidades y Artes', 'Edificio B'),
                (3, 'Dirección y Control Escolar', 'Edificio Administrativo');
            ";
            await cmd.ExecuteNonQueryAsync();
            _sqliteInicializado = true;
        }
        else
        {
            if (_sqlServerInicializado) return;
            var res = await ProbarYCrearSqlServerAsync(_sqlServerConnectionString);
            if (!res.Exito)
                throw new InvalidOperationException(res.Mensaje);
            _sqlServerInicializado = true;
        }
    }

    private DbConnection CrearConexion()
    {
        return _motorActual == MotorBaseDatos.SqlServer
            ? new SqlConnection(_sqlServerConnectionString)
            : new SqliteConnection(_sqliteConnectionString);
    }

    private static void AddParam(DbCommand cmd, string name, object? value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(p);
    }

    public async Task<int> CrearPersonaAsync(PersonaBase persona)
    {
        await InicializarAsync();
        using var connection = CrearConexion();
        await connection.OpenAsync();

        string datoEsp = persona switch
        {
            Alumno a => a.Semestre.ToString(),
            Docente d => d.Academia,
            Administrativo adm => adm.Puesto,
            _ => "General"
        };

        using var cmd = connection.CreateCommand();
        cmd.CommandText = _motorActual == MotorBaseDatos.SqlServer
            ? @"INSERT INTO Personas (Nombre, MatriculaOCurp, TipoPersona, DatoEspecifico, DepartamentoId)
                OUTPUT INSERTED.PersonaId
                VALUES (@nombre, @id, @tipo, @dato, @deptoId);"
            : @"INSERT INTO Personas (Nombre, MatriculaOCurp, TipoPersona, DatoEspecifico, DepartamentoId)
                VALUES (@nombre, @id, @tipo, @dato, @deptoId);
                SELECT last_insert_rowid();";

        AddParam(cmd, "@nombre", persona.Nombre);
        AddParam(cmd, "@id", persona.Identificador);
        AddParam(cmd, "@tipo", persona.Rol);
        AddParam(cmd, "@dato", datoEsp);
        AddParam(cmd, "@deptoId", persona.DepartamentoId);

        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task RegistrarAccesoAsync(int personaId, string tipoMovimiento, string obs)
    {
        await InicializarAsync();
        using var connection = CrearConexion();
        await connection.OpenAsync();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO RegistrosAcceso (PersonaId, FechaHora, TipoMovimiento, Observaciones)
            VALUES (@pid, @fecha, @mov, @obs);";

        AddParam(cmd, "@pid", personaId);
        AddParam(cmd, "@fecha", _motorActual == MotorBaseDatos.SqlServer
            ? DateTime.Now
            : DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        AddParam(cmd, "@mov", tipoMovimiento);
        AddParam(cmd, "@obs", obs);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<PersonaBase>> ObtenerTodasPersonasAsync()
    {
        await InicializarAsync();
        var lista = new List<PersonaBase>();

        using var connection = CrearConexion();
        await connection.OpenAsync();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT PersonaId, Nombre, MatriculaOCurp, TipoPersona, DatoEspecifico, DepartamentoId FROM Personas;";

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            int id = reader.GetInt32(0);
            string nombre = reader.GetString(1);
            string clave = reader.GetString(2);
            string tipo = reader.GetString(3);
            string dato = reader.GetString(4);
            int deptoId = reader.GetInt32(5);

            PersonaBase p = tipo switch
            {
                "Alumno" => new Alumno { Semestre = int.TryParse(dato, out int s) ? s : 1 },
                "Docente" => new Docente { Academia = dato },
                _ => new Administrativo { Puesto = dato }
            };

            p.Id = id;
            p.Nombre = nombre;
            p.Identificador = clave;
            p.DepartamentoId = deptoId;
            lista.Add(p);
        }
        return lista;
    }

    public async Task<PersonaBase?> ObtenerPersonaPorIdAsync(int personaId)
    {
        await InicializarAsync();
        using var connection = CrearConexion();
        await connection.OpenAsync();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT PersonaId, Nombre, MatriculaOCurp, TipoPersona, DatoEspecifico, DepartamentoId FROM Personas WHERE PersonaId = @id;";
        AddParam(cmd, "@id", personaId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            int id = reader.GetInt32(0);
            string nombre = reader.GetString(1);
            string clave = reader.GetString(2);
            string tipo = reader.GetString(3);
            string dato = reader.GetString(4);
            int deptoId = reader.GetInt32(5);

            PersonaBase p = tipo switch
            {
                "Alumno" => new Alumno { Semestre = int.TryParse(dato, out int s) ? s : 1 },
                "Docente" => new Docente { Academia = dato },
                _ => new Administrativo { Puesto = dato }
            };

            p.Id = id;
            p.Nombre = nombre;
            p.Identificador = clave;
            p.DepartamentoId = deptoId;
            return p;
        }
        return null;
    }

    public async Task ActualizarPersonaAsync(PersonaBase persona)
    {
        await InicializarAsync();
        using var connection = CrearConexion();
        await connection.OpenAsync();

        string datoEsp = persona switch
        {
            Alumno a => a.Semestre.ToString(),
            Docente d => d.Academia,
            Administrativo adm => adm.Puesto,
            _ => "General"
        };

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            UPDATE Personas 
            SET Nombre = @nombre, MatriculaOCurp = @clave, DatoEspecifico = @dato, DepartamentoId = @depto 
            WHERE PersonaId = @id;";
        AddParam(cmd, "@nombre", persona.Nombre);
        AddParam(cmd, "@clave", persona.Identificador);
        AddParam(cmd, "@dato", datoEsp);
        AddParam(cmd, "@depto", persona.DepartamentoId);
        AddParam(cmd, "@id", persona.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task EliminarPersonaAsync(int personaId)
    {
        await InicializarAsync();
        using var connection = CrearConexion();
        await connection.OpenAsync();

        if (_motorActual == MotorBaseDatos.SQLite)
        {
            using var pragmaCmd = connection.CreateCommand();
            pragmaCmd.CommandText = "PRAGMA foreign_keys = ON;";
            await pragmaCmd.ExecuteNonQueryAsync();
        }

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Personas WHERE PersonaId = @id;";
        AddParam(cmd, "@id", personaId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<ReporteAccesoJoinDto>> ObtenerBitacoraCompletaJoinAsync()
    {
        await InicializarAsync();
        var resultados = new List<ReporteAccesoJoinDto>();

        using var connection = CrearConexion();
        await connection.OpenAsync();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT p.Nombre, p.TipoPersona, d.Nombre AS Depto, d.Edificio, r.FechaHora, r.TipoMovimiento
            FROM RegistrosAcceso r
            INNER JOIN Personas p ON r.PersonaId = p.PersonaId
            INNER JOIN Departamentos d ON p.DepartamentoId = d.DepartamentoId
            ORDER BY r.FechaHora DESC;";

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            string fechaStr = reader.GetValue(4) is DateTime dt
                ? dt.ToString("yyyy-MM-dd HH:mm:ss")
                : reader.GetValue(4)?.ToString() ?? string.Empty;

            resultados.Add(new ReporteAccesoJoinDto
            {
                NombrePersona = reader.GetString(0),
                Rol = reader.GetString(1),
                NombreDepartamento = reader.GetString(2),
                Edificio = reader.GetString(3),
                FechaHoraFormateada = fechaStr,
                TipoMovimiento = reader.GetString(5)
            });
        }
        return resultados;
    }

    public async Task<List<ResumenDepartamentoJoinDto>> ObtenerEstadisticasPorDepartamentoJoinAsync()
    {
        await InicializarAsync();
        var resultados = new List<ResumenDepartamentoJoinDto>();

        using var connection = CrearConexion();
        await connection.OpenAsync();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT d.Nombre, d.Edificio, COUNT(DISTINCT p.PersonaId) AS TotalPersonas, COUNT(r.RegistroId) AS TotalAccesos
            FROM Departamentos d
            LEFT JOIN Personas p ON d.DepartamentoId = p.DepartamentoId
            LEFT JOIN RegistrosAcceso r ON p.PersonaId = r.PersonaId
            GROUP BY d.DepartamentoId, d.Nombre, d.Edificio;";

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            resultados.Add(new ResumenDepartamentoJoinDto
            {
                Departamento = reader.GetString(0),
                Edificio = reader.GetString(1),
                TotalPersonasRegistradas = reader.GetInt32(2),
                TotalEntradasHoy = reader.GetInt32(3)
            });
        }
        return resultados;
    }
}

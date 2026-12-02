using System.Windows.Input;
using ControlAccesoCuitlahuac.Services;

namespace ControlAccesoCuitlahuac.ViewModels;

public class ConfiguracionDbViewModel : BaseViewModel
{
    private readonly DatabaseService _dbService;

    private string _motorSeleccionado = "SQLite";
    public string MotorSeleccionado
    {
        get => _motorSeleccionado;
        set
        {
            if (SetProperty(ref _motorSeleccionado, value))
                OnPropertyChanged(nameof(EsSqlServer));
        }
    }

    public bool EsSqlServer => MotorSeleccionado == "SqlServer";

    private string _servidor = "localhost";
    public string Servidor { get => _servidor; set { SetProperty(ref _servidor, value); ConstruirCadena(); } }

    private string _baseDatos = "BachilleratoCuitlahuacDB";
    public string BaseDatos { get => _baseDatos; set { SetProperty(ref _baseDatos, value); ConstruirCadena(); } }

    private bool _usarAutenticacionWindows = true;
    public bool UsarAutenticacionWindows
    {
        get => _usarAutenticacionWindows;
        set
        {
            if (SetProperty(ref _usarAutenticacionWindows, value))
            {
                OnPropertyChanged(nameof(UsarAutenticacionSql));
                ConstruirCadena();
            }
        }
    }

    public bool UsarAutenticacionSql => !UsarAutenticacionWindows;

    private string _usuarioSql = "sa";
    public string UsuarioSql { get => _usuarioSql; set { SetProperty(ref _usuarioSql, value); ConstruirCadena(); } }

    private string _passwordSql = string.Empty;
    public string PasswordSql { get => _passwordSql; set { SetProperty(ref _passwordSql, value); ConstruirCadena(); } }

    private string _cadenaConexion = string.Empty;
    public string CadenaConexion { get => _cadenaConexion; set => SetProperty(ref _cadenaConexion, value); }

    private string _mensajeEstado = "Configure el motor de base de datos deseado.";
    public string MensajeEstado { get => _mensajeEstado; set => SetProperty(ref _mensajeEstado, value); }

    public ICommand ProbarConexionCommand { get; }
    public ICommand GuardarYActivarCommand { get; }
    public ICommand VolverCommand { get; }

    public ConfiguracionDbViewModel(DatabaseService dbService)
    {
        _dbService = dbService;
        ProbarConexionCommand = new Command(async () => await ProbarConexionAsync());
        GuardarYActivarCommand = new Command(async () => await GuardarYActivarAsync());
        VolverCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
    }

    public async Task InicializarVistaAsync()
    {
        await _dbService.InicializarAsync();
        MotorSeleccionado = _dbService.MotorActual.ToString();
        CadenaConexion = _dbService.SqlServerConnectionString;
    }

    private void ConstruirCadena()
    {
        if (UsarAutenticacionWindows)
        {
            CadenaConexion = $"Server={Servidor};Database={BaseDatos};Trusted_Connection=True;TrustServerCertificate=True;";
        }
        else
        {
            CadenaConexion = $"Server={Servidor};Database={BaseDatos};User Id={UsuarioSql};Password={PasswordSql};TrustServerCertificate=True;";
        }
    }

    private async Task ProbarConexionAsync()
    {
        if (MotorSeleccionado == "SQLite")
        {
            MensajeEstado = "SQLite local listo y operativo.";
            return;
        }

        MensajeEstado = "Conectando a SQL Server y verificando base de datos/tablas...";
        var resultado = await _dbService.ProbarYCrearSqlServerAsync(CadenaConexion);
        MensajeEstado = resultado.Mensaje;
        await Shell.Current.DisplayAlertAsync(resultado.Exito ? "Conexión Exitosa" : "Error de Conexión", resultado.Mensaje, "OK");
    }

    private async Task GuardarYActivarAsync()
    {
        try
        {
            var motor = MotorSeleccionado == "SqlServer"
                ? MotorBaseDatos.SqlServer
                : MotorBaseDatos.SQLite;

            await _dbService.ConfigurarConexionAsync(motor, CadenaConexion);
            await Shell.Current.DisplayAlertAsync("Configuración Guardada", $"Motor activo: {motor}", "OK");
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error al activar motor", ex.Message, "OK");
        }
    }
}

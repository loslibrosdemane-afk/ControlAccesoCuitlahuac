using System.Collections.ObjectModel;
using System.Windows.Input;
using ControlAccesoCuitlahuac.Generics;
using ControlAccesoCuitlahuac.Models;
using ControlAccesoCuitlahuac.Services;

namespace ControlAccesoCuitlahuac.ViewModels;

public class ControlAccesoViewModel : BaseViewModel
{
    private readonly DatabaseService _dbService;
    private CancellationTokenSource? _cts;

    private readonly object _lockContador = new();
    private int _totalAccesosProcesadosSesion = 0;

    public ObservableCollection<PersonaBase> ComunidadEscolar { get; } = new();
    private readonly GestorMemoria<Alumno> _cacheAlumnos = new();

    private string _nombreInput = string.Empty;
    public string NombreInput { get => _nombreInput; set => SetProperty(ref _nombreInput, value); }

    private string _claveInput = string.Empty;
    public string ClaveInput { get => _claveInput; set => SetProperty(ref _claveInput, value); }

    private string _rolSeleccionado = "Alumno";
    public string RolSeleccionado { get => _rolSeleccionado; set => SetProperty(ref _rolSeleccionado, value); }

    private string _datoExtraInput = "1";
    public string DatoExtraInput { get => _datoExtraInput; set => SetProperty(ref _datoExtraInput, value); }

    private double _progresoSincronizacion;
    public double ProgresoSincronizacion { get => _progresoSincronizacion; set => SetProperty(ref _progresoSincronizacion, value); }

    private string _estadoOperacion = "Listo - Bachillerato Cuitláhuac";
    public string EstadoOperacion { get => _estadoOperacion; set => SetProperty(ref _estadoOperacion, value); }

    private string _motorActivoTexto = "Motor: SQLite";
    public string MotorActivoTexto { get => _motorActivoTexto; set => SetProperty(ref _motorActivoTexto, value); }

    private bool _estaOcupado;
    public bool EstaOcupado { get => _estaOcupado; set => SetProperty(ref _estaOcupado, value); }

    public ICommand CargarDatosCommand { get; }
    public ICommand RegistrarPersonaCommand { get; }
    public ICommand RegistrarEntradaCommand { get; }
    public ICommand SincronizarMasivoCommand { get; }
    public ICommand CancelarOperacionCommand { get; }
    public ICommand IrADetalleCommand { get; }
    public ICommand EliminarDirectoCommand { get; }
    public ICommand IrAReportesCommand { get; }
    public ICommand IrAConfigSqlServerCommand { get; }

    public ControlAccesoViewModel(DatabaseService dbService)
    {
        _dbService = dbService;

        CargarDatosCommand = new Command(async () => await CargarPersonasAsync());
        RegistrarPersonaCommand = new Command(async () => await CrearNuevaPersonaAsync());
        RegistrarEntradaCommand = new Command<PersonaBase>(async (p) => await MarcarEntradaAsync(p));
        SincronizarMasivoCommand = new Command(async () => await EjecutarAuditoriaLargaAsync());
        CancelarOperacionCommand = new Command(() => _cts?.Cancel());
        IrADetalleCommand = new Command<PersonaBase>(async (p) => await NavegarADetalleAsync(p));
        EliminarDirectoCommand = new Command<PersonaBase>(async (p) => await EliminarPersonaDirectoAsync(p));
        IrAReportesCommand = new Command(async () => await Shell.Current.GoToAsync("ReportesPage"));
        IrAConfigSqlServerCommand = new Command(async () => await Shell.Current.GoToAsync("ConfiguracionDbPage"));
    }

    public async Task CargarPersonasAsync()
    {
        try
        {
            var lista = await _dbService.ObtenerTodasPersonasAsync();
            MotorActivoTexto = $"Base de Datos Activa: {_dbService.MotorActual}";
            ComunidadEscolar.Clear();

            foreach (var persona in lista)
            {
                ComunidadEscolar.Add(persona);
                if (persona is Alumno al) _cacheAlumnos.Agregar(al);
            }

            foreach (PersonaBase p in ComunidadEscolar)
            {
                string credencial = p.ObtenerCredencialFormateada();
                string pase = p.GenerarPaseAcceso();
                System.Diagnostics.Debug.WriteLine($"{credencial} -> {pase}");
            }
        }
        catch (Exception ex)
        {
            MotorActivoTexto = $"Error de conexión ({_dbService.MotorActual})";
            EstadoOperacion = ex.Message;
        }
    }

    private async Task CrearNuevaPersonaAsync()
    {
        try
        {
            PersonaBase nuevaPersona = RolSeleccionado switch
            {
                "Alumno" => new Alumno { Semestre = int.Parse(DatoExtraInput) },
                "Docente" => new Docente { Academia = DatoExtraInput },
                _ => new Administrativo { Puesto = DatoExtraInput }
            };

            nuevaPersona.Nombre = NombreInput;
            nuevaPersona.Identificador = ClaveInput;
            nuevaPersona.DepartamentoId = RolSeleccionado == "Administrativo" ? 3 : 1;

            string logTipo1 = UtilidadesAuditoria.FormatearEtiquetaSistema(nuevaPersona, "ALTA_PERSONA");
            string logTipo2 = UtilidadesAuditoria.FormatearEtiquetaSistema(DateTime.Now, "TIMESTAMP");
            EstadoOperacion = $"{logTipo1} | {logTipo2}";

            int idGenerado = await _dbService.CrearPersonaAsync(nuevaPersona);
            nuevaPersona.Id = idGenerado;
            ComunidadEscolar.Add(nuevaPersona);

            NombreInput = string.Empty;
            ClaveInput = string.Empty;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error de Validación", ex.Message, "OK");
        }
    }

    private async Task MarcarEntradaAsync(PersonaBase persona)
    {
        if (persona == null) return;

        if (!persona.ValidarHorarioPermitido(DateTime.Now))
        {
            await Shell.Current.DisplayAlertAsync("Acceso Denegado", $"Horario no permitido para {persona.Rol}", "OK");
            return;
        }

        await _dbService.RegistrarAccesoAsync(persona.Id, "ENTRADA", persona.GenerarPaseAcceso());

        int totalActual;
        lock (_lockContador)
        {
            _totalAccesosProcesadosSesion++;
            totalActual = _totalAccesosProcesadosSesion;
        }

        EstadoOperacion = $"Entrada registrada en {_dbService.MotorActual}: {persona.Nombre}. Total sesión: {totalActual}";
    }

    private async Task EliminarPersonaDirectoAsync(PersonaBase persona)
    {
        if (persona == null) return;

        bool confirmar = await Shell.Current.DisplayAlertAsync(
            "Confirmar Eliminación",
            $"¿Deseas eliminar a {persona.Nombre} ({persona.Identificador}) y sus registros de acceso?",
            "Sí, eliminar",
            "Cancelar");

        if (!confirmar) return;

        try
        {
            await _dbService.EliminarPersonaAsync(persona.Id);
            ComunidadEscolar.Remove(persona);
            EstadoOperacion = $"Registro eliminado: {persona.Nombre}";
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error al eliminar", ex.Message, "OK");
        }
    }

    private async Task EjecutarAuditoriaLargaAsync()
    {
        if (EstaOcupado) return;

        EstaOcupado = true;
        ProgresoSincronizacion = 0;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        IProgress<double> progress = new Progress<double>(valor =>
        {
            ProgresoSincronizacion = valor;
        });

        try
        {
            await Task.Run(async () =>
            {
                int totalPasos = 20;
                for (int i = 1; i <= totalPasos; i++)
                {
                    token.ThrowIfCancellationRequested();
                    await Task.Delay(250, token);

                    lock (_lockContador)
                    {
                        _totalAccesosProcesadosSesion++;
                    }

                    double porcentaje = (double)i / totalPasos;
                    progress.Report(porcentaje);

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        EstadoOperacion = $"Auditando registros... {(int)(porcentaje * 100)}%";
                    });
                }
            }, token);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                EstadoOperacion = "Auditoría completada con éxito.";
            });
        }
        catch (OperationCanceledException)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                EstadoOperacion = "Operación cancelada por el usuario.";
                ProgresoSincronizacion = 0;
            });
        }
        finally
        {
            EstaOcupado = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private async Task NavegarADetalleAsync(PersonaBase persona)
    {
        if (persona == null) return;

        try
        {
            await Shell.Current.GoToAsync($"DetallePersonaPage?PersonaId={persona.Id}");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error de navegación", ex.Message, "OK");
        }
    }
}

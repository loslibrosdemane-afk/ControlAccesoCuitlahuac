using System.Windows.Input;
using ControlAccesoCuitlahuac.Models;
using ControlAccesoCuitlahuac.Services;

namespace ControlAccesoCuitlahuac.ViewModels;

[QueryProperty(nameof(PersonaId), "PersonaId")]
public class DetallePersonaViewModel : BaseViewModel
{
    private readonly DatabaseService _dbService;
    private PersonaBase? _persona;
    private int _personaId;

    public int PersonaId
    {
        get => _personaId;
        set
        {
            _personaId = value;
            _ = CargarPersonaAsync(value);
        }
    }

    public PersonaBase? Persona
    {
        get => _persona;
        set
        {
            SetProperty(ref _persona, value);
            if (value != null)
            {
                NombreEdit = value.Nombre;
                ClaveEdit = value.Identificador;
                DetallePolimorfico = value.ObtenerDetalleEspecifico();
                PaseGenerado = value.GenerarPaseAcceso();

                switch (value)
                {
                    case Alumno a:
                        EtiquetaDatoEspecifico = "Semestre (1 a 6):";
                        DatoEspecificoEdit = a.Semestre.ToString();
                        break;
                    case Docente d:
                        EtiquetaDatoEspecifico = "Academia:";
                        DatoEspecificoEdit = d.Academia;
                        break;
                    case Administrativo adm:
                        EtiquetaDatoEspecifico = "Puesto:";
                        DatoEspecificoEdit = adm.Puesto;
                        break;
                }
            }
        }
    }

    private string _nombreEdit = string.Empty;
    public string NombreEdit { get => _nombreEdit; set => SetProperty(ref _nombreEdit, value); }

    private string _claveEdit = string.Empty;
    public string ClaveEdit { get => _claveEdit; set => SetProperty(ref _claveEdit, value); }

    private string _etiquetaDatoEspecifico = "Dato Específico:";
    public string EtiquetaDatoEspecifico { get => _etiquetaDatoEspecifico; set => SetProperty(ref _etiquetaDatoEspecifico, value); }

    private string _datoEspecificoEdit = string.Empty;
    public string DatoEspecificoEdit { get => _datoEspecificoEdit; set => SetProperty(ref _datoEspecificoEdit, value); }

    private string _detallePolimorfico = string.Empty;
    public string DetallePolimorfico { get => _detallePolimorfico; set => SetProperty(ref _detallePolimorfico, value); }

    private string _paseGenerado = string.Empty;
    public string PaseGenerado { get => _paseGenerado; set => SetProperty(ref _paseGenerado, value); }

    public ICommand GuardarCambiosCommand { get; }
    public ICommand EliminarCommand { get; }
    public ICommand VolverCommand { get; }

    public DetallePersonaViewModel(DatabaseService dbService)
    {
        _dbService = dbService;
        GuardarCambiosCommand = new Command(async () => await ActualizarAsync());
        EliminarCommand = new Command(async () => await EliminarAsync());
        VolverCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
    }

    private async Task CargarPersonaAsync(int id)
    {
        try
        {
            var p = await _dbService.ObtenerPersonaPorIdAsync(id);
            if (p != null)
            {
                Persona = p;
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"No se pudo cargar el registro: {ex.Message}", "OK");
        }
    }

    private async Task ActualizarAsync()
    {
        if (Persona == null) return;
        try
        {
            Persona.Nombre = NombreEdit;
            Persona.Identificador = ClaveEdit;

            switch (Persona)
            {
                case Alumno a:
                    if (!int.TryParse(DatoEspecificoEdit, out int semestre))
                        throw new ArgumentException("El semestre debe ser un número entero entre 1 y 6.");
                    a.Semestre = semestre;
                    break;

                case Docente d:
                    if (string.IsNullOrWhiteSpace(DatoEspecificoEdit))
                        throw new ArgumentException("La academia no puede estar vacía.");
                    d.Academia = DatoEspecificoEdit.Trim();
                    break;

                case Administrativo adm:
                    if (string.IsNullOrWhiteSpace(DatoEspecificoEdit))
                        throw new ArgumentException("El puesto no puede estar vacío.");
                    adm.Puesto = DatoEspecificoEdit.Trim();
                    break;
            }

            await _dbService.ActualizarPersonaAsync(Persona);
            await Shell.Current.DisplayAlertAsync("Actualizado", "Datos actualizados correctamente.", "OK");
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error de Validación", ex.Message, "OK");
        }
    }

    private async Task EliminarAsync()
    {
        if (Persona == null) return;

        bool confirmar = await Shell.Current.DisplayAlertAsync(
            "Confirmar Eliminación",
            $"¿Seguro que deseas eliminar a {Persona.Nombre}?",
            "Sí, eliminar",
            "Cancelar");

        if (!confirmar) return;

        try
        {
            await _dbService.EliminarPersonaAsync(Persona.Id);
            await Shell.Current.DisplayAlertAsync("Eliminado", "Registro eliminado de la base de datos.", "OK");
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", ex.Message, "OK");
        }
    }
}

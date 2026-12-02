namespace ControlAccesoCuitlahuac.Models;

public abstract class PersonaBase : IIdentificable, IValidableAcceso
{
    private int _id;
    private string _nombre = string.Empty;
    private string _identificador = string.Empty;

    public int Id
    {
        get => _id;
        set
        {
            if (value < 0) throw new ArgumentException("El ID no puede ser negativo.");
            _id = value;
        }
    }

    public string Nombre
    {
        get => _nombre;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length < 3)
                throw new ArgumentException("El nombre debe tener al menos 3 caracteres.");
            _nombre = value.Trim();
        }
    }

    public string Identificador
    {
        get => _identificador;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("La matrícula o clave no puede estar vacía.");
            _identificador = value.Trim().ToUpper();
        }
    }

    public int DepartamentoId { get; set; }
    public abstract string Rol { get; }

    public abstract string ObtenerDetalleEspecifico();

    public virtual string ObtenerCredencialFormateada()
    {
        return $"[{Rol.ToUpper()}] {Nombre} - ID: {Identificador}";
    }

    public virtual bool ValidarHorarioPermitido(DateTime horaIntento)
    {
        return horaIntento.Hour >= 6 && horaIntento.Hour <= 21;
    }

    public abstract string GenerarPaseAcceso();
}

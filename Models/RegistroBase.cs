namespace ControlAccesoCuitlahuac.Models;

public abstract class RegistroBase
{
    private DateTime _fechaHora;

    public int RegistroId { get; set; }
    public int PersonaId { get; set; }

    public DateTime FechaHora
    {
        get => _fechaHora;
        set
        {
            if (value > DateTime.Now.AddMinutes(5))
                throw new ArgumentException("No se permiten registros en el futuro.");
            _fechaHora = value;
        }
    }

    public abstract string TipoMovimiento { get; }
    public abstract string ResumenAuditoria();
}

public class RegistroEntrada : RegistroBase
{
    public string PuertaAcceso { get; set; } = "Puerta Principal";
    public override string TipoMovimiento => "ENTRADA";
    public override string ResumenAuditoria() => $"{FechaHora:HH:mm:ss} - Ingreso por {PuertaAcceso}";
}

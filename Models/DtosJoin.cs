namespace ControlAccesoCuitlahuac.Models;

public class ReporteAccesoJoinDto
{
    public string NombrePersona { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string NombreDepartamento { get; set; } = string.Empty;
    public string Edificio { get; set; } = string.Empty;
    public string FechaHoraFormateada { get; set; } = string.Empty;
    public string TipoMovimiento { get; set; } = string.Empty;
}

public class ResumenDepartamentoJoinDto
{
    public string Departamento { get; set; } = string.Empty;
    public string Edificio { get; set; } = string.Empty;
    public int TotalPersonasRegistradas { get; set; }
    public int TotalEntradasHoy { get; set; }
}

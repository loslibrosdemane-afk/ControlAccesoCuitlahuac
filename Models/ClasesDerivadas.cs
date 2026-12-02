namespace ControlAccesoCuitlahuac.Models;

public class Alumno : PersonaBase
{
    private int _semestre;
    public int Semestre
    {
        get => _semestre;
        set => _semestre = (value >= 1 && value <= 6) ? value : throw new ArgumentException("Semestre debe ser 1 a 6.");
    }

    public override string Rol => "Alumno";

    public override string ObtenerDetalleEspecifico() => $"Estudiante de {Semestre}° Semestre";

    public override bool ValidarHorarioPermitido(DateTime horaIntento)
    {
        return horaIntento.Hour >= 7 && horaIntento.Hour <= 20;
    }

    public override string GenerarPaseAcceso() => $"PASE-ESTUDIANTIL-{Identificador}-S{Semestre}";
}

public class Docente : PersonaBase
{
    public string Academia { get; set; } = "General";
    public override string Rol => "Docente";

    public override string ObtenerDetalleEspecifico() => $"Profesor Titular - Academia de {Academia}";

    public override string ObtenerCredencialFormateada()
    {
        return $"Prof. {Nombre} ({Academia}) | Clave: {Identificador}";
    }

    public override string GenerarPaseAcceso() => $"PASE-DOCENTE-{Identificador}-{Academia.Substring(0, Math.Min(3, Academia.Length)).ToUpper()}";
}

public class Administrativo : PersonaBase
{
    public string Puesto { get; set; } = "Apoyo";
    public override string Rol => "Administrativo";

    public override string ObtenerDetalleEspecifico() => $"Personal Administrativo - {Puesto}";

    public override bool ValidarHorarioPermitido(DateTime horaIntento)
    {
        return true;
    }

    public override string GenerarPaseAcceso() => $"PASE-ADMIN-{Identificador}-TOTAL";
}

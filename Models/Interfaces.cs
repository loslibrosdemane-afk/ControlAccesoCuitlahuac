namespace ControlAccesoCuitlahuac.Models;

public interface IIdentificable
{
    int Id { get; set; }
    string ObtenerCredencialFormateada();
}

public interface IValidableAcceso
{
    bool ValidarHorarioPermitido(DateTime horaIntento);
    string GenerarPaseAcceso();
}

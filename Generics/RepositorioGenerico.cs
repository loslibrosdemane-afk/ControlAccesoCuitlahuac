using ControlAccesoCuitlahuac.Models;

namespace ControlAccesoCuitlahuac.Generics;

public class GestorMemoria<T> where T : class, IIdentificable, new()
{
    private readonly List<T> _elementos = new();

    public void Agregar(T item)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));
        _elementos.Add(item);
    }

    public T? BuscarPorId(int id) => _elementos.FirstOrDefault(x => x.Id == id);

    public IReadOnlyList<T> ObtenerTodos() => _elementos.AsReadOnly();
}

public static class UtilidadesAuditoria
{
    public static string FormatearEtiquetaSistema<T>(T entidad, string prefijo)
    {
        if (entidad is IIdentificable idObj)
        {
            return $"{prefijo} >> {idObj.ObtenerCredencialFormateada()}";
        }
        return $"{prefijo} >> {entidad?.ToString() ?? "N/A"}";
    }
}

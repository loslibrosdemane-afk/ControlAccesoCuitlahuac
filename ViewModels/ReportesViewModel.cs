using System.Collections.ObjectModel;
using System.Windows.Input;
using ControlAccesoCuitlahuac.Models;
using ControlAccesoCuitlahuac.Services;

namespace ControlAccesoCuitlahuac.ViewModels;

public class ReportesViewModel : BaseViewModel
{
    private readonly DatabaseService _dbService;

    public ObservableCollection<ReporteAccesoJoinDto> BitacoraJoin { get; } = new();
    public ObservableCollection<ResumenDepartamentoJoinDto> ResumenDepartamentosJoin { get; } = new();

    public ICommand RefrescarReportesCommand { get; }

    public ReportesViewModel(DatabaseService dbService)
    {
        _dbService = dbService;
        RefrescarReportesCommand = new Command(async () => await CargarReportesAsync());
    }

    public async Task CargarReportesAsync()
    {
        var bitacora = await _dbService.ObtenerBitacoraCompletaJoinAsync();
        BitacoraJoin.Clear();
        foreach (var item in bitacora) BitacoraJoin.Add(item);

        var resumen = await _dbService.ObtenerEstadisticasPorDepartamentoJoinAsync();
        ResumenDepartamentosJoin.Clear();
        foreach (var item in resumen) ResumenDepartamentosJoin.Add(item);
    }
}

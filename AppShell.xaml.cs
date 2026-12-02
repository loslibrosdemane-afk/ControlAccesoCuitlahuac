using ControlAccesoCuitlahuac.Views;

namespace ControlAccesoCuitlahuac;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(DetallePersonaPage), typeof(DetallePersonaPage));
        Routing.RegisterRoute(nameof(ReportesPage), typeof(ReportesPage));
        Routing.RegisterRoute(nameof(ConfiguracionDbPage), typeof(ConfiguracionDbPage));
    }
}

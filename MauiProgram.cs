using ControlAccesoCuitlahuac.Services;
using ControlAccesoCuitlahuac.ViewModels;
using ControlAccesoCuitlahuac.Views;

namespace ControlAccesoCuitlahuac;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<DatabaseService>();

        builder.Services.AddTransient<ControlAccesoViewModel>();
        builder.Services.AddTransient<DetallePersonaViewModel>();
        builder.Services.AddTransient<ReportesViewModel>();
        builder.Services.AddTransient<ConfiguracionDbViewModel>();

        builder.Services.AddTransient<ControlAccesoPage>();
        builder.Services.AddTransient<DetallePersonaPage>();
        builder.Services.AddTransient<ReportesPage>();
        builder.Services.AddTransient<ConfiguracionDbPage>();

        return builder.Build();
    }
}

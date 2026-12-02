using ControlAccesoCuitlahuac.ViewModels;

namespace ControlAccesoCuitlahuac.Views;

public partial class ConfiguracionDbPage : ContentPage
{
    private readonly ConfiguracionDbViewModel _vm;
    public ConfiguracionDbPage(ConfiguracionDbViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.InicializarVistaAsync();
    }
}

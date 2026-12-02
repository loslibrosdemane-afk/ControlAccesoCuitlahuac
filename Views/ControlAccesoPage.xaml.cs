using ControlAccesoCuitlahuac.ViewModels;

namespace ControlAccesoCuitlahuac.Views;

public partial class ControlAccesoPage : ContentPage
{
    private readonly ControlAccesoViewModel _vm;
    public ControlAccesoPage(ControlAccesoViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarPersonasAsync();
    }
}

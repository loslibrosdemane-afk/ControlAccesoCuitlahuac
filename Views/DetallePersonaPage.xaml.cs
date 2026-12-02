using ControlAccesoCuitlahuac.ViewModels;

namespace ControlAccesoCuitlahuac.Views;

public partial class DetallePersonaPage : ContentPage
{
    public DetallePersonaPage(DetallePersonaViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}

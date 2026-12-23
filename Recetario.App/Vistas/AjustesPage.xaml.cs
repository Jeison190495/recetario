using Recetario.App.ViewModels;

namespace Recetario.App.Vistas;

public partial class AjustesPage : ContentPage
{
    public AjustesPage(AjustesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}

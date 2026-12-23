using CommunityToolkit.Mvvm.Input;
using Recetario.App.Servicios;

namespace Recetario.App.ViewModels;

/// <summary>
/// Pantalla de bienvenida: el "hub" de la app. Tres accesos directos:
/// ver recetas, crear una receta nueva y gestionar ingredientes.
/// No tiene estado propio — solo navegación.
/// </summary>
public partial class BienvenidaViewModel : ViewModelBase
{
    // ============================================================
    // COMANDOS DE NAVEGACIÓN
    // ============================================================

    /// <summary>Abre la lista de recetas (la pantalla que antes era la inicial).</summary>
    [RelayCommand]
    private async Task IrARecetasAsync()
    {
        // "MainPage" es un ShellContent (elemento de Shell), no una ruta
        // registrada con RegisterRoute. Para navegar a elementos de Shell
        // el URI necesita el prefijo "///" — sin eso, Shell lanza una
        // excepción ("Relative routing to shell elements is currently
        // not supported") y la app crashea.
        await Shell.Current.GoToAsync("///MainPage");
    }

    /// <summary>Abre el formulario de receta nueva.</summary>
    [RelayCommand]
    private async Task CrearRecetaAsync()
    {
        await Shell.Current.GoToAsync("recetas/editar");
    }

    /// <summary>Abre la lista/CRUD de ingredientes.</summary>
    [RelayCommand]
    private async Task IrAIngredientesAsync()
    {
        await Shell.Current.GoToAsync("ingredientes");
    }

    /// <summary>Abre la pantalla de fuentes registradas.</summary>
    [RelayCommand]
    private async Task IrAFuentesAsync()
    {
        await Shell.Current.GoToAsync("fuentes");
    }

    /// <summary>Abre el catálogo de empaques (cajas, bolsas...).</summary>
    [RelayCommand]
    private async Task IrAEmpaquesAsync()
    {
        await Shell.Current.GoToAsync("empaques");
    }
}

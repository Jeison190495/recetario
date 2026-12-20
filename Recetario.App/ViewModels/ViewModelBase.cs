using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Recetario.App.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    protected async Task EjecutarSeguroAsync(Func<Task> operacion)
    {
        try
        {
            await operacion();   // aquí ejecuta el método que te pasaron
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error inesperado: {ex.Message}");
            await Shell.Current.DisplayAlertAsync("Error", "Error Inesperado.", "OK");
        }
    }
}

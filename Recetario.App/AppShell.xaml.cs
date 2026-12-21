namespace Recetario.App;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		// Rutas para navegación con GoToAsync (el Id viaja como parámetro de query).
		Routing.RegisterRoute("recetas/detalle", typeof(Vistas.DetalleRecetaPage));
		Routing.RegisterRoute("recetas/editar", typeof(Vistas.EditarRecetaPage));
		Routing.RegisterRoute("ingredientes", typeof(Vistas.IngredientesPage));
		Routing.RegisterRoute("ingredientes/editar", typeof(Vistas.EditarIngredientePage));
		Routing.RegisterRoute("fuentes", typeof(Vistas.FuentesPage));
	}
}

using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Recetario.App.Servicios;
using Recetario.App.ViewModels;
using Recetario.Core;
using Recetario.Core.Calculo;
using Recetario.Infrastructure;

namespace Recetario.App;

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

#if DEBUG
		builder.Logging.AddDebug();
#endif


		// Path de donde esta la bd en el proyecto MAUI (en el dispositivo/emulador)
		var dbPath = Path.Combine(FileSystem.AppDataDirectory, "recetario.db");
		// Inyeccion de dependencias de la bd usando SQLite (EF Core) con el path creado
		builder.Services.AddDbContext<RecetarioDbContext>(options =>
			options.UseSqlite($"Data Source={dbPath}"));

		// Fábrica de runtime: para ViewModels que necesitan crear su propio
		// DbContext (ej. la calculadora de costos). Usa la MISMA ruta de la app.
		builder.Services.AddSingleton(new RecetarioDbContextOptionsFactory(dbPath));

		// Servicios de aplicación: CRUD de recetas y catálogos para los selects.
		builder.Services.AddSingleton<ServicioRecetas>();
		builder.Services.AddSingleton<ServicioCatalogos>();
		builder.Services.AddSingleton<ServicioIngredientes>();
		builder.Services.AddSingleton<ServicioEmpaques>();

		// Motor de fórmulas: necesita ConversionService armado con las
		// conversiones del catálogo y la unidad gramo (base de masa).
		// Se construye UNA vez al arrancar (después del Seed) porque lee la BD.
		builder.Services.AddSingleton(sp =>
		{
			// sp = el contenedor de dependencias; pide lo que necesitas.
			using var scope = sp.CreateScope();
			RecetarioDbContext db = scope.ServiceProvider.GetRequiredService<RecetarioDbContext>();

			List<ConversionUnidad> conversiones = db.ConversionesUnidad
				.Include(c => c.UnidadOrigen)
				.Include(c => c.UnidadDestino)
				.AsNoTracking()
				.ToList();

			ConversionService servicioConversiones = new ConversionService(conversiones);

			// La unidad base de masa es "gr" (así la siembra DbSeeder).
			Unidad gramo = db.UnidadesMedida.First(u => u.Nombre == "gr");

			return new ServicioFormulas(servicioConversiones, gramo);
		});

		// ViewModels y páginas (para que el DI las construya con sus dependencias).
		builder.Services.AddSingleton<ListaRecetasViewModel>();
		builder.Services.AddTransient<DetalleRecetaViewModel>();
		builder.Services.AddTransient<EditarRecetaViewModel>();
		builder.Services.AddTransient<Vistas.ListaRecetasPage>();
		builder.Services.AddTransient<Vistas.DetalleRecetaPage>();
		builder.Services.AddTransient<Vistas.EditarRecetaPage>();

		// Bienvenida + módulo de ingredientes.
		builder.Services.AddSingleton<BienvenidaViewModel>();
		builder.Services.AddTransient<IngredientesViewModel>();
		builder.Services.AddTransient<FuentesViewModel>();
		builder.Services.AddTransient<Vistas.FuentesPage>();
		builder.Services.AddTransient<EditarIngredienteViewModel>();
		builder.Services.AddTransient<Vistas.BienvenidaPage>();
		builder.Services.AddTransient<Vistas.IngredientesPage>();
		builder.Services.AddTransient<Vistas.EditarIngredientePage>();

		// Módulo de empaques (catálogo + formulario).
		builder.Services.AddTransient<EmpaquesViewModel>();
		builder.Services.AddTransient<EditarEmpaqueViewModel>();
		builder.Services.AddTransient<Vistas.EmpaquesPage>();
		builder.Services.AddTransient<Vistas.EditarEmpaquePage>();

		// Ajustes (configuración opcional de búsqueda de precios por internet).
		builder.Services.AddTransient<AjustesViewModel>();
		builder.Services.AddTransient<Vistas.AjustesPage>();
		builder.Services.AddTransient<PreciosInternetViewModel>();
		builder.Services.AddTransient<Vistas.PreciosInternetPage>();

		// ============================================================
		// ARRANQUE DE LA BD: migrar + sembrar
		//
		// Build() construye el contenedor de dependencias. A partir de él
		// pedimos una instancia del DbContext para preparar la BD UNA vez,
		// al arrancar la app (no en cada pantalla).
		// ============================================================
		var app = builder.Build();

		// `using` = cuando termine este bloque, el DbContext se libera solo.
		using (var scope = app.Services.CreateScope())
		{
			var db = scope.ServiceProvider.GetRequiredService<RecetarioDbContext>();

			// 1. Migrate(): crea la BD si no existe y aplica las migraciones
			//    pendientes (la carpeta Migrations/ que generamos con dotnet ef).
			//    Es idempotente: si ya está al día, no hace nada.
			db.Database.Migrate();

			// 2. Seed(): llena los catálogos (unidades, conversiones,
			//    categorías, dificultades) solo si están vacíos.
			DbSeeder.Seed(db);
		}

		return app;
	}
}

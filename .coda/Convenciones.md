# 📏 Convenciones de código — Recetario de Pastelería

> Reglas acordadas para que el código sea consistente entre sesiones.
> Si se acuerda una nueva regla con Jeison, se agrega aquí.

## C# general

- **Nullable habilitado**: strings obligatorios se inicializan con `= string.Empty;`,
  opcionales con `string?` / `decimal?`.
- **Colecciones**: inicializar con `[]` (collection expression, C# 12+).
- **Naming**: PascalCase para propiedades y métodos; camelCase para locales.
  Nombres completos, sin abreviaturas raras (`PesoProducto`, no `pesoProd`).
- **Un archivo por clase**, nombre del archivo = nombre de la clase.
- **Namespace**: `Recetario.Core` (file-scoped, sin bloques) para todo Core;
  `Recetario.Infrastructure` y `Recetario.App` igual.
- **Comentarios**: solo para reglas de negocio o decisiones no obvias
  (ej. por qué un total no se guarda). El código se explica solo.

## Entidades (Core)

- Propiedades con `{ get; set; }` (POCOs de EF, sin lógica en las entidades).
- FK explícita (`CategoriaId`) + navegación nullable (`Categoria?`).
- Colecciones de navegación siempre inicializadas (`= [];`) para evitar nulls.
- **Nada de totales ni porcentajes agregados guardados**: se calculan en vivo
  en los servicios de Core (regla del modelo).

## Lógica de cálculo (Core)

- Servicios estáticos o de instancia con métodos puros: entran valores,
  sale resultado, sin tocar BD ni UI.
- `decimal` para dinero y pesos (nunca `double` — errores de redondeo).
- Redondeo solo al final del cálculo, no en pasos intermedios.

## Infrastructure

- Configuración de entidades con la API de EF (`modelBuilder.Entity<T>()`),
  no con atributos `[Table]`/`[Column]` en las entidades — Core queda limpio.
- Repositorios solo si hacen falta; EF ya es el patrón repository.
- Cadena de conexión apuntando a `FileSystem.AppDataDirectory` (se inyecta desde App).

## MAUI (App)

- MVVM: code-behind solo para navegación y DI; lógica en ViewModels.
- Bindings con `{Binding }` y `CommunityToolkit.Mvvm` (`[ObservableProperty]`).
- Textos de UI en español (la app es para Jeison).
- **Comandos async**: todo comando `[RelayCommand]` async pasa por
  `ViewModelBase.EjecutarSeguroAsync(Func<Task>)` (patrón envoltorio) —
  CommunityToolkit se traga las excepciones no manejadas y el botón "no hace
  nada" sin error visible.
- **Alertas**: `Shell.Current.DisplayAlertAsync` (DisplayAlert está obsoleto
  en .NET 10 y genera warnings).
- **Errores de negocio en pantalla, nunca crash**: los catch-all de los VM
  muestran el mensaje (ej. `ErrorCostos` en DetalleRecetaViewModel).
- **DbContext singleton de vida larga** (ServicioIngredientes, etc.): antes de
  `Add`/`Update` de una entidad que pudo quedar trackeada por una consulta
  anterior, desadjuntar el duplicado (`EntityState.Detached`) o EF revienta
  con "instance with the same key value is already being tracked".
- **Entidades con AsNoTracking + Include** no se pasan directo a `db.Update()`:
  poner las navegaciones en null antes de guardar y viajar solo con los Ids.
- **Secciones colapsables**: MAUI base no tiene Expander (es del
  CommunityToolkit.Maui, no instalado) — se hacen manuales con `IsVisible` +
  `TapGestureRecognizer` + converter de flecha (`FlechaSeccionConverter`).
- **Navegación Shell**: a ShellContent con prefijo `///` (`GoToAsync("///MainPage")`);
  a rutas registradas (`recetas/editar`, `ingredientes`) relativas sin prefijo.
  Al volver con `GoToAsync("..")` recargar datos en `OnAppearing` del code-behind.
- **Tarjetas de lista (patrón visual acordado 2026-12-22):** Border
  `RoundRectangle 14` + `Stroke="{StaticResource Borde}"` + `Padding="0"` +
  Grid `6,*` con franja de color (BoxView) a la izquierda; nombre bold +
  chevron `›`; badge (FondoPanelAlt, RoundRectangle 10, Padding 10,3) para
  datos secundarios; precio en `Tertiary` (amarillo). Usado en Mis recetas
  (franja Primary) e Ingredientes (franja Secondary).
- **Números en UI**: sin ceros finales (`500.0` → `500`) con
  `DecimalLimpioConverter` (registrado en App.xaml como `DecimalLimpio`;
  acepta `ConverterParameter=$` para precios).
- **Leyendas sobre pickers**: cada filtro lleva un Label de 12px
  `TextoSecundario` encima (no títulos de sección grandes).
- **API keys**: NUNCA en el código ni en el repo. La configuración de
  proveedor/llave/modelo/ciudad del usuario vive en `Preferences` del teléfono
  (pantalla de Ajustes); sin configurar, la app funciona 100% local.
- **Precios por internet (2026-12-23):** el servicio `ServicioPreciosInternet`
  (Core, puro) consulta el proveedor de IA y devuelve referencias; NUNCA
  escribe en la BD — la escritura solo ocurre en `PreciosInternetViewModel.
  AplicarSeguroAsync` con las filas que el usuario marcó ☑. Errores por
  ingrediente viajan en `ResultadoPrecioIngrediente.Error` (nunca excepción).
  Conversión de unidades: `FactorConversion` devuelve "cuántas unidades
  destino caben en una origen" (kg→g = 1000) y el precio se DIVIDE por ese
  factor (bug detectado por tests: multiplicar daba precios 1000x).
- **Logo e iconos del menú (2026-12-23):** el logo (libro + tenedor) vive como
  SVG en `Resources/AppIcon/appiconfg.svg` y `Resources/Splash/splash.svg`;
  para el flyout se exporta a PNG con `rsvg-convert` (`logo_flyout.png`,
  mostrado en `Shell.FlyoutHeader`). Los iconos del menú lateral son PNG
  simples de trazo crema `#F3E8D0` (casa, libro, huevo, marcador, caja,
  engranaje) generados desde SVG en `Resources/Images/` y asignados con el
  atributo `Icon` de cada `FlyoutItem`. Para nuevos iconos: SVG 24x24 trazo 2,
  exportar a 48px con rsvg-convert.

## Pruebas (Recetario.Core.Tests)

- Naming: `Metodo_Condicion_ResultadoEsperado`
  (ej. `Convertir_KgAG_DevuelveMultiplicadoPor1000`).
- Un `Assert` por concepto; datos concretos, nada de random.
- El caso de referencia de costos de Jeison (15 pax → 228.69 teórico) es
  prueba sagrada: si falla, se detiene el avance.
- Rutina por sesión: `dotnet test` al empezar y al terminar.

## Pruebas de funcionalidad en emulador (sin supervisión)

- Scripts en `.coda/tmp/`: `emulador.sh` (utilidades: `app_lanzar`, `ui_tocar`,
  `ui_textos`, `ui_scroll`, `ui_escribir`, `ui_reemplazar`, `bd_sql`,
  `crash_reciente`...) y `prueba-e2e.sh` (E2E completo con reporte PASS/FAIL).
- Uso de `source` de esos scripts **sin pedir aprobación** (permiso de Jeison,
  2026-12-21, hasta que él diga lo contrario).
- Despliegue: `dotnet build Recetario.App/Recetario.App.csproj -f net10.0-android
  -c Debug -t:Run` (Fast Deployment: `adb install -r` NO actualiza código).
- Crashes .NET: stack real en `adb shell dumpsys dropbox --print`
  (tag `data_app_crash`); logcat solo deja JavaProxyThrowable.
- Teclado numérico del emulador inserta mal dígitos sobre un valor "0.0":
  usar KEYCODE_MOVE_END + KEYCODE_DEL x8 antes de `input text`
  (helper `ui_reemplazar`).
- BD del emulador: modo WAL — extraer `recetario.db` + `-wal` + `-shm` con
  `run-as` para consultarla; escribir con push a `/data/local/tmp` + `cp`.

## Git y ramas

- Mensajes de commit en español, descriptivos y cortos.
- Jeison maneja sus commits/push; Coda no hace commit sin pedirlo.
- Ramas: `main` (producción) ← `dev` (desarrollo) ← `test` (experimentos).
  Nunca commitear directo a `main`; el trabajo diario va en `dev`.

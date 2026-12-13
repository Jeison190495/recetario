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

## Pruebas (Recetario.Core.Tests)

- Naming: `Metodo_Condicion_ResultadoEsperado`
  (ej. `Convertir_KgAG_DevuelveMultiplicadoPor1000`).
- Un `Assert` por concepto; datos concretos, nada de random.
- El caso de referencia de costos de Jeison (15 pax → 228.69/unidad) es
  prueba sagrada: si falla, se detiene el avance.
- Rutina por sesión: `dotnet test` al empezar y al terminar.

## Git y ramas

- Mensajes de commit en español, descriptivos y cortos.
- Jeison maneja sus commits/push; Coda no hace commit sin pedirlo.
- Ramas: `main` (producción) ← `dev` (desarrollo) ← `test` (experimentos).
  Nunca commitear directo a `main`; el trabajo diario va en `dev`.

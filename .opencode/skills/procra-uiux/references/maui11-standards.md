# Estándares MAUI 11 / XAML / MVVM de ProcraStop

Estándares de código para `ProcraStop.Maui11`. Las lecciones marcadas con **[P]**
provienen de bugs reales y son obligatorias.

## 1. Marco técnico (.NET 11)

- **SDK**: `global.json` fija `11.0.100` con `rollForward: latestFeature`.
  C# 14, `Nullable` e `ImplicitUsings` habilitados en todos los proyectos.
- **Targets reales de `ProcraStop.Maui11`**:
  - `net11.0-android` (target principal, Android-first, `SupportedOSPlatformVersion` 24.0).
  - `net11.0-ios;net11.0-maccatalyst` condicionales (se añaden fuera de Linux;
    requieren macOS para compilar).
  - `net11.0-windows10.0.19041.0` condicional en Windows.
  No introducir `#if` de otras plataformas sin necesidad y no romper el build
  multi-target.
- **Runtime CoreCLR por defecto** (incluido Android) desde .NET 11: no añadir
  configuración Mono/AOT heredada; si se necesita AOT/trimming en Release,
  seguir la documentación oficial de .NET 11.
- `UseMaterial3=true` y `EmbedAssembliesIntoApk=true` están activos en el csproj
  para Android: los pickers, dialogs y controles nativos heredan Material 3; la
  UI compuesta usa el Design System propio (`PS*`). Entradas MAUI en Android se
  enlazan a `TextInputLayout` mediante `ConfigureAndroidMaterialInputs` en
  `MauiProgram.cs`.
- **No inventar APIs de MAUI 11**: antes de usar un control/propiedad nuevo,
  verificar en Microsoft Learn o en el código del proyecto.

## 2. Estándares XAML

### 2.1 Estructura de un archivo XAML

```xml
<?xml version="1.0" encoding="utf-8" ?>
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:vm="clr-namespace:ProcraStop.Maui11.ViewModels.Tasks"
             xmlns:buttons="clr-namespace:ProcraStop.Maui11.Components.Buttons"
             xmlns:sheets="clr-namespace:ProcraStop.Maui11.Components.Sheets"
             x:Class="ProcraStop.Maui11.Views.Tasks.TasksPage"
             x:DataType="vm:TasksPageViewModel"          <!-- SIEMPRE -->
             x:Name="PageRoot"                            <!-- para x:Reference -->
             Title="Mis tareas">

    <Grid RowDefinitions="Auto,Auto,*" RowSpacing="{StaticResource SpacingS}">
        ...
    </Grid>
</ContentPage>
```

Reglas:

1. **`x:DataType` en la raíz de la página y en cada `DataTemplate`**
   (compiled bindings siempre).
2. **`x:Name="PageRoot"` en el elemento raíz** del contenido: es el ancla
   estándar para bindings desde plantillas **[P]**.
3. Elementos ordenados: xmlns → x:Class → x:DataType → x:Name → propiedades
   visuales/Shell.
4. El fondo de página y el look de controles los aportan `Styles.xaml` y
   `Controls.xaml` (`AppThemeBinding`); no repetir `BackgroundColor` con
   `DynamicResource` (hoy 0 usos en el proyecto).
5. No hay clase base de página propia: todas las páginas heredan de
   `ContentPage` y se registran en el DI de `MauiProgram.cs`.
6. Comentarios `<!-- -->` solo para explicar *decisión*, no lo obvio.
7. Sin estilos inline repetidos: si un bloque de propiedades se repite 2+, es
   un `Style` en `Controls.xaml`.

### 2.2 Layouts — criterio de selección

| Layout | Cuándo | Cuándo NO |
|---|---|---|
| `Grid` | Alineación en filas/columnas, overlays, páginas completas | Como contenedor genérico de un solo hijo |
| `VerticalStackLayout` | Flujos verticales simples | Con muchos hijos que necesitan mezcla horizontal (anidar) |
| `HorizontalStackLayout` | Filas de chips, acciones, avatares | Contenido que necesita wrap → `FlexLayout` |
| `FlexLayout` | Chips dinámicos, tags, wrap | Layout principal de página |
| `AbsoluteLayout` | Capas flotantes declaradas en XAML (`PSAddSheet`) | Layout general **[P]: solo declarativo, jamás reparenting en runtime** |
| `ScrollView` | Contenido mayor que pantalla | Dentro de `CollectionView` (scroll anidado) |
| `CollectionView` | Listas dinámicas ≥ ~10 items | Listas fijas cortas → `BindableLayout`/estático |
| `BindableLayout` | Listas pequeñas (≤ ~10) dinámicas | Colecciones grandes → `CollectionView` |

Límite práctico de anidación: **3 niveles** de contenedores de layout. Con más,
reconsiderar la composición (el rendimiento de Android sufre con jerarquías
profundas).

### 2.3 Estilos y recursos

- `Resources/Styles/` contiene seis diccionarios fusionados en `App.xaml` en
  este orden: `Colors.xaml` (tokens), `Typography.xaml` (estilos con clave),
  `Spacing.xaml`, `Shapes.xaml`, `Controls.xaml` (estilos `PS*` con clave),
  `Styles.xaml` (estilos implícitos por control).
- Estilos **implícitos** (sin `x:Key`, `TargetType`) en `Styles.xaml` para el
  look por defecto: `Page`, `Shell`, `Label`, `Button`, `Border`, `BoxView`,
  `ActivityIndicator`, `RefreshView`, etc.
- Estilos **con clave** para variantes: `Style="{StaticResource PSCardStyle}"`,
  `PSButtonPrimaryStyle`, `TitleMediumStyle`, `BodySmallStyle`...
- `BasedOn` para derivar variantes (`PSButtonSecondaryStyle` deriva de
  `PSButtonPrimaryStyle`; `PSCardHeroStyle` de `PSCardStyle`).
- `AppThemeBinding` sobre pares `*Light`/`*Dark`; `StaticResource` para el
  resto. `DynamicResource` está reservado para el futuro tema manual (0 usos
  actuales).
- Prohibido: duplicar un estilo en dos diccionarios; colores literales fuera de
  `Colors.xaml`; estilos dentro de la página salvo que sean exclusivos de ella
  y no reutilizables.

### 2.4 Bindings — reglas de seguridad **[P]**

Estas reglas vienen de la depuración de un `NullReferenceException` en
producción (`CreateTypedBindingFrom_bindingExtension...` sobre
`OpenDetailCommand`):

1. **Prohibido `Source={RelativeSource AncestorType={x:Type ...}}` dentro de
   `DataTemplate`.** MAUI resuelve `RelativeSource` recorriendo el árbol visual
   en vivo; si el árbol se desconecta momentáneamente (navegación, reparent,
   theme change), el binding se aplica con `source == null` y el getter
   compilado lanza NRE. En el proyecto hay **0 usos de `RelativeSource`**.
   Patrón correcto:

```xml
<!-- En la raíz del contenido: x:Name="PageRoot" -->
<!-- Dentro de DataTemplate: -->
<TapGestureRecognizer
    Command="{Binding Path=BindingContext.OpenDetailCommand, Source={x:Reference PageRoot}}"
    CommandParameter="{Binding Id}" />
```

   `x:Reference` se resuelve en tiempo de parseo → nunca es null.

2. **Prohibido reparentar `Content` de una página en runtime** (envolver,
   mover, `Content = null` en `OnHandlerChanged`). Destruye handlers de
   `CollectionView` y reinfla plantillas con `BindingContext` heredado nulo.
   Toda capa flotante (hoy `PSAddSheet`) se declara en el XAML de la página.

3. `CommandParameter` siempre con tipo claro; el `CanExecute` del comando
   tolera item null.
4. Bindings `TwoWay` solo cuando el usuario edita el valor; default `OneWay`.
5. `Mode=OneTime` para datos que no cambian en vida del template.
6. Converters: tolerantes a null, sin estado, registrados como recurso
   (`InvertedBoolConverter` en `App.xaml`). `ConvertBack` no lanza excepción:
   devuelve `Binding.DoNothing` o el valor original.
7. `BindableLayout`/`CollectionView` `ItemTemplate`: `x:DataType` del modelo de
   fila (no del ViewModel de página).

## 3. MVVM

### 3.1 ViewModel

```csharp
public partial class TasksPageViewModel : ObservableObject
{
    private readonly ITasksFacade _tasks;          // fachadas/servicios de Application

    [ObservableProperty]
    private ObservableCollection<TaskItemModel> tasks = []?;

    [RelayCommand]
    private Task OpenTaskAsync(Guid id) =>
        ShellNavigation.GoToAsync(Routes.EditTaskEditor(id));
}
```

Reglas:

1. `[ObservableProperty]` + `[RelayCommand]` (CommunityToolkit.Mvvm 8.4.2) — el
   proyecto no escribe `INotifyPropertyChanged` a mano.
2. El ViewModel **no referencia** `Microsoft.Maui.Controls` (verificado: 0 usings
   de `Microsoft.Maui` en `ViewModels/`). No usa `Shell.Current`,
   `Application.Current` ni páginas. La navegación se hace con la clase estática
   `ShellNavigation` de `Navigation/ShellNavigation.cs`; los errores esperables
   se exponen como mensaje en una propiedad del ViewModel.
3. Async commands: sufijo `Async`, `CanExecute` cuando corresponda, y
   `try/catch` para errores esperables con `Trace.WriteLine` (`[PS-UI]` o
   prefijo del módulo) y mensaje al usuario. No existe logger global ni crash
   reporting.
4. Constructor: solo inyección de dependencias (DI de Shell resuelve las
   páginas y ViewModels registrados); los parámetros de ruta se reciben con
   `IQueryAttributable` o `[QueryProperty]`.
5. Colecciones: `ObservableCollection` creada una vez, actualizada con
   `Clear/Add` — no reasignar la referencia salvo reset completo (menos
   reseteo de layout en `CollectionView`).
6. No usar `DateTime.Now`/`DateTime.UtcNow` en lógica nueva cuando se pueda
   inyectar `TimeProvider`.

### 3.2 Code-behind

Permitido: `InitializeComponent`, asignación de `BindingContext` (solo si no
viene por Shell DI), subscribe/unsubscribe simétrico de eventos, handlers de
gesto que delegan en un comando, focus/scroll imperativo puntual, y soporte de
animación del propio control (como `PSAddSheet`).

Prohibido: lógica de negocio, llamadas a servicios de datos, crear ViewModels a
mano, o `DisplayAlert` con texto de lógica (hoy no hay `DisplayAlert` en la
app).

**[P]** Todo `OnAppearing` async (`async void`) va protegido:

```csharp
protected override void OnAppearing()
{
    base.OnAppearing();
    _ = SafeUi.RunAsync(async () => { await LoadAsync(); }, "TasksPage.OnAppearing");
}
```

`SafeUi.RunAsync` captura la excepción y la registra con
`Trace.WriteLine("[PS-UI] {context}: {exception}")`. Toda suscripción
(`Messenger`, eventos de servicio como `App.AppResumed`) se desuscribe en
`OnDisappearing` — sin dobles suscripciones al re-appearing.

## 4. Estados de UI

- **Carga**: `IsBusy` del ViewModel (o flag específico) + `PSLoadingState` /
  `ActivityIndicator`; nunca pantalla en blanco.
- **Vacío**: `CollectionView.EmptyView` obligatorio con `PSEmptyState`
  (icono, título, texto empático, acción sugerida opcional).
- **Error**: `PSErrorState` o banner/card en línea con acción de reintento;
  nunca depender de un toast que desaparece.
- **Éxito**: hoy el estado exitoso se refleja por cambio en la lista/estado
  (no existe snackbar ni Toast implementado). Si se añade feedback no
  bloqueante, documentarlo en el Design System.
- **Pull-to-refresh**: `RefreshView` + `IsRefreshing` OneWay con reset
  garantizado en `finally`.
- Cobertura actual desigual: verificar pantalla por pantalla antes de declarar
  un flujo terminado.

## 5. Accesibilidad

1. `SemanticProperties.Description` en todo elemento visual sin texto propio
   (iconos, FAB, avatares). `SemanticProperties.HeadingLevel` en títulos.
2. `AutomationId` estable en controles usados por pruebas/automatización. Hoy
   hay 76 `SemanticProperties` y 0 `AutomationProperties`: añadir
   `AutomationProperties` donde aporte.
3. Áreas táctiles ≥ 48×48 dp: el elemento visual puede ser más pequeño, pero
   el tappable (`Border`, `Grid` con recognizer) no. Botones: altura ≥ 44
   (`PSButton*Style` usa `MinimumHeightRequest=44`; `PSIconButtonStyle` 48×48;
   `PSFab` 56×56).
4. Contraste según `design-system.md` §2.3, verificado en Light **y** Dark.
5. `IsTabStop`/orden lógico; sin foco en decoración.
6. Texto no se corta (`LineBreakMode` consciente); nada crítico escondido solo
   con `IsVisible=false` sin alternativa accesible.
7. Feedback de acciones: toda acción async larga muestra progreso y deshabilita
   el botón (`CanExecute`), no deja doble-click.
8. Probar escalado de fuente del sistema (hasta 200 %) y layout sin clips.

## 6. Rendimiento (reglas con evidencia práctica del proyecto)

1. Compiled bindings siempre (§2.1) — binding reflejo en listas es el mayor
   coste típico en Android.
2. Celdas ligeras: `Grid` plano, imágenes con `Aspect` y tamaño fijo, sin
   sombras dentro de item templates.
3. `CollectionView` con `ItemsLayout` declarado y `ItemSizingStrategy`
   explícito cuando el template es heterogéneo.
4. Imágenes: solo recursos que existen; sin cargar PNG grandes para glyphs
   (usar fuentes de iconos `FluentUI`).
5. No suscribir a `PropertyChanged` global sin desuscripción; leak típico:
   servicio singleton escuchando a ViewModel transitorio.
6. Animaciones solo sobre `Opacity/Translation/Scale` (§8 design system).
7. Nada bloqueante en UI thread: I/O y BD siempre await; CPU pesada a
   `Task.Run` con resultado entregado al UI thread.
8. `OnDisappearing` cancela trabajos largos pendientes (`CancellationToken` por
   página cuando aplique).
9. No abrir más de un `DbContext` de vida larga: usar `IDbContextFactory` en
   Infrastructure (fuera de la UI).

## 7. Convenciones de nombres

| Elemento | Patrón | Ejemplo |
|---|---|---|
| Página | `<Feature>Page` en `Views/<Module>/` | `TasksPage`, `CreateHabitPage` |
| ViewModel | `<Feature>PageViewModel` en `ViewModels/<Module>/` | `TasksPageViewModel` |
| Componente | `PS<Purpose>` en `Components/<Group>/` | `PSStatCard`, `PSChip` |
| Estilo | `PS<Group><Variant>Style` o `<Rol>Style` | `PSButtonPrimaryStyle`, `PSCardStyle`, `TitleLargeStyle` |
| Token color | PascalCase + sufijo `Light`/`Dark` | `SurfaceContainerLight`, `TextSecondaryDark` |
| Token spacing | `Spacing<Size>` / clave de `Spacing.xaml` | `SpacingL`, `CardMargin` |
| Ruta Shell | kebab-case, sin espacios | `task-editor`, `create-habit`, `academic-help-detail` |
| Event handler code-behind | `On<Event>` | `OnSearchTapped` |

## 8. Checklist de compilación y verificación

1. `dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f net11.0-android`
   (o el target de trabajo) — **0 errores**. Advertencias conocidas de restore:
   `NU1903` (`SQLitePCLRaw.lib.e_sqlite3` 2.1.10) y `NU1510` (referencias
   explícitas de DI en Core/Application). El ruido `WMC1509` de WinUI en
   Windows no cuenta como advertencia propia.
2. Probar en Light y Dark.
3. Recorrer la pantalla con `quality-checklist.md`.
4. Si tocó navegación: seguir la checklist de `shell-navigation.md` §9
   (verificación manual de rutas; no hay smoke test automatizado).
5. No declarar terminado lo no compilado/probado.

## 9. Workflow CLI / Visual Studio (artifacts layout) **[P]**

**Problema histórico:** VS y la CLI compartían `obj\`/`bin\`; el build Android
de CLI fallaba con `XALNS7019 / UnauthorizedAccessException` (archivos
bloqueados por devenv) siempre que VS estuviera abierto. Un intento con
`-p:BaseIntermediateOutputPath=obj_cli\` produjo 40× CS0579: al mover el
intermedio, los `DefaultItemExcludes` dejan de excluir el `obj\` viejo y los
generados por VS (`.AssemblyInfo.cs` de otros TFMs) se compilan como fuentes.

**Solución activa:** `src/ProcraStop.Maui11/Directory.Build.props` fija
`ArtifactsPath=...\artifacts_cli` cuando `BuildingInsideVisualStudio != 'true'`.
Con eso el SDK .NET 11 activa el *artifacts output layout* (`UseArtifactsOutput`
+ `UseArtifactsIntermediateOutput`): bin y obj viven en `artifacts_cli\` y el
SDK **excluye automáticamente `bin/**` y `obj/**`** de los globs. Validado:
build Android CLI con devenv abierto → 0 errores.

**CRÍTICO — exclusión simétrica:** en el MISMO `Directory.Build.props`,
`artifacts_cli\**` se añade a `DefaultItemExcludes` SIEMPRE (también en VS).
Sin esto, los generados de los builds CLI (`App.g.cs`, `XamlTypeInfo.g.cs`,
`AssemblyInfo.cs`, resizetizer `FluentUI.cs`) se filtran como fuentes en el
build de VS y producen ~70 errores CS0101/CS0234/CS0579/CS0759/MAUIX2000. Es
seguro definirlo ahí: el SDK **concatena** este valor sobre sus defaults en
`Microsoft.NET.Sdk.DefaultItems.targets`.

Reglas:

- **VS**: usa siempre `obj\`/`bin\` del proyecto — no tocar. F5 y despliegue al
  móvil desde VS funcionan igual.
- **CLI**: build directo sin flags extra — `Directory.Build.props` lo enruta a
  `artifacts_cli\` solo. NUNCA pasar `-p:BaseIntermediateOutputPath` ni
  `-p:OutputPath` a mano (causa los CS0579).
- Salidas CLI: `src/ProcraStop.Maui11/artifacts_cli/bin/<Project>/debug_<tfm>/`
  (exe de Windows y APK incluidos). El exe de prueba de Windows está en
  `artifacts_cli\...\ProcraStop.Maui11.exe`.
- Si `artifacts_cli\` queda en estado corrupto: borrarlo y reconstruir; no
  afecta a VS.
- NO agregar un `Directory.Build.props` a nivel de repo: afectaría a todos los
  proyectos de la solución; el de `Maui11` solo aplica a `Maui11`.

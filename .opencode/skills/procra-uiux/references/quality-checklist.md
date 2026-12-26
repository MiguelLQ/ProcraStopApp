# Checklist de calidad UI/UX de ProcraStop

Ejecutar antes de declarar terminada cualquier pantalla, componente o cambio
visual. Marco la casilla solo con evidencia (compilación, ejecución, o
inspección real del código). Al entregar, reportar: qué pasó, qué quedó
pendiente y por qué.

## A. Arquitectura y cumplimiento del skill

- [ ] El cambio de UI vive en `src/ProcraStop.Maui11`; no se tocaron
      Domain/Application/Core/Infrastructure salvo petición explícita.
- [ ] Archivos nuevos en las ubicaciones del Design System
      (`Resources/Styles/`, `Components/<Grupo>/`, `Views/<Módulo>/`,
      `ViewModels/<Módulo>/`, `Navigation/`); nada "temporal" fuera de sitio.
- [ ] No se reescribió una pantalla existente sin necesidad; el cambio es
      incremental.
- [ ] Ninguna API usada sin verificar (MAUI 11 real, no Xamarin ni APIs
      removidas).
- [ ] Si se añadió una ruta global, está en `Navigation/Routes.cs` y registrada
      una sola vez en `AppShell.xaml.cs`.

## B. Design System

- [ ] Cero colores hardcoded en XAML nuevo: pares `*Light`/`*Dark` de
      `Colors.xaml` vía `AppThemeBinding` o estilos; `StaticResource` para
      tokens (`DynamicResource` tiene 0 usos, reservado al selector manual de
      tema no implementado).
- [ ] Cero medidas mágicas: espaciados de la escala (4/8/12/16/20/24/32) y
      radios de la escala (8/14/18/24/28/full).
- [ ] Tipografía solo de la escala (`DisplayLarge`→`LabelSmall`) y fuentes
      registradas en `MauiProgram.ConfigureFonts`. No añadir estilos que usen
      `InterSemiBold` (deuda conocida: `BodyLargeStyle` lo referencia pero no
      está registrado).
- [ ] Componente reutilizado en vez de duplicar estructura; si es nuevo PS*,
      existe segundo uso real y cumple el contrato de `components.md` §3.
- [ ] Elevación conforme: separación por tonalidad; sin sombras en items de
      lista (solo `PSFabStyle` tiene sombra y `PSAddSheet` usa scrim).
- [ ] Light y Dark verificados visualmente (o razonados token a token si no hay
      dispositivo).

## C. XAML

- [ ] `x:DataType` en raíz de página y en cada `DataTemplate`.
- [ ] **Ninguna `RelativeSource AncestorType` dentro de `DataTemplate`**
      (usar `{x:Reference PageRoot}` + `Path=BindingContext.X`) **[P]**.
- [ ] Nada reparenta `Content` en runtime **[P]**.
- [ ] Anidación de layouts ≤ 3 niveles; no hay `Grid` de un hijo, ni
      `StackLayout` con wrap implícito.
- [ ] Estilos repetidos extraídos a `Controls.xaml`; sin estilos duplicados
      entre páginas.
- [ ] Bindings con `Mode` explícito cuando no es OneWay; `OneTime` donde
      aplica; `x:DataType` de fila en item templates.
- [ ] Converters tolerantes a null; `ConvertBack` sin excepciones.
- [ ] Colores/medidas nuevas solo en tokens; ningún hex literal fuera de
      `Colors.xaml` (hoy los 47 hex del proyecto viven allí).

## D. MVVM y code-behind

- [ ] Cero lógica de negocio en code-behind.
- [ ] ViewModel sin referencias a `Microsoft.Maui.Controls` ni `Shell.Current`
      (verificado: 0 usings de `Microsoft.Maui` en `ViewModels/`); la
      navegación usa solo `ShellNavigation` de `Navigation/`.
- [ ] Comandos async con sufijo `Async` y `try/catch` para errores esperables
      con mensaje en el ViewModel; trazas con `Trace.WriteLine`.
- [ ] `OnAppearing` protegido con `SafeUi.RunAsync` **[P]**.
- [ ] Suscripciones (eventos, `App.AppResumed`, `Messenger` si aplica)
      deshechas en `OnDisappearing` (simetría total, idempotencia al
      re-appearing) **[P]**.
- [ ] Sin `DisplayAlert` con texto de lógica; los servicios se inyectan por DI
      en el constructor del ViewModel.

## E. Estados de datos

- [ ] Loading (`PSLoadingState` o indicador equivalente) al cargar.
- [ ] `EmptyView`/`PSEmptyState` con acción sugerida.
- [ ] Error en línea (`PSErrorState` o banner) con "Reintentar".
- [ ] Pull-to-refresh (`RefreshView`), si se usa, con reset de `IsRefreshing`
      en `finally`.
- [ ] Doble-click protegido (`CanExecute` o compuerta `ShellNavigation`).
- [ ] No se declara cobertura completa de estados sin revisar la pantalla real:
      hoy es desigual.

## F. Navegación

- [ ] Rutas nuevas en `Navigation/Routes.cs`, registradas
      idempotentemente en `AppShell.xaml.cs` (`_routesRegistered`) y sin
      duplicar rutas de `ShellContent` **[P]**.
- [ ] Navegación vía `ShellNavigation.GoToAsync` / `GoBackAsync` (compuerta con
      lease de 8 s que descarta peticiones concurrentes) **[P]**.
- [ ] Parámetros por query string (ids/primitivas); el destino recarga datos
      desde su fachada/servicio.
- [ ] Back funciona (pila correcta); `GoBackAsync` solo navega si hay pila o
      modal.
- [ ] Verificación manual de rutas/deep links según `shell-navigation.md` §9
      (no existe smoke test automatizado de navegación).
- [ ] Si se tocaron deep links: `procrastop://task/{id}` y
      `procrastop://academic-help/{id}` siguen funcionando desde notificación
      (`OnCreate`/`OnNewIntent`/`OnPostResume`). El manifiesto no declara
      `intent-filter` para `procrastop`; no asumir enlaces externos.

## G. Accesibilidad

- [ ] Áreas táctiles ≥ 48×48 dp (el visual puede ser menor; el tappable no).
      Botones ≥ 44 de alto (`PSButton*Style`), icon buttons 48×48, FAB 56×56.
- [ ] `SemanticProperties.Description` en iconos/controles sin texto; hoy hay
      76 `SemanticProperties` y 0 `AutomationProperties` (añadir
      `AutomationProperties` donde aporte).
- [ ] `SemanticProperties.HeadingLevel` en títulos de sección.
- [ ] Contraste ≥ 4.5:1 para texto de lectura en ambos temas.
- [ ] Textos con `LineBreakMode` consciente; nada crítico recortado.
- [ ] Estados de foco/orden lógico sin trampas (`IsTabStop` coherente); probar
      escalado de fuente del sistema (hasta 200 %).

## H. Rendimiento

- [ ] Compiled bindings en todas las plantillas.
- [ ] Celdas de lista ligeras (sin sombras, imágenes de tamaño fijo).
- [ ] `CollectionView` (no `BindableLayout`) para listas grandes.
- [ ] Animaciones solo `Opacity`/`Translation`/`Scale`, con restauración
      garantizada en `try/finally` **[P]**.
- [ ] Nada bloqueante en UI thread (I/O await; CPU pesada en background).
- [ ] Sin suscripciones sin desuscripción (leak audit incluido).

## I. Compilación y verificación

- [ ] `dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f <target>`
      (`net11.0-android` y/o `net11.0-windows10.0.19041.0`) → 0 errores.
      Advertencias conocidas de restore: `NU1903` (paquete transitivo
      `SQLitePCLRaw.lib.e_sqlite3` 2.1.10) y `NU1510` (DI abstractions en
      Core/Application); `WMC1509` de WinUI es ruido del SDK.
- [ ] `dotnet test tests/ProcraStop.UnitTests/ProcraStop.UnitTests.csproj -v:minimal --nologo`
      → 56/56.
- [ ] Ejecutado en el target principal (Android si hay dispositivo; Windows
      como mínimo) sin crash.
- [ ] Revisadas las trazas `Trace` (`[PS-NAV]`, `[PS-UI]`) o `adb logcat` tras
      la ejecución: sin excepciones nuevas. No existe logger a archivo ni crash
      reporting; no buscar `AppCrashLogger`.
- [ ] No se declaró "funcional" nada no compilado; lo no verificado se reporta
      como pendiente.

## J. Consistencia final (prueba de humo de diseño)

Mira la pantalla resultante y pregúntate:

- [ ] ¿Pertenece a la misma familia visual que el resto de la app?
- [ ] ¿Hay un solo CTA primario claro?
- [ ] ¿Se entiende el propósito en 5 segundos sin explicación?
- [ ] ¿Los textos hablan en español natural y empático?
- [ ] ¿La pantalla funciona con una mano (CTA alcanzable)?
- [ ] ¿Eliminaría algún elemento sin pérdida de función? (si sí, elimínalo)

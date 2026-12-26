# Estrategia de navegación Shell para ProcraStop

Documento operativo de navegación de `src/ProcraStop.Maui11`. Fuentes de verdad
en código: `AppShell.xaml`, `AppShell.xaml.cs`, `Navigation/Routes.cs`,
`Navigation/ShellNavigation.cs` y `Platforms/Android/MainActivity.cs`.

## 1. Estado actual: Flyout + 4 tabs + 5 entradas + rutas globales

`AppShell.xaml` usa **Shell con Flyout**:

```text
AppShell (FlyoutBehavior="Flyout", FlyoutWidth="300", FlyoutHeaderBehavior="CollapseOnScroll")
├─ FlyoutItem #1 (FlyoutDisplayOptions="AsMultipleItems") → 4 tabs inferiores:
│    Inicio (DashboardPage)
│    Tareas (TasksPage, Shell.FlyoutItemIsVisible="False")
│    Hábitos (HabitsPage, Shell.FlyoutItemIsVisible="False")
│    Ajustes (SettingsPage)
├─ 5 FlyoutItems con Shell.TabBarIsVisible="False":
│    Cursos y horarios (AcademicMenuPage → AcademicPage)
│    Ayuda académica (StudyToolsMenuPage → StudyToolsPage)
│    Proyectos colaborativos (CollaborativeProjectsPage)
│    Bienestar digital (AppUsagePage)
│    Componentes (DesignSystemPage)
└─ 14 rutas globales registradas en AppShell.xaml.cs
```

- Cabecera de flyout con monograma "P", título "ProcraStop" y pie
  "ProcraStop · .NET MAUI 11"; plantilla de ítem personalizada.
- Los tabs Tareas y Hábitos se ocultan del flyout, pero siguen en la barra
  inferior.
- `Stress` no es tab ni página propia: el check-in vive en Dashboard
  (`DashboardViewModel` + `RegisterStressHandler`) y el módulo expone sus
  señales al motor/dashboard.
- Deuda de UX: hay 9 destinos de primer nivel entre tabs y flyout; simplificar
  la arquitectura de información (ver `docs/arquitectura-procrastop-maui11.md`
  §12).

## 2. Jerarquía Shell y rutas globales

`AppShell.xaml.cs` registra rutas globales con `Routing.RegisterRoute` una sola
vez, protegido por el guard estático `_routesRegistered`, y **solo** para
páginas que no viven como `ShellContent`:

| Constante (`Routes.cs`) | Ruta | Página |
|---|---|---|
| `TaskEditor` | `task-editor` | `TaskEditorPage` |
| `CreateHabit` | `create-habit` | `CreateHabitPage` |
| `HabitDetail` | `habit-detail` | `HabitDetailPage` |
| `NotificationCenter` | `notification-center` | `NotificationCenterPage` |
| `Academic` | `courses-schedule` | `AcademicPage` |
| `AcademicHelp` | `academic-help` | `AcademicHelpPage` |
| `AcademicHelpDetail` | `academic-help-detail` | `AcademicHelpDetailPage` |
| `StudyTools` | `study-tools` | `StudyToolsPage` |
| `Pomodoro` | `study-pomodoro` | `PomodoroPage` |
| `TechniqueLibrary` | `study-techniques` | `TechniqueLibraryPage` |
| `StudyHistory` | `study-history` | `StudyHistoryPage` |
| `ExamPreparation` | `exam-preparation` | `ExamPreparationPage` |
| `Motivation` | `motivation-progress` | `MotivationPage` |
| `DesignSystem` | `design-system` | `DesignSystemPage` |

Constantes de rutas de jerarquía (`ShellContent`) en `Routes.cs`:
`Dashboard` (`"DashboardPage"`), `Tasks` (`"TasksPage"`), `Habits`
(`"HabitsPage"`), `Settings` (`"SettingsPage"`), `CollaborativeProjects`
(`"CollaborativeProjectsPage"`), `AppUsage` (`"AppUsagePage"`).

Reglas:

1. **Una ruta de `ShellContent` jamás se registra otra vez** en
   `Routing.RegisterRoute`. Las rutas duplicadas dejan Shell en estado roto.
2. `Routing.RegisterRoute` solo para páginas apilables que no viven en la
   jerarquía; el registro debe ser idempotente.
3. Nombres de ruta en kebab-case, únicos y estables; las constantes viven en
   `Navigation/Routes.cs` (ver §10.6).
4. Las páginas de tab se resuelven con `ContentTemplate` (lazy) + DI.
5. `Shell.CurrentItem` solo se manipula desde código de navegación centralizado,
   nunca desde ViewModels.
6. **Nuance real de duplicación por tipo de página:** `AcademicPage`,
   `StudyToolsPage` y `DesignSystemPage` existen a la vez como `ShellContent`
   (rutas `AcademicMenuPage`, `StudyToolsMenuPage`, `DesignSystemPage`) y como
   ruta global (`courses-schedule`, `study-tools`, `design-system`). No se ha
   observado el error `Ambiguous routes matched` porque los nombres de ruta son
   distintos, pero es una duplicación frágil con pilas diferentes. No añadir
   más duplicados de este tipo; consolidar es deuda.

## 3. Navegación desde ViewModels: `ShellNavigation` (compuerta) **[P]**

Toda navegación pasa por `ProcraStop.Maui11.Navigation.ShellNavigation`
(estática). Implementación real:

```csharp
public static class ShellNavigation
{
    private static readonly TimeSpan StaleNavigationThreshold = TimeSpan.FromSeconds(8);
    private static long _nextLease;
    private static long _activeLease;
    private static long _navigationStartedAt;

    public static async Task<bool> GoToAsync(string route, bool animate = true)
    {
        var lease = TryAcquireLease();
        if (lease == 0)
        {
            Trace.WriteLine($"[PS-NAV] omitido (navegación en curso): {route}");
            return false; // descarta doble toque; no encola
        }

        try
        {
            var shell = Shell.Current;
            if (shell is null) return false;
            await shell.GoToAsync(route, animate);
            Trace.WriteLine($"[PS-NAV] ok: {route}");
            return true;
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"[PS-NAV] error {route}: {exception}");
            return false;
        }
        finally
        {
            Interlocked.CompareExchange(ref _activeLease, 0, lease);
        }
    }

    public static void RecoverAfterResume() { /* libera _activeLease y _navigationStartedAt */ }

    public static async Task<bool> GoBackAsync()
    {
        var shell = Shell.Current;
        if (shell is null) return false;
        var navigation = shell.Navigation;
        if (navigation.NavigationStack.Count > 1 || navigation.ModalStack.Count > 0)
            return await GoToAsync("..");
        return false;
    }
}
```

Comportamiento verificado:

- **Compuerta por lease** (`Interlocked`): serializa navegaciones y **descarta**
  peticiones concurrentes devolviendo `false`; no las encola.
- **Recuperación de lease obsoleta:** si una navegación lleva más de **8 s**
  activa, la siguiente petición puede recuperar la compuerta y registra
  `[PS-NAV] compuerta obsoleta recuperada`.
- **Reanudación:** `App.OnResume()` llama a `ShellNavigation.RecoverAfterResume()`
  (registra `[PS-NAV] compuerta recuperada tras reanudar`) y dispara el evento
  `App.AppResumed`.
- **Back seguro:** `GoBackAsync()` solo navega a `".."` si hay pila
  (`NavigationStack.Count > 1`) o modal (`ModalStack.Count > 0`).
- **Diagnóstico:** todas las trazas usan `Trace.WriteLine` con prefijo
  `[PS-NAV]` (ok, omitido, error, recuperaciones).

Motivación (bug real): navegaciones simultáneas (doble tap, tap + back) dejan
el pipeline de Shell en un estado del que no se recupera. La compuerta
serializa y descarta.

Reglas:

- Los ViewModels llaman `ShellNavigation.GoToAsync` / `GoBackAsync` —
  **nunca** `Shell.Current.GoToAsync` directo.
- Los ViewModels exponen comandos (`OpenDetailCommand`), no métodos de
  navegación cruzada entre ViewModels.
- El resultado `bool` permite deshabilitar/rehabilitar el origen del comando si
  hace falta; no mostrar error al usuario cuando se descarta un doble toque.

## 4. Tipos de navegación y parámetros

| Tipo | Cuándo | Ejemplo real |
|---|---|---|
| **Tab (absoluta `//Ruta`)** | Cambiar de sección principal | `ShellNavigation.GoToAsync($"//{Routes.Tasks}")` desde Dashboard |
| **Ruta global apilada** | Detalle/creación dentro del contexto | `Routes.EditTaskEditor(id)`, `Routes.OpenHabitDetail(id)`, `Routes.OpenAcademicHelpDetail(id)` |
| **Hoja/overlay local** | Selección rápida sin salir de la página | `PSAddSheet` declarado en la página (no es ruta Shell) |
| **Back** | Siempre con guarda | `ShellNavigation.GoBackAsync()` |

Constructores de ruta disponibles en `Navigation/Routes.cs`:

- `CreateTaskEditor(string activityType)` → `task-editor?activityType=...`
- `EditTaskEditor(Guid taskId)` → `task-editor?taskId=...`
- `OpenHabitDetail(Guid habitId)` → `habit-detail?habitId=...`
- `OpenAcademicHelpDetail(Guid requestId)` → `academic-help-detail?id=...`
- `OpenAcademicHelp(Guid? courseId, Guid? taskId)` → `academic-help[?courseId=...&taskId=...]`
- `OpenExamPreparation(Guid? taskId)` → `exam-preparation[?taskId=...]`

Reglas de parámetros:

- Query string con ids/primitivas serializables; el destino la lee con
  `IQueryAttributable` o `[QueryProperty]` (tipado en el ViewModel, no parseo
  manual en la página).
- Objetos completos **no** viajan en la query; el destino recarga desde su
  fachada (fuente única de verdad).
- Estado transitorio de UI (scroll, filtro activo) vive en el ViewModel de la
  página/tab; al volver de un detalle, la página recarga datos en
  `OnAppearing`.

## 5. Ciclo de vida de páginas

- `OnAppearing`: carga de datos con `SafeUi.RunAsync(async () => { ... }, "Page.OnAppearing")`
  (protegida; registra errores con `Trace.WriteLine("[PS-UI] ...")`) y
  suscripción idempotente a eventos.
- `OnDisappearing`: cancelación de trabajos largos y desuscripción simétrica;
  no confiar en el orden `OnNavigated`/`OnAppearing` para datos.
- No tocar `Content`/árbol visual en `OnHandlerChanged` ni reparentar: ver
  `maui11-standards.md` §2.4.
- `App.OnResume` libera la compuerta de navegación (`RecoverAfterResume`) y
  dispara `AppResumed`; si una página escucha `AppResumed`, debe desuscribirse
  en `OnDisappearing`.

## 6. Deep links desde notificación (Android)

Implementado en `Platforms/Android/MainActivity.cs`:

- Las notificaciones llevan `Intent.Data` con `procrastop://task/{id}` o
  `procrastop://academic-help/{id}`.
- `MainActivity` (`[Activity(..., LaunchMode = SingleTop)]`) captura el intent
  en `OnCreate` y en `OnNewIntent`, y reintenta abrir el enlace pendiente en
  `OnPostResume`.
- `CaptureNotificationIntent` reconoce el esquema `procrastop`, los hosts `task`
  o `academic-help` y un GUID en el último segmento.
- En el hilo principal, `TryOpenPendingTask` navega con
  `ShellNavigation.GoToAsync(Routes.EditTaskEditor(id))` o
  `Routes.OpenAcademicHelpDetail(id)`. El id pendiente solo se limpia si la
  navegación tiene éxito.
- **El manifiesto NO declara `intent-filter` para el esquema `procrastop`**:
  estos enlaces funcionan desde las notificaciones de la app, no como App
  Links externos. Si se necesitan enlaces desde fuera, añadir `intent-filter` +
  verificación de App Links.

Reglas:

- Deep links siempre a rutas globales registradas; nunca a tabs con parámetros.
- Si se añade un host/scheme nuevo, actualizar `CaptureNotificationIntent`,
  `Routes.cs` y este documento.

## 7. Estados de navegación y UX

- Transiciones: las de Shell por defecto; no desactivar la animación global.
- Back de Android (gesto/botón): gestionado por Shell; solo interceptar con
  `Shell.SetBackButtonBehavior` cuando un flujo pueda perder datos.
- Al abrir un detalle se conserva la pestaña activa (el usuario vuelve con back
  al mismo contexto).
- Si una navegación se descarta por la compuerta (doble toque), la UX ya es
  correcta (gana la primera); no mostrar error.

## 8. Diagnóstico

- Trazas `System.Diagnostics.Trace` con prefijos `[PS-NAV]` (navegación) y
  `[PS-UI]` (errores en trabajo de UI protegido con `SafeUi`).
- Se consultan en la salida de depuración del IDE o con `adb logcat` en
  Android. **No existe** logger a archivo ni crash reporting.
- No hay test automático de humo de navegación; la verificación es manual
  (§9) y por compilación/pruebas.

## 9. Checklist de verificación de navegación

Al añadir o modificar rutas/páginas:

1. Añadir la constante/constructor en `Navigation/Routes.cs`.
2. Registrar la ruta una sola vez en `AppShell.xaml.cs` (guard
   `_routesRegistered`) sin duplicar una ruta de `ShellContent` (§2).
3. Navegar solo vía `ShellNavigation.GoToAsync` / `GoBackAsync`.
4. Revisar que el destino recibe bien la query string.
5. Probar en Android/Windows: ida y vuelta, back con pila vacía, doble toque
   rápido (segunda navegación descartada), reanudación tras pausa y, si aplica,
   apertura desde notificación con la app cerrada y en segundo plano.
6. Revisar trazas `[PS-NAV]`/`[PS-UI]` sin errores.
7. Ejecutar build (`-f net11.0-android` y/o `-f net11.0-windows10.0.19041.0`)
   y `dotnet test tests/ProcraStop.UnitTests/ProcraStop.UnitTests.csproj -v:minimal --nologo`.

## 10. Prohibiciones de navegación

### 10.1 Eventos improvisados entre páginas
No navegar por referencias page-to-page ni eventos sueltos; usar rutas.

### 10.2 `Shell.Current` fuera de `ShellNavigation`
No usar `Shell.Current` en ViewModels ni páginas (salvo soporte interno de
`Navigation/`).

### 10.3 Acoplar ViewModels entre sí
Un ViewModel no conoce ni invoca al ViewModel de otra página.

### 10.4 `PushAsync`/`PopAsync`/`PushModalAsync` de `INavigation` crudo
Rompe el modelo de rutas de Shell. Los modales se abren con `GoToAsync` a una
ruta global registrada; nunca con rutas absolutas `//` para apilar.

### 10.5 Duplicar registro de rutas
Prohibido registrar en `Routing.RegisterRoute` una ruta que ya es
`ShellContent` (§2), y prohibido duplicar el mismo tipo de página en ambas vías.

### 10.6 Sin strings mágicos: constantes en `Navigation/Routes.cs`
Toda ruta y todo constructor de query viven en `Navigation/Routes.cs`; las
páginas y ViewModels consumen `Routes.*`. No escribir `"task-editor?id="` a mano
en vistas, code-behind o ViewModels.

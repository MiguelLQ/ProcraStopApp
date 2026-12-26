---
name: ProcraStop UI/UX
description: >-
  Design system, XAML/MVVM standards and Shell navigation rules for ProcraStop
  (.NET 11 MAUI, Android-first). Use when designing, creating or modifying any
  screen, component, style, resource, theme, navigation or visual element of
  ProcraStop.Maui11 (or reviewing UI quality). Covers Material 3, Light/Dark
  theming, PS* component catalog, accessibility, performance and the mandatory
  ProcraStop navigation/binding safety rules.
license: MIT
compatibility: .NET 11, .NET MAUI 11, Android-first
---

# ProcraStop UI/UX Engineering Skill

Sistema de conocimiento operativo para diseñar e implementar las interfaces de
**ProcraStop**: app de productividad, hábitos y bienestar académico
(gestión de tareas, hábitos, estrés y autorregulación) construida en
**.NET MAUI 11**, **Android-first**, con Shell, XAML, MVVM y Material 3.

Este skill es la **referencia permanente** de presentación del proyecto. Su
objetivo: interfaces consistentes, modernas y profesionales durante todo el
ciclo de desarrollo, sin contaminar Domain/Application/Infrastructure.

Los documentos de `references/` distinguen de forma explícita lo
**implementado** en `src/ProcraStop.Maui11` de lo **planificado**; si el código
y la documentación difieren, manda el código y hay que actualizar la doc.

---

## 0. Reglas no negociables (leer primero)

1. **Trabaja exclusivamente sobre `src/ProcraStop.Maui11`** cuando te lo pidan.
   Solo toca Domain, Application, Infrastructure, Core o los tests si la tarea
   lo requiere explícitamente y nunca para "parchear" una necesidad visual.
2. **No cambies Domain/Application/Core/Infrastructure** para resolver un
   problema visual. Si un ViewModel necesita datos que no expone, propón el
   cambio y pregunta antes.
3. **No inventes APIs de MAUI 11.** Antes de recomendar un control, propiedad o
   handler, verifica que existe (docs oficiales o el código del proyecto).
   Si dudas, busca el API en Microsoft Learn o en el código del repo.
4. **MVVM obligatorio.** Cero lógica de negocio en code-behind. El code-behind
   solo admite: wiring de DI, subscribe/unsubscribe simétrico de eventos,
   soporte de animación del propio control y handlers de gesto triviales que
   delegan en comandos del ViewModel.
5. **Colores y medidas nunca hardcoded** en páginas: usa los tokens del
   Design System (`references/design-system.md`).
6. **Reglas de seguridad de binding/navegación** (provenidas de bugs reales,
   ver `references/maui11-standards.md` §2.4): nunca `RelativeSource
   AncestorType` dentro de `DataTemplate`; nunca reparentar `Content` de una
   página en runtime; toda navegación vía `ShellNavigation` (compuerta de
   serialización).
7. **No declares "implementado y funcional"** nada que no hayas compilado.
   Verifica con `dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f net11.0-android`
   (target principal) y/o `-f net11.0-windows10.0.19041.0` en Windows.

---

## 1. Cuándo activar este skill

Activa (o se auto-activa) cuando el usuario pida:

- Diseñar o implementar una pantalla, vista o componente ("crea la pantalla de
  X", "rediseña el Dashboard", "haz un card de progreso").
- Crear/modificar estilos, colores, temas, ResourceDictionaries, fuentes.
- Configurar o depurar navegación Shell, tabs, flyout, rutas o deep links.
- Revisar calidad de UI (accesibilidad, rendimiento, consistencia).

Cuando el usuario pida **solo lógica** (ViewModel sin UI, servicios, datos),
este skill aplica solo en lo relativo a bindings y navegación.

---

## 2. Composición con la librería oficial de skills de MAUI

Este skill es **específico de ProcraStop** (tokens, componentes, reglas del
proyecto). Se complementa con las **41 skills oficiales de MAUI**
(`davidortinau/maui-skills`, equipo .NET) para detalle técnico profundo:

| Tema | Skill oficial a cargar |
|---|---|
| Theming Light/Dark, AppThemeBinding | `maui-theming` |
| Shell, tabs, rutas, GoToAsync | `maui-shell-navigation` |
| CollectionView, EmptyView, RefreshView | `maui-collectionview` |
| Compiled bindings, converters, MultiBinding | `maui-data-binding` |
| Safe area / edge-to-edge | `maui-safe-area` |
| Accesibilidad, SemanticProperties | `maui-accessibility` |
| Rendimiento, trimming, AOT | `maui-performance` |
| Razonamiento de diseño para móvil | `ux-first-principles` + `ux-mobile` |
| Guardia anti-APIs obsoletas | `maui-current-apis` |
| Gestos (tap, swipe, drag) | `maui-gestures` |
| DI y resolución de ViewModels por Shell | `maui-dependency-injection` |

Instalación (una vez, por herramienta):

```sh
# Copilot CLI / Claude Code
/plugin marketplace add davidortinau/maui-skills
/plugin install maui-skills@maui-skills

# OpenCode / otros: copiar los directorios de skills que necesites a
# .opencode/skills/ o .claude/skills/ del proyecto.
```

**Regla de resolución:** este skill define *qué* y *con qué identidad*;
las skills oficiales definen *cómo* en detalle técnico. Si ambas contradicen
en algo específico del proyecto (tokens, rutas, componentes PS*), gana este
skill.

---

## 3. Workflow obligatorio para cualquier pantalla o componente

Sigue estos pasos en orden; no salte pasos sin justificarlo:

1. **Comprende el propósito funcional.** ¿Qué decide o hace el usuario aquí?
   ¿Qué módulo es (Dashboard/Tasks/Habits/Stress/Settings/Académico,
   Colaboración, Motivación...)? Lee `references/ux-guidelines.md`.
2. **Inspecciona el repo antes de escribir.** Lista `Components/`,
   `Resources/Styles/`, `Views/` y `ViewModels/` de `ProcraStop.Maui11`.
   **No inventes archivos existentes.** Si una pantalla ya existe, propón
   mejora incremental, no reescritura.
3. **Consulta el Design System** (`references/design-system.md`): usa tokens
   (colores, tipografía, espaciado, shapes, elevación). Prohibido definir
   valores ad-hoc fuera del sistema salvo justificación explícita.
4. **Reutiliza antes de crear.** Antes de un componente nuevo, revisa el
   catálogo (`references/components.md`). Aplica el árbol de decisión:
   ¿control nativo MAUI sirve? → usa el control. ¿Estilo XAML basta? → crea
   `Style` en `Controls.xaml`. ¿Solo un módulo lo usa? → control local del
   módulo. ¿2+ módulos, misma apariencia y propiedades estables? → componente
   `PS*` en `Components/`.
5. **Define la navegación** (`references/shell-navigation.md`): ¿tab, flyout,
   ruta global o back? Registra la ruta idempotente en `AppShell.xaml.cs` y
   navega por ViewModel con `ShellNavigation` usando constantes de `Routes.cs`.
6. **Implementa XAML + ViewModel** con los estándares de
   `references/maui11-standards.md` (compiled bindings, `x:DataType`, estilos
   implícitos, estados vacíos/carga/error).
7. **Verifica la compilación** del target correspondiente. Un cambio no
   compilado no está terminado.
8. **Pasa la checklist de calidad** (`references/quality-checklist.md`) y
   corrige lo que falle antes de entregar.

---

## 4. Resumen del Design System (detalles en `references/design-system.md`)

**Identidad:** productividad + calma + progreso. No dashboard empresarial.

- **Primario:** azul `#4075FF` (light) / `#6590FF` (dark) para acción, foco y
  progreso.
- **Fondos:** Light `#F1F3F8` / Dark `#222631` (`Surface`); superficies
  elevadas (`SurfaceContainer`) Light `#FFFFFF` / Dark `#171B24`.
- **Texto:** `TextPrimary` `#12141B` / `#FEFFFF`; `TextSecondary` `#6F7A8F` /
  `#AAB0C0`.
- **Semánticos:** Success `#46C771`/`#5BD78B`, Warning `#F59E0B`/`#FBBF24`,
  Error `#E5484D`/`#FF6B6E`, Info `#4075FF`/`#6590FF`.
- **Tipografía:** Montserrat (títulos), Inter (cuerpo), Manrope (labels y
  metadatos), `FluentUI` (iconografía). Deuda conocida: `BodyLargeStyle`
  referencia `InterSemiBold`, que no está registrado.
- **Radios:** inputs 8 · botones/chips 14 · cards 18 · sheets/calendario 24 ·
  FAB 28 · píldoras 999.
- **Elevación:** separación por tonalidad primero; sombra discreta solo en el
  FAB (`PSFabStyle`) y scrim en `PSAddSheet`. No existe snackbar ni bottom sheet
  genérico.

Theming: `AppThemeBinding` sobre pares `*Light`/`*Dark` definidos en
`Colors.xaml`; `StaticResource` es el mecanismo actual (1159 usos) y
`DynamicResource` tiene 0 usos. El tema sigue al sistema; el **selector manual
de tema no está implementado** (`SettingsPage` muestra "Apariencia —
Próximamente"). `UseMaterial3=true` está activo en Android: los controles
nativos (pickers, dialogs) heredan el tema del sistema; los controles MAUI usan
los recursos propios del Design System.

---

## 5. Navegación: decisión única y estable

**Estado real:** `AppShell.xaml` usa **Shell con Flyout** (`FlyoutWidth=300`,
cabecera "P"), con 4 tabs inferiores y 5 entradas adicionales de flyout:

```text
4 tabs (primer FlyoutItem, FlyoutDisplayOptions="AsMultipleItems"):
  Inicio (DashboardPage) · Tareas (TasksPage) · Hábitos (HabitsPage) · Ajustes (SettingsPage)
5 entradas de flyout (Shell.TabBarIsVisible="False"):
  Cursos y horarios · Ayuda académica · Proyectos colaborativos ·
  Bienestar digital · Componentes
14 rutas globales registradas en AppShell.xaml.cs (Navigation/Routes.cs)
Stress: integrado en Dashboard (check-in); sin tab ni página propia.
Deep links: notificaciones Android abren task-editor / academic-help-detail.
```

Reglas críticas (detalladas en `references/shell-navigation.md`):

- Rutas de `Routing.RegisterRoute` **jamás duplican** rutas de `ShellContent`;
  el registro es idempotente (`_routesRegistered`).
- Navegación desde ViewModel **siempre** por `ShellNavigation.GoToAsync` /
  `GoBackAsync` (compuerta con lease que descarta dobles toques; nunca
  `Shell.Current.GoToAsync` directo).
- Rutas y constructores de query viven en `Navigation/Routes.cs`; nada de
  strings mágicos.
- Parámetros por query string (`?id=`, `?taskId=`...); nada de estado global
  compartido como transporte de navegación.
- Deuda conocida: 9 destinos de primer nivel entre tabs y flyout, y páginas
  (`AcademicPage`, `StudyToolsPage`, `DesignSystemPage`) presentes a la vez como
  `ShellContent` y como ruta global.

---

## 6. Estados obligatorios en toda pantalla de datos

Toda vista que muestre datos del usuario define los 4 estados:

| Estado | Requisito |
|---|---|
| **Loading** | Indicador discreto o skeleton (`PSLoadingState`); nunca pantalla en blanco. |
| **Empty** | `EmptyView`/`PSEmptyState` con icono + título + texto empático + acción sugerida. |
| **Error** | `PSErrorState` o banner en línea con acción de reintento; nunca depender de un toast. |
| **Loaded** | Contenido con jerarquía clara y acciones rápidas al alcance del pulgar. |

Existen `PSEmptyState`, `PSErrorState` y `PSLoadingState` en `Components/Common`
e `Components/Indicators` (ver `references/components.md`). La cobertura actual
es desigual: revisa pantalla por pantalla antes de declarar un flujo terminado.

---

## 7. Criterios de calidad de entrega (resumen)

Antes de entregar, confirma (checklist completa en
`references/quality-checklist.md`):

- [ ] Compila el target solicitado (Android y/o Windows).
- [ ] Cero colores/medidas hardcoded fuera del Design System.
- [ ] Compiled bindings con `x:DataType` en raíces y plantillas; ninguna
      `RelativeSource AncestorType` dentro de `DataTemplate`.
- [ ] Estados loading/empty/error implementados en la pantalla tocada.
- [ ] Áreas táctiles ≥ 48×48 dp; `SemanticProperties` en elementos icónicos.
- [ ] Contraste de texto ≥ 4.5:1 en ambos temas.
- [ ] Navegación por comandos + `ShellNavigation`; sin acoplamiento entre
      ViewModels ni service locator.
- [ ] Suscripciones a eventos con unsubscribe simétrico en `OnDisappearing`.
- [ ] Dark theme revisado de verdad (no solo "asumo que se ve bien").
- [ ] Diagnóstico revisado: `Trace` `[PS-NAV]`/`[PS-UI]` sin errores nuevos;
      pruebas unitarias en verde (`56/56` en `ProcraStop.UnitTests`).

---

## 8. Estructura real del proyecto de presentación

```text
src/ProcraStop.Maui11/
├── App.xaml / App.xaml.cs          # fusiona 6 diccionarios; OnResume recupera navegación
├── AppShell.xaml / AppShell.xaml.cs# Flyout + 4 tabs + 5 entradas + 14 rutas globales
├── MauiProgram.cs                  # DI (páginas/VMs/App), fuentes y handlers Android
├── Resources/Styles/               # Colors, Typography, Spacing, Shapes, Controls, Styles
├── Resources/Fonts/                # Montserrat, Inter, Manrope, FluentUI, OpenSans
├── Components/                     # 11 componentes PS* implementados:
│   ├── Buttons/     # PSFab
│   ├── Cards/       # PSGradientCard, PSProgressCard, PSStatCard
│   ├── Common/      # PSBadge, PSChip, PSEmptyState, PSErrorState
│   ├── Indicators/  # PSLoadingState
│   ├── Inputs/      # PSInput
│   └── Sheets/      # PSAddSheet
├── Views/                          # 20 páginas + TaskCalendarDayCell (control local)
├── ViewModels/                     # 21 ViewModels (incluye AddSheetViewModel)
├── Navigation/                     # Routes.cs + ShellNavigation.cs
├── Services/                       # SafeUi.cs y servicios de uso de app
├── Platforms/Android/              # MainActivity (deep links), servicios, receivers, worker
└── Converters/                     # Converters de binding (p. ej. InvertedBoolConverter)
```

No crees carpetas ni archivos vacíos "por si acaso" y no añadas componentes
`PS*` sin segundo uso real: 11 es el catálogo implementado, el resto del
catálogo es planificado (`references/components.md` §2.3). No existen
`BasePage`, `AppCrashLogger`, `NavigationSmokeTest`, `PerformanceTracer`,
`CustomSnackbar` ni `Components/Navigation/`. No hay carpeta `Services/` con
snackbar ni selector de tema.

---

## 9. Referencias internas (leer según la tarea)

| Archivo | Cuándo |
|---|---|
| `references/design-system.md` | Siempre: tokens, theming, tipografía, shapes, elevación, motion. |
| `references/maui11-standards.md` | Al escribir XAML/C#: estándares, binding seguro, rendimiento, MAUI 11, layout de artifacts CLI/VS. |
| `references/shell-navigation.md` | Al tocar navegación, rutas, tabs, flyout, deep links o ciclo de vida de páginas. |
| `references/components.md` | Al crear/usar componentes visuales: catálogo PS* real y planificado. |
| `references/ux-guidelines.md` | Al diseñar una pantalla: principios por módulo, estado actual vs objetivo. |
| `references/quality-checklist.md` | Antes de entregar: checklist completa de diseño, XAML, MVVM, a11y, rendimiento. |

## 10. Fuentes técnicas de referencia

- Microsoft Learn: .NET MAUI docs (User interface, Shell, Theming,
  CollectionView, Accessibility, Performance).
- Anuncio .NET 11 (.NET Blog): MAUI 11 adopta CoreCLR como runtime por
  defecto (Android incluido) y mejora la iteración de XAML y controles
  nativos; .NET MAUI DevFlow (experimental) permite inspeccionar el árbol
  visual de una app en ejecución.
- `davidortinau/maui-skills` (MIT): 41 skills del equipo .NET MAUI; las de
  este proyecto se listan en §2.
- Grial UI Kit: referencia de calidad de composición (principios, no copia).
- Material Design 3: foundation de tokens y semántica de color/elevación.

**Prohibido** usar como fuentes: API de Xamarin.Forms sin verificar vigencia,
tutoriales no oficiales desactualizados, o APIs de librerías no presentes en
el proyecto (`CommunityToolkit.Mvvm` es la única librería MVVM referenciada).

# Arquitectura, UI, UX y patrones — ProcraStop

> Documento de referencia para el desarrollo y la evolución de ProcraStop,
> una app **.NET MAUI sobre .NET 11**. Está escrito para tres audiencias simultáneas:
>
> 1. **Desarrollo**: describe capas, patrones, convenciones y recetas reproducibles.
> 2. **Investigación**: conecta cada módulo con la variable dependiente (EPA) sin confundir
>    indicadores conductuales con el instrumento psicométrico.
> 3. **Documentación viva**: sirve de base para crear *skills* de desarrollo asistido.
>
> Versión del documento: **2.0**
> Fecha: **2026-12-25**
> Estado del código: **MVP en .NET 11 / MAUI 11; 56/56 casos de prueba pasan**
> Documento base: [`revision-arquitectura-procrastop.md`](./revision-arquitectura-procrastop.md)

---

## Índice

1. [Ficha y convenciones](#1-ficha-y-convenciones)
2. [Resumen ejecutivo](#2-resumen-ejecutivo)
3. [Contexto metodológico: VI, VD y EPA](#3-contexto-metodológico-vi-vd-y-epa)
4. [Principios de arquitectura](#4-principios-de-arquitectura)
5. [Mapa de capas y dependencias](#5-mapa-de-capas-y-dependencias)
6. [Estructura de la solución](#6-estructura-de-la-solución)
7. [Patrones de arquitectura](#7-patrones-de-arquitectura)
8. [Dominio e invariantes](#8-dominio-e-invariantes)
9. [Modelo de datos](#9-modelo-de-datos)
10. [Persistencia, migraciones y deuda](#10-persistencia-migraciones-y-deuda)
11. [Notificaciones multiplataforma](#11-notificaciones-multiplataforma)
12. [Navegación y arquitectura de información](#12-navegación-y-arquitectura-de-información)
13. [Sistema de diseño y tokens](#13-sistema-de-diseño-y-tokens)
14. [Accesibilidad](#14-accesibilidad)
15. [Estados de interfaz y retroalimentación](#15-estados-de-interfaz-y-retroalimentación)
16. [Onboarding y primera sesión](#16-onboarding-y-primera-sesión)
17. [Matriz de cobertura EPA](#17-matriz-de-cobertura-epa)
18. [Deuda técnica priorizada](#18-deuda-técnica-priorizada)
19. [Estado y decisiones de plataforma .NET 11](#19-estado-y-decisiones-de-plataforma-net-11)
20. [Riesgos](#20-riesgos)
21. [Checklist y criterios de aceptación](#21-checklist-y-criterios-de-aceptación)
22. [Cómo crear skills de desarrollo](#22-cómo-crear-skills-de-desarrollo)
23. [Anexos](#23-anexos)

---

## 1. Ficha y convenciones

### 1.1 Ficha del proyecto

| Campo | Valor |
|---|---|
| Nombre | ProcraStop |
| Tipo | Aplicación móvil multiplataforma (MAUI) con fines académicos y de investigación aplicada |
| Frameworks objetivo | `net11.0-android`; `net11.0-ios;net11.0-maccatalyst` (salvo Linux); `net11.0-windows10.0.19041.0` (solo Windows) |
| SDK / lenguaje | .NET SDK `11.0.100` (`global.json` con `rollForward: latestFeature`); C# 14; nullable e `ImplicitUsings` habilitados |
| Patrón | Clean Architecture pragmática + CQRS ligero + motor de reglas |
| Persistencia | EF Core 11 + SQLite (`procra-v3.db`), `IDbContextFactory<AppDbContext>`, 6 migraciones versionadas + bootstrap de bases anteriores |
| UI | XAML + CommunityToolkit.Mvvm 8.4.2 + Shell; Design System propio (`PS*`) e iconografía Fluent |
| Notificaciones | Plugin.LocalNotification 14.1.1 en Infrastructure; en Android, `AlarmManager` + `WorkManager` + receptores propios |
| Pruebas | xUnit, **56 casos**: 41 `[Fact]` + 3 `[Theory]` con 15 `[InlineData]`, repartidos en 14 archivos de prueba (incluye `UnitTest1.cs` vacío) |
| Estado | MVP operativo en .NET 11; deuda de investigación, accesibilidad y pruebas del motor documentada en §18 |

### 1.2 Convenciones del documento

- **VI**: variable independiente (la intervención ProcraStop).
- **VD**: variable dependiente (procrastinación académica medida con la EPA).
- **D1**: dimensión *postergación de actividades* de la EPA.
- **D2**: dimensión *autorregulación académica* de la EPA.
- **Señal**: dato conductual que la app registra. **No** es una puntuación de la EPA.
- **Regla**: condición + mensaje + acción sugerida del motor. **No** es IA ni una variable del estudio.
- Rutas de archivo relativas a la raíz del repositorio.
- Los bloques `text` describen estructura; los bloques `csharp` y `xml` son ejemplos normativos.
- **Implementado** significa presente en el código y compilado; **propuesto** o **pendiente** significa que todavía no existe en `src/`.

### 1.3 Regla de oro metodológica

> La app **no mide la EPA**. Registra comportamiento de uso. La EPA se aplica antes y después
> con su redacción, escala y puntuación originales. Cualquier métrica interna (balance, riesgo,
> foco) es un **indicador heurístico de la app**, no un constructo psicológico validado.

Esta regla condiciona la arquitectura: separa **datos de investigación** (EPA, participante,
eventos) de **datos de producto** (tareas, hábitos, sesiones).

---

## 2. Resumen ejecutivo

ProcraStop es un MVP operativo en .NET 11 con separación de capas, un motor de reglas
modular, persistencia SQLite versionada por migraciones y cobertura conductual de la EPA
amplia en D1 (postergación) y parcial en D2 (autorregulación). El circuito de investigación
(consentimiento, participante, eventos de uso y exportación) sigue **sin implementar**.

### 2.1 Fortalezas actuales

1. **Dirección de dependencias limpia** en lo esencial: el dominio no conoce la UI ni EF Core; la aplicación no conoce Infrastructure.
2. **Un solo motor de decisiones** en `ProcraStop.Core`, alimentado por 22 reglas modulares de Core y de los módulos Tareas, Hábitos y Estrés.
3. **Entidades ricas** (`StudyTask`, `Course`, `AcademicHelpRequest`, `Habit`, `StudyTechniqueSession`, `ExamSimulation`, `CollaborativeProject`, `Reward`) con invariantes y fábricas `Create`/`Rehydrate`/`FromPersistence`.
4. **Persistencia adecuada para MAUI**: `IDbContextFactory<AppDbContext>`, 17 tablas, índices explícitos, 6 migraciones EF Core 11 y bootstrap idempotente para bases creadas antes del historial de migraciones.
5. **Cobertura conductual implementada**: D1 (primer avance, retraso, inicio al límite, cursos valorados, lecturas por capítulos) y D2 (ayuda académica con ciclo de vida/resultados/recordatorios, exámenes y simulacros, hábitos, Pomodoro persistente, motivación y recompensas).
6. **Resiliencia de UI real**: compuerta de navegación `ShellNavigation` con lease y recuperación tras pausa, `SafeUi.RunAsync` y trazas `Trace.WriteLine` con prefijos `[PS-NAV]` / `[PS-UI]`.
7. **Notificaciones Android operativas**: recordatorios de vencimiento, inicio previsto y ayuda académica, reconciliación periódica cada 12 h y apertura de la tarea/consulta desde la notificación.
8. **Documentación metodológica** que separa explícitamente uso de la app y medición EPA.

### 2.2 Brechas actuales

| Brecha | Impacto | Prioridad |
|---|---|---|
| Sin consentimiento, código de participante, eventos de uso (`AppEvent`) ni exportación | No hay tesis cuantitativa defendible | 🔴 Crítica |
| Cobertura EPA incompleta: asistencia a clases ausente; entrega anticipada, revisión/repaso y lectura ampliada parciales | Indicadores D2 incompletos | 🟠 Alta |
| `NU1903`: `SQLitePCLRaw.lib.e_sqlite3` 2.1.10 (transitivo de `bundle_green` 2.1.10) con vulnerabilidad alta | Seguridad de dependencias | 🟠 Alta |
| Motor sin pruebas directas; `Priority` no se usa en la selección; `RuleCooldowns` nunca se arma y la memoria vive en RAM | Reglas no verificadas y cooldown inefectivo | 🟠 Alta |
| Accesibilidad incompleta: 76 `SemanticProperties`, 0 `AutomationProperties` | Exclusión de usuarios | 🟠 Alta |
| Sin CI ni `.editorconfig`; faltan pruebas de motor, reglas y ViewModels | Regresiones silenciosas | 🟡 Media |
| 90 atributos `FontFamily` en 41 XAML; `InterSemiBold` referenciado sin registrar; deuda visual en estilos | Inconsistencia y coste de mantenimiento | 🟡 Media |
| `ProcraStop.Shared` vacío y `UnitTest1.cs` vacío | Ruido en la solución y en las pruebas | 🟡 Media |
| `SettingsPage` solo enlaza al centro de notificaciones; apariencia manual "Próximamente" | Ajustes incompletos | 🟡 Media |
| Advertencias `NU1510` por referencias explícitas a `Microsoft.Extensions.DependencyInjection.Abstractions` en Core y Application | Ruido de compilación | 🟡 Baja |

### 2.3 Decisión estratégica

La prioridad **no** es añadir pantallas. Es cerrar el circuito de investigación (instrumento,
participante, eventos, exportación), completar la cobertura EPA faltante y después pulir
accesibilidad, deuda del motor, pruebas y CI. La base técnica está sobre .NET 11 con
migraciones versionadas, por lo que el trabajo pendiente es incremental y no requiere
cambios de plataforma.

---

## 3. Contexto metodológico: VI, VD y EPA

### 3.1 Diseño del estudio

| Elemento | Definición |
|---|---|
| Enfoque | Cuantitativo |
| Diseño | Preexperimental de un solo grupo con pretest/postest |
| Alcance | Descriptivo-aplicativo |
| VI | ProcraStop como intervención (uso de módulos) |
| VD | Procrastinación académica medida con la EPA de 12 ítems |
| Instrumento | Escala de Procrastinación Académica (Domínguez Lara et al., 2014) |
| Duración sugerida | 4–6 semanas |
| Muestra objetivo | ≥30 participantes para inferencia; 10–15 para piloto de usabilidad |

### 3.2 Dimensiones de la EPA

| Dimensión | Ítems | Constructo |
|---|---|---|
| D1 — Postergación de actividades | 1, 6, 7 | Tendencia a dejar tareas para el último momento |
| D2 — Autorregulación académica | 2, 3, 4, 5, 8, 9, 10, 11, 12 | Planificación, constancia, búsqueda de ayuda, preparación |

### 3.3 Qué registra la app y qué no

```text
┌─────────────────────────────────────────────────────────────┐
│  EPA (instrumento externo o modo investigación)              │
│  · 12 ítems Likert 1–5                                       │
│  · Pretest y postest                                        │
│  · Puntuación original, sin reinterpretación                 │
└───────────────────────────┬─────────────────────────────────┘
                            │ se vincula por ParticipantCode (pendiente)
┌───────────────────────────▼─────────────────────────────────┐
│  ProcraStop (intervención)                                   │
│  · Tareas, cursos, hábitos, estrés, técnicas, exámenes       │
│  · Señales conductuales con timestamps                       │
│  · Decisiones mostradas y seguidas (eventos) — pendiente      │
│  · Exportación CSV/JSON anonimizada — pendiente               │
└─────────────────────────────────────────────────────────────┘
```

**Prohibiciones de diseño:**

- No presentar una métrica interna como “nivel de procrastinación”.
- No usar el motor de reglas para puntuar la VD.
- No introducir una tercera variable de IA.
- No inferir respuestas EPA a partir del comportamiento.

### 3.4 Modo investigación mínimo (propuesto, no implementado)

El circuito mínimo defendible requiere cuatro piezas:

1. **Consentimiento** versionado con fecha de aceptación.
2. **Código de participante** que etiquete todos los registros.
3. **Eventos de uso** con tipo, entidad, timestamp y versión de app.
4. **Exportación** CSV/JSON con diccionario de datos.

Sin estas cuatro piezas, la app es un producto de productividad, no un instrumento de estudio.
El estado actual es **🔴 ausente**: no existen entidades `AppEvent` ni `ResearchParticipant`,
no hay pantalla de consentimiento ni exportación, y solo existe la base metodológica en
[`alcance-academico.md`](./alcance-academico.md).

---

## 4. Principios de arquitectura

| Principio | Aplicación concreta |
|---|---|
| **Dependencias hacia dentro** | `Domain` no referencia nada; `Core` referencia `Domain`; `Application` referencia `Domain` y `Core`; `Infrastructure` referencia `Application` y `Domain`; `ProcraStop.Maui11` compone todo. |
| **Un motor, muchas reglas** | `DecisionEngine` es único; las reglas viven en `Core/Decisions/Rules` y en `Application/{Tasks,Habits,Stress}/Engine<Módulo>/Rules`. |
| **Composición explícita** | Cada módulo expone `Add<Módulo>Application()` y `Add<Módulo>Infrastructure()`; `MauiProgram` los encadena y registra páginas/ViewModels. |
| **Contratos pequeños** | DTOs y `record`s para cruzar capas; la UI no expone entidades EF. |
| **Persistencia por fábrica** | `IDbContextFactory<AppDbContext>` en lugar de un `DbContext` de larga vida. |
| **Heurísticas etiquetadas** | Todo indicador compuesto se nombra como interno de la app. |
| **Trazabilidad temporal** | Toda señal EPA usa timestamps UTC o fechas locales explícitas y documentadas. |
| **Determinismo del motor** | Ante el mismo contexto y la misma memoria, `DecisionEngine` debe producir la misma decisión (excepto el reloj interno usado en memoria y cooldown). |
| **Fallar de forma segura** | `ShellNavigation.GoToAsync`, `SafeUi.RunAsync` y los handlers capturan y registran con `Trace.WriteLine`; no tumban la app. |
| **Esquema versionado** | Los cambios de esquema se aplican con migraciones EF Core versionadas; las bases anteriores al historial pasan una sola vez por un bootstrap idempotente. |
| **Sin lógica en la UI** | El code-behind solo cablea DI, ciclo de vida y gestos que delegan en comandos. |

---

## 5. Mapa de capas y dependencias

### 5.1 Diagrama de capas

```mermaid
graph TD
    subgraph Presentación
        APP["ProcraStop.Maui11<br/>XAML · ViewModels · Shell · Servicios de plataforma"]
    end
    subgraph Infraestructura
        INF["ProcraStop.Infrastructure<br/>EF Core 11 · Repositorios · Mappers · Recordatorios"]
    end
    subgraph Aplicación
        APL["ProcraStop.Application<br/>Casos de uso · Handlers · DTOs · Métricas · Fachadas"]
    end
    subgraph Núcleo
        CORE["ProcraStop.Core<br/>DecisionEngine · Reglas base · Memoria · Contexto"]
    end
    subgraph Dominio
        DOM["ProcraStop.Domain<br/>Entidades · Enums · ValueObjects · Invariantes"]
    end
    subgraph Sin uso
        SH["ProcraStop.Shared<br/>(vacío)"]
    end

    APP --> APL
    APP --> INF
    INF --> APL
    INF --> DOM
    APL --> DOM
    APL --> CORE
    CORE --> DOM
    SH -.-> APL
```

### 5.2 Reglas de dependencia

| Proyecto | Puede depender de | No puede depender de |
|---|---|---|
| `ProcraStop.Domain` | — | Application, Core, Infrastructure, MAUI |
| `ProcraStop.Core` | Domain | Application, Infrastructure, MAUI |
| `ProcraStop.Application` | Domain, Core | Infrastructure, MAUI |
| `ProcraStop.Infrastructure` | Application, Domain | MAUI |
| `ProcraStop.Maui11` | Application, Infrastructure | — |
| `ProcraStop.Shared` | — | (sin uso actual) |

### 5.3 Verificación de la regla

Antes de fusionar un cambio, comprobar:

```powershell
# El dominio no debe conocer EF Core ni MAUI
Select-String -Path src\ProcraStop.Domain\**\*.cs -Pattern 'Microsoft\.EntityFrameworkCore|Microsoft\.Maui'
# La aplicación no debe conocer la infraestructura
Select-String -Path src\ProcraStop.Application\**\*.cs -Pattern 'ProcraStop\.Infrastructure'
# El núcleo no debe conocer la capa de aplicación ni la infraestructura
Select-String -Path src\ProcraStop.Core\**\*.cs -Pattern 'ProcraStop\.Application|ProcraStop\.Infrastructure'
```

Si aparece una coincidencia real (fuera de comentarios o cadenas de texto), es una violación
de capas y debe resolverse con una abstracción en `Application` e implementación en
`Infrastructure`.

---

## 6. Estructura de la solución

### 6.1 Vista de primer nivel

```text
ProcraStopProject/
├─ ProcraStopProject.slnx
├─ global.json                    SDK 11.0.100 (rollForward: latestFeature)
├─ README.md
├─ docs/
│  ├─ alcance-academico.md
│  ├─ revision-arquitectura-procrastop.md
│  └─ arquitectura-procrastop-maui11.md
├─ .opencode/skills/procra-uiux/   skill de UI/UX y sus referencias
├─ src/
│  ├─ ProcraStop.Domain/
│  ├─ ProcraStop.Core/
│  ├─ ProcraStop.Application/
│  ├─ ProcraStop.Infrastructure/
│  ├─ ProcraStop.Maui11/          app MAUI 11 (única app del proyecto)
│  └─ ProcraStop.Shared/          vacío, sin uso
├─ tests/
│  └─ ProcraStop.UnitTests/
└─ Artifacts/                     capturas y salidas de apoyo (no es código)
```

La salida de compilación por CLI de `ProcraStop.Maui11` se redirige a
`src/ProcraStop.Maui11/artifacts_cli/` mediante `Directory.Build.props` (ver
`maui11-standards.md` §9).

### 6.2 Estructura interna por capa

```text
ProcraStop.Domain/
├─ Academic/Entities/            Course, ClassSchedule
├─ Collaboration/Entities/       CollaborativeProject, CollaborativeParticipant, CollaborativeAssignment
├─ Habits/Entities/              Habit, HabitLog
│           Enums/               HabitTrackingType, HabitUnit
│           ValueObjects/        HabitCompletionRule, HabitSchedule, HabitTarget
├─ Motivation/Entities/          ProgressEvent, Reward, RewardRedemption
├─ Stress/Entities/              StressRecord
│         Enums/                 StressSource
│         ValueObject/           StressLevel
├─ StudyTechniques/Entities/     AcademicHelpRequest, AcademicHelpEvent, ExamSimulation, StudyTechniqueSession
│                  Enums/        AcademicHelpEventKind, AcademicHelpStatus, HelpChannel, HelpRequestStatus, StudyTechniqueType
└─ Tasks/Entities/               StudyTask, Subtask
        Enums/                   AcademicActivityType, ReminderOffset, TaskEffort, TaskItemStatus, TaskPriority

ProcraStop.Core/
└─ Decisions/
   ├─ Context/                   DecisionContext
   ├─ DTOs/                      DecisionResult, DecisionType, DecisionCategory, DecisionViewModel
   ├─ Engine/                    DecisionEngine
   ├─ Enums/                     StressTrend
   ├─ Mappers/                   DecisionMapper, TaskSignalExtractor, HabitSignalExtractor, StressSignalExtractor
   ├─ Memory/                    IDecisionMemoryStore, InMemoryDecisionMemoryStore, DecisionMemory
   ├─ Rules/                     IDecisionRule + Rules/Behavior (7 reglas)
   ├─ Signals/                   UnifiedSignal, TaskSignals, HabitSignals, StressSignals
   └─ DependencyInjection.cs

ProcraStop.Application/
├─ Academic/                     Commands (Create/Update/Delete Course y ClassSchedule), Queries, DTOs,
│                                 Abstractions (ICourseRepository, IClassScheduleRepository),
│                                 Facade (CoursesFacade, AcademicScheduleFacade), DependencyInjection
├─ Collaboration/                Services/CollaborativeProjectService, ICollaborativeProjectRepository, DependencyInjection
├─ Common/                       OperationResult
├─ Dashboard/                    Interfaces (IDashboardProjectionService, ISignalProjectionService,
│                                 IDashboardMaintenanceService), Core/TrendEngine, servicios y persistencia
├─ Decisions/                    DecisionContextBuilder y soporte de señales
├─ Habits/                       Commands, Queries, Abstractions, Interfaces, EngineHabits/Rules, métricas
├─ Motivation/                   Servicios de puntos, recompensas y canjes
├─ Notifications/                ReminderSchedule, ReminderScheduleStatus, IReminderScheduleRepository, IReminderHistoryRepository, IReminderDiagnosticsService
├─ Stress/                       Commands, Queries, Abstractions, EngineStress/Rules, métricas
├─ StudyTechniques/              Services (AcademicHelpService, AcademicHelpMetricsService, ExamPreparationService,
│                                 ExamSimulationService, ExamTopicParser, StudyDashboardService,
│                                 StudyRecommendationEngine, StudyTechniqueCatalogService), Commands (RegisterStudySession),
│                                 DTOs, Abstractions
└─ Tasks/                        Commands, Queries, Abstractions, Analytics, EngineTask/Rules, Services (TaskReminderSchedulingExtensions, ExamPlanBuilder), Facade

ProcraStop.Infrastructure/
├─ DBContext/                    AppDbContext, AppDbContextDesignFactory, DatabasePerformanceInterceptor,
│                                PersistenceDependencyInjection, Migrations/ (6 migraciones + snapshot)
├─ Academic/                     Persistence, Repositories, Mappers, DependencyInjection
├─ Collaboration/                Persistence, Repositories, DependencyInjection
├─ Dashboard/                    Persistence, Services, DependencyInjection
├─ Habits/                       Persistence, Repositories, Mappers, DependencyInjection
├─ Motivation/                   Persistence, Repositories, DependencyInjection
├─ Stress/                       Persistence, Repositories, Configs, DependencyInjection
├─ StudyTechniques/              Persistence, Repositories, Mappers, DependencyInjection
└─ Tasks/                        Persistence, Repositories, Services (TaskReminderService), DependencyInjection

ProcraStop.Maui11/
├─ App.xaml / App.xaml.cs        recursos globales y recuperación al reanudar
├─ AppShell.xaml / AppShell.xaml.cs  Flyout + 4 tabs + rutas globales
├─ MauiProgram.cs                DI, fuentes, handlers Android e inicialización de BD
├─ Directory.Build.props         salida CLI a artifacts_cli\
├─ Components/                   PSFab (Buttons); PSGradientCard, PSProgressCard, PSStatCard (Cards);
│                                PSBadge, PSChip, PSEmptyState, PSErrorState (Common);
│                                PSLoadingState (Indicators); PSInput (Inputs); PSAddSheet (Sheets)
├─ Views/                        Academic, AppUsage, Collaboration, Dashboard, DesignSystem, Habits,
│                                Motivation, Notifications, Settings, StudyTechniques, Tasks
│                                (+ Tasks/Controls/TaskCalendarDayCell)
├─ ViewModels/                   Academic, AppUsage, Collaboration, Common (AddSheetViewModel), Dashboard,
│                                DesignSystem, Habits, Motivation, Notifications, Settings, StudyTechniques, Tasks
├─ Navigation/                   Routes.cs, ShellNavigation.cs
├─ Services/                     SafeUi.cs, AppUsage/ (IAppUsageService, UnsupportedAppUsageService), Converters/ (InvertedBoolConverter)
├─ Resources/Styles/             Colors.xaml, Typography.xaml, Spacing.xaml, Shapes.xaml, Controls.xaml, Styles.xaml
├─ Resources/Fonts/              Montserrat*, Inter*, Manrope*, OpenSans*, FluentSystemIcons + FluentUI.cs
└─ Platforms/Android/            MainActivity, MainApplication, AndroidManifest.xml,
                                 Services/ (AndroidTaskReminderService, AndroidAppUsageService,
                                 AndroidReminderDiagnosticsService, ReminderRuntime, TaskReminderReceiver,
                                 TaskReminderSystemReceiver), Workers/ReminderReconciliationWorker.cs
```

### 6.3 Convenciones de nombres

| Elemento | Convención | Ejemplo |
|---|---|---|
| Entidad | Sustantivo singular | `StudyTask`, `ExamSimulation`, `StressRecord` |
| Comando | `<Verbo><Entidad>Command` | `CreateTaskCommand` |
| Handler | `<Comando>Handler` | `CreateTaskCommandHandler` |
| Query | `Get<Entidad>Query` | `GetTasksQuery` |
| DTO | `<Entidad>Dto` | `CourseMetricDto` |
| Repositorio | `I<Entidad>Repository` | `ITaskRepository`, `IStudyTechniqueSessionRepository` |
| Servicio de aplicación | `<Dominio>Service` | `ExamPreparationService` |
| Regla | `<Comportamiento>Rule` | `AvoidingHardTasksRule` |
| Página | `<Sustantivo>Page` | `TechniqueLibraryPage` |
| ViewModel | `<Página>ViewModel`; hay excepciones consolidadas (`DashboardViewModel`, `TaskEditorViewModel`, `AddSheetViewModel`, `CollaborativeProjectsViewModel`, `CreateHabitViewModel`, `HabitDetailViewModel`) | `TasksPageViewModel` |
| Módulo DI | `Add<Módulo>Application()` / `Add<Módulo>Infrastructure()` | `AddStudyTechniquesApplication()` |
| Ruta global | kebab-case en `Navigation/Routes.cs` | `task-editor`, `academic-help-detail` |
| Migración EF | `<timestamp>_<NombrePascalCase>` | `20261127015611_AddMotivationAndRewards` |

---

## 7. Patrones de arquitectura

### 7.1 CQRS ligero

**Qué es.** Separación de lecturas (queries) y escrituras (commands) sin event sourcing ni buses
de mensajes. Cada operación tiene su propio objeto y su propio handler.

**Estructura típica:**

```text
Application/Tasks/Commands/CreateTask/
├─ CreateTaskCommand.cs          # datos de entrada
└─ CreateTaskCommandHandler.cs   # orquestación
Application/Tasks/Queries/GetTasks/
├─ GetTasksQuery.cs
└─ GetTasksQueryHandler.cs
```

**Reglas:**

1. Un handler hace **una** cosa y devuelve un resultado explícito (`Guid`, DTO o `void`).
2. El handler no conoce XAML, Shell ni `Page`.
3. Las validaciones de negocio viven en el dominio; el handler solo orquesta.
4. Los errores de infraestructura se envuelven en `InvalidOperationException` con contexto.
5. Las queries no modifican estado.
6. Los handlers reciben `TimeProvider` cuando manejan fechas (por defecto `TimeProvider.System`) para poder probarse.

**Ejemplo real simplificado — comando:**

```csharp
public sealed class CreateTaskCommandHandler
{
    private readonly ITaskRepository _repository;
    private readonly ITaskReminderService _reminderService;
    private readonly TimeProvider _timeProvider;

    public CreateTaskCommandHandler(
        ITaskRepository repository,
        ITaskReminderService reminderService,
        TimeProvider? timeProvider = null)
    {
        _repository = repository;
        _reminderService = reminderService;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public Task<Guid> HandleAsync(
        CreateTaskCommand command,
        CancellationToken cancellationToken = default)
        => HandleAsyncCore(command, cancellationToken);
}
```

El handler crea `StudyTask` (el dominio valida), aplica plan académico y etiquetas
(`SetTags`, `SetAcademicPlan`), persiste con el repositorio y sincroniza recordatorios con
`_reminderService.SyncTaskRemindersAsync(task, _timeProvider, cancellationToken)`.
El recordatorio se programa después de persistir y un fallo de recordatorio se registra con
`Debug.WriteLine` sin perder la tarea creada.

**Anti-patrón:** handler que actualiza la UI, muestra un snackbar o navega. Eso pertenece al ViewModel.

### 7.2 Repositorios

**Contrato** en `Application/<Módulo>/Abstractions`; **implementación** en
`Infrastructure/<Módulo>/Repositories`.

```csharp
// Application/Tasks/Abstractions
public interface ITaskRepository
{
    Task<StudyTask?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(StudyTask task, CancellationToken ct = default);
    Task UpdateAsync(StudyTask task, CancellationToken ct = default);
    Task<IReadOnlyList<StudyTask>> GetAllAsync(CancellationToken ct = default);
}
```

**Reglas:**

- El repositorio devuelve **entidades de dominio**, no entidades EF.
- El mapeo entidad EF ↔ dominio ocurre en `Infrastructure/*/Mappers` o en la persistencia del módulo.
- Cada método abre su propio `DbContext` desde `IDbContextFactory<AppDbContext>`.
- Los repositorios no contienen reglas de negocio.
- Los índices se declaran en `AppDbContext` y se verifican en `DatabaseIndexPlanTests`.
- `IReliableTaskRepository` es una capacidad opcional que implementa `TaskRepository` para detectar/actualizar de forma segura tareas existentes.

**Deuda conocida:** no hay `IUnitOfWork`; las operaciones compuestas no son transaccionales.
La sincronización de recordatorios ocurre después de guardar; un fallo de notificación no revierte
la escritura ni se reintenta con outbox (el worker de reconciliación corrige estados pendientes).

### 7.3 Inyección de dependencias modular

**Composición real en `MauiProgram.cs`:**

```csharp
var databasePath = Path.Combine(FileSystem.AppDataDirectory, "procra-v3.db");
builder.Services
    .AddPersistence(databasePath)
    .AddCoreDependencyInjection()
    .AddDashboardApplication().AddDashboardInfrastructure()
    .AddAcademicApplication().AddAcademicInfrastructure()
    .AddTasksApplication().AddTasksInfrastructure()
    .AddStressApplication().AddStressInfrastructure()
    .AddStudyTechniquesApplication().AddStudyTechniquesInfrastructure()
    .AddHabitsApplication().AddHabitsInfrastructure();
builder.Services.AddCollaborationApplication().AddCollaborationInfrastructure();
builder.Services.AddMotivationApplication().AddMotivationInfrastructure();
```

Después de `builder.Build()` se llama a
`PersistenceDependencyInjection.InitializeDatabase(app.Services)`, que aplica migraciones y
bootstrap de bases anteriores. En `MainApplication` (Android) se inicializa
`ReminderRuntime.Initialize(app.Services)` para que los receptores resuelvan servicios.

**Cada módulo** registra sus capas con dos métodos:

```csharp
public static class DependencyInjection
{
    public static IServiceCollection AddAcademicApplication(this IServiceCollection services) { /* handlers, reglas, fachada */ }
    public static IServiceCollection AddAcademicInfrastructure(this IServiceCollection services) { /* repositorios, persistencia */ }
}
```

**Servicios de plataforma registrados condicionalmente en `MauiProgram`:**

| Condición | Registro |
|---|---|
| `#if ANDROID` | `IAppUsageService → AndroidAppUsageService` (singleton), `AndroidTaskReminderService` (singleton), `ITaskReminderService` y `IAcademicHelpReminderService → AndroidTaskReminderService` (singleton), `IReminderDiagnosticsService → AndroidReminderDiagnosticsService` (singleton) |
| `#if !ANDROID` | `IAppUsageService → UnsupportedAppUsageService` (singleton) |

**Ciclos de vida usados:**

| Registro | Ciclo | Motivo |
|---|---|---|
| Handlers, reglas `IDecisionRule` | `Transient` (las 5 reglas de Estrés son `Scoped`) | Sin estado entre operaciones |
| Repositorios | `Scoped` | Abren su propio contexto |
| `IDbContextFactory<AppDbContext>` | Singleton (fábrica EF) | Crea contextos cortos |
| `IDecisionMemoryStore` / `DecisionEngine` | `Singleton` (memoria en RAM) | Comparte memoria entre evaluaciones |
| `DatabasePerformanceInterceptor` | `Singleton` | Intercepta todas las consultas |
| `TaskReminderService` (Infrastructure) | `Singleton` | Servicio de notificaciones base |
| Páginas y ViewModels | `Transient` | Se recrean por navegación; reciben su ViewModel por constructor |
| `TimeProvider` | `Singleton` (`TimeProvider.System` vía `TryAddSingleton`) | Reloj inyectable |

**Regla:** un módulo nuevo debe registrarse en `Application` (`Add<X>Application`),
`Infrastructure` (`Add<X>Infrastructure`), en `MauiProgram` y, si tiene páginas/ViewModels,
en los registros `AddTransient` de `MauiProgram`.

### 7.4 Motor de reglas

**Ubicación:** `src/ProcraStop.Core/Decisions/Engine/DecisionEngine.cs`.

**Flujo real de `Evaluate(DecisionContext context)`:**

```mermaid
flowchart TD
    A[DecisionContext + señales] --> B[Filtrar reglas por IsMatch]
    B --> C[Excluir reglas en cooldown]
    C --> D{¿Hay reglas?}
    D -- No --> E[DefaultDecision]
    D -- Sí --> F[CreateDecision context, signals para cada regla]
    F --> G[Agrupar por Category y sumar Score]
    G --> H[Elegir categoría con mayor TotalScore; primaria = Top de esa categoría]
    H --> I[Secundarias: categorías siguientes compatibles, hasta 2]
    I --> J[Repartir insights en TaskInsights / HabitInsights / SecondaryInsights]
    J --> K[Actualizar memoria: LastDecisionType, LastDecisionTime, BurnoutAlertsLast24h]
    K --> L[DecisionResult]
```

**Detalles verificados del comportamiento actual:**

1. **Filtro**: `IsMatch(context)` y `!IsInCooldown(rule, memory)`; si no queda ninguna regla, devuelve `DefaultDecision` (Warning si `Stress.CurrentLevel > 0.6`, si no Info). `DefaultDecision` no actualiza memoria.
2. **Evaluación**: cada regla devuelve `DecisionResult` con `Message`, `Type`, `SuggestedAction?`, `Reason?`, `Score` y `Category`; no recibe estado mutado.
3. **Agrupación**: se suma `Score` por `Category`; gana la categoría con mayor suma y su resultado de mayor `Score` es la decisión primaria.
4. **Soporte**: se toman hasta 2 categorías siguientes compatibles (`misma categoría`, `Performance + Behavior`, o `Risk` con cualquier categoría). Los mensajes se reparten por categoría: `Performance → TaskInsights`, `Behavior/Recovery → HabitInsights`, resto → `SecondaryInsights`.
5. **Memoria**: `UpdateMemory` guarda `LastDecisionType`, `LastDecisionTime` e incrementa `BurnoutAlertsLast24h` si `Type == Critical`. **No escribe `RuleCooldowns`**, aunque `DecisionMemory.RuleCooldowns` existe e `IsInCooldown` comprueba una ventana de 30 minutos: en la práctica el cooldown está declarado pero no se arma. `InMemoryDecisionMemoryStore` es un singleton en RAM y se pierde al reiniciar.
6. **`Priority`**: la propiedad existe en `IDecisionRule` y en las reglas, pero el motor no la usa para desempatar ni seleccionar.

**Contrato de regla real:**

```csharp
public interface IDecisionRule
{
    int Priority { get; }                 // declarada; el motor aún no la usa
    DecisionCategory Category { get; }
    bool IsMatch(DecisionContext context);
    DecisionResult CreateDecision(
        DecisionContext context,
        IReadOnlyList<UnifiedSignal> signals);
}
```

**Reglas registradas: 22 en total**

| Módulo | Registro | Reglas |
|---|---|---|
| Tareas (5) | `AddTasksApplication` | `OverdueOverloadRule`, `QuickWinRule`, `MomentumRule`, `OverPlanningRule`, `AvoidingHardTasksRule` |
| Hábitos (5) | `AddHabitsApplication` | `HighDisciplineRule`, `LowConsistencyRule`, `RecoveryMomentumRule`, `HighFailureRule`, `MomentumGrowthRule` |
| Estrés (5) | `AddStressApplication` (Scoped) | `HighStressRule`, `RecoveryNeededRule`, `HighStressRisingRule`, `HighStressLowRecoveryRule`, `RecoveryOpportunityRule` |
| Núcleo — comportamiento (7) | `AddCoreDependencyInjection` | `FakeProductivityRule`, `BurnoutRiskRule`, `FakeProductivityWithStressRule`, `BurnoutWithStressRule`, `LowStressHighEfficiencyRule`, `OverloadWithStressRule`, `StablePerformanceRule` |

**Reglas de diseño del motor:**

1. **Determinismo**: mismo contexto + misma memoria ⇒ misma decisión.
2. **Cooldown**: la intención es 30 minutos por regla para no repetir el mismo consejo; hoy **no está operativo** porque `UpdateMemory` no registra `RuleCooldowns` (deuda §18).
3. **Una principal + secundarias**: máximo 2 insights de apoyo.
4. **Explicación obligatoria**: `Message`, `Reason`, `SuggestedAction`.
5. **Prioridad**: debe usarse como desempate o eliminarse; hoy no se aplica en la selección.
6. **Memoria efímera**: `InMemoryDecisionMemoryStore` se pierde al reiniciar; documentarlo o persistirlo.
7. **Versionado**: añadir `RulesVersion` cuando el estudio esté en curso.
8. **No medir la VD**: el motor recomienda; no puntúa procrastinación.

**Cómo añadir una regla:**

1. Crear la clase en `Application/<Módulo>/Engine<Módulo>/Rules/`.
2. Implementar `IsMatch` con señales tipadas del contexto.
3. Implementar `CreateDecision(context, signals)` devolviendo `DecisionResult` con mensaje, razón, acción y `Score`.
4. Registrarla en el `DependencyInjection` del módulo como `IDecisionRule`.
5. Añadir prueba unitaria con caso positivo, negativo y límite.
6. Documentarla en la tabla de catálogo.

### 7.5 Proyecciones

**Qué son.** Servicios que combinan señales de varios módulos para producir un modelo de lectura
para la UI (dashboard, analítica, resumen). No persisten estado.

**Implementación actual:** `Application/Dashboard` expone `IDashboardProjectionService`,
`ISignalProjectionService` e `IDashboardMaintenanceService`, con `TrendEngine` en
`Application/Dashboard/Core`; `Application/Tasks/Analytics/TaskAnalyticsService` y los
servicios de ayuda académica/exámenes producen métricas D1/D2.

**Reglas:**

- Una proyección no escribe en base de datos.
- No contiene lógica de presentación (colores, textos de UI).
- Devuelve DTOs inmutables o `record`s.
- Debe poder probarse sin MAUI.

### 7.6 Fachadas

**Qué son.** Un punto de entrada simplificado para la UI cuando un módulo expone muchas operaciones.

**Estado actual:** implementadas `CoursesFacade`, `AcademicScheduleFacade` y `TasksFacade`
(con `ICoursesFacade`, `IAcademicScheduleFacade`, `ITasksFacade`). No hay
`NotImplementedException` en `src/`.

**Regla:** una fachada solo agrupa; no añade lógica de negocio ni duplica handlers.

### 7.7 Mappers

**Ubicación:** `Infrastructure/*/Mappers` y persistencia (EF ↔ dominio); `Application/*/Mappers`
y `Core/Decisions/Mappers` (señales ↔ dominio/DTO).

**Reglas:**

- Un mapper es estático y sin estado.
- `Rehydrate` / `FromPersistence` reconstruyen entidades sin disparar validaciones de creación.
- `Create` aplica invariantes y fechas.
- Nunca exponer entidades EF a la UI.

### 7.8 Servicios de plataforma

**Ubicación:** interfaces en `Application` y en `Services/AppUsage` de la app; implementaciones
en `Infrastructure` y en `Platforms/Android`.

| Contrato | Implementación | Ubicación |
|---|---|---|
| `ITaskReminderService` | `TaskReminderService` | `src/ProcraStop.Infrastructure/Tasks/Services/TaskReminderService.cs` (Plugin.LocalNotification) |
| `ITaskReminderService` + `IAcademicHelpReminderService` | `AndroidTaskReminderService` | `src/ProcraStop.Maui11/Platforms/Android/Services/AndroidTaskReminderService.cs` |
| `IReminderDiagnosticsService` | `AndroidReminderDiagnosticsService` | `src/ProcraStop.Maui11/Platforms/Android/Services/AndroidReminderDiagnosticsService.cs` |
| `IAppUsageService` | `AndroidAppUsageService` / `UnsupportedAppUsageService` | `Platforms/Android/Services/` y `Services/AppUsage/` |
| Converters | `InvertedBoolConverter` | `Services/Converters/` |

**Regla:** la interfaz vive en `Application` (o en `Services/AppUsage` para presentación); la
implementación específica de plataforma vive en la app MAUI. El code-behind no resuelve
servicios con `App.Current?.Handler?.MauiContext`.

---

## 8. Dominio e invariantes

### 8.1 `StudyTask` y `Subtask`

Entidad central. Campos relevantes:

| Campo | Tipo | Uso |
|---|---|---|
| `Title` | `string` | No vacío |
| `Description` | `string?` | Detalle |
| `DueDate` | `DateTime?` | Fecha límite |
| `ReminderDate` | `DateTime?` | Aviso de vencimiento |
| `Priority` | `TaskPriority` | `Low`, `Medium`, `High` |
| `Status` | `TaskItemStatus` | `Pending`, `InProgress`, `Completed` |
| `IsArchived` | `bool` | Exclusión de métricas activas |
| `CourseId` | `Guid?` | Vínculo con curso |
| `EstimatedMinutes` | `int?` | Estimación |
| `CreatedAtUtc` | `DateTime` | Inicio de la ventana de postergación |
| `CompletedAtUtc` | `DateTime?` | Cierre |
| `ActivityType` | `AcademicActivityType` | `Task`, `Reading`, `Exam`, `Deliverable` |
| `PlannedStartDate` | `DateTime?` | Inicio previsto declarado |
| `StartedAtUtc` | `DateTime?` | Primer avance real |
| `FirstStep` | `string?` | Activación conductual |
| `PlannedReviewDate` | `DateTime?` | Revisión previa |
| `ReviewedAtUtc` | `DateTime?` | Revisión realizada |
| `Tags` | colección | Hasta 6 etiquetas; `SetTags` recorta `#`, elimina `\|`, quita duplicados |
| `Subtasks` | `IReadOnlyCollection<Subtask>` | Hitos, capítulos o temas |

**Invariantes y métodos:**

1. `Title` no vacío.
2. `PlannedStartDate` no puede ser posterior a `DueDate`.
3. Un hito (`Subtask.PlannedDate`) no puede planificarse después de la fecha límite.
4. `Exam` requiere `DueDate`; el plan de temas se genera con `ExamPlanBuilder`.
5. `Deliverable` exige `MarkReviewed()` (con `ReviewedAtUtc`) antes de `Complete()`; la revisión solo aplica a `Deliverable`, debe ser ≤ `DueDate` y ≥ `PlannedStartDate`.
6. `MarkReviewed()` exige todas las subtareas completadas.
7. `Complete()` registra `CompletedAtUtc`; la cancelación de recordatorios la coordina el handler que llama a `SyncTaskRemindersAsync`.
8. `Archive()` marca `IsArchived` y excluye de métricas activas; los handlers sincronizan/cancelan recordatorios.
9. `Reading` usa subtareas como capítulos/secciones; el primer capítulo completo marca el primer avance.
10. `SetReminder`, `SetEstimatedMinutes`, `SetTags`, `SetAcademicPlan` validan y asignan; `Start()` registra `StartedAtUtc`.

### 8.2 `Course` y `ClassSchedule`

| Campo | Tipo | Uso |
|---|---|---|
| `Name`, `Description`, `Color`, `CreatedAt` | — | Identidad y presentación |
| `InterestLevel` | `int?` (1–5) | Contexto declarado opcional |
| `DifficultyLevel` | `int?` (1–5) | Contexto declarado opcional |
| `AppraisedAtUtc` | `DateTime?` | Momento de la valoración |

**Invariante:** `SetAppraisal` exige que `InterestLevel` y `DifficultyLevel` estén entre 1 y 5
o sean `null`.

**Principio:** la valoración es contexto, **no** sustituto de la conducta.

`ClassSchedule` modela el horario semanal: `CourseId`, `DayOfWeek`, `StartTicks`/hora de inicio,
`EndTicks`/hora de fin, `Classroom`, `Instructor`, `ReminderMinutesBefore`, `IsActive`.
El recordatorio de clase aún no se usa para asistencia (ver §17).

### 8.3 `AcademicHelpRequest` y `AcademicHelpEvent`

| Campo | Uso |
|---|---|
| `TaskId`, `CourseId` | Vínculo opcional con tarea/curso |
| `Topic`, `Question` | Tema y pregunta concreta |
| `Channel` | `CourseMaterial`, `Classmate`, `Teacher`, `AcademicSupport` |
| `ContactName` | Persona o recurso de apoyo |
| `Status` | `Planned`, `Requested`, `Resolved`, `Cancelled`, `Archived` |
| `CreatedAtUtc` | Inicio de la necesidad |
| `RequestedAtUtc` | Momento de pedir ayuda |
| `ResolvedAtUtc` | Momento de resolver |
| `ReminderAtUtc` | Recordatorio programado |
| `Response`, `Solution`, `Notes`, `ResourceUsed` | Resultado registrado (`RecordOutcome`) |
| `History` | `AcademicHelpEvent` (`Kind`, `OccurredAtUtc`) |

**Invariante:** una solicitud requiere tema y pregunta; el flujo es
`Planned → Requested → Resolved`, con `Cancel()`, `Archive()` y `Reopen()` permitidos según estado.
Los eventos registran `Created`, `Edited`, `Requested`, `Resolved`, `Cancelled`, `Archived`,
`Reopened`, `ReminderScheduled`, `OutcomeRecorded`.

**Métricas:** tiempo hasta pedir ayuda, tiempo hasta resolver, consultas estancadas (≥ 2 días
en `Planned` o sin resolver), resultados registrados y recordatorios.

### 8.4 `ExamSimulation` y `StudyTechniqueSession`

**`ExamSimulation`:**

| Campo | Regla |
|---|---|
| `ExamTaskId` | Vínculo al examen |
| `Score` | Entero 0–100; fuera de rango se rechaza |
| `Errors` | Texto opcional ≤ 1000 caracteres; espacios → `null` |
| `TakenAtUtc` | Fecha del intento |

**Principio:** cada intento se conserva; no se sobrescribe el historial.

**`StudyTechniqueSession`:**

| Campo | Uso |
|---|---|
| `TaskId` | Vínculo opcional |
| `CourseName`, `Topic` | Contexto académico |
| `Technique` | `StudyTechniqueType` |
| `PlannedMinutes`, `CompletedMinutes` | Dedicación |
| `FocusBefore`, `EnergyBefore`, `ConfidenceBefore`, `ConfusionAfter` | Enteros 1–5 (se limitan al rango) |
| `ProgressPercent` | 0–100 |
| `PomodoroCycles` | Ciclos completados en Pomodoro |
| `HelpStatus` | `AcademicHelpStatus` |
| `StartedAtUtc`, `CompletedAtUtc`, `Notes` | Ciclo de vida de la sesión |

El creado por Pomodoro persiste la sesión al completar; el historial y la biblioteca de técnicas
se alimentan de estas sesiones.

### 8.5 Otras entidades

- **`Habit` / `HabitLog`**: hábito con `Name`, `Unit`, `Target` (`HabitTarget`), `Schedule`
  (`HabitSchedule`), `CompletionRule` (`HabitCompletionRule`), `Weight`, `IsActive`,
  `TrackingType` (`Quantitative`, `Binary`); métodos `CalculateProgress`, `IsCompleted`,
  `IsScheduledFor`, `IsCompleted(int value)`. `HabitLog`: `HabitId`, `Date`, `Value ≥ 0`, `Notes`.
- **`StressRecord`**: `Level` en 0–1 (se limita con `Math.Clamp`), `Source` (`Manual`/`System`) y
  `Timestamp` UTC. `StressRecord` es la única entidad de estrés; el check-in se registra con
  fuente `Manual` (no hay una entidad separada de check-in).
- **`CollaborativeProject`**: `Name` ≤ 160, `Objective` ≤ 1000, `DueDate?`, `IsArchived?`,
  participantes únicos con nombre ≤ 120 (`CollaborativeParticipant`), asignaciones con una por
  tarea (`CollaborativeAssignment`); una persona asignada debe pertenecer al proyecto; permite
  alternar el completado de la asignación. Es colaboración **local**, sin identidad ni sincronización.
- **`ProgressEvent`**: `Source`, `SourceKey`, `Kind`, `Description`, `Points`, `OccurredAtUtc`;
  índice único por `(Source, SourceKey, Kind)` para evitar puntos duplicados.
- **`Reward`**: `Name` ≤ 160, `Cost` 10–10000, `IsActive`.
- **`RewardRedemption`**: registro de canje con fecha de canje (`RedeemedAtUtc`).

### 8.6 Enumeraciones

```csharp
public enum AcademicActivityType { Task = 0, Reading = 1, Exam = 2, Deliverable = 3 }
public enum TaskPriority { Low = 1, Medium = 2, High = 3 }
public enum TaskItemStatus { Pending = 1, InProgress = 2, Completed = 3 }
public enum TaskEffort { Unknown = 0, Quick = 1, Medium = 2, Heavy = 3 }
public enum ReminderOffset
{
    None = 0, OneMinuteBefore = 1, FiveMinutesBefore = 5,
    ThirtyMinutesBefore = 30, OneHourBefore = 60, OneDayBefore = 1440
}
public enum HabitTrackingType { Quantitative = 1, Binary = 2 }
public enum HabitUnit { Minutes = 1, Repetitions = 2, Sessions = 3 }
public enum StressSource { Manual, System }
public enum AcademicHelpEventKind
{
    Created, Edited, Requested, Resolved, Cancelled, Archived, Reopened,
    ReminderScheduled, OutcomeRecorded
}
public enum AcademicHelpStatus { NotNeeded = 0, Suggested = 1, Requested = 2, Avoided = 3 }
public enum HelpChannel { CourseMaterial = 0, Classmate = 1, Teacher = 2, AcademicSupport = 3 }
public enum HelpRequestStatus { Planned = 0, Requested = 1, Resolved = 2, Cancelled = 3, Archived = 4 }
public enum StudyTechniqueType
{
    Pomodoro = 1, ActiveRecall = 2, SpacedRepetition = 3, Feynman = 4, CornellNotes = 5,
    Interleaving = 6, PracticeProblems = 7, ExamSimulation = 8, ConceptMap = 9, ErrorLog = 10
}
```

---

## 9. Modelo de datos

### 9.1 Tablas actuales (17)

| Tabla | Entidad de dominio | Propósito |
|---|---|---|
| `Tasks` | `StudyTask` | Tareas, lecturas, exámenes, entregables |
| `Subtasks` | `Subtask` | Hitos, capítulos, temas |
| `Courses` | `Course` | Cursos con valoración opcional |
| `ClassSchedules` | `ClassSchedule` | Horario semanal |
| `Habits` | `Habit` | Hábitos de estudio |
| `HabitLogs` | `HabitLog` | Registro diario |
| `StressRecords` | `StressRecord` | Check-in de bienestar y señales de estrés |
| `StudyTechniqueSessions` | `StudyTechniqueSession` | Sesiones de técnicas y Pomodoro |
| `ExamSimulations` | `ExamSimulation` | Historial de simulacros |
| `AcademicHelpRequests` | `AcademicHelpRequest` | Consultas académicas y resultados |
| `CollaborativeProjects` | `CollaborativeProject` | Proyectos colaborativos locales |
| `ProgressEvents` | `ProgressEvent` | Puntos de motivación (idempotentes) |
| `Rewards` | `Reward` | Catálogo de recompensas |
| `RewardRedemptions` | `RewardRedemption` | Canjes |
| `SystemSnapshots` | — (persistencia de dashboard) | Instantáneas del sistema para proyecciones |
| `ReminderHistory` | — (persistencia de notificaciones) | Historial de avisos |
| `ReminderSchedules` | `ReminderSchedule` (Application) | Estado de avisos pendientes/reintentos |

**No existe tabla `DecisionMemories`**: la memoria del motor vive en RAM
(`InMemoryDecisionMemoryStore`). Tampoco hay tabla de check-ins de estrés (ver §8.5).

### 9.2 Relaciones principales

```mermaid
erDiagram
    Course ||--o{ StudyTask : "CourseId"
    Course ||--o{ ClassSchedule : "CourseId"
    StudyTask ||--o{ Subtask : "TaskId"
    StudyTask ||--o{ StudyTechniqueSession : "TaskId (opcional)"
    StudyTask ||--o{ ExamSimulation : "ExamTaskId"
    Habit ||--o{ HabitLog : "HabitId"
    StudyTask ||--o{ AcademicHelpRequest : "TaskId (opcional)"
    Course ||--o{ AcademicHelpRequest : "CourseId (opcional)"
    AcademicHelpRequest ||--o{ AcademicHelpEvent : "History"
    StudyTask ||--o{ ReminderHistory : "TaskId"
    StudyTask ||--o{ ReminderSchedules : "TaskId"
```

### 9.3 Índices

Los índices se declaran en `AppDbContext` con `HasIndex` y se verifican con
`DatabaseIndexPlanTests` (9 planes de índice comprobados):

- `Tasks`: `(IsArchived, DueDate)`, `(IsArchived, CreatedAtUtc)`.
- `Courses` / `ClassSchedules`: `(IsActive, DayOfWeek, StartTicks)`, `(IsActive, Name)` y horario por curso.
- `Subtasks`: `TaskId`.
- `Habits` / `HabitLogs`: `(HabitId, Date)`, `Date`, `(IsActive, Name)`.
- `StudyTechniqueSessions`: `TaskId`, `StartedAtUtc`.
- `ExamSimulations`: `(ExamTaskId, TakenAtUtc)`.
- `AcademicHelpRequests`: `(Status, CreatedAtUtc)`, `TaskId`; `AcademicHelpEvents`: `(TaskId, OccurredAtUtc)`, `OccurredAtUtc`.
- `StressRecords`: `Timestamp`.
- `ReminderSchedules`: `(Status, ScheduledForUtc)`; `ReminderHistory`: `(TaskId, OccurredAtUtc)`, `OccurredAtUtc`.
- `ProgressEvents`: `(Source, SourceKey, Kind)` único y `OccurredAtUtc`; `RewardRedemptions`: `RedeemedAtUtc`.
- `CollaborativeProjects`: `(IsArchived, DueDate)`; `Rewards`: `(IsActive, Cost)`.

**Regla:** toda consulta frecuente nueva debe tener índice y prueba de plan.

### 9.4 Diccionario de datos mínimo

| Columna | Tipo | Nulo | Descripción |
|---|---|---|---|
| `Tasks.Id` | `TEXT` (GUID) | No | Identificador |
| `Tasks.Title` | `TEXT` | No | Título |
| `Tasks.Status` | `INTEGER` | No | 1/2/3 |
| `Tasks.Priority` | `INTEGER` | No | 1/2/3 |
| `Tasks.ActivityType` | `INTEGER` | No | 0–3 |
| `Tasks.CreatedAtUtc` | `TEXT` | No | Alta |
| `Tasks.PlannedStartDate` | `TEXT` | Sí | Inicio previsto |
| `Tasks.StartedAtUtc` | `TEXT` | Sí | Primer avance |
| `Tasks.DueDate` | `TEXT` | Sí | Límite |
| `Tasks.CompletedAtUtc` | `TEXT` | Sí | Cierre |
| `Tasks.ReviewedAtUtc` | `TEXT` | Sí | Revisión previa a entrega |
| `Tasks.IsArchived` | `INTEGER` | No | Archivo lógico |
| `Courses.InterestLevel` | `INTEGER` | Sí | 1–5 |
| `Courses.DifficultyLevel` | `INTEGER` | Sí | 1–5 |
| `Courses.AppraisedAtUtc` | `TEXT` | Sí | Fecha de valoración |
| `ExamSimulations.Score` | `INTEGER` | No | 0–100 |
| `ExamSimulations.Errors` | `TEXT` | Sí | ≤ 1000 caracteres |
| `StressRecords.Level` | `REAL` | No | 0–1 |
| `AcademicHelpRequests.Status` | `INTEGER` | No | 0–4 |
| `ReminderSchedules.Status` | `INTEGER` | No | 0–4 (`Active`, `Delivered`, `Cancelled`, `Failed`, `Pending`) |

> El diccionario completo debe generarse desde `AppDbContext` antes de la exportación de datos.

---

## 10. Persistencia, migraciones y deuda

### 10.1 Configuración actual

```csharp
services.TryAddSingleton(TimeProvider.System);
services.AddSingleton<DatabasePerformanceInterceptor>();
services.AddDbContextFactory<AppDbContext>((provider, options) =>
    options
        .UseSqlite($"Data Source={databasePath}")
        .AddInterceptors(provider.GetRequiredService<DatabasePerformanceInterceptor>()));
```

- Ruta: `procra-v3.db` en `FileSystem.AppDataDirectory`.
- Inicialización: `PersistenceDependencyInjection.InitializeDatabase(app.Services)` al final de `CreateMauiApp`.
- Interceptor: `DatabasePerformanceInterceptor` registra con `ILogger` las consultas SQL de **≥ 100 ms** como `Warning` con prefijo `[PERF]`.
- Paquetes: `Microsoft.Data.Sqlite.Core 11.0.0`, `Microsoft.EntityFrameworkCore.Sqlite 11.0.0`, `Microsoft.EntityFrameworkCore.Design 11.0.0` (privado), `SQLitePCLRaw.bundle_green 2.1.10`.

### 10.2 Flujo de `InitializeDatabaseAsync`

```text
1. Crea un AppDbContext desde IDbContextFactory<AppDbContext>.
2. Comprueba si existe la tabla "Tasks" (indica base anterior al historial EF).
3. Lee las migraciones aplicadas (__EFMigrationsHistory).
4. Si es base anterior:
   a. Asegura la tabla AcademicHelpRequests si falta.
   b. Si no hay migraciones aplicadas:
      - completa columnas heredadas (Courses.InterestLevel/DifficultyLevel/AppraisedAtUtc,
        StudyTechniqueSessions.TaskId);
      - crea tablas heredadas si faltan (ExamSimulations, ReminderHistory, ReminderSchedules);
      - inserta la migración baseline en __EFMigrationsHistory.
5. Ejecuta siempre db.Database.MigrateAsync(ct):
   - base nueva → aplica las 6 migraciones;
   - base anterior ya marcada → aplica solo las migraciones pendientes.
```

El bootstrap es **idempotente** y se apoya en `PRAGMA table_info` + `ALTER TABLE ADD COLUMN` /
`CREATE TABLE IF NOT EXISTS`; solo se ejecuta una vez sobre bases anteriores al historial de
migraciones. El esquema de producción se crea solo con `MigrateAsync`; la creación directa de
esquema de EF Core únicamente se usa en pruebas (`DatabaseIndexPlanTests`) y se menciona en un
comentario histórico de `PersistenceDependencyInjection.cs`.

### 10.3 Migraciones versionadas

Ubicación: `src/ProcraStop.Infrastructure/DBContext/Migrations/`.

| Migración | Contenido |
|---|---|
| `20261121031319_InitialNet11` | Esquema base .NET 11 |
| `20261123230523_AddTaskTags` | Etiquetas de tareas |
| `20261127005550_AddAcademicHelpLifecycle` | Ciclo de vida de ayuda académica |
| `20261127011329_AddAcademicHelpOutcomesAndReminders` | Resultados y recordatorios de ayuda |
| `20261127014254_AddCollaborativeProjects` | Proyectos colaborativos |
| `20261127015611_AddMotivationAndRewards` | Motivación, eventos de progreso y recompensas |

`AppDbContextModelSnapshot.cs` refleja el modelo actual. `AppDbContextDesignFactory` permite
generar migraciones en tiempo de diseño (`Data Source=procra-design.db`).

**Crear una migración nueva:**

```powershell
dotnet ef migrations add <Nombre> --project src/ProcraStop.Infrastructure --startup-project src/ProcraStop.Infrastructure --context AppDbContext
```

**Regla:** no editar migraciones ya aplicadas; los cambios de esquema siempre van en una
migración nueva y se verifican con `DatabaseInitializationTests` y `DatabaseIndexPlanTests`.

### 10.4 Reglas para cambios de esquema

| Situación | Acción |
|---|---|
| Columna nueva nullable | Añadir propiedad + configuración EF + migración nueva |
| Columna obligatoria nueva | Añadir nullable, backfill en la migración, luego restricción |
| Tabla nueva | `DbSet` + configuración EF + migración nueva (+ índices) |
| Renombrado | Migración con `RenameColumn`/`RenameTable` o tabla nueva + copia + borrado |
| Índice nuevo | `HasIndex` + migración nueva + prueba de plan en `DatabaseIndexPlanTests` |
| Base anterior al historial EF | El bootstrap de `InitializeDatabaseAsync` se ejecuta una sola vez; no añadir ahí lógica de esquemas nuevos (usar migraciones) |

### 10.5 Respaldo y recuperación

- La base local no se respalda automáticamente.
- `android:allowBackup="true"` en `AndroidManifest.xml` expone los datos a copias del sistema;
  para investigación debe desactivarse o documentarse.
- Antes de un cambio de esquema, exportar o copiar la base.
- No borrar automáticamente la base en cada inicio; `procra-v3.db` conserva datos entre versiones.

## 11. Notificaciones multiplataforma

### 11.1 Arquitectura

```text
Application/Tasks/Abstractions/ITaskReminderService           contrato de avisos de tarea
Application/StudyTechniques/Abstractions/IAcademicHelpReminderService   contrato de aviso de ayuda
Application/Notifications/IReminderDiagnosticsService        diagnóstico y reconciliación
Application/Notifications/IReminderScheduleRepository        estado persistido de avisos
Application/Notifications/IReminderHistoryRepository         historial de avisos
        │
        ├─ Infrastructure/Tasks/Services/TaskReminderService            implementación base (Plugin.LocalNotification)
        └─ Platforms/Android/Services/AndroidTaskReminderService        implementación Android
             (AlarmManager + WorkManager + receptores propios; ITaskReminderService + IAcademicHelpReminderService)
```

En Android, `MauiProgram` registra `AndroidTaskReminderService` como singleton y lo expone
como `ITaskReminderService` y `IAcademicHelpReminderService`; `AndroidReminderDiagnosticsService`
se registra como `IReminderDiagnosticsService`. En otros targets queda la implementación base
de Infrastructure (`TaskReminderService`), registrada en `AddTasksInfrastructure`.

`TaskReminderSchedulingExtensions.SyncTaskRemindersAsync` (en
`Application/Tasks/Services/TaskReminderSchedulingExtensions.cs`) es el único punto que decide
qué programar o cancelar tras crear, actualizar, completar, archivar o cambiar subtareas de una
tarea. Los handlers lo invocan; no duplicar la lógica en la UI.

### 11.2 Avisos independientes

| Aviso | Método del contrato | Programación | Cancelación |
|---|---|---|---|
| Vencimiento | `ScheduleAsync` | `ReminderDate` de la tarea | `CancelDueReminderAsync` |
| Inicio previsto | `ScheduleStartReminderAsync` | 08:00 de `PlannedStartDate` o pocos minutos después si ya pasó | `CancelStartReminderAsync` |
| Ayuda académica | `IAcademicHelpReminderService.ScheduleAsync` | `AcademicHelpRequest.ReminderAtUtc` | `IAcademicHelpReminderService.CancelAsync` |
| Todos los de una tarea | — | — | `CancelAsync` |

**Regla:** una tarea puede tener vencimiento e inicio activos a la vez. Completar o archivar
cancela los avisos que correspondan; `SyncTaskRemindersAsync` es la vía única.

### 11.3 Reconciliación y estado persistido

- `ReminderSchedules` guarda cada aviso (`TaskId`, `Kind`, `ScheduledForUtc`, `Status`,
  `Attempts`, `NextAttemptUtc`, `LastError`, ...) y `ReminderHistory` registra lo ocurrido.
- `ReminderScheduleStatus`: `Active = 0`, `Delivered = 1`, `Cancelled = 2`, `Failed = 3`, `Pending = 4`.
- `AndroidTaskReminderService.ReconcileAsync(bool audit)` reprograma avisos activos/pendientes y
  audita el estado; se ejecuta al iniciar (`MainActivity.OnCreate`), desde los receptores y
  periódicamente cada **12 horas** con `WorkManager` (`ReminderReconciliationWorker`, trabajo
  periódico único `procrastop-reminder-reconciliation`).
- `ReminderRuntime` guarda el `IServiceProvider` inicializado en `MainApplication` para que
  receptores y worker resuelvan el servicio.

### 11.4 Android

- **Canales**: `task_due_reminders_v3`, `task_start_reminders_v3`, `task_summary_v1`,
  `academic_help_v1` (creados/asegurados por `AndroidReminderDiagnosticsService.EnsureChannels`).
- **Programación**: `AlarmManager` para alarmas exactas; `WorkManager`
  (`Xamarin.AndroidX.Work.Runtime 2.11.0`, solo target Android) para reconciliación diferida.
- **Receptores**: `TaskReminderReceiver` (entrega de una alarma concreta, no exportado) y
  `TaskReminderSystemReceiver` (exportado; `BOOT_COMPLETED`, `TIME_CHANGED`, `TIMEZONE_CHANGED`,
  `SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED` → `ReconcileAsync`).
- **Permisos declarados** en `Platforms/Android/AndroidManifest.xml`: `POST_NOTIFICATIONS`,
  `SCHEDULE_EXACT_ALARM`, `WAKE_LOCK`, `RECEIVE_BOOT_COMPLETED`, `ACCESS_NETWORK_STATE`,
  `INTERNET`, `PACKAGE_USAGE_STATS`.
- **Apertura desde la notificación**: la notificación lleva `Intent.Data` con
  `procrastop://task/{id}` o `procrastop://academic-help/{id}`. `MainActivity` captura el
  intent en `OnCreate` y en `OnNewIntent` (`LaunchMode.SingleTop`) y navega con
  `ShellNavigation.GoToAsync(Routes.EditTaskEditor(id))` o
  `Routes.OpenAcademicHelpDetail(id)`. El manifiesto **no** declara un `intent-filter` para el
  esquema: el enlace funciona desde las notificaciones de la app, no como App Link externo.

### 11.5 Reglas de implementación

1. Usar un ID de notificación estable derivado del GUID (no `Guid.GetHashCode()`).
2. Solicitar `POST_NOTIFICATIONS` en runtime en Android 13+ con explicación; si falta permiso,
   registrar el evento y no fallar.
3. No usar `Task.Delay` artificial ni logs con emojis en producción.
4. Verificar permiso antes de mostrar; si falta, registrar y dejar el aviso en estado pendiente
   para la reconciliación.
5. Probar el ciclo completo: crear → programar → iniciar → cancelar; y la apertura desde la
   notificación con la app cerrada y en segundo plano.

---

## 12. Navegación y arquitectura de información

### 12.1 Estado actual

`AppShell.xaml` usa **Shell con Flyout**:

- `FlyoutBehavior="Flyout"`, `FlyoutIsPresented="False"`, `FlyoutWidth="300"`,
  `FlyoutHeaderBehavior="CollapseOnScroll"`.
- Cabecera de flyout con monograma "P", título "ProcraStop" y pie "ProcraStop · .NET MAUI 11".
- Primer `FlyoutItem` con `FlyoutDisplayOptions="AsMultipleItems"`: agrupa **4 tabs**:
  Inicio (`DashboardPage`), Tareas (`TasksPage`, `Shell.FlyoutItemIsVisible="False"`),
  Hábitos (`HabitsPage`, `Shell.FlyoutItemIsVisible="False"`) y Ajustes (`SettingsPage`).
  Los tabs Tareas y Hábitos se ocultan del flyout, pero siguen en la barra inferior.
- **5 `FlyoutItem` adicionales**, todos con `Shell.TabBarIsVisible="False"`:

| Flyout | Ruta de `ShellContent` | Página |
|---|---|---|
| Cursos y horarios | `AcademicMenuPage` | `AcademicPage` |
| Ayuda académica | `StudyToolsMenuPage` | `StudyToolsPage` |
| Proyectos colaborativos | `CollaborativeProjectsPage` | `CollaborativeProjectsPage` |
| Bienestar digital | `AppUsagePage` | `AppUsagePage` |
| Componentes | `DesignSystemPage` | `DesignSystemPage` |

- **Rutas globales** registradas idempotentemente en `AppShell.xaml.cs` con guard
  `_routesRegistered` (14):

| Constante en `Navigation/Routes.cs` | Ruta | Página |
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

`Routes.cs` expone además constructores de ruta con query string:
`CreateTaskEditor(activityType)`, `EditTaskEditor(taskId)`, `OpenHabitDetail(habitId)`,
`OpenAcademicHelpDetail(requestId)`, `OpenAcademicHelp(courseId?, taskId?)`,
`OpenExamPreparation(taskId?)`.

**Nuance real de rutas duplicadas por tipo de página:** `AcademicPage`, `StudyToolsPage` y
`DesignSystemPage` existen a la vez como `ShellContent` (rutas `AcademicMenuPage`,
`StudyToolsMenuPage`, `DesignSystemPage`) y como ruta global (`courses-schedule`, `study-tools`,
`design-system`). Como los nombres de ruta son distintos no se ha observado el error
`Ambiguous routes matched`, pero es una duplicación frágil: la misma página se alcanza por dos
caminos con pilas distintas. Deuda a consolidar (§18).

### 12.2 Problemas actuales

1. **Destinos de primer nivel de facto**: 4 tabs + 5 entradas de flyout con páginas propias
   (Cursos, Ayuda, Colaboración, Bienestar digital, Componentes), más rutas globales.
2. **Flyout como interfaz real** pese a que el diseño original priorizaba navegación inferior;
   la UI de navegación sigue siendo la del Shell (`FlyoutItem` + `Tab`), no un TabBar custom.
3. **Rutas duplicadas por tipo de página** (ver §12.1).
4. **Ajustes incompleto**: `SettingsPage` solo enlaza al centro de notificaciones; apariencia
   manual "Próximamente".
5. No hay página de onboarding ni de consentimiento.

### 12.3 Arquitectura de información recomendada (propuesta)

```text
Inicio (Hoy)
  · Próxima acción
  · Check-in rápido
  · Próxima clase
  · Racha / progreso

Tareas
  · Hoy / Semana / Todas
  · Calendario
  · Revisión

Horario
  · Horario semanal
  · Asistencia

Estudio
  · Técnicas
  · Pomodoro
  · Exámenes
  · Ayuda académica

Progreso
  · Métricas de tareas
  · Hábitos
  · Bienestar
  · Insights

Perfil / Configuración
  · Participante
  · Privacidad
  · Exportar datos
  · Notificaciones
```

### 12.4 Reglas de navegación

- Máximo **5 destinos** de primer nivel (hoy el flyout muestra más; es deuda de UX).
- Un destino = una intención del estudiante, no un módulo técnico.
- Las rutas de detalle se registran con `Routing.RegisterRoute` en `AppShell.xaml.cs` y sus
  constantes viven en `Navigation/Routes.cs`.
- **Nunca registrar con `Routing.RegisterRoute` una ruta que ya es ruta de `ShellContent`.**
- No duplicar un mismo tipo de página como `ShellContent` y como ruta global (ver §12.1).
- Los parámetros viajan por query string (`?id=`, `?taskId=`, `?habitId=`, `?activityType=`)
  y el destino los lee con `IQueryAttributable` o `[QueryProperty]`.
- No anidar más de dos niveles de detalle.
- La navegación no contiene lógica de negocio y no usa `Shell.Current.GoToAsync` fuera de
  `ShellNavigation` (salvo el caso ya implementado en `MainActivity` para el intent de
  notificación, que igualmente pasa por `ShellNavigation`).

### 12.5 Migración de navegación (pasos propuestos)

1. Consolidar la duplicación de `AcademicPage`, `StudyToolsPage` y `DesignSystemPage` en una
   sola vía por página.
2. Revisar qué entradas del flyout deben ser destino de primer nivel (ideal ≤ 5) y cuáles
   rutas globales accesibles desde Dashboard/Estudio.
3. Resolver `SettingsPage` completo (tema, notificaciones, datos, acerca de).
4. Añadir la pantalla de onboarding/consentimiento cuando exista el flujo de investigación.
5. Verificar cada ruta con `Routes.cs`, `ShellNavigation` y prueba manual en Android y Windows.

### 12.6 Navegación segura y resiliencia de UI

| Pieza | Archivo | Responsabilidad |
|---|---|---|
| `ShellNavigation` | `src/ProcraStop.Maui11/Navigation/ShellNavigation.cs` | Compuerta estática con lease: serializa navegaciones y **descarta** peticiones concurrentes (doble toque) en vez de encolarlas; devuelve `bool`; recupera una lease obsoleta tras **8 s**; registra `[PS-NAV]` con `Trace.WriteLine`; `GoBackAsync` solo retrocede si hay pila (`NavigationStack.Count > 1`) o modal. |
| `RecoverAfterResume` | `ShellNavigation.cs` + `App.xaml.cs` | `App.OnResume()` libera la compuerta (`ShellNavigation.RecoverAfterResume()`) y dispara el evento `AppResumed`. |
| `SafeUi` | `src/ProcraStop.Maui11/Services/SafeUi.cs` | `SafeUi.RunAsync(Func<Task> action, string context)` envuelve trabajo asíncrono disparado desde `async void` y registra cualquier error con `Trace.WriteLine("[PS-UI] ...")`. |
| `Routes` | `src/ProcraStop.Maui11/Navigation/Routes.cs` | Constantes y constructores de rutas; única fuente de strings de navegación. |

**Diagnóstico disponible:** trazas de `System.Diagnostics.Trace` con prefijos `[PS-NAV]`
(navegación aceptada, descartada, error, compuerta obsoleta recuperada, compuerta recuperada
tras reanudar) y `[PS-UI]` (errores en trabajo de UI). En desarrollo se ven en la salida de
depuración del IDE o con `adb logcat` en Android. **No existe** un logger a archivo, un servicio
de crash reporting ni un test de humo de navegación automatizado; la verificación de rutas es
manual y por compilación/pruebas.

Reglas obligatorias:

1. **Ningún `async void` sin protección.** Los `OnAppearing` async deben ejecutarse dentro de
   `SafeUi.RunAsync` o tener `try/catch` con `Trace.WriteLine`.
2. **No usar `Shell.Current` directamente en ViewModels.** Usar `ShellNavigation.GoToAsync` /
   `GoBackAsync`.
3. **No resolver servicios con `App.Current?.Handler?.MauiContext`.** Las páginas y ViewModels
   se registran en DI y se inyectan por constructor.
4. **Los converters deben tolerar `null`.** Un binding puede entregar `null` antes de que el
   `BindingContext` esté resuelto (`InvertedBoolConverter` debe devolver un valor seguro).
5. **No desapilar a ciegas.** `GoBackAsync` verifica pila/modal antes de `".."`.
6. **Serializar la navegación.** Toda navegación de la UI pasa por `ShellNavigation`; una
   segunda petición concurrente se descarta y se registra, no se encola.
7. **La capa flotante (bottom sheet) se declara en XAML** (p. ej. `PSAddSheet`); no se
   reparenta `Content` en runtime.

### 12.7 NullReferenceException en bindings compilados: causa raíz y prohibición

**Síntoma.** En bindings compilados dentro de plantillas se observó:

```text
System.NullReferenceException
  Microsoft.Maui.Controls.BindingBase.CreateTypedBindingFrom_bindingExtension...
  getter: source => (source.OpenDetailCommand, true)
```

**Causa raíz.** Dos hechos combinados:

1. Un binding dentro de `DataTemplate` con
   `Source={RelativeSource AncestorType={x:Type viewModels:MiViewModel}}`. MAUI resuelve
   `RelativeSource` **recorriendo el árbol visual** en busca de un ancestro cuyo `BindingContext`
   sea del tipo indicado. Si en ese instante el árbol está desconectado, la resolución devuelve
   `null` y el getter compilado (`source.Prop`) lanza `NullReferenceException`.
2. Reparentar el contenido de una página en runtime (envolverlo, moverlo o asignar
   `Content = null` desde `OnHandlerChanged` u otro handler) desconecta el contenido de la
   página: el `BindingContext` heredado pasa a `null`, los `CollectionView` pierden su handler
   y MAUI vuelve a inflar plantillas con el origen de la binding en `null`.

**Corrección y regla vigente.**

1. **Nunca reparentar el `Content` de una página en runtime.** Las capas flotantes se declaran
   en el XAML de la página.
2. Dentro de un `DataTemplate`, **nunca** usar `RelativeSource` para alcanzar el ViewModel de la
   página: usar `x:Reference` a un elemento nombrado en el mismo namescope del archivo XAML
   (normalmente la raíz con `x:Name="PageRoot"`), que se resuelve en tiempo de parseo:

   ```xml
   <!-- Prohibido dentro de DataTemplate -->
   Command="{Binding OpenDetailCommand,
             Source={RelativeSource AncestorType={x:Type viewModels:TasksPageViewModel}}}"

   <!-- Correcto -->
   Command="{Binding Path=BindingContext.OpenDetailCommand,
                     Source={x:Reference PageRoot}}"
   ```

3. Los `x:Name` referenciados se declaran en un elemento ancestro de la plantilla dentro del
   mismo archivo XAML. En `Maui11` hay **0 usos de `RelativeSource`** en los 41 archivos XAML.

---

## 13. Sistema de diseño y tokens

### 13.1 Estado medido

| Métrica | Valor |
|---|---|
| Archivos XAML | 41 (20 páginas + `TaskCalendarDayCell.xaml` + 11 componentes + `App.xaml`, `AppShell.xaml`, 6 diccionarios + `Platforms/Windows/App.xaml`) |
| Colores hexadecimales | 47, **todos en `Resources/Styles/Colors.xaml`** (0 en el resto de XAML) |
| Atributos `FontFamily` | 90 en XAML (+ `FontFamily` en setters de `Typography.xaml`/`Controls.xaml`) |
| `SemanticProperties` | 76 |
| `AutomationProperties` | 0 |
| `RelativeSource` | 0 |
| `DynamicResource` | 0 |
| `StaticResource` | 1159 |
| `x:DataType` | 63 |

**Familias usadas en XAML:** `FluentUI`, `InterRegular`, `ManropeRegular`,
`MontserratSemiBold` (y `MontserratRegular`, `InterSemiBold` en setters de `Typography.xaml`).

**Fuentes registradas en `MauiProgram.ConfigureFonts`:** `MontserratRegular` (Montserrat-Regular.ttf),
`MontserratSemiBold` (Montserrat-SemiBold.ttf), `InterRegular` (Inter_18pt-Regular.ttf),
`ManropeRegular` (Manrope-Regular.ttf), `FluentUI` (FluentSystemIcons-Regular.ttf),
`OpenSansRegular`, `OpenSansSemibold`.
**Deuda:** `BodyLargeStyle` referencia `InterSemiBold`, que **no está registrado** en
`ConfigureFonts`; no existen archivos de fuente SemiBold de Inter/Manrope en `Resources/Fonts/`.

### 13.2 Tokens de color (`Colors.xaml`)

Cada token tiene par `*Light`/`*Dark`; los consumidores los unen con `AppThemeBinding`
(el `Color` de MAUI no admite `AppThemeBinding` como contenido).

| Token | Light | Dark |
|---|---|---|
| `Primary` | `#4075FF` | `#6590FF` |
| `OnPrimary` (único) | `#FFFFFF` | `#FFFFFF` |
| `PrimaryContainer` | `#F0F2FA` | `#1E232E` |
| `OnPrimaryContainer` | `#1F2845` | `#D9E2FF` |
| `Surface` | `#F1F3F8` | `#222631` |
| `SurfaceContainer` | `#FFFFFF` | `#171B24` |
| `SurfaceContainerHigh` | `#FFFFFF` | `#1F2430` |
| `TabBar` | `#FFFFFF` | `#131821` |
| `Outline` | `#DBE0ED` | `#333949` |
| `TextPrimary` | `#12141B` | `#FEFFFF` |
| `TextSecondary` | `#6F7A8F` | `#AAB0C0` |
| `TextTertiary` | `#9CA3AF` | `#6B7280` |
| `TextDisabled` | `#B0B7CA` | `#8F94A7` |
| `Success` | `#46C771` | `#5BD78B` |
| `SuccessContainer` | `#E4F8EC` | `#1E3328` |
| `Warning` | `#F59E0B` | `#FBBF24` |
| `WarningContainer` | `#FAEDD7` | `#352B14` |
| `OnWarningContainer` | `#8A5A06` | `#FBBF24` |
| `Error` | `#E5484D` | `#FF6B6E` |
| `ErrorContainer` | `#FDE8E9` | `#3A1F22` |
| `Info` | `#4075FF` | `#6590FF` |
| `PrimaryDeep` | `#2F5FE0` | `#3D5BC7` |
| `Scrim` | `#14000000` | `#40000000` |
| `ModalScrim` | `#52000000` | `#99000000` |

También existen los brushes `PrimaryGradientLight` / `PrimaryGradientDark` derivados de `Primary`
y `PrimaryDeep`.

### 13.3 Tipografía (`Typography.xaml`)

Estilos con clave (no implícitos) usados por `Style="{StaticResource ...}"`:

| Estilo | Tamaño | Fuente | Uso previsto |
|---|---|---|---|
| `DisplayLargeStyle` | 26 | `MontserratSemiBold` | Números grandes, hero |
| `HeadlineLargeStyle` | 24 | `MontserratSemiBold` | Título de pantalla |
| `TitleLargeStyle` | 21 | `MontserratSemiBold` | Título de sección |
| `TitleMediumStyle` | 18 | `MontserratRegular` | Título de card/grupo |
| `BodyLargeStyle` | 15 | `InterSemiBold` (**sin registrar**) | Texto destacado |
| `BodyMediumStyle` | 14 | `InterRegular` | Cuerpo estándar |
| `BodySmallStyle` | 13 | `InterRegular` | Texto secundario |
| `LabelLargeStyle` | 14 | `InterRegular` | Botones/labels |
| `LabelMediumStyle` | 12 | `ManropeRegular` | Chips, badges, tabs |
| `LabelSmallStyle` | 11 | `ManropeRegular` | Timestamps, metadatos, pie del flyout |

Reglas: no usar `FontAttributes="Bold"` sobre fuentes SemiBold; botones ≥ 14; metadatos ≥ 11;
no fijar `FontSize` con `OnIdiom` para compactar; tolerar escalado del sistema (wrapping).

### 13.4 Espaciado, formas y estilos (`Spacing.xaml`, `Shapes.xaml`, `Controls.xaml`, `Styles.xaml`)

**Espaciado:**

| Clave | Valor |
|---|---|
| `SpacingXS` | 4 |
| `SpacingS` | 8 |
| `SpacingM` | 12 |
| `SpacingL` | 16 |
| `SpacingXL` | 20 |
| `SpacingXXL` | 24 |
| `SpacingScreen` | 20 |
| `SpacingScreenBottom` | 32 |
| `FabListClearance` | 72 |
| `ScreenMargin` | Thickness `0,0,0,0` |
| `CardMargin` | Thickness `0,0,0,12` |
| `CardPadding` | Thickness `16` |

**Radios (`Shapes.xaml`):** `RadiusS` 8, `RadiusM` 14, `RadiusL` 18, `RadiusXL` 24,
`RadiusFull` 999.

**Estilos de `Controls.xaml`:** `PSButtonPrimaryStyle`, `PSButtonSecondaryStyle`,
`PSButtonDestructiveStyle`, `PSButtonTextStyle`; `PSCardStyle`, `PSCardHeroStyle`;
`PSChipStyle`; `PSIconButtonStyle` (48×48); `PSFabStyle` (56, radio 28, sombra con
`ModalScrimLight`, opacidad 0.35, offset `0,4`, radio 10); `PSBadgePrimaryStyle`,
`PSBadgeSuccessStyle`, `PSBadgeWarningStyle`, `PSBadgeErrorStyle`; `PSInputStyle`,
`PSInputFrameStyle` (radio 8).

**Estilos implícitos y recursos (`Styles.xaml`, `App.xaml`):** `App.xaml` fusiona `Colors`,
`Typography`, `Spacing`, `Shapes`, `Controls`, `Styles` y registra `InvertedBoolConverter`.
`Styles.xaml` define el look por defecto de `Page`, `Shell`, `Label`, etc. con
`AppThemeBinding` y tokens.

### 13.5 Componentes `PS*` implementados (11)

| Grupo | Componentes |
|---|---|
| `Buttons/` | `PSFab` |
| `Cards/` | `PSGradientCard`, `PSProgressCard`, `PSStatCard` |
| `Common/` | `PSBadge`, `PSChip`, `PSEmptyState`, `PSErrorState` |
| `Indicators/` | `PSLoadingState` |
| `Inputs/` | `PSInput` |
| `Sheets/` | `PSAddSheet` |

No existen carpetas `Components/Navigation/` ni los componentes planificados del catálogo
aspiracional; el catálogo implementado frente al planificado vive en la skill `procra-uiux`
(`references/components.md`).

### 13.6 Android: Material 3 en controles de entrada

`MauiProgram.ConfigureAndroidMaterialInputs` (bajo `#if ANDROID`) enlaza `EntryHandler2`,
`EditorHandler2`, `PickerHandler2`, `DatePickerHandler2` y `TimePickerHandler2` al
`TextInputLayout` de Material 3 con los recursos `ps_primary`, `ps_outline` y
`ps_on_surface_variant`. El csproj activa `<UseMaterial3>true</UseMaterial3>` para Android.

### 13.7 Theming y deuda visual

- **Tema actual:** `AppThemeBinding` sobre los pares Light/Dark; sigue el tema del sistema.
  **No hay selector manual** de tema: `SettingsPage` solo enlaza al centro de notificaciones y
  la apariencia figura como "Próximamente". `DynamicResource` tiene 0 usos.
- **Reglas:** cero colores literales fuera de `Colors.xaml`; reutilizar estilos de
  `Controls.xaml`/`Typography.xaml`; todo texto y superficie con `AppThemeBinding` o
  `StaticResource` del par semántico.
- **Deuda visual prioritaria:**

| Hallazgo | Acción |
|---|---|
| `InterSemiBold` sin registrar (usado por `BodyLargeStyle`) | Registrar la fuente o cambiar el estilo a `InterRegular` + peso |
| 90 atributos `FontFamily` en XAML | Migrar a estilos tipográficos por rol |
| Valores literales de tamaño/padding/radios en algunos estilos y páginas | Sustituir por tokens cuando exista equivalente |
| `SettingsPage` sin selector de tema ni secciones de datos/privacidad | Completar Ajustes |
| 0 `AutomationProperties` y 76 `SemanticProperties` | Completar accesibilidad (§14) |
| Sin feedback tipo snackbar | Definir patrón de feedback no bloqueante (ver §15) |

---

## 14. Accesibilidad

### 14.1 Estado

- 76 `SemanticProperties` en 41 archivos XAML.
- 0 `AutomationProperties`.
- 0 `RelativeSource` (bindings seguros con `x:Reference`).
- Sin auditoría de contraste documentada ni verificación con lector de pantalla.
- Sin soporte documentado de escalado de fuente a 200 %.
- La iconografía es `FluentUI` (fuente), no imágenes; no hay gráficos de terceros.

### 14.2 Requisitos

| Requisito | Implementación |
|---|---|
| Etiquetas semánticas | `SemanticProperties.Description` en botones e iconos |
| Roles | `SemanticProperties.Hint` en acciones |
| Encabezados | `SemanticProperties.HeadingLevel` en títulos (p. ej. flyout) |
| Estado | Anunciar cambios con `SemanticScreenReader` cuando aplique |
| Contraste | Verificar claro/oscuro |
| Tamaño táctil | ≥ 48×48 dp (los estilos `PSIconButtonStyle`/`PSFabStyle` lo respetan) |
| Escalado | No fijar `FontSize` en píxeles absolutos sin probar |
| Teclado | Orden de tabulación en Windows |
| Gráficos | Texto alternativo o resumen numérico |

### 14.3 Patrón de etiqueta semántica

```xml
<Button Text="+"
        AutomationId="AddTaskButton"
        SemanticProperties.Description="Crear tarea"
        SemanticProperties.Hint="Abre el formulario de nueva tarea"
        Command="{Binding CreateTaskCommand}" />
```

### 14.4 Checklist de accesibilidad por pantalla

- [ ] Todos los botones e iconos tienen descripción.
- [ ] Los iconos decorativos están ocultos al lector (`IsInAccessibleTree="False"`).
- [ ] Los estados vacíos se anuncian.
- [ ] Los errores se anuncian y son accionables.
- [ ] El contraste cumple en Light y Dark.
- [ ] La pantalla funciona con fuente al 200 %.
- [ ] `AutomationId` estable en controles usados por pruebas/automatización.

---

## 15. Estados de interfaz y retroalimentación

### 15.1 Estados canónicos

Toda pantalla con datos debe cubrir:

| Estado | Comportamiento | Componente disponible |
|---|---|---|
| **Cargando** | Skeleton o spinner | `PSLoadingState` (si la pantalla lo usa) |
| **Vacío** | Mensaje + acción primaria | `PSEmptyState` en `EmptyView` o en la vista |
| **Error** | Mensaje + reintentar | `PSErrorState` con comando de reintento |
| **Éxito** | Confirmación breve no bloqueante | **Sin componente implementado** (no hay snackbar/toast) |
| **Hoja de acciones** | Selección rápida de tipo de tarea | `PSAddSheet` (bottom sheet) |

### 15.2 Implementación real

- **No existe** una clase base de página, ni un componente o servicio de snackbar/toast.
- **No hay** `DisplayAlert`/`Snackbar`/`Toast` en `src/ProcraStop.Maui11` (búsqueda sin
  coincidencias): las pantallas no muestran confirmaciones efímeras.
- `PSAddSheet` es la hoja inferior para elegir el tipo de tarea antes de abrir `task-editor`.
- `PSEmptyState`, `PSErrorState`, `PSLoadingState` existen como componentes y se usan en
  varias pantallas; no está garantizado que todas las pantallas con datos cubran los cuatro
  estados (deuda §18).
- Los errores técnicos se registran con `Trace.WriteLine` (`[PS-UI]`, `[PS-NAV]`).

### 15.3 Reglas de retroalimentación (objetivo)

1. Una confirmación por acción; no encadenar mensajes.
2. Los errores deben decir **qué pasó** y **qué hacer**.
3. No usar `Console.WriteLine` para feedback de usuario ni en producción.
4. El estado vacío debe ofrecer la acción que lo resuelve.
5. El estado de carga no debe bloquear la navegación.
6. Las acciones destructivas usan confirmación explícita.

### 15.4 Deuda actual

- Sin patrón de feedback no bloqueante (snackbar/Toast) implementado; las acciones exitosas
  solo se reflejan por cambio de estado en la lista.
- Cobertura desigual de estados de carga/error/vacío entre pantallas.
- Sin indicador de offline.
- `SettingsPage` es parcial y `Onboarding` no existe.

---

## 16. Onboarding y primera sesión

### 16.1 Objetivo (propuesto)

Que el estudiante entienda qué es ProcraStop, qué no es, qué permisos necesita y cuál es su
primer paso concreto en menos de 3 minutos.

**Estado actual: no implementado.** No hay pantallas de onboarding ni de consentimiento en
`src/ProcraStop.Maui11/Views`; la primera pantalla es el Dashboard. El flujo siguiente es la
especificación para cuando se construya, no una descripción del estado actual.

### 16.2 Flujo propuesto

```text
1. Bienvenida
   · Qué es ProcraStop
   · Qué no es (no es terapia, no es diagnóstico)
2. Consentimiento informado (si aplica)
   · Versión, fecha, aceptación
3. Código de participante
   · Anónimo, vinculable a pretest/postest
4. Permisos
   · Notificaciones con explicación
   · Alarmas exactas (Android)
5. Configuración mínima
   · 1 curso
   · 1 bloque de horario
6. Primera tarea
   · Título + primer paso pequeño + fecha límite
7. Hoy
   · Una acción concreta
```

### 16.3 Reglas de onboarding

- No pedir más de lo necesario para la primera acción.
- Explicar cada permiso antes de solicitarlo.
- Permitir omitir la valoración de cursos.
- Guardar el progreso del onboarding.
- No bloquear la app si el usuario rechaza notificaciones.

### 16.4 Métricas de onboarding

- Tiempo hasta la primera tarea creada.
- Tareas creadas en la primera sesión.
- Abandono por paso.
- Permisos concedidos/rechazados.

---

## 17. Matriz de cobertura EPA

Leyenda: ✅ cubierto · 🟡 parcial · 🔴 ausente. La cobertura se refiere a **señales
conductuales registradas/métricas**, no a la medición de la VD.

### 17.1 D1 — Postergación de actividades

| Indicador | Módulo | Estado | Dato / métrica | Qué falta |
|---|---|---|---|---|
| Postergación al último momento | Tareas + Analítica + Motor | ✅ | `CreatedAtUtc`, `PlannedStartDate`, `StartedAtUtc`, `DueDate`; tiempo hasta primer avance, retraso vs inicio previsto, % inicio puntual, % inicio al límite | Registrar motivo de postergación |
| Cursos no preferidos | Tareas + Cursos + Analítica | ✅/🟡 | `CourseId`, `InterestLevel`, `DifficultyLevel`, `AppraisedAtUtc`; métricas por curso con mínimo 3 inicios | Regla del motor que compare cursos |
| Lecturas no preferidas | `ActivityType.Reading` + subtareas | 🟡 | Capítulos/secciones como subtareas; primer capítulo = primer avance; métricas por curso | Páginas/minutos por sesión y comprensión |

### 17.2 D2 — Autorregulación académica

| Indicador | Módulo | Estado | Dato / métrica | Qué falta |
|---|---|---|---|---|
| Preparación de exámenes | Exámenes + Estudio | ✅ | `StudyTechniqueSession.TaskId`, temas `Estudiar: X`, cobertura, anticipación, simulacros | Repaso espaciado; cobertura por subtema |
| Búsqueda de ayuda | Ayuda académica | ✅ | Ciclo de vida (`CreatedAtUtc`, `RequestedAtUtc`, `ResolvedAtUtc`), resultados, recordatorios; tiempo hasta pedir/resolver; estancadas ≥ 2 días | Vínculo explícito con la recomendación que originó la ayuda |
| Asistencia a clases | Horario | 🔴 | `ClassSchedule` tiene `ReminderMinutesBefore`, pero no se usa para asistencia | Registro presente/ausente/tarde/justificado |
| Tareas oportunas | Tareas + Analítica | 🟡 | `CompletedAtUtc`, `IsOverdue`, tasa de finalización | Métrica on-time explícita y tendencia |
| Hábitos de estudio | Hábitos | ✅ | `HabitLog`, consistencia, racha, ranking | Plantillas y vínculo con metas |
| Dedicación al estudio | Pomodoro + Sesiones | ✅/🟡 | Pomodoro persistente (`PomodoroCycles`, sesiones); historial de sesiones | Metas semanales |
| Motivación | Motivación + Dashboard | ✅ | `ProgressEvent` (puntos idempotentes), `Reward`, `RewardRedemption`, resumen en Dashboard | Exportación/integración con investigación |
| Entrega anticipada | Tareas + Revisión | 🟡 | `CompletedAtUtc < DueDate` | `SubmittedAtUtc` y clasificación |
| Revisión de tareas | Revisión | 🟡 | Solo `Deliverable` exige `MarkReviewed()`/`ReviewedAtUtc`; `PlannedReviewDate` | Checklist y repaso espaciado |

### 17.3 Prioridad de módulos faltantes

1. Asistencia a clases (dato ya modelado en `ClassSchedule`).
2. Revisión/repaso espaciado y entrega anticipada (`SubmittedAtUtc`, clasificación).
3. Cobertura de lectura ampliada (páginas/minutos/comprensión).
4. Cobertura por subtema más fina en exámenes.
5. Metas semanales de dedicación al estudio.
6. Regla de evitación por curso en el motor.
7. Integración de motivación con investigación/exportación.

### 17.4 Fórmulas de referencia

| Métrica | Fórmula |
|---|---|
| Tiempo hasta primer avance | `StartedAtUtc - CreatedAtUtc` |
| Retraso vs inicio previsto | `StartedAtUtc.Date - PlannedStartDate.Date` |
| % inicio puntual | `inicios con StartedAtUtc.Date <= PlannedStartDate.Date / inicios medidos` |
| % inicio al límite | `inicios en últimas 24 h antes de DueDate / inicios con DueDate` |
| Tiempo hasta pedir ayuda | `RequestedAtUtc - CreatedAtUtc` |
| Tiempo hasta resolver | `ResolvedAtUtc - RequestedAtUtc` |
| Cobertura de temas | `temas con al menos una sesión / total de temas` |
| Anticipación de examen | `ExamDueDate.Date - SessionDate.Date` (días) |
| Mejora de simulacro | `último puntaje - primer puntaje` |

---

## 18. Deuda técnica priorizada

### 18.1 Crítica

| Hallazgo | Evidencia | Riesgo | Acción |
|---|---|---|---|
| Sin consentimiento ni participante | No existen entidades ni pantallas | Estudio no defendible | Implementar consentimiento versionado + `ResearchParticipant` |
| Sin exportación | No hay servicios de exportación | Datos atrapados en SQLite | CSV/JSON + diccionario de datos |
| Sin eventos de uso | No existe `AppEvent` | No se mide adherencia ni evaluación del motor | `AppEvent` + `recommendation_shown` / `followed` |
| `SQLitePCLRaw.lib.e_sqlite3` 2.1.10 vulnerable (`GHSA-2m69-gcr7-jv3q`, transitivo de `bundle_green` 2.1.10) | `NU1903` en Infrastructure/MAUI | Seguridad de dependencias | Actualizar `SQLitePCLRaw`/`bundle_green` a versión corregida |

### 18.2 Alta

| Hallazgo | Evidencia | Acción |
|---|---|---|
| Cooldown del motor no operativo | `DecisionEngine.UpdateMemory` no escribe `RuleCooldowns`; `IsInCooldown` comprueba 30 min | Registrar la regla ejecutada en memoria o eliminar el cooldown declarado |
| `Priority` de regla sin uso | El motor agrupa por `Category` y `Score` | Usar como desempate o eliminar la propiedad |
| Memoria del motor en RAM | `InMemoryDecisionMemoryStore` | Persistir o documentar explícitamente su carácter efímero |
| Sin pruebas del motor, reglas ni ViewModels | `tests/ProcraStop.UnitTests` no los cubre | Añadir pruebas de `DecisionEngine` (agrupación, default, insights, memoria) y reglas |
| Cobertura EPA incompleta | Asistencia 🔴; entrega anticipada/revisión/lectura 🟡 | Implementar flujos de §17.3 |
| Accesibilidad incompleta | 0 `AutomationProperties`; 76 `SemanticProperties` | Completar descripciones y auditoría |
| `NU1510` en Core y Application | Referencias explícitas a `Microsoft.Extensions.DependencyInjection.Abstractions` 11.0.0 | Quitar la referencia explícita (el paquete ya está disponible) |
| `Console.WriteLine` de depuración en producción | `TaskRepository` (≈13 llamadas) | Eliminar o sustituir por `ILogger<T>` |
| Sin validación de comandos | Handlers + validaciones de dominio | Añadir `FluentValidation` o patrón `Result<T>` |
| Sin Unit of Work / transacciones | Repositorios y sincronización de recordatorios | Transacciones explícitas u outbox |
| Sin CI ni `.editorconfig` | — | Workflow build/test + reglas de estilo |
| Rutas duplicadas por tipo de página | `AcademicPage`, `StudyToolsPage`, `DesignSystemPage` como `ShellContent` y ruta global | Consolidar en una sola vía |
| `SettingsPage` parcial | Solo enlaza al centro de notificaciones; "Próximamente" | Tema manual, notificaciones, datos, acerca de |
| `InterSemiBold` sin registrar | `Typography.xaml` (`BodyLargeStyle`) vs `ConfigureFonts` | Registrar fuente o usar `InterRegular` |

### 18.3 Media

| Hallazgo | Acción |
|---|---|
| `ProcraStop.Shared` vacío | Eliminar o poblar |
| `UnitTest1.cs` vacío | Eliminar |
| 90 atributos `FontFamily` en XAML | Migrar a estilos por rol |
| Tokens de color usados solo con `StaticResource`/`AppThemeBinding` (`DynamicResource` = 0) | Mantener el patrón o migrar cuando exista tema manual |
| Sin patrón de feedback no bloqueante (snackbar/toast) | Definir e implementar (p. ej. override de `DisplayAlert` no; snackbar en XAML raíz) |
| Sin onboarding ni consentimiento | Implementar cuando exista investigación |
| Sin ADRs en carpeta dedicada | Las ADR resumidas viven en §23.4 |
| Sin pruebas de actualización de bases anteriores más allá de `DatabaseInitializationTests` | Ampliar casos de bootstrap |
| Deep links solo por notificación (sin `intent-filter` de esquema) | Añadir App Links si se requiere abrir enlaces externos |

### 18.4 Orden recomendado

```text
1. Instrumento + participante + eventos + exportación
2. Actualización de SQLitePCLRaw + advertencias NU1510
3. Cobertura EPA faltante (asistencia, revisión/repaso, entrega anticipada, lectura)
4. Motor: pruebas, cooldown operativo, prioridad, memoria documentada
5. Limpieza: ILogger en TaskRepository, Shared, UnitTest1, validación/transacciones
6. UI/UX: accesibilidad, feedback, tema manual, consolidar rutas/flyout, onboarding
7. CI, documentación y usabilidad
```

## 19. Estado y decisiones de plataforma .NET 11

### 19.1 Toolchain y frameworks objetivo

- **SDK**: `global.json` fija `11.0.100` con `rollForward: latestFeature`.
- **Lenguaje**: C# 14, `Nullable` e `ImplicitUsings` habilitados en todos los proyectos.
- **Targets de `ProcraStop.Maui11`**:

```xml
<TargetFrameworks>net11.0-android</TargetFrameworks>
<TargetFrameworks Condition="!$([MSBuild]::IsOSPlatform('linux'))">$(TargetFrameworks);net11.0-ios;net11.0-maccatalyst</TargetFrameworks>
<TargetFrameworks Condition="$([MSBuild]::IsOSPlatform('windows'))">$(TargetFrameworks);net11.0-windows10.0.19041.0</TargetFrameworks>
```

- **Targets de librerías y pruebas**: `net11.0`.
- **Plataforma principal**: Android (`SupportedOSPlatformVersion` 24.0), con build de Windows
  como segundo target de verificación rápida. iOS/Mac Catalyst requieren macOS.
- **Configuración Android relevante**: `UseMaterial3=true` y `EmbedAssembliesIntoApk=true`
  para el target Android; `ApplicationId` `com.companyname.procrastop.maui11`.

### 19.2 Paquetes reales

| Proyecto | Paquete | Versión | Notas |
|---|---|---|---|
| `ProcraStop.Maui11` | `Microsoft.Maui.Controls` | `$(MauiVersion)` | Versión fijada por el workload de MAUI 11 |
| `ProcraStop.Maui11` | `Microsoft.Extensions.Logging.Debug` | `11.0.0` | Logging de depuración |
| `ProcraStop.Maui11` | `CommunityToolkit.Mvvm` | `8.4.2` | `[ObservableProperty]`, `[RelayCommand]` |
| `ProcraStop.Maui11` (solo Android) | `Xamarin.AndroidX.Work.Runtime` | `2.11.0` | `WorkManager` para reconciliación de avisos |
| `ProcraStop.Infrastructure` | `Microsoft.Data.Sqlite.Core` | `11.0.0` | Proveedor SQLite |
| `ProcraStop.Infrastructure` | `Microsoft.EntityFrameworkCore.Sqlite` | `11.0.0` | EF Core SQLite |
| `ProcraStop.Infrastructure` | `Microsoft.EntityFrameworkCore.Design` | `11.0.0` | `PrivateAssets=all`; diseño/migraciones |
| `ProcraStop.Infrastructure` | `Plugin.LocalNotification` | `14.1.1` | Notificaciones locales (implementación base) |
| `ProcraStop.Infrastructure` | `SQLitePCLRaw.bundle_green` | `2.1.10` | Arrastra `SQLitePCLRaw.lib.e_sqlite3` 2.1.10 → **NU1903** |
| `ProcraStop.Core` | `Microsoft.Extensions.DependencyInjection.Abstractions` | `11.0.0` | **NU1510**: ya está disponible en el framework; quitar referencia explícita |
| `ProcraStop.Application` | `Microsoft.Extensions.DependencyInjection.Abstractions` | `11.0.0` | **NU1510**: ya está disponible en el framework; quitar referencia explícita |

**No hay referencias** a paquetes de UI de terceros (toolkits, gráficos, controles comerciales)
en la solución. La UI es MAUI + Design System propio. `Microsoft.Maui.Controls.Compatibility`
no se usa.

### 19.3 Decisiones de plataforma vigentes

| Decisión | Estado |
|---|---|
| Única app MAUI del repositorio: `src/ProcraStop.Maui11` | Aceptada; la solución (`ProcraStopProject.slnx`) solo incluye `ProcraStop.Maui11` como proyecto de app |
| Sin convivencia de dos apps MAUI ni ramas de framework | Aceptada; el proyecto avanza solo sobre .NET 11 / MAUI 11 |
| EF Core 11 con migraciones versionadas | Aceptada; `MigrateAsync` al inicio + bootstrap único para bases anteriores |
| `IDbContextFactory<AppDbContext>` | Aceptada; contextos cortos por operación |
| Un solo motor de decisiones (`DecisionEngine`) | Aceptada; reglas en Core y en Application |
| Navegación exclusiva por `ShellNavigation` | Aceptada; compuerta estática con lease |
| Diagnóstico con `System.Diagnostics.Trace` | Aceptada; sin logger a archivo ni crash reporting |
| Salida CLI aislada de Visual Studio | Aceptada; `Directory.Build.props` de `ProcraStop.Maui11` |

### 19.4 Riesgos de toolchain y cómo verificarlos

| Riesgo | Mitigación |
|---|---|
| Workloads MAUI incompletos (`android`, `ios`, `maccatalyst`, `maui-windows`, `maui-android`) | `dotnet workload list` y `dotnet workload restore` / `repair` |
| Bloqueos de archivos entre Visual Studio y CLI | `Directory.Build.props` de Maui11 redirige CLI a `artifacts_cli/`; no pasar `-p:BaseIntermediateOutputPath` ni `-p:OutputPath` |
| `global.json` con SDK distinto al instalado | `rollForward: latestFeature` sobre `11.0.100`; verificar con `dotnet --version` |
| Cambios de Material 3 en controles Android | Revisar `ConfigureAndroidMaterialInputs` y capturas antes/después |
| Advertencias NuGet (`NU1903`, `NU1510`) | Actualizar `SQLitePCLRaw` y quitar referencias redundantes de DI |

**Validación mínima de plataforma:**

```powershell
dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f net11.0-android -v:minimal
dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f net11.0-windows10.0.19041.0 -v:minimal
dotnet test tests/ProcraStop.UnitTests/ProcraStop.UnitTests.csproj -v:minimal --nologo
```

---

## 20. Riesgos

### 20.1 Riesgos técnicos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| Base anterior con esquema divergente al bootstrap | Media | Alto | Probar `DatabaseInitializationTests`; respaldar antes de actualizar; bootstrap solo una vez |
| Dependencia `SQLitePCLRaw` vulnerable (NU1903) | Alta | Alto | Actualizar el paquete y verificar `dotnet list package --vulnerable` |
| Regresiones sin CI | Alta | Medio | Workflow de build/test; ampliar pruebas del motor y ViewModels |
| Cooldown del motor inefectivo y `Priority` sin uso | Alta | Medio | Completar `UpdateMemory`/selección o retirar la funcionalidad declarada |
| Motor no determinista por memoria en RAM | Media | Medio | Probar con `TimeProvider`/memoria controlada; documentar reinicio |
| Notificaciones no entregadas por fabricante | Media | Medio | Reconciliación cada 12 h + prueba en dispositivo real |
| Deep link solo funciona desde notificaciones (sin `intent-filter` de esquema) | Media | Bajo | Añadir App Links si se necesita abrir enlaces externos |
| Fuente `InterSemiBold` sin registrar | Alta | Bajo | Registrar o cambiar `BodyLargeStyle` |
| Workloads incompletos | Media | Alto | `dotnet workload restore/repair` |

### 20.2 Riesgos metodológicos

| Riesgo | Impacto | Mitigación |
|---|---|---|
| Confundir métricas internas con EPA | Alto | Etiquetado explícito en doc y UI |
| Cambiar reglas a mitad del estudio | Alto | `RulesVersion` |
| Sin eventos de recomendación | Alto | Registrar `shown`/`followed` con `AppEvent` |
| Sin consentimiento ni exportación | Alto | Cerrar el circuito de investigación antes del estudio |
| Muestra insuficiente | Medio | Reportar como piloto |
| Sesgo por onboarding deficiente | Medio | Implementar onboarding y métricas |

### 20.3 Riesgos de UX

| Riesgo | Impacto | Mitigación |
|---|---|---|
| Exceso de destinos de primer nivel en flyout (4 tabs + 5 entradas) | Alto | Simplificar arquitectura de información (§12.3) |
| Rutas duplicadas por tipo de página | Medio | Consolidar en una sola vía |
| Accesibilidad incompleta | Alto | Checklist por pantalla y auditoría |
| Sin feedback no bloqueante | Medio | Implementar snackbar/confirmaciones |
| Estados vacíos/carga/error desiguales | Medio | Patrón canónico con `PSEmptyState`/`PSErrorState`/`PSLoadingState` |
| Ajustes parciales ("Próximamente") | Medio | Completar `SettingsPage` |

---

## 21. Checklist y criterios de aceptación

### 21.1 Checklist de arquitectura

- [ ] `Domain` no referencia EF Core ni MAUI.
- [ ] `Application` no referencia `Infrastructure`; `Core` no referencia `Application` ni `Infrastructure`.
- [ ] Cada módulo expone `Add<Módulo>Application()` y `Add<Módulo>Infrastructure()` y está encadenado en `MauiProgram`.
- [ ] Cada handler tiene una responsabilidad.
- [ ] Cada entidad tiene invariantes probadas.
- [ ] Cada consulta frecuente tiene índice y prueba de plan (`DatabaseIndexPlanTests`).
- [ ] Cada regla del motor tiene prueba (pendiente de ampliar).
- [ ] No hay `NotImplementedException` en `src/`.
- [ ] No hay `Console.WriteLine` de depuración en producción.
- [ ] La memoria del motor está documentada como efímera o persistida.
- [ ] Todo cambio de esquema va en una migración EF nueva; no se amplía el bootstrap para esquemas nuevos.

### 21.2 Checklist de UI/UX

- [ ] Máximo 5 destinos de primer nivel (ideal); sin rutas duplicadas por tipo de página.
- [ ] Sin etiquetas duplicadas.
- [ ] Toda pantalla cubre carga/vacío/error.
- [ ] Todos los botones e iconos tienen descripción semántica.
- [ ] Contraste verificado en claro/oscuro.
- [ ] Colores solo con tokens de `Colors.xaml`; tipografía con estilos de `Typography.xaml`.
- [ ] Estados vacíos con acción.
- [ ] Feedback de acciones exitosas definido (hoy sin snackbar).
- [ ] Deep link de notificación funciona (`procrastop://task/{id}`, `procrastop://academic-help/{id}`).
- [ ] Onboarding completo (propuesto).

### 21.3 Checklist de investigación

- [ ] Consentimiento versionado.
- [ ] Código de participante.
- [ ] Pretest y postest registrados.
- [ ] Eventos de uso (`AppEvent`).
- [ ] Exportación CSV/JSON.
- [ ] Diccionario de datos.
- [ ] Borrado de datos.
- [ ] Anonimización.
- [ ] Protocolo de investigación.
- [ ] Aprobación ética.

### 21.4 Criterios de aceptación de una feature

Una feature se considera terminada cuando:

1. Tiene comando/query y handler (o servicio de aplicación).
2. Tiene validaciones de dominio.
3. Tiene persistencia y mapeo (con migración si cambia el esquema).
4. Tiene UI con estados y accesibilidad.
5. Tiene pruebas (caso feliz, error, límite).
6. Tiene documentación de la regla o métrica.
7. No rompe recordatorios ni aviso de inicio.
8. Pasa `dotnet build` del target y `dotnet test` (56/56 o más).

### 21.5 Criterios de aceptación del proyecto .NET 11

- [ ] Build Android sin errores.
- [ ] Build Windows sin errores (verificación rápida en Windows).
- [ ] Pruebas **56/56** en verde.
- [ ] Sin workloads faltantes.
- [ ] Migraciones aplicadas correctamente sobre base nueva y sobre base anterior (bootstrap).
- [ ] Notificaciones de vencimiento, inicio y ayuda funcionando en Android.
- [ ] Apertura de tarea y consulta desde la notificación.
- [ ] Tema claro/oscuro correcto con `AppThemeBinding`.
- [ ] Navegación y `GoBackAsync` funcionando; trazas `[PS-NAV]` sin errores.
- [ ] Sin regresiones visuales en pantallas clave.

---

## 22. Cómo crear skills de desarrollo

Esta sección convierte el documento en un **catálogo de skills** reutilizables por agentes de
desarrollo. Una skill es una unidad de conocimiento operativo: cuándo usarla, qué reglas seguir,
qué archivos tocar y cómo verificar el resultado.

### 22.1 Formato de una skill

Cada skill vive en su propia carpeta con un `SKILL.md`:

```text
.opencode/skills/
└─ procrastop-add-command/
   ├─ SKILL.md
   ├─ examples/
   │  ├─ Command.cs
   │  └─ Handler.cs
   └─ checklist.md
```

**Frontmatter obligatorio:**

```markdown
---
name: procrastop-add-command
description: Añade un comando CQRS a un módulo de ProcraStop con handler, DTO,
  registro de DI, persistencia y pruebas. Úsala cuando se pida una nueva acción
  de escritura (crear, actualizar, completar, archivar).
---
```

**Cuerpo obligatorio:**

1. **Cuándo usar** la skill.
2. **Precondiciones** (archivos y capas existentes).
3. **Pasos** ordenados y numerados.
4. **Archivos a crear/modificar**.
5. **Reglas de negocio** que no se pueden romper.
6. **Verificación** (build, tests, checklist).
7. **Anti-patrones**.
8. **Ejemplo mínimo**.

### 22.2 Catálogo propuesto

| Skill | Propósito | Cuándo usarla |
|---|---|---|
| `procrastop-domain-entity` | Crear o modificar una entidad rica | Nueva entidad o invariante |
| `procrastop-add-command` | Añadir comando + handler | Acción de escritura |
| `procrastop-add-query` | Añadir query + handler + DTO | Lectura nueva |
| `procrastop-ef-sqlite` | Añadir tabla/columna/índice con migración EF | Cambio de esquema |
| `procrastop-decision-rule` | Añadir regla al motor | Nuevo consejo |
| `procrastop-epa-metric` | Añadir métrica conductual | Nuevo indicador EPA |
| `procrastop-maui-page` | Crear página + ViewModel + DI | Nueva pantalla |
| `procrastop-notifications` | Programar/cancelar avisos | Recordatorios |
| `procrastop-testing` | Añadir pruebas xUnit | Cobertura |
| `procrastop-maui11-ui` | Tokens, estilos, componentes `PS*` y accesibilidad | Cambios visuales en `ProcraStop.Maui11` |

### 22.3 Plantilla de skill

````markdown
---
name: procrastop-<acción>
description: <qué hace> Úsala cuando <disparador>.
---

# <Título>

## Cuándo usar
- ...

## Precondiciones
- ...

## Pasos
1. ...
2. ...

## Archivos
| Acción | Ruta |
|---|---|
| Crear | ... |
| Modificar | ... |

## Reglas que no se pueden romper
- No romper el recordatorio de vencimiento.
- No romper el aviso de inicio previsto.
- No romper el aviso de ayuda académica.
- No introducir IA ni una tercera variable.
- No presentar métricas internas como EPA.
- No duplicar rutas de `ShellContent` en `Routing.RegisterRoute`.
- Toda navegación de UI pasa por `ShellNavigation`.

## Verificación
```powershell
dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f net11.0-android
dotnet test tests/ProcraStop.UnitTests/ProcraStop.UnitTests.csproj -v:minimal --nologo
```

## Anti-patrones
- ...

## Ejemplo
```csharp
// ...
```
````

### 22.4 Receta: añadir un comando

**Skill:** `procrastop-add-command`

1. Crear `src/ProcraStop.Application/<Módulo>/Commands/<Acción>/<Acción>Command.cs`.
2. Crear `<Acción>CommandHandler.cs` con una dependencia por responsabilidad; inyectar
   `TimeProvider? timeProvider = null` si maneja fechas.
3. Validar en el dominio, no en el handler.
4. Persistir con el repositorio (`Application/<Módulo>/Abstractions/I<Entidad>Repository`).
5. Sincronizar recordatorios con `SyncTaskRemindersAsync` si aplica.
6. Registrar el handler en el `DependencyInjection.cs` del módulo (`Add<Módulo>Application`).
7. Exponer el método en la fachada (`Facade/`) si la UI la usa.
8. Añadir prueba de caso feliz, error y límite en `tests/ProcraStop.UnitTests/`.

**Verificación:** build + test + prueba manual del flujo.

### 22.5 Receta: añadir una regla

**Skill:** `procrastop-decision-rule`

1. Identificar la señal en `DecisionContext` (`src/ProcraStop.Core/Decisions/Context/`).
2. Crear la regla en `src/ProcraStop.Application/<Módulo>/Engine<Módulo>/Rules/` (o en
   `ProcraStop.Core/Decisions/Rules/Behavior/` si es transversal).
3. Implementar `IsMatch(DecisionContext)` con umbrales explícitos.
4. Implementar `CreateDecision(DecisionContext, IReadOnlyList<UnifiedSignal>)` devolviendo
   `DecisionResult` con `Message`, `Reason`, `SuggestedAction`, `Score`, `Category` y `Type`.
5. Asignar `Category` y `Priority` (tener presente que el motor aún no usa `Priority`).
6. Registrar como `IDecisionRule` en el `DependencyInjection` del módulo.
7. Añadir pruebas: positiva, negativa y límite (el cooldown no está operativo aún; probar la
   memoria que realmente se actualiza).
8. Documentar en el catálogo de reglas (§7.4).

**Regla:** una regla no debe depender de otra; el motor las combina.

### 22.6 Receta: añadir una métrica EPA

**Skill:** `procrastop-epa-metric`

1. Verificar que existe el timestamp necesario (UTC).
2. Si falta, añadir propiedad a la entidad de dominio + configuración EF + migración nueva
   (`procrastop-ef-sqlite`), nunca ampliar el bootstrap.
3. Calcular la métrica en un servicio de aplicación (`Application/<Módulo>/Analytics` o
   `Services`).
4. Exponerla en un DTO.
5. Mostrarla en la pantalla de analítica correspondiente.
6. Añadir prueba con fechas controladas (`Rehydrate`/`FromPersistence` con fechas fijas).
7. Documentar fórmula y limitaciones.
8. Etiquetarla como indicador conductual, no EPA.

**Regla:** no usar `DateTime.UtcNow` en pruebas; usar `TimeProvider` o fechas fijas.

### 22.7 Receta: añadir una página

**Skill:** `procrastop-maui-page`

1. Crear `src/ProcraStop.Maui11/Views/<Módulo>/<Nombre>Page.xaml` y su code-behind.
2. Crear `src/ProcraStop.Maui11/ViewModels/<Módulo>/<Nombre>ViewModel.cs`.
3. Registrar ambos como `Transient` en `MauiProgram.cs`.
4. Si es página de detalle/modal, registrar la ruta en `AppShell.xaml.cs` con
   `Routing.RegisterRoute(Routes.<Const>, typeof(<Nombre>Page))` y añadir la constante/constructor
   en `Navigation/Routes.cs`. No reutilizar una ruta de `ShellContent` ni registrar dos veces el
   mismo tipo de página.
5. Añadir `x:DataType` en la raíz y en cada `DataTemplate`; usar `{x:Reference PageRoot}` dentro
   de plantillas, nunca `RelativeSource`.
6. Cubrir estados con `PSLoadingState`, `PSEmptyState`, `PSErrorState`.
7. Añadir `SemanticProperties.Description` en iconos/botones.
8. Navegar con `ShellNavigation.GoToAsync` / `GoBackAsync`.
9. Verificar compilación en Android/Windows y tema claro/oscuro.

### 22.8 Receta: cambiar el esquema

**Skill:** `procrastop-ef-sqlite`

1. Actualizar la entidad de dominio y/o la entidad EF y su configuración en
   `src/ProcraStop.Infrastructure/DBContext/AppDbContext.cs`.
2. Añadir índice (`HasIndex`) si hay consulta frecuente.
3. Generar la migración:

   ```powershell
   dotnet ef migrations add <NombrePascalCase> --project src/ProcraStop.Infrastructure --startup-project src/ProcraStop.Infrastructure --context AppDbContext
   ```

4. Revisar la migración generada; no editar migraciones ya aplicadas ni sumar esquemas nuevos al
   bootstrap de `PersistenceDependencyInjection.BootstrapLegacyDatabaseAsync`.
5. Añadir prueba de plan de índice en `DatabaseIndexPlanTests` si aplica.
6. Ejecutar `DatabaseInitializationTests` y `dotnet test` (56/56 o más).
7. Documentar en el diccionario de datos (§9.4) y en la matriz EPA si corresponde.
8. Verificar que `InitializeDatabaseAsync` aplica la migración sobre una base nueva y sobre una
   base anterior existente.

### 22.9 Convenciones para skills

| Convención | Regla |
|---|---|
| Idioma | Español para documentación; inglés para código |
| Rutas | Relativas a la raíz del repositorio |
| Comandos | PowerShell en Windows |
| Ejemplos | Código real, no pseudocódigo |
| Reglas | Explícitas y verificables |
| Anti-patrones | Al menos 3 por skill |
| Verificación | Build + test + checklist |

### 22.10 Anti-patrones de skills

1. **Skill demasiado amplia**: “haz una feature completa” no es una skill; divídela.
2. **Skill sin verificación**: si no se puede comprobar, no es operativa.
3. **Skill que contradice el dominio**: no proponer `DateTime.Now` donde se usa UTC.
4. **Skill que rompe notificaciones**: siempre sincronizar avisos.
5. **Skill que introduce IA**: prohibido por diseño metodológico.
6. **Skill que mezcla capas**: no poner EF en `Application`.
7. **Skill que ignora la accesibilidad**: toda página debe tener etiquetas.
8. **Skill que cambia el esquema sin migración**: prohibido.
9. **Skill que duplica rutas de `ShellContent`**: prohibido.
10. **Skill que navega con `Shell.Current.GoToAsync` directamente**: usar `ShellNavigation`.

### 22.11 Cómo validar una skill

- [ ] Tiene frontmatter válido.
- [ ] Tiene “cuándo usar”.
- [ ] Tiene pasos numerados.
- [ ] Tiene archivos concretos.
- [ ] Tiene reglas que no se rompen.
- [ ] Tiene verificación ejecutable.
- [ ] Tiene anti-patrones.
- [ ] Tiene ejemplo real.
- [ ] No contradice este documento.

---

## 23. Anexos

### 23.1 Archivos clave

| Área | Archivo |
|---|---|
| Composición / DI | `src/ProcraStop.Maui11/MauiProgram.cs`, `src/ProcraStop.Maui11/Platforms/Android/MainApplication.cs` |
| Navegación | `src/ProcraStop.Maui11/AppShell.xaml`, `AppShell.xaml.cs`, `Navigation/Routes.cs`, `Navigation/ShellNavigation.cs` |
| Resiliencia UI | `src/ProcraStop.Maui11/Services/SafeUi.cs` |
| Motor | `src/ProcraStop.Core/Decisions/Engine/DecisionEngine.cs` |
| Memoria del motor | `src/ProcraStop.Core/Decisions/Memory/InMemoryDecisionMemoryStore.cs`, `DecisionMemory.cs` |
| Contexto de decisión | `src/ProcraStop.Application/Decisions/DecisionContextBuilder.cs` |
| Dominio tareas | `src/ProcraStop.Domain/Tasks/Entities/StudyTask.cs`, `Subtask.cs` |
| Dominio cursos | `src/ProcraStop.Domain/Academic/Entities/Course.cs`, `ClassSchedule.cs` |
| Ayuda académica | `src/ProcraStop.Domain/StudyTechniques/Entities/AcademicHelpRequest.cs`; `Application/StudyTechniques/Services/AcademicHelpService.cs` |
| Exámenes / simulacros | `src/ProcraStop.Application/StudyTechniques/Services/ExamPreparationService.cs`, `ExamSimulationService.cs` |
| Hábitos / estrés | `src/ProcraStop.Domain/Habits/Entities/Habit.cs`, `src/ProcraStop.Domain/Stress/Entities/StressRecord.cs` |
| Motivación | `src/ProcraStop.Application/Motivation/Services/MotivationService.cs`, `src/ProcraStop.Domain/Motivation/Entities/` |
| Colaboración | `src/ProcraStop.Application/Collaboration/Services/CollaborativeProjectService.cs` |
| Persistencia | `src/ProcraStop.Infrastructure/DBContext/AppDbContext.cs`, `PersistenceDependencyInjection.cs`, `DatabasePerformanceInterceptor.cs` |
| Migraciones | `src/ProcraStop.Infrastructure/DBContext/Migrations/` |
| Recordatorios (Infrastructure) | `src/ProcraStop.Infrastructure/Tasks/Services/TaskReminderService.cs` |
| Recordatorios (Android) | `src/ProcraStop.Maui11/Platforms/Android/Services/AndroidTaskReminderService.cs`, `TaskReminderReceiver.cs`, `TaskReminderSystemReceiver.cs`, `ReminderRuntime.cs`, `Platforms/Android/Workers/ReminderReconciliationWorker.cs` |
| Deep links / notificación | `src/ProcraStop.Maui11/Platforms/Android/MainActivity.cs` |
| Bienestar digital | `src/ProcraStop.Maui11/Services/AppUsage/IAppUsageService.cs`, `Platforms/Android/Services/AndroidAppUsageService.cs` |
| Estilos | `src/ProcraStop.Maui11/Resources/Styles/{Colors,Typography,Spacing,Shapes,Controls,Styles}.xaml` |
| Componentes `PS*` | `src/ProcraStop.Maui11/Components/` |
| Pruebas | `tests/ProcraStop.UnitTests/` |
| Skill UI/UX | `.opencode/skills/procra-uiux/SKILL.md` y `references/` |

### 23.2 Comandos de verificación

```powershell
# Restaurar
dotnet restore

# Compilar Android
dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f net11.0-android -v:minimal

# Compilar Windows
dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f net11.0-windows10.0.19041.0 -v:minimal

# Pruebas (esperado: 56/56)
dotnet test tests/ProcraStop.UnitTests/ProcraStop.UnitTests.csproj -v:minimal --nologo

# Vulnerabilidades
dotnet list package --vulnerable

# Workloads
dotnet workload list

# SDK
dotnet --version
```

### 23.3 Glosario

| Término | Definición |
|---|---|
| EPA | Escala de Procrastinación Académica |
| D1 | Dimensión de postergación de actividades |
| D2 | Dimensión de autorregulación académica |
| VI | Variable independiente (intervención) |
| VD | Variable dependiente (procrastinación medida) |
| Señal | Dato conductual registrado por la app |
| Regla | Condición + mensaje + acción del motor |
| Indicador interno | Métrica heurística de la app, no validada |
| CQRS ligero | Separación de comandos y queries sin bus |
| Proyección | Servicio que combina señales para la UI |
| Bootstrap de base anterior | Upgrades idempotentes aplicados una sola vez a bases sin historial de migraciones EF |

### 23.4 Decisiones de arquitectura (ADR resumidas)

| ID | Decisión | Estado |
|---|---|---|
| ADR-001 | Clean Architecture pragmática en 5 capas | Aceptada |
| ADR-002 | CQRS ligero sin bus de mensajes | Aceptada |
| ADR-003 | Un motor de reglas, reglas modulares | Aceptada |
| ADR-004 | SQLite + EF Core con `IDbContextFactory` | Aceptada |
| ADR-005 | Migraciones EF Core versionadas (`MigrateAsync`) + bootstrap único para bases anteriores sin historial | Aceptada |
| ADR-006 | Valoración híbrida opcional por curso | Aceptada |
| ADR-007 | Lecturas sin entidad nueva (subtareas como capítulos) | Aceptada |
| ADR-008 | Simulacro como entidad separada | Aceptada |
| ADR-009 | Plataforma .NET 11 / MAUI 11 con paquetes EF Core 11 | Aceptada |
| ADR-010 | Un único proyecto MAUI 11; sin convivencia con frameworks anteriores | Aceptada |
| ADR-011 | Memoria del motor en RAM (`InMemoryDecisionMemoryStore`) | Aceptada; revisar para estudio |
| ADR-012 | Resiliencia con `ShellNavigation` (lease), `SafeUi` y `Trace.WriteLine` | Aceptada |

### 23.5 Referencias

- Domínguez Lara, S. A., Villegas García, G., & Centeno Leyva, C. (2014). *Procrastinación académica: validación de una escala en una muestra de estudiantes de una universidad privada*.
- .NET MAUI — What's new in .NET 11: <https://learn.microsoft.com/dotnet/maui/whats-new/dotnet-11>
- EF Core — Migrations: <https://learn.microsoft.com/ef/core/managing-schemas/migrations/>
- .NET MAUI — Accessibility: <https://learn.microsoft.com/dotnet/maui/fundamentals/accessibility>

---

## Cierre

ProcraStop tiene una base sólida sobre .NET 11 y una deuda manejable. El valor del proyecto no
está en parecer inteligente, sino en ser **transparente, reproducible y medible**. Este documento
fija ese contrato: capas claras, reglas explicables, métricas etiquetadas, migraciones
versionadas y un circuito de investigación que todavía debe cerrarse antes de usar la app en un
estudio con participantes.


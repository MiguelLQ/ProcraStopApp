# Revisión de arquitectura, UX y cobertura EPA — ProcraStop

> Revisión técnica realizada sobre el estado actual del repositorio.
> Enfoque: tesis aplicada, diseño preexperimental de un solo grupo con pretest/postest,
> enfoque cuantitativo, alcance descriptivo-aplicativo.
>
> Fecha de revisión original: 2026-11-09
> **Actualización 2026-12-25:** revisión alineada con el estado real del repositorio
> (app única `src/ProcraStop.Maui11` sobre .NET 11, 56/56 pruebas, 6 migraciones EF Core
> versionadas, notificaciones Android con deep link desde notificación, Design System con
> 47 hexadecimales en `Colors.xaml`). Las cifras y afirmaciones obsoletas sobre pruebas,
> persistencia, gráficos y trazadores se sustituyeron en el texto. Las recomendaciones
> metodológicas y de producto se conservan.

---

## 1. Veredicto general

ProcraStop ya es un **MVP funcional con una base de ingeniería por encima del promedio** de un proyecto de tesis. La separación en capas, el motor de reglas y la cantidad de módulos implementados son un buen punto de partida. Sin embargo, **todavía no es un instrumento de investigación defendible**: le falta el puente entre "app de productividad" y "estudio con datos recolectables, trazables y exportables".

| Dimensión | Nota | Comentario |
|---|---:|---|
| Arquitectura de software | 7/10 | Buenas capas y módulos; hay deuda de validación, migraciones, observabilidad y limpieza. |
| Modelo de dominio | 7/10 | `StudyTask` y `Habit` son ricos; `Course` ya incorpora valoración opcional de interés/dificultad, pero sigue siendo simple. Falta el dominio de investigación. |
| Persistencia | 6/10 | EF Core 11 + SQLite con índices, `IDbContextFactory`, 6 migraciones versionadas y bootstrap único para bases anteriores; sin cifrado ni multiperfil. |
| Motor de reglas | 6/10 | Buena idea y buena estructura; `Priority` sin uso, cooldown declarado pero no armado, memoria en RAM y sin pruebas directas. |
| UI/UX | 6/10 | Buena base visual; la arquitectura de información, onboarding y accesibilidad están incompletos. |
| Pruebas y CI | 4/10 | 56 pruebas que pasan; ya hay cobertura de métricas D1 por curso/lecturas, ayuda académica (D2), exámenes y simulacros, pero el motor, reglas y ViewModels siguen sin cubrir; no hay CI. |
| Seguridad y privacidad | 3/10 | Sin consentimiento, sin participante, sin cifrado, sin borrado/exportación de datos. |
| Preparación para la tesis | 3/10 | No existe módulo EPA, ni pretest/postest, ni exportación, ni registro de eventos de uso. |

**Conclusión corta:** como producto, el proyecto va bien; como plataforma de investigación, está en una etapa temprana. La prioridad no es agregar más pantallas, sino **cerrar el circuito de investigación** (instrumento, participantes, eventos, exportación) y luego pulir la experiencia.

---

## 2. Lo que ya tienes (y conviene conservar)

### 2.1 Arquitectura

- Solución (`ProcraStopProject.slnx`) con 6 proyectos:
  - `ProcraStop.Domain`
  - `ProcraStop.Core` (motor de decisiones)
  - `ProcraStop.Application`
  - `ProcraStop.Infrastructure`
  - `ProcraStop.Maui11` (app MAUI 11, única app del repositorio)
  - `ProcraStop.Shared` (vacío)
- Dirección de dependencias correcta en lo esencial:
  - `Domain` no depende de nadie.
  - `Application` depende de `Domain` y `Core`.
  - `Infrastructure` depende de `Application` y `Domain`.
  - La app MAUI compone todo en `MauiProgram.cs`.
- Módulos de aplicación con CQRS "ligero": comandos, consultas, handlers, DTOs, repositorios y fachadas.
- Registro por módulos con `Add<Módulo>Application()` / `Add<Módulo>Infrastructure()` encadenados en `MauiProgram.cs`, más páginas y ViewModels `Transient` registrados explícitamente; facilita explicar la arquitectura en la tesis.
- EF Core 11 con SQLite, `IDbContextFactory`, índices explícitos, interceptor de rendimiento (`DatabasePerformanceInterceptor`) y 6 migraciones versionadas con bootstrap único para bases anteriores.
- Pruebas de dominio, de base de datos, de analítica D1 por curso/lecturas, de métricas de ayuda académica, de cobertura de exámenes y de simulacros: **56 casos, todos pasan** (`dotnet test`).
- Resiliencia de UI con `ShellNavigation` (compuerta con lease y recuperación), `SafeUi.RunAsync` y trazas `Trace.WriteLine` (`[PS-NAV]`/`[PS-UI]`).

### 2.2 Funcionalidad ya implementada

- **Tareas**: creación, edición, subtareas/hitos, fecha límite, recordatorio, inicio previsto, primer paso, revisión previa a entrega, archivo, estados, prioridad, esfuerzo estimado, curso, tipo de actividad (`Task`, `Reading`, `Exam`, `Deliverable`). En lecturas, las subtareas representan capítulos/secciones y el primer capítulo completado marca el primer avance.
- **Académico**: cursos y horario de clases con día, hora, aula, docente y minutos de aviso. Cada curso admite una valoración opcional de interés y dificultad percibida (1–5).
- **Hábitos**: creación, seguimiento diario, metas, reglas de completitud, peso, analítica, ranking de disciplina y reglas de decisión.
- **Estrés**: check-in, historial, analítica y reglas de decisión.
- **Técnicas de estudio**: catálogo, recomendador basado en reglas, Pomodoro persistente (sesiones con `PomodoroCycles`), historial, ayuda académica con ciclo de vida/resultados/recordatorios y biblioteca de técnicas. La ayuda académica muestra tiempo medio hasta pedir ayuda, tiempo hasta resolver y consultas estancadas. Las sesiones pueden vincularse a un examen concreto y muestran cobertura de temas y anticipación media. También existen proyectos colaborativos locales, motivación/recompensas y bienestar digital (Android).
- **Dashboard**: señales, balance, tendencias, snapshots, insights, decisión principal y resumen de motivación.
- **Motor de reglas**: 22 reglas (7 Core + 5 Tareas + 5 Hábitos + 5 Estrés), señales unificadas, proyección a dashboard y explicaciones (`Message`, `Reason`, `SuggestedAction`). La memoria de decisiones vive en RAM; `RuleCooldowns` existe pero `UpdateMemory` no la arma.
- **UI**: tema claro/oscuro con `AppThemeBinding`, Design System con tokens y estilos centralizados, iconografía Fluent, 11 componentes `PS*`, estados vacíos en varias listas y Shell con Flyout + 4 tabs + 5 entradas adicionales. Sin gráficos de terceros.

### 2.3 Lo que está bien resuelto para la tesis

- La documentación `docs/alcance-academico.md` ya aclara algo fundamental: **los registros de la app no son la EPA ni una puntuación de procrastinación**. Eso es correcto y hay que mantenerlo.
- El motor es **basado en reglas**, no un modelo de IA. Eso evita introducir una tercera variable y es defendible metodológicamente si se documenta como "sistema experto basado en reglas".
- `StudyTask` ya guarda fechas clave para medir comportamiento: `CreatedAtUtc`, `PlannedStartDate`, `StartedAtUtc`, `PlannedReviewDate`, `ReviewedAtUtc`, `CompletedAtUtc`, `DueDate`.
- `AcademicHelpRequest` ya guarda estados y fechas (`Planned`, `Requested`, `Resolved`), lo que permite medir tiempo de búsqueda de ayuda.
- `HabitLog` y `StudyTechniqueSession` ya permiten construir métricas de constancia y dedicación.

---

## 3. La brecha más importante: la tesis necesita un "modo investigación"

### 3.1 Aclaración conceptual

En tu diseño hay dos variables:

- **Variable independiente (VI):** ProcraStop como intervención (uso de la app y sus módulos).
- **Variable dependiente (VD):** procrastinación académica, medida con la EPA.
- **No hay una tercera variable de IA.** El motor de reglas es una característica de la intervención, no una variable del estudio.

La app **no mide la EPA**. La EPA se aplica antes y después con su redacción, escala y puntuación originales. Lo que la app debe hacer es:

1. Aplicar la EPA (o al menos vincular sus resultados) en pretest y postest.
2. Registrar el uso real de la intervención (dosis, adherencia, fidelidad).
3. Exportar ambos conjuntos de datos de forma anónima y trazable.

### 3.2 Lo que falta hoy

| Necesidad | Estado | Consecuencia |
|---|---|---|
| Consentimiento informado | 🔴 Ausente | No hay evidencia ética del participation. |
| Código de participante | 🔴 Ausente | No se pueden vincular pretest, postest y uso de la app. |
| Cuestionario EPA (12 ítems) | 🔴 Ausente | La VD se mide fuera de la app, sin control de calidad. |
| Pretest / postest con fecha | 🔴 Ausente | No hay registro estructurado de los dos momentos. |
| Exportación CSV/JSON | 🔴 Ausente | Los datos quedan atrapados en SQLite; difícil análisis en SPSS/R. |
| Registro de eventos de uso | 🔴 Ausente | No se puede demostrar adherencia ni dosis de intervención. |
| Multiperfil / participantes | 🔴 Ausente | Una app por dispositivo o un solo usuario; no escala a una muestra. |
| Borrado / portabilidad de datos | 🔴 Ausente | Riesgo ético y legal. |
| Migraciones de base de datos | ✅ Implementado | 6 migraciones EF Core (`MigrateAsync`) + bootstrap único para bases anteriores sin historial; sigue faltando probar todos los escenarios heredados. |
| Pruebas del motor y métricas | 🟡 Parcial | No hay evidencia técnica de que las recomendaciones sean estables. |

### 3.3 Dos caminos válidos

**Opción A — Modo investigación dentro de la app (recomendado si tienes tiempo):**

- Pantalla de bienvenida con consentimiento y código de participante.
- Pretest EPA de 12 ítems (Likert 1–5) con instrucciones neutras.
- Uso normal de la app durante N semanas.
- Postest EPA al finalizar.
- Exportación CSV/JSON por participante y global.
- Panel del investigador protegido por PIN para ver avance y exportar.

**Opción B — Instrumento externo + vinculación por código (recomendado si el tiempo aprieta):**

- La EPA se aplica en Google Forms o papel.
- La app solo pide un **código de participante** al inicio.
- Toda la actividad se etiqueta con ese código.
- La app exporta CSV con ese código.
- Tú unes pretest/postest con uso en Excel/SPSS/R.

En ambos casos, **sin código de participante y sin exportación no hay tesis cuantitativa defendible**.

### 3.4 Modelo de datos mínimo para investigación

```text
ResearchParticipant
  Id, ParticipantCode, ConsentVersion, ConsentAcceptedAtUtc,
  PretestStartedAtUtc, PretestCompletedAtUtc,
  PosttestStartedAtUtc, PosttestCompletedAtUtc,
  Group, CreatedAtUtc

EpaResponse
  Id, ParticipantId, Timepoint (Pre/Post), ItemNumber (1..12),
  Dimension (D1/D2), RawScore (1..5), ReverseScored, CreatedAtUtc

AppEvent
  Id, ParticipantId, EventType, EntityType, EntityId,
  OccurredAtUtc, AppVersion, MetadataJson

AttendanceRecord
  Id, ParticipantId, ClassScheduleId, Date, Status (Present/Absent/Late/Justified),
  Reason, RegisteredAtUtc

NotificationLog
  Id, ParticipantId, NotificationType, EntityId,
  ScheduledAtUtc, DeliveredAtUtc, OpenedAtUtc

StudyGoal
  Id, ParticipantId, CourseId, WeekStart, TargetMinutes, ActualMinutes

ReviewRecord
  Id, ParticipantId, TaskId, ReviewedAtUtc,
  ChecklistJson, NextReviewAtUtc

Reward
  Id, ParticipantId, BadgeCode, EarnedAtUtc, RedeemedAtUtc
```

Eventos mínimos a registrar desde el primer día:

- `app_opened`, `app_closed`
- `task_created`, `task_started`, `task_completed`, `task_reviewed`, `task_archived`
- `subtask_completed`
- `reminder_scheduled`, `reminder_delivered`, `reminder_opened`
- `habit_created`, `habit_logged`
- `study_session_started`, `study_session_completed`, `pomodoro_completed`
- `help_requested`, `help_resolved`
- `exam_plan_created`, `exam_simulation_completed`
- `class_attended`, `class_missed`
- `recommendation_shown`, `recommendation_followed`
- `pretest_started`, `pretest_completed`, `posttest_started`, `posttest_completed`
- `data_exported`

Sin `recommendation_shown` / `recommendation_followed` no puedes evaluar si el motor sirvió de algo.

---

## 4. Cobertura de las dimensiones e indicadores EPA

Leyenda: ✅ cubierto · 🟡 parcial · 🔴 ausente.

### D1 — Postergación de actividades

| Indicador | Módulo actual | Cobertura | Qué falta |
|---|---|---|---|
| Postergación de tareas al último momento | Tareas + analítica + motor | ✅ | Implementado: primer avance, retraso vs inicio previsto, % de inicios puntuales, % de inicios en las últimas 24 h, aviso de inicio y señal en la lista. Falta registrar el motivo de postergación. |
| Postergación de trabajos de cursos no preferidos | Tareas + Cursos + analítica | ✅/🟡 | Implementado con preferencia híbrida: interés y dificultad opcionales (1–5) por curso + métricas conductuales de inicio por curso. Falta una regla del motor que compare cursos y emita «estás evitando el curso X». |
| Postergación de lecturas de cursos no preferidos | `ActivityType.Reading` + subtareas + analítica | 🟡 | Implementado: capítulos/secciones como subtareas, primer capítulo completado = primer avance y métricas de lecturas por curso. Falta registrar páginas/minutos por sesión y verificación de comprensión. |

### D2 — Autorregulación académica

| Indicador | Módulo actual | Cobertura | Qué falta |
|---|---|---|---|
| Preparación para exámenes | Examen + `ExamPlanBuilder` + técnicas | ✅ | Implementado: `StudyTechniqueSession.TaskId`, selección de examen y tema al guardar la sesión, cobertura de temas, anticipación media y registro de simulacros con puntaje, errores y evolución. Falta repaso espaciado y cobertura por subtema más fina. |
| Búsqueda de ayuda académica | `AcademicHelpRequest` + pantalla de ayuda | ✅ | Implementado: estados, eventos, tiempo medio hasta pedir ayuda (`CreatedAtUtc` → `RequestedAtUtc`), tiempo hasta resolver (`RequestedAtUtc` → `ResolvedAtUtc`), consultas pendientes, señal de estancamiento a partir de 2 días, resultados/recursos y recordatorios de ayuda. Falta vínculo explícito con la recomendación que la originó. |
| Asistencia a clases | Horario (`ClassSchedule`) | 🔴 | No hay registro de asistencia. `ReminderMinutesBefore` se guarda pero **no se usa para programar ninguna notificación**. Falta marcar presente/ausente/tarde/justificado y calcular tasa de asistencia. |
| Realización oportuna de tareas | Tareas + analítica | 🟡 | Hay `Completed`, `Overdue` y tasa de finalización, pero no una métrica explícita de "a tiempo" (`CompletedAtUtc <= DueDate`), ni tendencia de puntualidad, ni motivo de entrega tardía. |
| Mejora de hábitos de estudio | Hábitos + analítica + ranking | ✅ | Bien cubierto. Falta plantillas de hábitos de estudio y vínculo explícito con metas académicas. |
| Dedicación al estudio | Pomodoro + sesiones + dashboard | ✅/🟡 | El Pomodoro **persiste la sesión** al completar (`PomodoroCycles`, minutos, foco) y se puede vincular a tarea/curso; historial de sesiones. Faltan metas semanales de minutos por curso. |
| Motivación para estudiar | Motivación + Dashboard | ✅ | Implementado: `ProgressEvent` idempotente, `Reward`, `RewardRedemption`, puntos y resumen en Dashboard. Falta integración con investigación/exportación. |
| Entrega anticipada de trabajos | Tareas + revisión | 🟡 | Se puede calcular con `CompletedAtUtc < DueDate`, pero no hay un estado/timestamp explícito de "entregado", ni indicador de entrega anticipada, ni celebración/refuerzo. |
| Revisión de tareas | Revisión de entregables | 🟡 | Solo los `Deliverable` exigen revisión. No hay checklist de revisión, ni repaso espaciado de tareas/notas ya completadas, ni recordatorio de repaso. |

### Prioridad de módulos nuevos

1. **Asistencia a clases** (indicador hoy ausente y con datos ya modelados en `ClassSchedule`).
2. **Flujo de lectura ampliado** (páginas/minutos por sesión y verificación de comprensión).
3. **Revisión/repaso espaciado** y checklist de revisión (indicador parcial).
4. **Entrega anticipada** (`SubmittedAtUtc`, clasificación) (indicador parcial).
5. **Metas semanales de dedicación al estudio** (Pomodoro persistente ya implementado).
6. **Regla de evitación por curso** (completar D1 comparando cursos; la valoración y las métricas ya existen).
7. **Repaso espaciado y cobertura por subtema más fina** (el vínculo sesión↔examen, la cobertura de temas y el puntaje de simulacro ya están implementados).

---

## 5. Hallazgos de arquitectura

### 5.1 Fortalezas

- Capas separadas y dependencias mayormente correctas.
- Un solo motor de decisiones en `ProcraStop.Core`, alimentado por reglas de cada módulo (`EngineTask`, `EngineHabits`, `EngineStress`). La idea es coherente: **no hay dos motores**, hay un motor con reglas modulares.
- Persistencia con `IDbContextFactory`, lo cual es adecuado para MAUI.
- Índices declarados y probados (`DatabaseIndexPlanTests`).
- Uso de `record`/DTOs y mapeos explícitos.
- Módulos de aplicación con `Add<Módulo>Application()` / `Add<Módulo>Infrastructure()`, más páginas y ViewModels registrados explícitamente en `MauiProgram.cs`.

### 5.2 Deuda técnica prioritaria

| Hallazgo | Evidencia | Riesgo | Recomendación |
|---|---|---|---|
| Historial de esquema y bases heredadas | `PersistenceDependencyInjection.cs`, `MauiProgram.cs` | ✅ Resuelto: 6 migraciones EF Core versionadas + `MigrateAsync` + bootstrap único para bases sin historial (`PRAGMA table_info`, `ALTER TABLE`, `CREATE TABLE IF NOT EXISTS`). Deuda restante: ampliar pruebas de bases heredadas. | Migraciones nuevas siempre en `Migrations/`; no ampliar el bootstrap para esquemas nuevos. |
| `ProcraStop.Shared` vacío y sin uso | `src/ProcraStop.Shared` | Ruido arquitectónico | Eliminarlo o mover allí contratos realmente compartidos. |
| `GetFocusTasksHandler` completamente comentado | `Application/Tasks/Queries/GetFocusTasks` | Código muerto | Eliminar o implementar. |
| `ProgressToWidthConverter` | No existe en el repositorio actual | Sin impacto | Verificado ausente. |
| `UnitTest1` vacío | `tests/ProcraStop.UnitTests/UnitTest1.cs` | Ruido | Eliminar. |
| Recordatorios con implementación base + Android | `Infrastructure/Tasks/Services/TaskReminderService.cs` y `Platforms/Android/Services/AndroidTaskReminderService.cs` | Dos implementaciones por diseño; riesgo de divergencia | La interfaz vive en Application; Android usa `AlarmManager`/`WorkManager` y el resto la base con `Plugin.LocalNotification`. Mantener paridad de contrato. |
| `Console.WriteLine` en producción | 12 llamadas activas en `TaskRepository` (más 2 comentadas en `HabitMapper`) | Ruido, PII en logs, no estructurado | Sustituir por `ILogger<T>` y logs estructurados. |
| Sin validación de comandos | Handlers reciben comandos sin `FluentValidation` ni `Result<T>` | Errores de negocio cruzan capas como excepciones | Añadir validadores y un `Result`/`Error` uniforme. |
| Sin Unit of Work | Cada repositorio crea su `DbContext` | Operaciones compuestas no transaccionales | Evaluar `IUnitOfWork` o transacciones explícitas para flujos críticos. |
| Recordatorio fuera de la transacción | `CreateTaskCommandHandler` guarda y luego programa | Tarea guardada sin recordatorio si falla la notificación | Patrón outbox o reintento con log. |
| El motor ignora `Priority` | `IDecisionRule.Priority` no se usa en `DecisionEngine` | Reglas no compiten como se espera | Usar prioridad como desempate o eliminar la propiedad. |
| Memoria del motor en RAM | `InMemoryDecisionMemoryStore` | Cooldowns se pierden al reiniciar | Persistir memoria/decisiones o documentar que es efímera. |
| `GetRecentAsync(int days)` y nombres "ThisWeek" | `StudyDashboardService` | Métrica semanal engañosa | Renombrar a "últimos 7 días" o calcular semana calendario. |
| `CalculateHelpNeedScore(3, 3, sessions)` | `StudyDashboardService` | Ignora el check-in real del estudiante | Usar la última sesión/estado real. |
| Cooldown declarado pero no armado | `DecisionEngine.UpdateMemory` no escribe `RuleCooldowns`; `IsInCooldown` comprueba 30 min | Cooldown inefectivo | Registrar la regla ejecutada en memoria o retirar el cooldown declarado. |
| Tareas/fachadas | `TasksFacade` implementada; no hay `NotImplementedException` en `src/` | Sin deuda activa | Mantener sin excepciones de no implementado. |
| Sesiones de Pomodoro | Persistencia y vínculo a tarea/curso implementados | Falta meta semanal | Añadir metas de minutos. |

### 5.3 Seguridad y privacidad

- No hay cifrado de SQLite. Para datos de estudiantes y respuestas EPA, evaluar SQLCipher o, como mínimo, una política de anonimización y borrado.
- No hay autenticación ni perfiles. Para un estudio con varios participantes, se necesita al menos un código de participante y separación lógica de datos.
- No hay consentimiento, política de privacidad ni opción de eliminar datos.
- La app declara `POST_NOTIFICATIONS` en el manifest y solicita el permiso en runtime con `Permissions.RequestAsync<Permissions.PostNotifications>()` desde `AndroidReminderDiagnosticsService`; el servicio Android verifica el permiso antes de notificar y registra `PermissionMissing` en el historial si falta.
- El manifest tiene `android:allowBackup="true"`. Para datos de investigación, conviene desactivarlo o documentar el riesgo.
- Deep link desde notificación implementado: `MainActivity` captura el intent en `OnCreate`/`OnNewIntent` (`LaunchMode.SingleTop`) y navega con `ShellNavigation` a `procrastop://task/{id}` (`Routes.EditTaskEditor`) o `procrastop://academic-help/{id}` (`Routes.OpenAcademicHelpDetail`). No hay `intent-filter` de esquema en el manifest: solo funciona desde notificaciones de la app, no como App Link externo.

### 5.4 Pruebas y CI

- 56 casos que pasan (41 `[Fact]` + 3 `[Theory]` con 15 `[InlineData]`, 14 archivos de prueba). Cubren dominio, base de datos, métricas D1 por curso/lecturas, métricas D2 de ayuda académica, cobertura de exámenes y simulacros.
- Sin pruebas de:
  - `DecisionEngine` y sus reglas.
  - `StudyRecommendationEngine`.
  - `HabitMetricsService`, `StressMetricsService`, `TrendEngine`.
  - Métricas de puntualidad distintas de D1 y ViewModels críticos.
  - Exportación y serialización.
- No hay pipeline de CI (`.github/workflows` ausente).
- `dotnet test` reporta una vulnerabilidad de severidad alta (`NU1903`) en `SQLitePCLRaw.lib.e_sqlite3` 2.1.10, transitivo de `SQLitePCLRaw.bundle_green` 2.1.10 (`GHSA-2m69-gcr7-jv3q`). Actualizar el paquete.
- No hay pipeline de CI (`.github/workflows` ausente) ni `.editorconfig` ni análisis estático/cobertura mínima. `src/ProcraStop.Maui11/Directory.Build.props` solo aísla la salida CLI en `artifacts_cli/`.
- Advertencias `NU1510` en `ProcraStop.Core` y `ProcraStop.Application` por referencias explícitas a `Microsoft.Extensions.DependencyInjection.Abstractions` 11.0.0.

### 5.5 Documentación

- `README.md` está completo con estado real, arquitectura, comandos y deuda.
- Existen `docs/alcance-academico.md`, `docs/arquitectura-procrastop-maui11.md`, `docs/revision-arquitectura-procrastop.md` y la skill `.opencode/skills/procra-uiux/` (convenciones UI/UX).
- Faltan:
  - Manual de usuario.
  - Protocolo de investigación.
  - Guía de despliegue y recolección de datos.
  - Diccionario de datos completo generado desde `AppDbContext`.

---

## 6. Hallazgos de UI/UX

### 6.1 Fortalezas

- Tema claro/oscuro y colores de marca.
- Uso de `Shell`, flyout, tabs y rutas.
- Tarjetas, gráficos y jerarquía visual en dashboard.
- Algunos estados vacíos y `RefreshView`.
- Iconografía consistente con Fluent UI.
- Copy en español y orientado al estudiante.

### 6.2 Problemas de arquitectura de información

La navegación actual usa **Flyout** con un primer `FlyoutItem` (`AsMultipleItems`) que agrupa **4 tabs** (Inicio, Tareas, Hábitos, Ajustes; Tareas y Hábitos ocultos del flyout con `Shell.FlyoutItemIsVisible="False"`) y **5 `FlyoutItem` adicionales** con `Shell.TabBarIsVisible="False"` (Cursos y horarios, Ayuda académica, Proyectos colaborativos, Bienestar digital, Componentes), más 14 rutas globales. La organización sigue lejos de las tareas del estudiante:

- Hay 9 destinos de primer nivel entre tabs y entradas del flyout.
- `AcademicPage`, `StudyToolsPage` y `DesignSystemPage` existen a la vez como `ShellContent` y como ruta global registrada (`courses-schedule`, `study-tools`, `design-system`): duplicación frágil con pilas distintas.
- "Ayuda académica" y "Cursos y horarios" viven en el flyout, mientras "Técnicas de estudio" se alcanza por rutas globales.
- `SettingsPage` solo enlaza al centro de notificaciones; la apariencia manual figura como "Próximamente".

**Recomendación de arquitectura de información:**

```text
Inicio (Hoy)
  - Próxima acción
  - Check-in rápido
  - Próxima clase
  - Racha / progreso
Tareas
  - Hoy / Semana / Todas
  - Calendario
  - Revisión
Horario
  - Horario semanal
  - Asistencia
Estudio
  - Técnicas
  - Pomodoro
  - Exámenes
  - Ayuda académica
Progreso
  - Métricas de tareas
  - Hábitos
  - Bienestar
  - Insights
Perfil / Configuración
  - Participante
  - Privacidad
  - Exportar datos
  - Notificaciones
```

### 6.3 Onboarding y primera impresión

Hoy no hay onboarding. Para una tesis, la primera sesión debe:

1. Explicar qué es ProcraStop y qué no es (no es terapia, no es diagnóstico).
2. Pedir consentimiento informado (si aplica).
3. Pedir código de participante.
4. Solicitar permisos de notificaciones con explicación.
5. Configurar cursos y horario mínimos.
6. Crear la primera tarea con "primer paso pequeño".
7. Mostrar un "Hoy" con una acción concreta.

Sin onboarding, la adherencia inicial y la calidad de los datos caen.

### 6.4 Accesibilidad

- Hay **76** referencias a `SemanticProperties` y **0** a `AutomationProperties` en 41 archivos XAML.
- Falta:
  - `AutomationProperties` en controles usados por pruebas/automatización.
  - Descripciones semánticas verificadas en todos los botones, iconos y estados.
  - Contraste verificado en modo claro/oscuro.
  - Verificación de tamaños táctiles mínimos (48 dp) en todas las pantallas.
  - Soporte de escalado de fuente documentado/probado al 200 %.
  - Navegación por teclado en Windows.
- La iconografía es `FluentUI` (fuente); no hay gráficos de terceros que requieran alternativa textual.

### 6.5 Sistema de diseño

- **47** colores hexadecimales en XAML, concentrados en `Resources/Styles/Colors.xaml` (pares Light/Dark).
- **90** atributos `FontFamily` en XAML más `FontFamily` en setters de `Typography.xaml`/`Controls.xaml`.
- Familias usadas en XAML: Montserrat, Inter, Manrope, FluentUI (más OpenSans registrada como respaldo). `Typography.xaml` referencia `InterSemiBold`, que no está registrado en `ConfigureFonts`.
- La base de tokens semánticos y estilos globales ya existe (`Colors`, `Typography`, `Spacing`, `Shapes`, `Controls`, `Styles`), pero aún hay valores literales en estilos y atributos `FontFamily` repetidos en vistas; `DynamicResource` tiene 0 usos.
- Recomendación:
  - 2 familias máximo (por ejemplo, Manrope para títulos e Inter para cuerpo).
  - Mantener los tokens semánticos de `Colors.xaml` como única fuente de color.
  - Estilos por rol, no por página; sustituir atributos `FontFamily` por estilos tipográficos.
  - Registrar `InterSemiBold` o ajustar `BodyLargeStyle`.
  - Revisar contraste y modo oscuro.

### 6.6 Estados y retroalimentación

- Hay `EmptyView` en varias listas, pero no en todas; existen `PSEmptyState`, `PSErrorState` y `PSLoadingState` como componentes, con cobertura desigual entre pantallas.
- No hay estados de error consistentes ni mensajes accionables en todas las pantallas.
- No hay indicador de offline.
- No hay snackbar, Toast ni servicio de feedback no bloqueante en `src/ProcraStop.Maui11`; las acciones exitosas solo se reflejan por cambio de estado.
- El artefacto `artifacts/procrastop-current.png` muestra una pantalla vacía con tabs; conviene verificar si es un estado de carga, un fallo de render en Android o una captura antigua.
- Queda deuda de `Console.WriteLine` (12 activas en `TaskRepository`), sin `ILogger` estructurado ni crash reporting.

### 6.7 Otras oportunidades de UX

- Deep link de notificación a la tarea concreta: ✅ implementado en Android (`OnNewIntent`/`OnCreate` → `ShellNavigation`).
- Acción rápida "Empezar ahora" desde la notificación.
- Widget de próxima tarea/clase.
- "Modo enfoque" que bloquee distracciones (fuera del alcance inicial).
- Celebración de entrega anticipada y rachas.
- Resumen semanal ("Esta semana avanzaste en 3 cursos, pero evitastes Cálculo").
- Pregunta de cierre: "¿Qué te impidió avanzar hoy?" con opciones (cansancio, ansiedad, distracción, no sé por dónde empezar).
- Recordatorio de revisión de tareas completadas (repaso espaciado).

---

## 7. Recomendaciones para el motor de reglas

El motor es una buena decisión. Para que sea defendible en la tesis:

1. **Nómbralo correctamente**: "sistema experto basado en reglas" o "motor de recomendaciones basado en reglas", no "IA".
2. **Documenta el catálogo de reglas** en una tabla:

   | Regla | Condición | Mensaje | Acción sugerida | Fundamento |
   |---|---|---|---|---|
   | `OverdueOverloadRule` | Tareas vencidas > N | "Tienes carga vencida" | "Elige una tarea de 10 min" | Carga cognitiva |
   | `AvoidingHardTasksRule` | Tareas difíciles postergadas | "Estás evitando lo difícil" | "Empieza por 2 minutos" | Activación conductual |
   | ... | ... | ... | ... | ... |

3. **Haz el scoring determinista**: usa `Priority` en la selección (hoy declarada pero sin uso), define desempates y prueba cada regla con casos límite.
4. **Persiste las decisiones mostradas**: el motor mantiene memoria en RAM (`InMemoryDecisionMemoryStore`); el registro de eventos de recomendación (`recommendation_shown`, `recommendation_followed`) sigue pendiente.
5. **Explica siempre**: mensaje + razón + acción + señal que la originó. Ya lo haces parcialmente; consolídalo.
6. **Evita métricas compuestas presentadas como validadas**: "health score", "balance" y "riesgo" son heurísticas. Etiquétalas como "indicador interno de la app", no como constructo psicológico.
7. **Versiona las reglas**: `RulesVersion`. Si cambias una regla a mitad del estudio, los datos cambian de significado.
8. **Prueba el motor**: tests de reglas, de selección, de cooldown y de explicaciones.
9. **No satures**: limita a 1 recomendación principal + 2 secundarias. El límite ya está implementado (hasta 2 insights de apoyo); el cooldown de 30 min está declarado pero `UpdateMemory` no arma `RuleCooldowns`, así que aún no es efectivo.
10. **No uses el motor para medir la VD**. Solo para recomendar.

---

## 8. Recomendaciones metodológicas para la tesis

### 8.1 Diseño

- Un solo grupo, pretest y postest, N semanas de intervención (4–6 semanas es razonable).
- Define claramente:
  - Población y muestra.
  - Criterios de inclusión/exclusión.
  - Tiempo de exposición mínima (por ejemplo, ≥3 tareas y ≥2 sesiones de estudio por semana).
  - Defines "uso activo" de la app.
- Amenazas a la validez interna: historia, maduración, testing, regresión a la media, mortalidad experimental. Documéntalas y mitiga con:
  - Grupo de comparación si es posible (aunque sea cuasi-experimental).
  - Registro de eventos y adherencia.
  - Entrevista breve de cierre.
  - Triangulación con EPA.

### 8.2 Instrumento

- Usa la versión validada de la EPA (12 ítems) con su redacción y escala originales.
- Dimensiones:
  - D1 Postergación de actividades: ítems 1, 6 y 7.
  - D2 Autorregulación académica: ítems 2, 3, 4, 5, 8, 9, 10, 11 y 12.
- Verifica en la fuente si hay ítems inversos y cómo se puntúa. No lo improvises.
- Calcula:
  - Puntaje total.
  - Puntaje por dimensión.
  - Alfa de Cronbach en tu muestra.
  - Normalidad (Shapiro-Wilk).
- Análisis:
  - Wilcoxon si no hay normalidad o si tratas los ítems como ordinales.
  - t de Student pareada si hay normalidad y suma puntajes.
  - Tamaño del efecto (r o d de Cohen).
  - Estadísticos descriptivos y gráficos pre/post.
- No presentes las métricas de la app como "nivel de procrastinación". Son **indicadores conductuales de uso**, no la VD.

### 8.3 Ética

- Consentimiento informado.
- Anonimato mediante código de participante.
- Derecho a retirarse y a eliminar sus datos.
- Protección de datos según la normativa de tu país.
- Autorización/cita de los autores de la EPA.
- Aprobación del comité de ética de tu universidad, si aplica.

### 8.4 Tamaño muestral

- Para un pretest/postest con Wilcoxon o t pareada, apunta a **≥30 participantes** si es posible.
- Un piloto de 10–15 usuarios sirve para validar usabilidad y bugs, no para inferencia.
- Si el tiempo aprieta, reporta el estudio como piloto y ajusta las conclusiones.

### 8.5 Evaluación de usabilidad

- Aplica SUS (System Usability Scale) o un cuestionario UX breve, **separado de la EPA**.
- Mide:
  - Tiempo para crear la primera tarea.
  - Tareas completadas en la primera sesión.
  - Errores reportados.
  - Abandono por pantalla.
- Esto fortalece la discusión y la carta de presentación profesional.

---

## 9. Roadmap sugerido

### Fase 0 — Cerrar el circuito de investigación (1–2 semanas)

1. Escribir `docs/protocolo-investigacion.md`: objetivos, hipótesis, variables, muestra, instrumento, procedimiento, análisis y ética.
2. Definir el código de participante y el flujo pretest/postest.
3. Implementar `ResearchParticipant`, `EpaResponse` y `AppEvent` (o al menos el evento y el código).
4. Implementar exportación CSV/JSON con diccionario de datos.
5. Añadir consentimiento y borrado de datos.
6. ✅ Migraciones EF Core versionadas implementadas (6 migraciones + bootstrap único para bases anteriores). Deuda: ampliar pruebas de actualización.
7. Actualizar `SQLitePCLRaw`/`bundle_green` por la vulnerabilidad alta (`NU1903`, versión actual 2.1.10).
8. Crear CI mínimo: `dotnet restore`, `dotnet build`, `dotnet test`.

### Fase 1 — Completar la cobertura EPA (2–4 semanas)

9. Asistencia a clases: registro y notificaciones usando `ReminderMinutesBefore`.
10. Motivación y recompensas: ✅ implementado (`ProgressEvent`, `Reward`, `RewardRedemption`); quedan metas semanales, insignias/rachas celebrables.
11. Pomodoro persistente + vínculo con tarea/curso: ✅ implementado (`StudyTechniqueSession` con `PomodoroCycles`); faltan metas de minutos semanales.
12. Preferencia/aversión por curso + regla de evitación. _(Valoración y métricas por curso ya implementadas; falta la regla del motor.)_
13. Flujo de lectura: sesiones, páginas/minutos, comprensión. _(Capítulos/secciones y métricas de inicio ya implementados; falta el detalle por sesión.)_
14. Examen vinculado a sesiones + simulacro con puntaje: ✅ implementado; falta repaso espaciado y cobertura por subtema más fina.
15. Revisión/repaso de tareas completadas + checklist.
16. Entrega anticipada: `SubmittedAtUtc`, clasificación on-time/early/late.
17. Intenciones de implementación: "Si… entonces…", cuándo/dónde/cómo.

### Fase 2 — Pulido profesional (2–4 semanas)

18. Reorganizar navegación (consolidar Flyout/rutas duplicadas) y crear pantalla "Hoy".
19. Onboarding + permisos + consentimiento. _(Solicitud runtime de `POST_NOTIFICATIONS` ya implementada en Android.)_
20. Sistema de diseño: mantener tokens sin literales, reducir familias tipográficas, accesibilidad y contraste.
21. Estados de carga/error/offline/empty consistentes y feedback no bloqueante (hoy no hay snackbar).
22. Deep link de notificación a la tarea: ✅ implementado en Android (`procrastop://task/{id}` y `procrastop://academic-help/{id}`); falta `intent-filter` si se quieren enlaces externos.
23. Sustituir los `Console.WriteLine` de `TaskRepository` por `ILogger`, añadir manejo global de excepciones y crash reporting.
24. Eliminar código muerto y `NotImplementedException`.
25. Pruebas del motor, métricas, exportación y ViewModels críticos.
26. Documentación: README, diagrama, ADRs, diccionario de datos, manual.
27. Evaluación de usabilidad (SUS/UX) y análisis de resultados.

---

## 10. Quick wins (1–2 días)

- Actualizar `SQLitePCLRaw` y verificar que `dotnet test` siga pasando.
- Eliminar `UnitTest1.cs` y `GetFocusTasksHandler` comentado (`TasksFacade` ya está implementada; `ProgressToWidthConverter` no existe).
- Reemplazar las 12 llamadas activas a `Console.WriteLine` en `TaskRepository` por `ILogger`.
- Reducir familias tipográficas y atributos `FontFamily`; los colores ya están centralizados en `Colors.xaml` (47 hex, 0 fuera).
- Añadir `AutomationProperties` donde falten y completar descripciones semánticas (hay 76 `SemanticProperties` y 0 `AutomationProperties`).
- Solicitud runtime de `POST_NOTIFICATIONS`: ✅ implementada en `AndroidReminderDiagnosticsService`.
- `OnNewIntent` para abrir la tarea desde la notificación: ✅ implementado en `MainActivity`.
- Persistir la sesión de Pomodoro al completar: ✅ implementado (`StudyTechniqueSession` con `PomodoroCycles`).
- Añadir un `README.md` con arquitectura, cómo ejecutar y cómo probar: ✅ implementado.
- Añadir un registro mínimo de eventos (`AppEvent`) y exportación CSV.
- Añadir un campo de código de participante en la configuración.

---

## 11. Matriz de trazabilidad sugerida para la tesis

| Dimensión | Indicador | Módulo(s) | Dato que se registra | Métrica conductual | Instrumento |
|---|---|---|---|---|---|
| D1 | Postergación al último momento | Tareas | `CreatedAtUtc`, `PlannedStartDate`, `StartedAtUtc`, `CompletedAtUtc`, `DueDate` | ✅ Implementado: tiempo medio hasta el primer avance, retraso medio vs inicio previsto, % de inicios puntuales, % de inicios en las últimas 24 h y aviso de tareas con inicio vencido sin empezar | EPA ítems 1, 6, 7 |
| D1 | Cursos no preferidos | Tareas + Cursos + analítica | `CourseId`, `InterestLevel`, `DifficultyLevel`, `AppraisedAtUtc`, tiempos de inicio | ✅/🟡 Implementado: valoración híbrida opcional (interés/dificultad) + retraso medio, % de inicio puntual, % al límite y tareas sin iniciar por curso | EPA ítems 1, 6, 7 |
| D1 | Lecturas no preferidas | Tareas + Lecturas + analítica | `ActivityType.Reading`, subtareas de capítulos/secciones, tiempos de inicio | 🟡 Implementado: primer capítulo completado = primer avance; métricas de inicio de lecturas por curso. Falta páginas/minutos y comprensión | EPA ítems 1, 6, 7 |
| D2 | Preparación de exámenes | Exámenes + Estudio | `TaskId` en sesión, temas del examen, `ExamSimulations`, `StartedAtUtc`, `DueDate` | ✅ Implementado: sesiones vinculadas al examen, cobertura de temas, sesiones/minutos, anticipación media y simulacros con puntaje/errores/evolución | EPA ítems 2, 8, 9, 10 |
| D2 | Búsqueda de ayuda | Ayuda académica | `CreatedAtUtc`, `RequestedAtUtc`, `ResolvedAtUtc`, canal | ✅ Implementado: tiempo medio hasta pedir ayuda, tiempo medio hasta resolver, pendientes y consultas estancadas (≥2 días) | EPA ítems 3, 4 |
| D2 | Asistencia a clases | Horario + Asistencia | `AttendanceRecord` | % de asistencia, tardanzas, faltas justificadas | EPA ítem 4 |
| D2 | Tareas oportunas | Tareas | `CompletedAtUtc`, `DueDate` | % on-time, días de anticipación/retraso | EPA ítems 5, 11 |
| D2 | Hábitos de estudio | Hábitos | `HabitLog` | Consistencia, racha, tasa de fallo | EPA ítems 8, 9 |
| D2 | Dedicación al estudio | Pomodoro + Sesiones | `StudyTechniqueSession` | Minutos/semana, sesiones/semana, foco promedio | EPA ítems 9, 10 |
| D2 | Motivación | Motivación/Recompensas | `Reward`, metas, rachas | Logros obtenidos, metas cumplidas | EPA ítem 10 |
| D2 | Entrega anticipada | Tareas | `SubmittedAtUtc`, `DueDate` | % de entregas anticipadas, días de anticipación | EPA ítems 11, 12 |
| D2 | Revisión de tareas | Revisión/Repaso | `ReviewRecord` | % de tareas revisadas, repasos completados | EPA ítem 12 |

### 11.1. Cobertura D1 implementada

- **Primer avance:** se registra con `StartedAtUtc` y se calcula el tiempo desde `CreatedAtUtc` (media en horas/días en la pantalla de análisis).
- **Retraso al iniciar:** diferencia entre la fecha local de `StartedAtUtc` y `PlannedStartDate`; se muestra la media y el % de inicios puntuales.
- **Inicio al último momento:** % de tareas cuyo primer avance ocurre en las últimas 24 h antes de `DueDate` (o después del vencimiento).
- **Aviso de inicio:** cada tarea puede tener dos notificaciones independientes (vencimiento e inicio previsto). El aviso de inicio se programa a las 08:00 de `PlannedStartDate` o, si esa fecha ya pasó, unos minutos después de guardar la tarea. Se cancela al iniciar, completar o archivar.
- **Señal en la lista:** las tareas con fecha de inicio vencida y sin empezar muestran «Debías empezar hace X día(s)».
- **Cursos no preferidos (preferencia híbrida):** cada curso puede valorarse opcionalmente con interés y dificultad percibida (1–5). La valoración es contexto declarado y no sustituye a la conducta; la analítica muestra, por curso, retraso medio vs inicio previsto, % de inicio puntual, % de inicio al límite y tareas sin iniciar. Se exige un mínimo de 3 inicios medidos para mostrar métricas.
- **Lecturas por curso:** las lecturas usan subtareas como capítulos, secciones o páginas. El primer capítulo completado cuenta como primer avance y alimenta las mismas métricas de inicio, separadas de las tareas generales.
- **Sin circularidad:** la preferencia declarada es una variable de contexto independiente; la procrastinación observada sigue siendo la conducta registrada por la app, no la valoración del curso.

### 11.2. Cobertura D2 de ayuda académica implementada

- **Tiempo hasta pedir ayuda:** media de `RequestedAtUtc - CreatedAtUtc` sobre las consultas que ya se realizaron.
- **Tiempo hasta resolver:** media de `ResolvedAtUtc - RequestedAtUtc` sobre las consultas resueltas.
- **Consulta estancada:** una consulta en estado “Por consultar” durante 2 días o más se marca visualmente y cuenta en el resumen.
- **Resumen visible:** total, pendientes, en curso, resueltas, tiempo medio hasta pedir ayuda y tiempo medio hasta resolver.
- **Sin cambio de esquema:** se reutilizan los timestamps existentes; no se agregaron columnas ni entidades.

### 11.3. Cobertura D2 de preparación de exámenes implementada

- **Vínculo sesión → examen:** `StudyTechniqueSession.TaskId` opcional, con selector de examen del curso y tema al guardar la sesión.
- **Temas del examen:** se extraen de las subtareas «Estudiar: X»; los pasos genéricos de recordar y simulacro no cuentan como temas.
- **Cobertura:** temas con al menos una sesión vinculada / total de temas; se muestran los pendientes y el siguiente tema sugerido.
- **Anticipación:** diferencia en días entre la fecha de la sesión y la fecha del examen; se muestra la media.
- **Volumen:** número de sesiones vinculadas y minutos completados.
- **Simulacros:** ver §11.4.

### 11.4. Registro de simulacros de examen implementado

- **Entidad de historial:** cada simulacro se guarda como `ExamSimulation` vinculado al examen mediante `ExamTaskId`; no se sobrescribe el intento anterior.
- **Puntaje:** entero validado entre 0 y 100.
- **Errores:** texto opcional de hasta 1000 caracteres; los espacios en blanco se normalizan a `null`.
- **Evolución:** el resumen muestra número de intentos, primer puntaje, último puntaje, mejor puntaje, mejora en puntos y últimos errores.
- **UI:** tarjeta «Simulacro del examen» con campo de puntaje, errores y botón de guardado; se actualiza al cambiar de examen y después de guardar.
- **Esquema:** la tabla `ExamSimulations` se crea en la migración `20261121031319_InitialNet11`; el bootstrap de `PersistenceDependencyInjection` la crea además con `CREATE TABLE IF NOT EXISTS` una sola vez en bases anteriores sin historial de migraciones.
- **Pendiente:** repaso espaciado y cobertura por subtema más fina.


---

## 12. Archivos clave revisados

- `docs/alcance-academico.md`
- `src/ProcraStop.Maui11/MauiProgram.cs`
- `src/ProcraStop.Maui11/AppShell.xaml` y `AppShell.xaml.cs`
- `src/ProcraStop.Maui11/Navigation/Routes.cs` y `ShellNavigation.cs`
- `src/ProcraStop.Maui11/Platforms/Android/MainActivity.cs`
- `src/ProcraStop.Core/Decisions/Engine/DecisionEngine.cs`
- `src/ProcraStop.Application/Decisions/DecisionContextBuilder.cs`
- `src/ProcraStop.Application/Dashboard/Services/DashboardProjectionService.cs`
- `src/ProcraStop.Domain/Tasks/Entities/StudyTask.cs`
- `src/ProcraStop.Domain/Academic/Entities/Course.cs`
- `src/ProcraStop.Application/Tasks/Analytics/TaskAnalyticsService.cs`
- `src/ProcraStop.Infrastructure/Tasks/Services/TaskReadService.cs`
- `src/ProcraStop.Domain/Habits/Entities/Habit.cs`
- `src/ProcraStop.Domain/StudyTechniques/Entities/StudyTechniqueSession.cs`
- `src/ProcraStop.Infrastructure/DBContext/AppDbContext.cs`
- `src/ProcraStop.Infrastructure/DBContext/PersistenceDependencyInjection.cs`
- `src/ProcraStop.Infrastructure/Tasks/Services/TaskReminderService.cs`
- `src/ProcraStop.Maui11/Platforms/Android/Services/AndroidTaskReminderService.cs`
- `src/ProcraStop.Application/StudyTechniques/Services/StudyRecommendationEngine.cs`
- `src/ProcraStop.Application/StudyTechniques/Services/AcademicHelpMetricsService.cs`
- `src/ProcraStop.Application/StudyTechniques/Services/ExamPreparationService.cs`
- `src/ProcraStop.Application/StudyTechniques/Services/ExamSimulationService.cs`
- `src/ProcraStop.Domain/StudyTechniques/Entities/ExamSimulation.cs`
- `src/ProcraStop.Maui11/ViewModels/StudyTechniques/AcademicHelpPageViewModel.cs`
- `src/ProcraStop.Maui11/ViewModels/StudyTechniques/AcademicHelpDetailViewModel.cs`
- `src/ProcraStop.Maui11/ViewModels/StudyTechniques/StudyToolsPageViewModel.cs`
- `src/ProcraStop.Maui11/ViewModels/StudyTechniques/PomodoroPageViewModel.cs`
- `src/ProcraStop.Application/StudyTechniques/Services/StudyDashboardService.cs`
- `tests/ProcraStop.UnitTests/*`

---

## 13. Recomendación final

No agregues más módulos antes de cerrar el circuito de investigación. El orden correcto es:

1. **Instrumento + participantes + eventos + exportación** (sin esto no hay tesis cuantitativa).
2. **Cobertura EPA faltante** (asistencia, motivación, lectura, revisión, entrega anticipada).
3. **Pulido de arquitectura y UX** (migraciones, accesibilidad, navegación, diseño, pruebas, CI).
4. **Documentación y evaluación de usabilidad**.

El motor de reglas es un diferenciador valioso, pero su valor para la tesis no está en "parecer inteligente", sino en **ser transparente, reproducible y medible**. Si documentas las reglas, registras cuándo se mostraron y si el estudiante las siguió, puedes defenderlo como parte de la intervención y no como una caja negra.

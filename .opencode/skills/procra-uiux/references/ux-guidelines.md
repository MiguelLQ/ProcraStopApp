# UX por módulo y filosofía visual de ProcraStop

Guía de composición de pantallas de `ProcraStop.Maui11`. En cada sección se
separa **lo implementado hoy** de la **guía objetivo / pendiente**, para no
diseñar sobre componentes o flujos que aún no existen. Si difiere del código,
manda el código.

## 1. Filosofía visual (referencias Grial + imagen de guía)

Principios extraídos de las referencias y adoptados como criterio de
composición:

1. **Minimalismo funcional**: cada elemento responde a "¿qué decide el
   usuario aquí?". Sin decoración que no comunique.
2. **Superficies suaves**: fondo `Surface`, cards `SurfaceContainer` sin
   bordes; separación por tonalidad y aire, no por líneas.
3. **Espacio negativo generoso**: `SpacingL` mínimo entre cards; márgenes de
   pantalla 20; la densidad se gana con jerarquía, no con compresión.
4. **Jerarquía tipográfica estricta**: máximo 3 niveles por pantalla
   (Headline/Title + Body + Label).
5. **Cards redondeadas (radius 18, `PSCardStyle`)** como unidad de contenido;
   una card = un concepto.
6. **Navegación discreta**: hoy hay TabBar inferior con 4 tabs (Inicio, Tareas,
   Hábitos, Ajustes) más Flyout con 5 entradas adicionales; la decisión de
   producto es reducir el primer nivel (ver deuda en
   `docs/arquitectura-procrastop-maui11.md` §12). No añadir más destinos de
   primer nivel.
7. **TopBar discreto**: título + una acción; nada de headers saturados.
8. **Progreso como firma visual**: barras finas (hoy `ProgressBar` de 8 dp en
   Dashboard/Motivación) y anillos solo cuando exista un motivo real.
9. **Botones compactos y con propósito**: 1 CTA primario por pantalla;
   acciones secundarias como iconos o texto.
10. **Formularios limpios**: un campo por fila, labels visibles, validación en
    línea.
11. **Sin sobrecarga**: máx. ~2 niveles de scroll por pantalla, máx. 5-7
    cards visibles antes de una sección nueva.
12. **Apariencia premium**: consistencia total de tokens > elementos
    "bonitos" aislados.

## 2. Dashboard (Inicio)

Propósito: **orientar el día en 5 segundos** y llevar al usuario a su
siguiente acción.

**Implementado hoy (`Views/Dashboard/DashboardPage.xaml`):**

- Saludo contextual (`Greeting`, `HeadlineLargeStyle`) + fecha (`TodayText`).
- Hero card (`PSCardHeroStyle`): "Tu día", resumen (`TodaySummary`),
  progreso diario (`DailyProgressText`, `DisplayLargeStyle`), próximo
  vencimiento (`NextDueText`) y CTA "Empezar enfoque" (`StartFocusCommand`).
- Check-in de estrés **inline** (no existe componente `StressCheckIn`): card
  "¿Cómo te sientes?" con resumen (`StressSummary`), badge "Registrado"
  (`HasStressCheckIn`) y 5 opciones táctiles (`StressLevelInput.VeryLow` →
  `VeryHigh`) con iconos y etiqueta "Tranquilo · Neutral · Saturado";
  registra con `RegisterStressHandler`.
- "Siguiente acción": card con la próxima tarea (`NextTask.Title`,
  `NextTask.Meta`, badge `DueText`) y "Ver actividad"; enlace "Ver todas".
- "Hábitos pendientes": lista con check para completar, nombre y progreso;
  enlace "Ver hábitos"; estado vacío con `PSEmptyState` y acción "Crear
  primera actividad".
- Card de sugerencia del motor/coach (`CoachTone`, `CoachMessage`,
  `SystemStateText`, `CoachReason`, `CoachAction`, `TrendText`).
- Card de "Motivación y progreso" con barra y siguiente hito; accesos rápidos
  "Tarea", "Hábitos" y "Ayuda"; mensaje de acción (`ActionMessage`).

**Guía objetivo / pendiente:**

- Onboarding de usuario nuevo en cards ("Crea tu primera tarea", "Define un
  hábito", "Registra cómo te sientes") con progreso de setup; hoy solo hay
  empty state con CTA.
- Colapsar el check-in a mini-estado con acceso a analítica de estrés cuando
  ya se registró hoy (hoy se muestra resumen + badge "Registrado").
- Máximo 5 secciones visibles por defecto; sin tablas ni grillas de KPIs.
- El Dashboard **no** es un dashboard administrativo: cero tablas, cero
  grillas de KPIs.

## 3. Tasks (Tareas)

Propósito: **ver el día/semana, priorizar, ejecutar sin fricción.**

**Implementado hoy (`Views/Tasks/TasksPage.xaml` + `TaskEditorPage`):**

- Cabecera con fecha seleccionada (`SelectedDateTitle`), navegación de mes
  (`SelectedDateTitle`, `VisibleMonthTitle`, chips de días con `PSChip` y
  `TaskCalendarDayCell` local), acción de calendario y chip "Hoy".
- Agenda con `TaskCountLabel`, hora/período (`TimelineTimeText`,
  `TimelinePeriodText`), lista de actividades con título, prioridad, metadatos,
  tags, estimación y estado; check para completar en la fila.
- Estados de error y vacío con `PSErrorState` (Reintentar) / `PSEmptyState`
  (acción "Crear actividad").
- Alta/edición de tarea en `TaskEditorPage` (ruta global `task-editor`,
  `Routes.CreateTaskEditor`/`EditTaskEditor`); alta rápida mediante
  `PSAddSheet` embebido (`AddSheetViewModel`).
- `ActionErrorMessage` para errores de acción.

**Guía objetivo / pendiente:**

- Filtros como chips (Todas / Hoy / Prioridad alta / Atrasadas / Completadas):
  hoy solo existe la navegación por fecha; no hay chips de filtro implementados.
- Cards de tarea dedicadas (`PSTaskCard`) y acciones por swipe: **no
  implementadas**; hoy la fila se compone inline y no hay `SwipeView`.
- Snackbar de confirmación al guardar: **no existe snackbar** (el guardado se
  refleja por cambio de estado/lista).
- Zona de apertura vs. check separadas **[P]** al añadir gestos: el check
  completa; el tap en la fila abre detalle. Nunca ambas acciones en el mismo
  gesto.
- Empty states diferenciados (día libre vs. filtro sin resultados) cuando
  existan filtros.
- Vencimiento visible como `PSBadge` Warning/Error; no bloquear la UI con
  modales de vencimiento.

## 4. Habits (Hábitos)

Propósito: **ritual diario satisfactorio con evidencia de progreso.**

**Implementado hoy (`Views/Habits/HabitsPage.xaml`, `CreateHabitPage`,
`HabitDetailPage`):**

- Cabecera "Mis hábitos" con fecha seleccionada (`SelectedDateTitle`) y
  navegación de semana/día (`chevron_left`/`chevron_right`, `WeekTitle`,
  `DayName`/`DayNumber`), icono de racha y `StreakLabel`.
- Card "Progreso del día" (`ProgressLabel`, `CompletedCount`).
- Lista de hábitos con nombre, frecuencia (`ScheduleText`), racha
  (`StreakLabel`), estado check, controles +/- para cuantitativos, valor actual
  y feedback "Meta alcanzada · buen trabajo".
- Estado vacío con `PSEmptyState` y acción "Crear hábito".
- Creación en `create-habit` y detalle en `habit-detail` (rutas globales).

**Guía objetivo / pendiente:**

- Cards de hábito dedicadas (`PSHabitCard`) y `PSCalendarItem` con heatmap de
  7 días: **no implementados**; hoy la semana y los ítems se componen inline.
- Snackbar al completar y celebración breve (anillo que se completa, sin
  confeti industrial): pendientes; hoy el feedback es el texto de meta
  alcanzada.
- Wizard corto con preview del hábito: hoy `CreateHabitPage` existe, sin
  wizard multipaso ni preview.
- Fallo mostrado con tono apagado, sin rojo agresivo; no castigar visualmente.
- Disciplina/ranking como analítica accesible, no como tab.

## 5. Stress (módulo, sin tab propia)

Propósito: **conciencia emocional sin ansiedad**. Este módulo exige el mayor
cuidado UX del producto.

**Implementado hoy:**

- Registro (check-in) dentro de Dashboard (ver §2) con 5 niveles
  (`StressLevelInput`) y `RegisterStressHandler`; el resumen y la señal
  alimentan al motor de decisión (`DecisionEngine`, reglas de estrés) y al
  coach del Dashboard.
- No existe página/tab de Estrés ni componente `StressCheckIn`.

**Guía objetivo / pendiente:**

- Escala con etiquetas ("Muy tranquilo → Muy estresado"), controles grandes y
  opción "Prefiero no decirlo"; hoy hay iconos con descripción semántica y
  leyenda, sin opción de omitir explícita.
- Técnicas de regulación sugeridas cuando el nivel es alto (4–5), sin modal
  invasivo ni alertas rojas: la sugerencia existe como coach/sugerencia del
  motor; el acceso directo a una técnica concreta está pendiente.
- Analítica de tendencias (7/30 días) y correlación con días de estudio en
  lenguaje claro, sin diagnósticos ni lenguaje clínico: **pendiente** (hoy solo
  hay `TrendText` en el coach).
- Prohibido: rojo dominante en niveles altos (usar `Warning` con contorno
  suave), comparaciones sociales, gamificación del estrés.

## 6. Settings (Ajustes)

**Implementado hoy (`Views/Settings/SettingsPage.xaml`):**

- Título "Ajustes" + subtítulo "Personaliza ProcraStop a tu ritmo."
- Sección "Preferencias" con:
  - "Notificaciones y recordatorios" (enlace al Centro de notificaciones,
    ruta `notification-center`).
  - "Apariencia" marcada como **"Próximamente"**: el selector manual de tema
    (Light/Dark/Sistema) **no está implementado**; el tema sigue al sistema
    vía `AppThemeBinding`.

**Guía objetivo / pendiente:**

- Lista de secciones con `PSListItem` (planificado): Apariencia, Recordatorios,
  Cursos y horario, Datos (exportar/limpiar), Acerca de.
- Selector de tema persistido en Preferences y migración a `DynamicResource`
  (hoy 0 usos).
- Confirmación destructiva con diálogo nativo M3 + `Error` y doble
  confirmación para limpiar datos.
- `PSBottomSheet` genérico: **no existe** (solo `PSAddSheet` local).

## 7. Cross-cutting UX

**Implementado hoy:**

- Toda pantalla con trabajo async en `OnAppearing` va protegida con
  `SafeUi.RunAsync` (traza `[PS-UI]` en `Trace`).
- Errores esperables se muestran en línea (`PSErrorState`,
  `ActionErrorMessage`) y se registran con `Trace.WriteLine`; no hay logger a
  archivo ni crash reporting.
- Navegación serializada con `ShellNavigation` (descarta dobles toques).
- Textos en español natural y empático; estados vacíos con `PSEmptyState`.

**Guía objetivo / pendiente:**

- **Una mano**: CTAs primarios en el tercio inferior; acciones destructivas
  lejos del pulgar.
- **Feedback inmediato**: snackbar breve (≤ 2 s) tras acción exitosa o cambio
  visual de estado; indicador si la acción tarda > 400 ms. El snackbar **no
  está implementado**.
- **Consistencia de patrones**: swipe/tap equivalentes entre listas cuando
  existan gestos; hoy no hay patrón swipe implementado.
- **Onboarding**: primera vez = 3 pasos máx. o empty states que enseñan;
  pendiente (hoy solo empty states).
- **Accesibilidad**: `SemanticProperties` en elementos icónicos, objetivos
  táctiles ≥ 48×48 dp, contraste y escalado de fuente (ver
  `quality-checklist.md` §G).
- **Textos**: español natural, tú informal, frases cortas, sin jerga técnica.
  Ej.: "Aún no tienes tareas para hoy" ≠ "Lista vacía".

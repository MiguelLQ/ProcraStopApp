# ProcraStop

Aplicación móvil multiplataforma para ayudar al estudiante universitario a **iniciar, sostener y
cerrar actividades académicas a tiempo**. Construida con **.NET MAUI sobre .NET 11**, arquitectura
en capas, CQRS ligero y un **motor de recomendaciones basado en reglas** (sin IA).

> **Nota metodológica:** ProcraStop es la intervención (variable independiente). La procrastinación
> académica se mide con la **EPA de 12 ítems** (variable dependiente). Las métricas de la app son
> **indicadores conductuales de uso**, no una puntuación de procrastinación.

---

## Características

- **Tareas**: creación/edición, subtareas e hitos, fecha límite, recordatorio de vencimiento, aviso
  de inicio previsto, primer paso, revisión previa a entrega, etiquetas, calendario, archivo y
  estados. En lecturas, las subtareas representan capítulos/secciones y el primer capítulo
  completado marca el primer avance.
- **Académico**: cursos con valoración opcional de interés/dificultad (1–5), horario de clases con
  aula, docente y minutos de aviso.
- **Hábitos**: seguimiento diario, metas (unidades, porcentaje, programación, regla de completitud),
  rachas, analítica y ranking de disciplina.
- **Estrés**: check-in de bienestar, historial, analítica y señales para el motor.
- **Técnicas de estudio**: catálogo, recomendador basado en reglas, Pomodoro persistente, sesiones
  e historial, biblioteca de técnicas.
- **Ayuda académica**: solicitudes con ciclo de vida, eventos e historial, tiempos hasta
  pedir/resolver, consultas estancadas, resultados, recursos y recordatorios.
- **Exámenes**: plan de temas, cobertura, anticipación y simulacros con puntaje, errores y
  evolución.
- **Motivación**: puntos por progreso, recompensas, canjes y resumen en Dashboard.
- **Proyectos colaborativos**: proyectos, integrantes, actividades asignadas y progreso local.
- **Bienestar digital**: estadísticas de uso de aplicaciones en Android (`PACKAGE_USAGE_STATS`).
- **Centro de notificaciones**: permisos, capacidades, programación y diagnóstico de recordatorios
  (Android).
- **Dashboard**: señales, balance, tendencias, insights, decisión principal y motivación.
- **Motor de reglas**: reglas modulares en `ProcraStop.Core`, explicaciones (`Message`,
  `Reason`, `SuggestedAction`) y `Priority`/cooldown declarados en el contrato pero no
  operativos todavía (sin pruebas directas del motor).
- **UI**: Design System propio con tokens Light/Dark, Shell con Flyout y 4 tabs principales,
  componentes `PS*` e iconografía Fluent.

---

## Arquitectura

```text
┌──────────────────────────────────────────────────────────────────────┐
│  ProcraStop.Maui11 (MAUI 11, Android-first)                          │
│  XAML · ViewModels · Components PS* · Shell · Servicios de plataforma │
└───────────────┬──────────────────────────────┬───────────────────────┘
                │                              │
┌───────────────▼──────────────┐  ┌────────────▼──────────────────────┐
│  ProcraStop.Application      │  │  ProcraStop.Infrastructure        │
│  Casos de uso · DTOs         │  │  EF Core 11 · Repositorios        │
│  Métricas · Señales · Facades│  │  Mappers · Migraciones            │
└───────┬──────────────┬───────┘  └────────────┬──────────────────────┘
        │              │                       │
┌───────▼──────┐  ┌────▼────────────┐  ┌───────▼──────────────────────┐
│ ProcraStop.  │  │ ProcraStop.Core │  │  ProcraStop.Domain           │
│ Application  │  │ DecisionEngine  │  │  Entidades · Enums           │
│ (arriba)     │  │ Reglas · Memoria│  │  Invariantes                 │
└──────────────┘  └─────────────────┘  └──────────────────────────────┘
```

| Proyecto | Responsabilidad |
|---|---|
| `src/ProcraStop.Domain` | Entidades, enums, value objects e invariantes. Sin dependencias. |
| `src/ProcraStop.Core` | Motor de decisiones, reglas base, contexto y memoria de decisiones en RAM (cooldown declarado, no armado). |
| `src/ProcraStop.Application` | Comandos, queries, handlers, DTOs, métricas, servicios y fachadas. |
| `src/ProcraStop.Infrastructure` | EF Core 11 + SQLite, migraciones, repositorios, mappers y recordatorios. |
| `src/ProcraStop.Maui11` | App MAUI 11: XAML, ViewModels, Shell, DI, Design System y servicios Android. |
| `src/ProcraStop.Shared` | Vacío; pendiente de eliminar o poblar. |
| `tests/ProcraStop.UnitTests` | Pruebas xUnit (56 casos). |

La dirección de dependencias apunta hacia dentro: `Domain` no conoce nada; `Core` conoce `Domain`;
`Application` conoce `Domain` y `Core`; `Infrastructure` conoce `Application` y `Domain`; la app
MAUI compone todo.

---

## Requisitos

- **.NET SDK 11** (`global.json` fija `11.0.100` con `rollForward: latestFeature`).
- **Workloads MAUI**: `android`, `ios`, `maccatalyst`, `maui-windows` y `maui-android`.
- **Android SDK** y un emulador o dispositivo.
- Windows 10/11 para compilar los targets de Windows.
- macOS para compilar iOS/Mac Catalyst.

> **Layout de salida:** `src/ProcraStop.Maui11/Directory.Build.props` redirige los builds de CLI
> a `artifacts_cli/` (bin + obj) y excluye `artifacts_cli/**` de los items también en Visual
> Studio. Visual Studio sigue usando `obj/` y `bin/` del proyecto. No pasar
> `-p:BaseIntermediateOutputPath` ni `-p:OutputPath` manualmente.

---

## Inicio rápido

```powershell
# Restaurar dependencias
dotnet restore

# Compilar Android
dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f net11.0-android

# Compilar Windows
dotnet build src/ProcraStop.Maui11/ProcraStop.Maui11.csproj -f net11.0-windows10.0.19041.0

# Ejecutar pruebas (56/56)
dotnet test tests/ProcraStop.UnitTests/ProcraStop.UnitTests.csproj

# Comprobar vulnerabilidades
dotnet list package --vulnerable

# Ver workloads instalados
dotnet workload list
```

Si `dotnet build` falla por workloads:

```powershell
dotnet workload restore
# o, si persiste:
dotnet workload repair
```

---

## Documentación

| Documento | Contenido |
|---|---|
| [`docs/arquitectura-procrastop-maui11.md`](docs/arquitectura-procrastop-maui11.md) | Arquitectura, UI, UX, patrones, matriz EPA, deuda técnica, plataforma .NET 11 y guía para crear skills. |
| [`docs/revision-arquitectura-procrastop.md`](docs/revision-arquitectura-procrastop.md) | Revisión técnica, hallazgos, roadmap y recomendaciones. |
| [`docs/alcance-academico.md`](docs/alcance-academico.md) | Alcance de los flujos y reglas de la primera versión. |
| [`.opencode/skills/procra-uiux/`](.opencode/skills/procra-uiux/SKILL.md) | Skill de UI/UX de `ProcraStop.Maui11`: Design System, estándares XAML/MVVM, navegación y checklist. |

---

## Estado del proyecto

| Área | Estado |
|---|---|
| Arquitectura | ✅ Capas separadas, DI modular y CQRS ligero |
| Motor de reglas | 🟡 Funcional con 22 reglas modulares; cooldown declarado pero no armado, `Priority` sin uso en la selección y faltan pruebas directas del motor y de reglas |
| Cobertura D1 (postergación) | ✅ Tareas, aviso de inicio, cursos valorados y lecturas por capítulos |
| Cobertura D2 (autorregulación) | ✅ Ayuda académica, exámenes/simulacros, hábitos, Pomodoro persistente y motivación; 🟡 asistencia, revisión/repaso y entrega anticipada |
| Persistencia | ✅ EF Core 11 + SQLite con migraciones versionadas y bootstrap de bases heredadas |
| Notificaciones y deep links | ✅ Android: recordatorios de vencimiento/inicio/ayuda, reconciliación periódica y `OnNewIntent` (`procrastop://task/{id}`, `procrastop://academic-help/{id}`) |
| UI/UX | 🟡 Design System y componentes `PS*` implementados; quedan accesibilidad, tokens en XAML y selector manual de tema |
| Pruebas | ✅ 56/56 pasan; 🟡 faltan pruebas del motor/reglas, ViewModels y CI |
| Investigación | 🔴 Sin consentimiento, participante, eventos de uso (`AppEvent`) ni exportación |

### Deuda conocida

- Faltan consentimiento informado, código de participante, registro de eventos de uso y
  exportación CSV/JSON con diccionario de datos.
- Cobertura EPA incompleta: asistencia a clases, revisión/repaso espaciado, entrega anticipada.
- `ProcraStop.Shared` sigue vacío y `tests/ProcraStop.UnitTests/UnitTest1.cs` es una prueba vacía.
- Advertencia `NU1903` por `SQLitePCLRaw.lib.e_sqlite3` 2.1.10 (transitivo de
  `SQLitePCLRaw.bundle_green`); actualizar el paquete.
- Advertencias `NU1510` por referencias explícitas a `Microsoft.Extensions.DependencyInjection.Abstractions`
  en Core y Application.
- Quedan 47 colores hexadecimales y 90 atributos `FontFamily` en 41 archivos XAML, 0
  `AutomationProperties` y 76 `SemanticProperties`; la tipografía referencia `InterSemiBold` sin
  registro en `MauiProgram.ConfigureFonts`.
- `SettingsPage` solo enlaza al centro de notificaciones; la apariencia manual está como
  "Próximamente" y el tema sigue al sistema mediante `AppThemeBinding`.
- No hay pipeline de CI ni `.editorconfig`.

---

## Próximos pasos

1. Cerrar el circuito de investigación: consentimiento, código de participante, eventos de uso y
   exportación CSV/JSON.
2. Completar la cobertura EPA: asistencia a clases, revisión/repaso espaciado y entrega anticipada.
3. Limpiar deuda: `ProcraStop.Shared`, `UnitTest1.cs`, actualización de `SQLitePCLRaw` y
   advertencias `NU1510`.
4. Pulir UI/UX: accesibilidad, tokens/estilos sin valores literales, selector manual de tema y
   simplificación de destinos del Flyout.
5. Añadir pruebas del motor/reglas, ViewModels críticos y CI.

El plan detallado, los criterios de aceptación y las convenciones están en
[`docs/arquitectura-procrastop-maui11.md`](docs/arquitectura-procrastop-maui11.md).

---

## Licencia

Proyecto académico. Consultar con el autor antes de reutilizar datos o código.

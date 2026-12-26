# Catálogo de componentes PS* de ProcraStop

Decisión de creación y especificaciones del espacio de componentes del Design
System de ProcraStop (`ProcraStop.Maui11`). El catálogo distingue con claridad
lo **implementado** de lo **planificado**.

## 1. Árbol de decisión: ¿necesito un componente nuevo?

```text
¿Existe un control MAUI nativo que cubra el caso?
├─ Sí → usa el control + Style de Controls.xaml. FIN.
└─ No → ¿Solo cambia apariencia (no estructura)?
        ├─ Sí → crea un Style (Controls.xaml) o plantilla de control. FIN.
        └─ No → ¿Lo usan 2+ módulos con misma estructura y propiedades estables?
                ├─ No (1 módulo) → control local en Views/<Módulo>/Controls/
                │                   (ej. TaskCalendarDayCell). FIN.
                └─ Sí → crea PS* en Components/<Grupo>/ siguiendo §3. FIN.
```

Reglas transversales:

1. No duplicar controles MAUI (`PSButton` no re-implementa `Button`: es un
   `Button` con estilo de `Controls.xaml`).
2. **Composición sobre herencia**: `PSStatCard` compone `Border` + `Label` +
   `Label`; no hereda de `Frame`.
3. Componentes simples: si necesita 15+ BindableProperties, está mal cortado.
4. Sin lógica de negocio: un componente recibe estado ya calculado
   (`Value`, `DeltaText`, `IsSelected`); no calcula.
5. MVVM: comunicación por BindableProperties + comandos expuestos.
6. Documentar en el header de la clase: propósito, propiedades, ejemplo XAML
   (ver `PSStatCard.xaml.cs`).
7. Accesibilidad incluida (`SemanticProperties`, tap target ≥ 48×48).
8. Cero dependencias nuevas por componente (CommunityToolkit.Mvvm solo si ya
   está referenciado).

**Regla del segundo uso:** no se crea `Components/<Grupo>/PSX` hasta que existe
el segundo caso de uso. Primero: estilo o control local.

## 2. Catálogo implementado y planificado

### 2.1 Implementado en `src/ProcraStop.Maui11/Components/` (11 componentes)

| Componente | Grupo / archivo | Tipo raíz | Notas |
|---|---|---|---|
| `PSFab` | `Buttons/PSFab` | `Border` | FAB 56×56, radio 28, sombra `ModalScrimLight`; `Command`/`CommandParameter`. |
| `PSGradientCard` | `Cards/PSGradientCard` | `Border` | Card con gradiente primario (`PrimaryGradient*`). |
| `PSProgressCard` | `Cards/PSProgressCard` | `Border` | Título + barra de progreso + `PercentageText`; propiedades `Title`, `PercentageText`, `Value` (0–1). |
| `PSStatCard` | `Cards/PSStatCard` | `Border` | Valor grande + label + delta opcional (`Value`, `Label`, `DeltaText`, `IsPositive`). |
| `PSBadge` | `Common/PSBadge` | `Border` | Estado/contador pequeño no interactivo; estilos `PSBadgePrimaryStyle`, `PSBadgeSuccessStyle`, `PSBadgeWarningStyle`, `PSBadgeErrorStyle`. |
| `PSChip` | `Common/PSChip` | `Border` | Chip seleccionable; `Text`, `IsSelected`, `Command`, `CommandParameter`; estilo `PSChipStyle` (radio 14). |
| `PSEmptyState` | `Common/PSEmptyState` | `ContentView` | Estado vacío con icono/título/texto/acción; usado en `EmptyView`. |
| `PSErrorState` | `Common/PSErrorState` | `ContentView` | Error en línea con mensaje y reintento. |
| `PSLoadingState` | `Indicators/PSLoadingState` | `ContentView` | Indicador/skeleton de carga. |
| `PSInput` | `Inputs/PSInput` | `Border` | Entrada estilizada con `PSInputStyle`/`PSInputFrameStyle` (radio 8). |
| `PSAddSheet` | `Sheets/PSAddSheet` | `ContentView` | Overlay/hoja "Agregar" embebido en la página; abre con slide-up 250 ms y scrim (`PSAddSheet.xaml.cs`); enlaza `AddSheetViewModel.IsOpen`. |

### 2.2 Estilos `PS*` en `Controls.xaml` (no son componentes)

`PSButtonPrimaryStyle`, `PSButtonSecondaryStyle`, `PSButtonDestructiveStyle`,
`PSButtonTextStyle` (altura mínima 44, radio 14); `PSIconButtonStyle`
(48×48, radio 14); `PSFabStyle` (56, radio 28, sombra);
`PSCardStyle` / `PSCardHeroStyle` (radio 18, padding 16, sin borde);
`PSChipStyle`; `PSBadgePrimaryStyle/SuccessStyle/WarningStyle/ErrorStyle`;
`PSInputStyle` / `PSInputFrameStyle` (radio 8).

### 2.3 Planificado (NO implementado todavía)

No existen en `src/ProcraStop.Maui11/Components/` ni deben referenciarse como
si existieran:

| Componente planificado | Grupo previsto | Nota |
|---|---|---|
| `PSSectionHeader` | Common | Título `TitleLarge` + acción opcional. |
| `PSProgressIndicator` | Indicators | Barra reutilizable independiente de `PSProgressCard`. |
| `PSTaskCard` | Cards | Card de tarea (hoy la UI de tareas usa composición local). |
| `PSHabitCard` | Cards | Card de hábito. |
| `PSListItem` | Common | Fila estándar icono + título + subtítulo + trailing. |
| `PSSearchBar` | Inputs | Entry estilizada con búsqueda/cancelar. |
| `PSAvatar` | Common | Círculo con iniciales/icono. |
| `PSBottomSheet` | Sheets | Sheet genérico como ruta/página; hoy solo existe `PSAddSheet` local. |
| `PSDialog` | Common | Wrapper de diálogo M3 (mientras tanto usar diálogos nativos). |
| `PSDateSelector` | Inputs | Selector de fecha tipo chips sobre DatePicker. |
| `PSCalendarItem` | Common | Celda de calendario reutilizable; hoy existe `TaskCalendarDayCell` local en `Views/Tasks/Controls/`. |

**Vetados como control custom:** `PSBottomNavigation` (duplicaría Shell
`TabBar`) y `PSTopBar` (usar `Shell.TitleView` + estilos). No crear una carpeta
`Components/Navigation/`.

La filosofía del catálogo es de composición de primitivas bien espaciadas, no
widgets monolíticos.

## 3. Contrato de implementación de un PS*

```csharp
// Components/Cards/PSStatCard.xaml.cs
/// <summary>
/// Card de estadística: valor destacado + label + delta opcional.
/// Ejemplo:
/// <components:PSStatCard Value="1240" Label="Minutos de foco"
///                        DeltaText="+12%" IsPositive="True" />
/// </summary>
public partial class PSStatCard : Border
{
    public static readonly BindableProperty ValueProperty =
        BindableProperty.Create(nameof(Value), typeof(string), typeof(PSStatCard), default(string));
    public static readonly BindableProperty LabelProperty =
        BindableProperty.Create(nameof(Label), typeof(string), typeof(PSStatCard), default(string));
    // DeltaText, IsPositive...
    public PSStatCard() => InitializeComponent();
}
```

Checklist de un componente nuevo:

1. `Border`/`ContentView` raíz — el tipo raíz comunica el contrato.
2. `x:Class` en namespace `ProcraStop.Maui11.Components.<Grupo>`.
3. BindableProperties públicas con `BindingMode` correcto (OneWay default;
   TwoWay solo edición).
4. Estilos desde tokens: cero valores literales en el XAML del componente.
5. `ControlTemplate`/`IsTemplateBindingScoped` solo cuando se necesite
   re-skinning; preferir composición directa.
6. Sin `BindingContext` fijo interno: hereda el del consumidor o recibe por
   propiedades.
7. Regla **[P]**: el componente no manipula el árbol de sus padres ni se
   reparenta a sí mismo.
8. Accesibilidad: descripciones cuando el contenido es icónico.
9. Compilado y probado en Light + Dark antes de declararse disponible.
10. Documentado en este catálogo (mover de §2.3 a §2.1 si se implementa).

## 4. Componentes explícitamente vetados

- **`PSBottomNavigation` custom**: duplicaría Shell `TabBar` y rompería el
  modelo de navegación. Prohibido.
- Controles que envuelven `CollectionView` "mágicos": el consumo directo de
  `CollectionView` con estilos es más simple y configurable.
- Cualquier componente que resuelva servicios por constructor (los XAML los
  instancia el framework): los componentes son *view-only*; los servicios se
  inyectan en páginas/VMs.

## 5. Estados de componentes (interacción)

Estados que debe cubrir todo componente interactivo al implementarse:

| Estado | Tratamiento visual |
|---|---|
| Default | Token base |
| Pressed | Opacidad 0.85 o fondo `PrimaryContainer` |
| Disabled | `TextDisabled` + `Opacity` 0.6 |
| Selected | `PrimaryContainer` + `OnPrimaryContainer` |
| Error (inputs) | borde `Error` + mensaje debajo |

Los estilos de `Controls.xaml` ya usan `VisualStateManager` para
`Normal`/`Pressed`/`Disabled` en botones; al crear componentes nuevos, seguir el
mismo patrón (VSM o triggers en el estilo).

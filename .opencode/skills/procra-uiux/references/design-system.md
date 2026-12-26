# Design System de ProcraStop

Fuente única de verdad para tokens visuales de `ProcraStop.Maui11`. Está
implementado en `src/ProcraStop.Maui11/Resources/Styles/`:

- `Colors.xaml` (47 colores hexadecimales, únicos del proyecto; pares Light/Dark)
- `Typography.xaml` (10 estilos tipográficos con clave)
- `Spacing.xaml` (escala 4-pt + márgenes/paddings de card)
- `Shapes.xaml` (radios)
- `Controls.xaml` (estilos `PS*` de botones, cards, chips, badges, inputs, FAB)
- `Styles.xaml` (estilos implícitos de `Page`, `Shell`, `Label`, `Button`, `Border`, etc.)

`App.xaml` fusiona los seis diccionarios. Si este documento y el código difieren,
manda el código y hay que actualizar este archivo.

## 1. Principios de identidad

ProcraStop transmite: **productividad, claridad, calma, progreso, autocontrol,
bienestar**. Traducción práctica:

- Superficies suaves con aire (light: gris azulado `#F1F3F8`; dark:
  azul-noche `#222631`) — nunca blanco puro ni negro puro a full screen.
- Un único color de acción (azul `#4075FF` light / `#6590FF` dark). Los
  semánticos (success/error) solo aparecen cuando comunican estado real.
- Cards con `PSCardStyle`: radio 18, sin borde, `SurfaceContainer` y padding 16;
  la separación se logra por tonalidad (superficie elevada sobre fondo).
- Tipografía con jerarquía marcada por tamaño/peso, no por colores extra.
- Movimiento discreto y restaurable (fade/translate 150–250 ms); sin rebotes ni
  spins llamativos.

Anti-patrones prohibidos: dashboard administrativo saturado, tablas densas,
bordes en todo, sombras exageradas, gradientes agresivos, rojo/verde
decorativos.

## 2. Tokens de color

### 2.1 Tabla canónica (claves reales de `Colors.xaml`)

Cada token de tema tiene su par `*Light` / `*Dark`; `OnPrimary` es único.

| Token | Light | Dark | Uso |
|---|---|---|---|
| `Primary` | `#4075FF` | `#6590FF` | Acción primaria, foco, progreso |
| `OnPrimary` | `#FFFFFF` | `#FFFFFF` | Texto/iconos sobre primario |
| `PrimaryContainer` | `#F0F2FA` | `#1E232E` | Fondos de selección, botón secundario, hero cards |
| `OnPrimaryContainer` | `#1F2845` | `#D9E2FF` | Texto sobre `PrimaryContainer` |
| `Surface` | `#F1F3F8` | `#222631` | Fondo de página y Shell |
| `SurfaceContainer` | `#FFFFFF` | `#171B24` | Cards y superficies elevadas |
| `SurfaceContainerHigh` | `#FFFFFF` | `#1F2430` | Sheets, capas altas |
| `TabBar` | `#FFFFFF` | `#131821` | Fondo de la TabBar de Shell |
| `Outline` | `#DBE0ED` | `#333949` | Bordes de inputs/separadores |
| `TextPrimary` | `#12141B` | `#FEFFFF` | Texto principal |
| `TextSecondary` | `#6F7A8F` | `#AAB0C0` | Texto secundario |
| `TextTertiary` | `#9CA3AF` | `#6B7280` | Tabs inactivas, metadatos |
| `TextDisabled` | `#B0B7CA` | `#8F94A7` | Contenido deshabilitado |
| `Success` | `#46C771` | `#5BD78B` | Éxito, cumplimiento |
| `SuccessContainer` | `#E4F8EC` | `#1E3328` | Fondo de éxito |
| `Warning` | `#F59E0B` | `#FBBF24` | Rachas, vencimiento cercano |
| `WarningContainer` | `#FAEDD7` | `#352B14` | Fondo de advertencia |
| `OnWarningContainer` | `#8A5A06` | `#FBBF24` | Texto sobre advertencia |
| `Error` | `#E5484D` | `#FF6B6E` | Error, acciones destructivas |
| `ErrorContainer` | `#FDE8E9` | `#3A1F22` | Fondo de error |
| `Info` | `#4075FF` | `#6590FF` | Información |
| `PrimaryDeep` | `#2F5FE0` | `#3D5BC7` | Extremo del gradiente primario |
| `Scrim` | `#14000000` | `#40000000` | Sombra/scrim ligero |
| `ModalScrim` | `#52000000` | `#99000000` | Scrim de modales/sheets |

También existen los brushes `PrimaryGradientLight` y `PrimaryGradientDark`
(`LinearGradientBrush` derivados de `Primary`/`PrimaryDeep`).

### 2.2 Reglas de implementación

```xml
<!-- Colors.xaml: una clave por tema. Color NO admite AppThemeBinding como
     contenido (XAMLC: "Cannot set the content of Color"); el patrón es
     par de claves + AppThemeBinding en el consumidor. -->
<Color x:Key="SurfaceLight">#F1F3F8</Color>
<Color x:Key="SurfaceDark">#222631</Color>

<!-- Consumidor (página o Setter): -->
<Setter Property="BackgroundColor">
    <Setter.Value>
        <AppThemeBinding Light="{StaticResource SurfaceLight}"
                         Dark="{StaticResource SurfaceDark}" />
    </Setter.Value>
</Setter>
```

- **Los 47 hexadecimales viven solo en `Colors.xaml`**; el resto del XAML no
  contiene colores literales. Si falta un token, se añade primero al
  diccionario.
- Los estilos de `Styles.xaml`, `Typography.xaml` y `Controls.xaml` ya unen los
  pares Light/Dark con `AppThemeBinding`; las páginas usan esos estilos.
- Cuando una página necesita un token fuera de estilo, usa `AppThemeBinding`
  inline con las claves `XLight`/`XDark` o `StaticResource` del par.
- `StaticResource` es el mecanismo actual (1159 usos); `DynamicResource` tiene
  **0 usos** y queda reservado para un futuro selector manual de tema.
- `{StaticResource OnPrimary}` es correcto para contenido sobre botón primario
  porque no cambia con el tema.
- Los brushes se derivan de los colores, no al revés.
- **Prohibido**: `BackgroundColor="#4075FF"` en una página o estilo.
- Color dinámico de Android (Material You): los controles nativos bajo Material
  3 lo toman del sistema; los controles MAUI usan los tokens propios.

### 2.3 Contraste mínimo (obligatorio)

- Texto primario sobre `Surface`: ≥ 12:1 (cumplido por diseño).
- Texto secundario sobre `Surface`: ≥ 4.5:1.
- Texto blanco sobre `Primary`: ≥ 4.5:1 (`#4075FF` pasa con texto bold ≥ 14).
- `TextSecondary` nunca como único texto de acción crítica.

## 3. Tipografía

Fuentes registradas en `MauiProgram.ConfigureFonts`:

| Fuente registrada | Archivo | Uso |
|---|---|---|
| `MontserratRegular` | `Montserrat-Regular.ttf` | Títulos medios (`TitleMediumStyle`) |
| `MontserratSemiBold` | `Montserrat-SemiBold.ttf` | Títulos display/headline/title |
| `InterRegular` | `Inter_18pt-Regular.ttf` | Cuerpo, labels, botones, inputs |
| `ManropeRegular` | `Manrope-Regular.ttf` | Labels pequeños (chips, badges, tabs, timestamps) |
| `FluentUI` | `FluentSystemIcons-Regular.ttf` | Iconografía (`FluentUI.cs`) |
| `OpenSansRegular` | `OpenSans-Regular.ttf` | Respaldo de plantilla |
| `OpenSansSemibold` | `OpenSans-Semibold.ttf` | Respaldo de plantilla |

**Deuda conocida:** `BodyLargeStyle` referencia `InterSemiBold`, que **no** está
registrado en `ConfigureFonts` ni tiene archivo en `Resources/Fonts/`. Hay que
registrar la fuente o cambiar el estilo a una fuente registrada.

Escala real (`Typography.xaml`, estilos con `x:Key`, se aplican con
`Style="{StaticResource ...Style}"`):

| Estilo | Tamaño | Fuente | Uso |
|---|---|---|---|
| `DisplayLargeStyle` | 26 | `MontserratSemiBold` | Números grandes de progreso, hero |
| `HeadlineLargeStyle` | 24 | `MontserratSemiBold` | Título de pantalla |
| `TitleLargeStyle` | 21 | `MontserratSemiBold` | Título de sección |
| `TitleMediumStyle` | 18 | `MontserratRegular` | Título de card, header de grupo |
| `BodyLargeStyle` | 15 | `InterSemiBold` ⚠️ sin registrar | Texto destacado |
| `BodyMediumStyle` | 14 | `InterRegular` | Cuerpo estándar, items de lista |
| `BodySmallStyle` | 13 | `InterRegular` | Descripciones secundarias |
| `LabelLargeStyle` | 14 | `InterRegular` | Botones/labels |
| `LabelMediumStyle` | 12 | `ManropeRegular` | Chips, badges, tabs |
| `LabelSmallStyle` | 11 | `ManropeRegular` | Timestamps, metadatos, pie del flyout |

Reglas:

- Prohibido `FontAttributes="Bold"` sobre fuentes que ya son SemiBold.
- El tamaño de botón nunca baja de 14. Los metadatos nunca bajan de 11.
- No fijar `FontSize` con `OnIdiom` para "compactar": los layouts deben tolerar
  el escalado de fuente del sistema (wrapping, sin clips).
- Al crear XAML nuevo, usar los estilos tipográficos; los 90 atributos
  `FontFamily` repartidos en vistas son deuda a migrar a estilos por rol.

## 4. Espaciado

Escala 4-pt (`Spacing.xaml`):

| Token | Valor | Uso |
|---|---|---|
| `SpacingXS` | 4 | Icono↔texto dentro de un elemento compacto |
| `SpacingS` | 8 | Elementos íntimamente relacionados |
| `SpacingM` | 12 | Padding de chips/inputs, separación entre cards (`CardMargin`) |
| `SpacingL` | 16 | Padding de card (`CardPadding`) |
| `SpacingXL` | 20 | Entre secciones dentro de una pantalla |
| `SpacingXXL` | 24 | Separación entre bloques mayores |
| `SpacingScreen` | 20 | Margen lateral estándar de pantalla |
| `SpacingScreenBottom` | 32 | Reserva inferior antes de la TabBar |
| `FabListClearance` | 72 | Altura del FAB (56) + separación inferior |

Claves de tipo `Thickness`:

| Token | Valor | Uso |
|---|---|---|
| `ScreenMargin` | `0,0,0,0` | Padding por defecto de `Page` en `Styles.xaml` |
| `CardMargin` | `0,0,0,12` | Margen inferior estándar de card en listas |
| `CardPadding` | `16` | Padding interno estándar de card |

Reglas:

- Usar tokens; evitar `Padding="14"` o márgenes mágicos.
- Las páginas suelen aplicar su margen lateral de 20 explícitamente en el
  layout raíz (p. ej. `Margin="20,4,20,32"` en `SettingsPage`).
- Separación vertical entre cards: `CardMargin` (12). Entre secciones: 20–24.

## 5. Shapes (radios)

| Token | Valor | Aplica a |
|---|---|---|
| `RadiusS` | 8 | Inputs (`PSInputFrameStyle`), tooltips |
| `RadiusM` | 14 | Botones (`PSButton*`), chips (`PSChipStyle`), icon buttons |
| `RadiusL` | 18 | Cards (`PSCardStyle` / `Border` implícito) |
| `RadiusXL` | 24 | Sheets, card de calendario (`TasksPage.xaml`) |
| `RadiusFull` | 999 | Badges/píldoras (FAB usa radio 28) |

`Shapes.xaml` define los tokens como `x:Double`. En `Border.StrokeShape` se usa
`RoundRectangle 18`/`RoundRectangle 14`/etc.; `Button.CornerRadius` consume el
`x:Double` directamente. Un radio nunca es menor que la mitad del padding del
elemento.

## 6. Elevación y sombras

Regla de decisión, en orden de preferencia:

1. **Separación por tonalidad** (default): card = `SurfaceContainer` sobre
   `Surface`, con `PSCardStyle` (sin borde ni sombra). El `Border` implícito de
   `Styles.xaml` tiene borde `Outline` de 1; las cards lo anulan con
   `StrokeThickness=0`.
2. **Sombra ligera**: `PSFabStyle` define `Shadow` con brush `ModalScrimLight`,
   `Opacity=0.35`, `Offset="0,4"`, `Radius=10`.
3. **Elevación real** (flotantes): FAB, bottom sheets y modales; los sheets usan
   scrim con `ModalScrim` (no existe aún snackbar).
4. **Prohibido**: sombras en elementos dentro de listas, doble sombra, sombra +
   borde juntos.

## 7. Theming Light/Dark

- **Implementado:** el tema sigue al sistema mediante `AppThemeBinding` sobre
  los pares Light/Dark. `Styles.xaml` cubre `Page`, `Shell` (incluida
  `TabBar`), `Label`, `Button`, `Border`, `BoxView`, `ActivityIndicator`,
  `RefreshView`, etc.
- **No implementado:** selector manual de tema (Light/Dark/Sistema) y
  persistencia en Preferences. `SettingsPage` solo enlaza al centro de
  notificaciones; la tarjeta "Apariencia" figura como "Próximamente".
- `DynamicResource` tiene 0 usos; cuando exista selector manual, se migrarán
  los tokens que deban cambiar en runtime.
- **Toda** página debe verse correcta en ambos temas: si algo se ve mal en
  dark, es un bug de tokens; no se parchea con un color literal.
- Imágenes/ilustraciones: proveer variante dark cuando el asset tenga fondo
  propio (`AppThemeBinding` en `Source` o `Aspect` tolerante).
- Scrim de modales y estados de presionado se definen por tema.

## 8. Motion (animación)

**Implementado:** `PSAddSheet` (sheet "Agregar") anima con
`Scrim.FadeToAsync` + `SheetPanel.TranslateToAsync`:

- Apertura: slide-up + fade-in de scrim, **250 ms**, `Easing.CubicOut`;
  oculta TabBar y NavBar de la página anfitriona.
- Cierre: slide-down + fade-out, **150 ms**, `Easing.CubicIn`; restaura
  visibilidad de TabBar/NavBar.
- `try/finally` garantiza estado final (`Scrim.Opacity=1`/`TranslationY=0` al
  abrir; `Opacity=0`/`TranslationY=460` al cerrar) — lección del bug de
  Dashboard.

**Planificado (no implementado):**

| Contexto | Animación objetivo | Duración | Easing |
|---|---|---|---|
| Aparición de card/sección | Fade + sutil translateY(8) | 200 ms | Sin |
| Cambio de tab | Nada extra (Shell hace el switch) | — | — |
| Snackbar | Slide up + fade in; fade out | 250 ms | Cubic out |
| Check de hábito/tarea | Scale 1.0→1.06→1.0 del check | 220 ms | Cubic in-out |
| Bottom sheet genérico | Slide up con scrim fade | 250 ms | — |
| Progreso | Animar el valor, no la barra entera | 400 ms | Linear |

Reglas: toda animación en `try/finally` que garantice restaurar el estado
final (`Opacity=1`, `Scale=1`, `Translation=0`). Animar solo propiedades
baratas (`Opacity`, `Translation`, `Scale`); nunca animar `Layout`/`Size` en
listas.

# MiWidgets · Desarrollo

C# WPF, `net10.0-windows10.0.19041.0` (la versión de Windows da las API de WinRT, para los controles multimedia), x64.
Dos ejecutables que van siempre en la misma carpeta:

- `MiWidgets.exe`: la app (ventanas, widgets, bandeja). Corre **sin** administrador.
- `MiWidgets.Sensors.exe`: el lector de sensores (LibreHardwareMonitor), que sirve los datos por *named pipe*.

## Compilar

Requisitos: SDK de .NET 10 y [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) clonado
junto a este repositorio (`MiWidgets.Sensors.csproj` referencia `..\..\LibreHardwareMonitor\LibreHardwareMonitorLib`).

```powershell
dotnet build MiWidgets -c Release -p:Platform=x64
# los dos ejecutables, a la misma carpeta
foreach ($p in "MiWidgets", "MiWidgets.Sensors") {
  dotnet publish $p -c Release -p:Platform=x64 -r win-x64 --self-contained false `
      -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o MiWidgets\publish
}
powershell -File MiWidgets\tools\make-icon.ps1     # regenera app.ico
```

## Comprobaciones sin ventanas

Con el .exe publicado, pasa los argumentos desde un `.ps1` (`Start-Process ... -ArgumentList '--preview', $out`),
no con comillas escapadas en `pwsh -Command`.

| Argumento | Qué hace |
|---|---|
| `--preview <carpeta>` | PNG de todas las páginas, widgets, temas y diálogos con datos inventados (un PC, sonidos de `C:\Windows\Media`, una semana de eventos). No toca la configuración. Las capturas de `docs/img` salen de aquí |
| `--agenda-check <salida>` | Escribe `ok accounts=N` si el broker WAM carga (sin leer eventos ni nombres) |
| `--media-check <salida>` | Sesiones multimedia que ve Windows y si la actual tiene título, carátula, controles y duración (sin enviar órdenes) |
| `--calc-check <entrada> <salida>` | Evalúa cada línea con la calculadora (descarga antes el cambio de moneda). Pruebas en `MiWidgets\tools\calc-tests.txt` |
| `--lang es\|en\|fr` | Junto a cualquiera de los anteriores, fuerza el idioma (sin tocar la configuración) |

## Datos

Todo en `%LOCALAPPDATA%\MiWidgets\`:

| Archivo | Contenido |
|---|---|
| `config.json` | Ajustes, tema y la lista de widgets (`Widgets`: tipo, posición, tamaño, fijado y `Settings` propios de cada widget: texto de una nota, ciudad del Tiempo, historial de la calculadora…). Admite `NaN` (posiciones aún sin colocar) |
| `soundboard.json` | Carpetas y sonidos del Soundboard (con `Favorite`). La primera vez se **copia** de `%LOCALAPPDATA%\SimpleSoundboard\config.json` si existe (sin modificarlo); si no, importa de Amplitude. Desde *Ajustes del Soundboard* se puede volver a importar (reemplaza todo) |
| `agenda.json` | Id de la cuenta de Microsoft (seudónimo de WAM), si se cerró sesión y los calendarios ocultos. Sin nombres, correos, asuntos ni tokens. La primera vez lee los calendarios ocultos de `%LOCALAPPDATA%\MiAgenda\state.json` (sin modificarlo) |
| `msal.cache` | Caché de MSAL cifrada con DPAPI (qué cuentas iniciaron sesión; sin ella se pide la cuenta en cada arranque) |
| `tareas.json` | Las tareas y los colores de los grupos. Las hechas se borran solas a los 30 días |
| `cambios.json` | Caché del cambio de moneda de la calculadora (se renueva cada 12 h si se usa) |
| `monitor.json` | Ajustes del monitor (intervalo, driver, hardware, sensores del widget, nombres). La primera vez lee `%LOCALAPPDATA%\MiMonitor\config.json` (sin modificarlo) |
| `log.txt`, `sensors-log.txt` | Registros breves de la app y del lector |

- El historial de la gráfica (un punto cada 5 s, 1 h) y el del ping solo están en memoria.
- *Iniciar con Windows*: valor `MiWidgets` en `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- Tarea programada **MiWidgets Sensores** (solo si se activan todos los sensores): sin desencadenador, ejecuta
  `MiWidgets.Sensors.exe --serve` con los privilegios más altos. MiWidgets la lanza con `schtasks /Run`, sin UAC.
  Se quita en *Ajustes del monitor*. Si se mueve la carpeta, MiWidgets lo detecta y vuelve a ofrecer activarla.

## Arquitectura

| Archivo | Contenido |
|---|---|
| `App.xaml(.cs)` | Instancia única (mutex + evento «Show»), arranque, `Quit`, comprobaciones sin ventanas |
| `Theme.xaml` | Paleta y estilos de las ventanas (acento `#7C6CF2`) y de los widgets (tema «Noche»); valores por defecto |
| `Core\Themes.cs` | Temas: colores de ventanas y widgets, esquinas, borde, halo de neón, fuentes y colores de gráficas. `Themes.Apply` reemplaza los pinceles en `Application.Resources` y lanza `Themes.Changed`. Para añadir uno: una entrada `Make(...)` en `Themes.All` con su `group:`; los claros definen todas las claves de ventana (ver «claro») |
| `Core\ThemePreview.cs` | Ventana y widgets de ejemplo de la pestaña *Temas*, pintados con un `ThemeDef` sin aplicarlo |
| `MainWindow.xaml(.cs)` | Ventana principal: *Widgets* (galería y lista), *Herramientas*, *Temas*, *Ajustes* |
| `Widgets\Widget.cs` | `WidgetKind` (entrada de la galería), `Catalog` (lista de tipos), `Widget` (clase base), `Menus` |
| `Widgets\WidgetHost.cs` | La tarjeta de escritorio: marco, arrastrar, redimensionar, menú común, encima / Progman |
| `Widgets\WidgetManager.cs` | Crea, muestra, oculta y quita tarjetas; mantiene `AppConfig.Widgets` |
| `Widgets\ClockWidget.cs`, `NotesWidget.cs`, `SoundboardWidget.cs`, `HardwareWidget.cs`, `CalendarWidgets.cs` | Widgets |
| `Widgets\WeatherWidget.cs`, `WeatherIcon.cs` | Tiempo: Open-Meteo (previsión y buscador de ciudades), iconos dibujados con geometrías |
| `Widgets\NetworkWidget.cs` | Red: `Ping` cada 2 s y contadores de bytes de `NetworkInterface` cada segundo |
| `Widgets\MediaWidget.cs`, `Media\MediaHub.cs` | Multimedia: `GlobalSystemMediaTransportControlsSessionManager` (sesión actual o elegida, carátula, posición interpolada, órdenes) |
| `Widgets\TasksWidget.cs`, `Tasks\TaskStore.cs` | Tareas: lista compartida en `tareas.json`, grupos por `#`, paleta fija de 8 colores, arrastrar con `DragDrop` |
| `Widgets\CalculatorWidget.cs`, `Calc\Calculator.cs`, `Calc\Rates.cs` | Calculadora: analizador recursivo propio (números en español, porcentajes, unidades, fechas) y cambio de moneda de Frankfurter |
| `Widgets\SensorGraphWidget.cs`, `Chart.cs` | Gráfica de sensores (`SensorView.LongHistory`) y el gráfico de líneas común |
| `Agenda\AgendaHub.cs` | Calendario de Microsoft: inicio de sesión con WAM (MSAL.NET, solo `Calendars.Read`), Microsoft Graph por rangos de fechas, recarga cada 10 min, menú de cuenta |
| `Agenda\AgendaModel.cs`, `MsalCache.cs` | Eventos, días y cuadrícula del mes; caché de MSAL con DPAPI |
| `Monitor\SensorProtocol.cs` | Mensajes JSON (uno por línea) entre MiWidgets y el lector; lo compilan los dos proyectos |
| `Monitor\SensorHub.cs` | Lanza el lector (tarea o sin elevar), lee la tubería, mantiene las vistas de sensores |
| `Monitor\MonitorWindow`, `MonitorSettings`, `SensorViews`, `Format`, `Sparkline`, `MonitorConfig` | Ventana del monitor, sin depender de la librería (tipos de sensor propios por nombre) |
| `..\MiWidgets.Sensors\Program.cs` | El lector: `--serve` (tubería), `--install-task` / `--remove-task` (con `runas`) |
| `Sounds\Soundboard.cs` | Servicio compartido: config, un solo `AudioEngine` para ventana y widgets, `Changed`, `Open` |
| `Sounds\SoundboardWindow.xaml(.cs)`, `EditSoundWindow`, `SoundboardSettings`, `Models`, `AudioEngine` | Ventana del Soundboard (NAudio) |
| `Core\` | `Config` + `Log`, `Ui` (diálogos oscuros), `Tray`, `Native`, `Autostart` |
| `Preview.cs` | `--preview` |

## Idiomas

Español, inglés y francés. El texto en español es la clave: en el código, `L.T("Ajustes")`, `L.F("Hace {0} días", n)`
(con formato) y `L.N(n, "{0} tarea", "{0} tareas")` (singular/plural); en XAML, `xmlns:l="clr-namespace:MiWidgets"` y
`Text="{l:T 'Ocultar widgets'}"`. Las traducciones están en `MiWidgets\Lang\Tx.*.cs`, una fila
`("español", "English", "Français")` por texto (un archivo por zona); lo que no tiene fila sale en español.
Fechas y números que ve el usuario, con `L.Culture` (no con `es-ES` fijo); los formatos de fecha con palabras
(`"d 'de' MMMM"`) también se traducen como textos.

El idioma se elige al arrancar (`Language` en `config.json`; vacío = el de Windows, y si no es uno de los tres, inglés)
y cambiarlo en *Ajustes* pide reiniciar. `python MiWidgets\tools\loc-check.py` lista los textos sin traducir, las filas
duplicadas o sin usar y los `{0}` que no cuadran.

La calculadora acepta además las palabras del idioma elegido (`in`, `days until`, `today`… / `en`, `jours jusqu'au`,
`aujourd'hui`…); en inglés el punto es el decimal y la coma, la de miles. En español se comporta igual que siempre.

## Añadir un widget

1. Clase que herede de `Widget` con un `public static readonly WidgetKind Kind = new(id, L.T(nombre), L.T(descripción), glifo, ancho, () => new MiWidget())`; todos los textos visibles con `L.T`/`L.F` y su fila en `Lang\Tx.*.cs`.
2. `Build()` devuelve el contenido (el marco lo pone `WidgetHost`); `FillMenu()` añade opciones al clic derecho;
   `Get`/`Set` guardan opciones en `State.Settings`; `Rebuild()` vuelve a construir; `Dispose()` para timers.
3. Añadir `MiWidget.Kind` a `Catalog.All`.
4. Colores siempre del tema: `R("NightGold")`, `Col("NightGold")` o `Themes.Current.Series`, nunca hex fijos;
   números grandes con `Bright(textBlock)` (color `NightBright` + halo de neón). Al cambiar de tema se llama a `Rebuild()`.
   En XAML, colores con `DynamicResource` (no `StaticResource`), para que cambien en vivo.

## Lector de sensores (`MiWidgets.Sensors`)

- Es lo único que carga `LibreHardwareMonitorLib` y lo único que corre como administrador. MiWidgets nunca se eleva.
- Tubería `MiWidgets.Sensors.<SID del usuario>`, con una ACL que solo deja entrar a ese usuario. Un lector por usuario (mutex).
- Mensajes: lector → app `hello` (elevado, driver), `tree` (hardware y sensores, al cambiar), `v` (valores, mín y máx en el
  orden del último `tree`); app → lector `config` (intervalo, driver, categorías), `reset` (mín/máx), `bye`.
- El lector se cierra con `bye`, o solo si nadie se conecta en 30 s (al arrancar) / 15 s (tras desconectarse).
- Cambiar de driver reinicia el lector.
- Sin elevar, el lector lee lo que puede (GPU, discos, red, memoria y parte de la CPU) y el monitor avisa.

## Notas técnicas

- Las tarjetas son ventanas WPF con `AllowsTransparency`, `WS_EX_TOOLWINDOW` (sin botón ni Alt+Tab) y, si no están
  fijadas encima, con `Progman` como propietario para seguir visibles tras Win+D.
- La app **no** se eleva a propósito: una ventana elevada no recibe archivos arrastrados desde el Explorador (UIPI),
  y el Soundboard los necesita. Lo que pide administrador (sensores) va en el proceso auxiliar.
- No pongas un estilo implícito de `TextBlock` en `Theme.xaml` (rompe menús y desplegables).
- `Theme.xaml` ya tiene un pincel `Tile`: el estilo de las tarjetas de la ventana se llama `TileCard`.
- El README está en tres idiomas: `README.md` (inglés, el que muestra GitHub), `README.es.md` y `README.fr.md`, con la barra de idiomas arriba. Sus imágenes, una carpeta por idioma: para cada `xx` en `es en fr`, `--lang xx --preview <carpeta>` (los datos inventados de `Preview.cs` también salen en ese idioma, con `P(es, en, fr)`) y `python MiWidgets\tools\readme-images.py <carpeta> docs\img\xx xx` (Pillow, numpy y scipy). Vista previa local: `python MiWidgets\tools\readme-html.py README.xx.md docs\README.xx.html`.

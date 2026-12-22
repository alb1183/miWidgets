<div align="center">

[English](README.md) · **Español** · [Français](README.fr.md)

<img src="docs/img/icono.png" width="88" alt="">

# MiWidgets

**Widgets de escritorio y herramientas para Windows, en una sola app ligera.**
Reloj, tiempo, calendario de Outlook, tareas, calculadora, música, sensores del PC, red y un soundboard,
con 30 temas que cambian al momento. En español, inglés y francés.

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows11&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/WPF-C%23-7C6CF2)
![Temas](https://img.shields.io/badge/temas-30-CDA869)
![Idiomas](https://img.shields.io/badge/idiomas-ES%20%7C%20EN%20%7C%20FR-7C6CF2)
![Sin administrador](https://img.shields.io/badge/sin-administrador-E8806F)

<br>

<img src="docs/img/es/hero.png" alt="Escritorio con los widgets de MiWidgets: reloj, tiempo, multimedia, agenda, red, mes, gráfica de sensores, sensores y calculadora" width="100%">

</div>

---

## ✨ Qué trae

<table>
<tr>
<td width="50%" valign="top">

### 🗓️ Tu día
- **Agenda** y **Mes**: tu calendario de Outlook / Microsoft 365, con la reunión en curso y el enlace de Teams.
- **Tareas**: pendientes con grupos (`#cliente`), colores, fechas límite, notas y arrastrar para ordenar.
- **Reloj** y **Nota** adhesiva (puedes tener varias).

</td>
<td width="50%" valign="top">

### 🖥️ Tu PC
- **Sensores**: temperaturas, cargas y ventiladores (CPU, GPU, RAM, discos).
- **Gráfica de sensores**: la última hora, hasta 4 sensores.
- **Red**: ping, jitter, pérdida y tráfico en vivo.
- **Monitor de hardware** completo en su propia ventana.

</td>
</tr>
<tr>
<td valign="top">

### 🎵 Música y sonidos
- **Multimedia**: lo que suena en Spotify, el navegador o cualquier app, con carátula y controles.
- **Soundboard**: botones de sonido con carpetas, favoritos en un widget y *Parar todo*.

</td>
<td valign="top">

### 🧮 Utilidades
- **Calculadora** de una línea: `1.250,5 * 21%`, `5 GB en MB`, `100 USD en EUR`, `días hasta 15/03`…
- **Tiempo**: ahora y por horas, de cualquier ciudad (Open-Meteo, sin cuenta).
- **30 temas**: oscuros, neón y claros.

</td>
</tr>
</table>

## 🎨 30 temas, al momento

Oscuros tranquilos, neón con halo y claros. Se cambian desde la pestaña *Temas* y todo (ventanas y widgets)
se repinta sin reiniciar.

<p align="center"><img src="docs/img/es/themes.png" alt="Doce de los treinta temas: Noche, Medianoche, Espresso, Bosque, Neón morado, Synthwave, Ciberpunk, Terminal, Aurora, Claro, Arena y Lavanda" width="100%"></p>

<details>
<summary><b>Ver la pestaña Temas en movimiento</b></summary>
<br>
<p align="center"><img src="docs/img/es/themes.gif" alt="La pestaña Temas pasando por varios temas" width="80%"></p>

| Grupo | Temas |
|---|---|
| **Oscuros** | Noche, Medianoche, Obsidiana, Espresso, Ámbar, Burdeos, Ciruela, Índigo, Pizarra, Abismo, Salvia, Nórdico, Bosque, Grafito |
| **Neón y color** | Neón morado, Neón rosa, Ciberpunk, Synthwave, Terminal, Neón azul, Ácido, Láser, Aurora, Arcade |
| **Claros** | Claro, Nieve, Arena, Menta, Lavanda, Pétalo |

</details>

## 🧩 Más widgets

<p align="center">
<img src="docs/img/es/w-sensors.png" alt="Widget Sensores" height="300">
<img src="docs/img/es/w-calculator.png" alt="Widget Calculadora con historial y teclado" height="300">
</p>
<p align="center">
<img src="docs/img/es/w-soundboard.png" alt="Widget Soundboard con favoritos" height="170">
<img src="docs/img/es/w-note.png" alt="Widget Nota" height="170">
</p>

## 🪟 Las ventanas

<table>
<tr>
<td width="50%"><img src="docs/img/es/window-widgets.png" alt="Ventana principal: galería de widgets"><p align="center"><sub><b>Galería</b>: añade widgets con un clic</sub></p></td>
<td width="50%"><img src="docs/img/es/window-themes.png" alt="Ventana principal: pestaña Temas"><p align="center"><sub><b>Temas</b>: ejemplo en vivo antes de aplicarlo</sub></p></td>
</tr>
<tr>
<td><img src="docs/img/es/monitor.png" alt="Monitor de hardware"><p align="center"><sub><b>Monitor de hardware</b>: todos los sensores, con mínimo y máximo</sub></p></td>
<td><img src="docs/img/es/soundboard.png" alt="Soundboard"><p align="center"><sub><b>Soundboard</b>: arrastra tus audios y elige la salida</sub></p></td>
</tr>
</table>

## 🚀 Empezar

1. Instala el **[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)** (x64).
2. Descarga `MiWidgets.exe` y `MiWidgets.Sensors.exe` de [**Releases**](../../releases) y déjalos **en la misma carpeta**.
3. Abre `MiWidgets.exe`. No pide administrador.
4. En *Widgets* → **Añadir**, y arrástralos donde quieras.

La app sigue el idioma de Windows (español, inglés o francés; con cualquier otro, inglés).
Se puede cambiar en *Ajustes* → *Idioma*.

> [!TIP]
> Para leer **todos** los sensores (CPU, placa base, ventiladores) pulsa el aviso «Sin administrador…» del monitor:
> se pide permiso **una sola vez** y queda una tarea programada que arranca el lector sin más avisos.
> La app principal sigue sin elevar.

## 🖱️ Uso rápido

| Quiero… | Cómo |
|---|---|
| Mover un widget | Arrastrarlo (salvo que esté *Bloquear posición*) |
| Ver sus opciones | **Clic derecho** en el widget |
| Cambiar el tema | Pestaña *Temas*, o clic derecho en un widget → *Cambiar tema…* |
| Encontrar un widget perdido | *En el escritorio* → botón del ojo (parpadea) |
| Ocultarlos todos | Botón *Ocultar widgets* o menú de la bandeja |
| Iniciar con Windows, opacidad, idioma | *Ajustes* (el idioma sigue al de Windows salvo que elijas otro) |
| Ver mi calendario | Widget Agenda o Mes → *Iniciar sesión* (cuentas de Windows) |
| Añadir una tarea | Escribir y **Enter**; `#trabajo revisar informe` la mete en el grupo «trabajo» |
| Calcular | Escribir la operación; **Enter** la guarda en el historial. Clic derecho → *Ejemplos…* |
| Parar todos los sonidos | **Esc** en el Soundboard, *Parar todo* o la bandeja |

<details>
<summary><b>Todos los detalles, widget a widget</b></summary>

| Widget | Detalles |
|---|---|
| **Agenda / Mes** | Clic en un evento: lo abre en Outlook. Clic derecho: abrir en el navegador, calendarios visibles, cambiar de cuenta, cerrar sesión. Se recarga cada 10 min. Solo pide permiso de **lectura** del calendario (`Calendars.Read`). |
| **Tareas** | Círculo: hecha. Clic: ver la nota; doble clic: editar (texto, grupo, fecha límite, color, nota). Arrastrar: reordenar o cambiar de grupo. Clic en un grupo lo pliega. La antigüedad sale en coral a partir de un mes. Clic derecho → *Ver un solo grupo…*, *Mostrar las hechas*, *Borrar las hechas*. Todos los widgets Tareas comparten la lista. Redimensionable. |
| **Calculadora** | Coma decimal y punto de miles (`1.250,5`); `350 - 15%`; `^`, `mod`, `raiz()`, `redondear()`… Conversiones con `en`: `5 GB en MB`, `72 F en C`, `1 h 30 min en min`, `100 USD en EUR` (cambio del BCE). Fechas: `hoy + 45 días`, `días hasta 15/03`, `24/12/2026 - hoy`. ↑/↓ recorren el historial; clic en un resultado lo copia. Teclado opcional. |
| **Multimedia** | Sigue lo que Windows considera que suena. Clic en la barra: saltar a ese punto. Clic derecho → *Seguir lo que suena* / *Solo &lt;app&gt;* y *Mostrar el álbum*. |
| **Tiempo** | *Elegir ciudad* (buscador de Open-Meteo, sin cuenta ni clave). Se actualiza cada 15 min. |
| **Red** | Servidor de ping configurable (por defecto `1.1.1.1`), cada 2 s; tráfico en bytes o bits. |
| **Sensores** | Elige los sensores con la estrella del monitor; el primero sale en grande. |
| **Gráfica de sensores** | Hasta 4 sensores, últimos 5/15/30/60 min. Redimensionable. |
| **Soundboard** | Favoritos (estrella dorada en la ventana) o una carpeta. Botón ↗ para abrir la ventana. |
| **Nota** | Se guarda sola. Redimensionable desde la esquina. |

- Cerrar la ventana la deja en la **bandeja**; *Salir* desde la bandeja.
- Los widgets siguen visibles tras **Win+D** y no aparecen en Alt+Tab ni en la barra de tareas.
- Solo una copia a la vez: abrir el .exe otra vez muestra la ventana de la que ya está abierta.

</details>

## 🔒 Privacidad

- Todo se guarda **en tu equipo**, en `%LOCALAPPDATA%\MiWidgets`. Sin telemetría ni cuentas propias.
- El calendario usa el inicio de sesión de Windows (WAM): los tokens los guarda Windows; la app no guarda nombres,
  correos ni asuntos.
- Conexiones a Internet: Microsoft Graph (si inicias sesión), [Open-Meteo](https://open-meteo.com) (Tiempo),
  [Frankfurter](https://frankfurter.dev) (monedas de la calculadora) y el ping del widget Red.

## 🛠️ Compilar

Necesitas el **SDK de .NET 10** y [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
clonado **junto a** este repositorio (el lector de sensores lo referencia como `..\..\LibreHardwareMonitor`).

```powershell
foreach ($p in "MiWidgets", "MiWidgets.Sensors") {
  dotnet publish $p -c Release -p:Platform=x64 -r win-x64 --self-contained false `
      -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o MiWidgets\publish
}
```

Arquitectura, formato de los datos, cómo añadir un widget o una traducción y las comprobaciones sin ventanas (`--preview`, que genera
todas las capturas de este README con datos inventados): **[docs/DESARROLLO.md](docs/DESARROLLO.md)**.

## 🙏 Gracias a

[LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (sensores) ·
[NAudio](https://github.com/naudio/NAudio) (audio) ·
[MSAL.NET](https://github.com/AzureAD/microsoft-authentication-library-for-dotnet) (inicio de sesión) ·
[Open-Meteo](https://open-meteo.com) (tiempo) ·
[Frankfurter](https://frankfurter.dev) (tipos de cambio del BCE)

<div align="center">

**English** · [Español](README.es.md) · [Français](README.fr.md)

<img src="docs/img/icono.png" width="88" alt="">

# MiWidgets

**Desktop widgets and tools for Windows, in one lightweight app.**
Clock, weather, Outlook calendar, to-do list, calculator, now playing, PC sensors, network and a soundboard,
with 30 themes that switch instantly. In English, Spanish and French.

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows11&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/WPF-C%23-7C6CF2)
![Themes](https://img.shields.io/badge/themes-30-CDA869)
![Languages](https://img.shields.io/badge/languages-EN%20%7C%20ES%20%7C%20FR-7C6CF2)
![No admin](https://img.shields.io/badge/no-admin%20rights-E8806F)

<br>

<img src="docs/img/en/hero.png" alt="Desktop with MiWidgets widgets: clock, weather, media, agenda, network, month, sensor graph, sensors and calculator" width="100%">

</div>

---

## ✨ What's inside

<table>
<tr>
<td width="50%" valign="top">

### 🗓️ Your day
- **Agenda** and **Month**: your Outlook / Microsoft 365 calendar, with the meeting in progress and its Teams link.
- **Tasks**: to-dos with groups (`#client`), colours, due dates, notes and drag to reorder.
- **Clock** and sticky **Note** (you can have several).

</td>
<td width="50%" valign="top">

### 🖥️ Your PC
- **Sensors**: temperatures, loads and fans (CPU, GPU, RAM, drives).
- **Sensor graph**: the last hour, up to 4 sensors.
- **Network**: ping, jitter, packet loss and live traffic.
- A full **hardware monitor** in its own window.

</td>
</tr>
<tr>
<td valign="top">

### 🎵 Music and sounds
- **Media**: what's playing in Spotify, the browser or any app, with cover art and controls.
- **Soundboard**: sound buttons with folders, favourites in a widget and *Stop all*.

</td>
<td valign="top">

### 🧮 Utilities
- One-line **calculator**: `1,250.5 * 21%`, `5 GB in MB`, `100 USD in EUR`, `days until 3/15`…
- **Weather**: now and hour by hour, for any city (Open-Meteo, no account).
- **30 themes**: dark, neon and light.

</td>
</tr>
</table>

## 🎨 30 themes, instantly

Calm dark themes, glowing neon and light ones. Pick them in the *Themes* tab and everything (windows and widgets)
repaints without restarting.

<p align="center"><img src="docs/img/en/themes.png" alt="Twelve of the thirty themes: Night, Midnight, Espresso, Forest, Purple neon, Synthwave, Cyberpunk, Terminal, Aurora, Light, Sand and Lavender" width="100%"></p>

<details>
<summary><b>See the Themes tab in motion</b></summary>
<br>
<p align="center"><img src="docs/img/en/themes.gif" alt="The Themes tab going through several themes" width="80%"></p>

| Group | Themes |
|---|---|
| **Dark** | Night, Midnight, Obsidian, Espresso, Amber, Burgundy, Plum, Indigo, Slate, Abyss, Sage, Nordic, Forest, Graphite |
| **Neon and colour** | Purple neon, Pink neon, Cyberpunk, Synthwave, Terminal, Blue neon, Acid, Laser, Aurora, Arcade |
| **Light** | Light, Snow, Sand, Mint, Lavender, Petal |

</details>

## 🧩 More widgets

<p align="center">
<img src="docs/img/en/w-sensors.png" alt="Sensors widget" height="300">
<img src="docs/img/en/w-calculator.png" alt="Calculator widget with history and keypad" height="300">
</p>
<p align="center">
<img src="docs/img/en/w-soundboard.png" alt="Soundboard widget with favourites" height="170">
<img src="docs/img/en/w-note.png" alt="Note widget" height="170">
</p>

## 🪟 The windows

<table>
<tr>
<td width="50%"><img src="docs/img/en/window-widgets.png" alt="Main window: widget gallery"><p align="center"><sub><b>Gallery</b>: add widgets with one click</sub></p></td>
<td width="50%"><img src="docs/img/en/window-themes.png" alt="Main window: Themes tab"><p align="center"><sub><b>Themes</b>: live preview before applying</sub></p></td>
</tr>
<tr>
<td><img src="docs/img/en/monitor.png" alt="Hardware monitor"><p align="center"><sub><b>Hardware monitor</b>: every sensor, with min and max</sub></p></td>
<td><img src="docs/img/en/soundboard.png" alt="Soundboard"><p align="center"><sub><b>Soundboard</b>: drop in your audio files and pick the output</sub></p></td>
</tr>
</table>

## 🚀 Getting started

1. Install the **[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)** (x64).
2. Download `MiWidgets.exe` and `MiWidgets.Sensors.exe` from [**Releases**](../../releases) and keep them **in the same folder**.
3. Open `MiWidgets.exe`. It doesn't need administrator rights.
4. In *Widgets* → **Add**, then drag them wherever you like.

The app follows your Windows language (English, Spanish or French; any other language falls back to English).
You can change it in *Settings* → *Language*.

> [!TIP]
> To read **every** sensor (CPU, motherboard, fans), click the “No administrator…” notice in the monitor:
> Windows asks for permission **only once** and a scheduled task then starts the sensor reader without further prompts.
> The main app keeps running without elevation.

## 🖱️ Quick guide

| I want to… | How |
|---|---|
| Move a widget | Drag it (unless *Lock position* is on) |
| See its options | **Right-click** the widget |
| Change the theme | *Themes* tab, or right-click a widget → *Change theme…* |
| Find a lost widget | *On the desktop* → eye button (it blinks) |
| Hide them all | *Hide widgets* button or the tray menu |
| Start with Windows, opacity, language | *Settings* (the language follows Windows unless you pick another) |
| See my calendar | Agenda or Month widget → *Sign in* (Windows accounts) |
| Add a task | Type and press **Enter**; `#work check report` puts it in the “work” group |
| Calculate | Type the operation; **Enter** saves it to the history. Right-click → *Examples…* |
| Stop all sounds | **Esc** in the Soundboard, *Stop all* or the tray |

<details>
<summary><b>All the details, widget by widget</b></summary>

| Widget | Details |
|---|---|
| **Agenda / Month** | Click an event: opens it in Outlook. Right-click: open in the browser, visible calendars, switch account, sign out. Reloads every 10 min. Only asks for **read** access to the calendar (`Calendars.Read`). |
| **Tasks** | Circle: done. Click: show the note; double-click: edit (text, group, due date, colour, note). Drag: reorder or move to another group. Click a group to fold it. Age turns coral after a month. Right-click → *Show a single group…*, *Show done tasks*, *Delete done tasks*. All Tasks widgets share the list. Resizable. |
| **Calculator** | In English, decimal point and thousands comma (`1,250.5`); `350 - 15%`; `^`, `mod`, `sqrt()`, `round()`… Conversions with `in`: `5 GB in MB`, `72 F in C`, `1 h 30 min in min`, `100 USD in EUR` (ECB rates). Dates: `today + 45 days`, `days until 3/15`, `12/24/2026 - today`. ↑/↓ browse the history; click a result to copy it. Optional keypad. |
| **Media** | Follows whatever Windows considers playing. Click the bar to seek. Right-click → *Follow what's playing* / *Only &lt;app&gt;* and *Show album*. |
| **Weather** | *Choose city* (Open-Meteo search, no account or key). Updates every 15 min. |
| **Network** | Configurable ping server (default `1.1.1.1`), every 2 s; traffic in bytes or bits. |
| **Sensors** | Pick sensors with the star in the monitor; the first one is shown large. |
| **Sensor graph** | Up to 4 sensors, last 5/15/30/60 min. Resizable. |
| **Soundboard** | Favourites (gold star in the window) or a folder. ↗ button opens the window. |
| **Note** | Saves itself. Resize from the corner. |

- Closing the window leaves it in the **tray**; *Exit* from the tray.
- Widgets stay visible after **Win+D** and don't show up in Alt+Tab or the taskbar.
- Only one copy at a time: opening the .exe again shows the window of the one already running.

</details>

## 🔒 Privacy

- Everything is stored **on your PC**, in `%LOCALAPPDATA%\MiWidgets`. No telemetry, no accounts of its own.
- The calendar uses Windows sign-in (WAM): Windows keeps the tokens; the app doesn't store names,
  emails or subjects.
- Internet connections: Microsoft Graph (if you sign in), [Open-Meteo](https://open-meteo.com) (Weather),
  [Frankfurter](https://frankfurter.dev) (calculator currencies) and the Network widget's ping.

## 🛠️ Building

You need the **.NET 10 SDK** and [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
cloned **next to** this repository (the sensor reader references it as `..\..\LibreHardwareMonitor`).

```powershell
foreach ($p in "MiWidgets", "MiWidgets.Sensors") {
  dotnet publish $p -c Release -p:Platform=x64 -r win-x64 --self-contained false `
      -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o MiWidgets\publish
}
```

Architecture, data format, how to add a widget or a translation, and the windowless checks (`--preview`, which
renders every screenshot in this README with made-up data): **[docs/DESARROLLO.md](docs/DESARROLLO.md)** (in Spanish).

## 🙏 Thanks to

[LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (sensors) ·
[NAudio](https://github.com/naudio/NAudio) (audio) ·
[MSAL.NET](https://github.com/AzureAD/microsoft-authentication-library-for-dotnet) (sign-in) ·
[Open-Meteo](https://open-meteo.com) (weather) ·
[Frankfurter](https://frankfurter.dev) (ECB exchange rates)

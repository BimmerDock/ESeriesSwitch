<p align="center">
  <img src="Assets/icon_256.png" width="112" alt="ESeriesSwitch icon">
</p>

<h1 align="center">E-Series ⇄ ISTA+ Switch</h1>

<p align="center">
  <b>One-click switching between the legacy BMW E-series coding tools and the official BMW ISTA+ on the same Windows PC.</b>
</p>

<p align="center">
  Made by <a href="https://bimmerdock.com"><b>BimmerDock</b></a> · <a href="https://bimmerdock.com">bimmerdock.com</a>
</p>

<p align="center">
  🇭🇺 <a href="README.hu.md">Magyar leírás / Hungarian README</a>
</p>

<p align="center">
  <img src="docs/banner.png" alt="E-Series ⇄ ISTA+ Switch: one click between the legacy BMW E-series coding tools and the official ISTA+">
</p>

---

## The problem

Many BMW technicians and enthusiasts keep two diagnostic worlds on one laptop:

| | Legacy "Standard Tools" | Factory ISTA+ |
|---|---|---|
| **Programs** | EDIABAS, INPA, WinKFP, NCS Expert, Tool32 | ISTA+ (ISTA-D), downloaded from BMW AOS (Aftersales Online System) |
| **Used for** | Diagnostics, coding and programming of **E-series** BMWs (roughly the late 1990s to the mid-2010s, e.g. E39, E46, E60/E61, E65, E70, E81–E88, E90–E93) and the **R-series MINIs** of the same era | BMW's official workshop diagnostic system for E, F, G and newer series |
| **Needs** | EDIABAS in the **system environment**: the `EDIABAS_CONFIG_DIR` variable and the EDIABAS `BIN` folder in `PATH` | **No** system-wide EDIABAS in the environment. ISTA+ ships its own EDIABAS, and a global one interferes with it |

So the legacy tools only work **with** the environment variables, and ISTA+ only works reliably **without** them. Until now that meant editing the system environment variables by hand or running a batch script every time you changed cars.

**ESeriesSwitch** does this with one click, safely, and shows you at a glance which mode is active.

> The exact vehicle coverage of the legacy tools depends on the version of your data files (SP-Daten). For F, G, I and U series cars you normally use E-Sys or ISTA+, so this tool is only relevant if you also use the legacy tools.

## Features

<p align="center">
  <img src="docs/features.png" alt="ESeriesSwitch features: one-click mode switch, interface setup, WinKFP / NFS in sync, safe by design">
</p>

- **Clear status**: 🟠 *E-series mode*, 🟢 *Factory ISTA+ mode* or 🔴 *Partial state* (only one of the two settings is present).
- **One-click switching** in both directions.
- **Automatic backup** of the previous values before every change.
- **Safe PATH handling**: only the EDIABAS entry is added or removed. The rest of `PATH` and its registry type (`REG_EXPAND_SZ`) are left untouched, so entries like `%SystemRoot%\system32` keep working.
- **EDIABAS interface selection** (ICOM, ENET, K+DCAN or Offline), with the ICOM IP, the ENET address and the K+DCAN COM port editable in the app.
- **Works with the [ESeries Link](https://github.com/BimmerDock/ESeriesLink)** (free ICOM finder and reservation tool): the interface card shows the ICOMs it sees, the address of the ICOM reserved there is one click away, and switching to ISTA+ warns while the Link still holds an ICOM ([details below](#with-the-eseries-link)).
- **WinKFP / NFS**: `NFS.INI` automatically uses the same interface as EDIABAS, so NFS starts without an OPPS ([details below](#winkfp--nfs)). Offline avoids the `NET-0009: TIMEOUT` error when no ICOM is connected ([details below](#ediabas-interface-icom--enet--kdcan--offline)).
- **No switching while a tool is running**: if ISTA+ or an E-series tool (INPA, Tool32, NCS Expert, WinKFP…) is open, the app tells you which one and does not switch until you close it.
- **Two ISTA+ versions on one PC**: if both the AOS version and the Standalone version are installed, the app finds them on any drive, shows their versions and switches between them ([details below](#two-ista-versions)). With one ISTA+ nothing changes.
- **Restart offer** after switching.
- **Desktop shortcuts** (optional): the E-series shortcuts disappear while ISTA+ is active, and the F/G-series ones (ISTA+, E-Sys) while E-series mode is, so you can see the mode at a glance ([details below](#desktop-shortcuts-optional)).
- **Quick switch** without opening the window: taskbar right-click menu, or a desktop shortcut with the Ctrl+Alt+S hotkey ([details below](#quick-switch)).
- **Wide two-column layout**, which falls back to one column on small screens. The window keeps its size when you expand a list and can be resized.
- **Warnings** if the EDIABAS folder is missing or if user-level variables could override the system ones.
- **English and Hungarian** user interface, switchable at any time.
- **Update notification**: on startup the app checks GitHub for a newer release and shows a *Download* button if there is one.
- A **single portable `.exe`**. No installation and no .NET runtime needed.

## Requirements

- Windows 10 or 11 (64-bit)
- Administrator rights. The app changes system-wide environment variables, so Windows asks for permission (UAC) when it starts.
- An existing EDIABAS installation for the legacy tools, in `C:\EC-APPS\EDIABAS\BIN` or `C:\EDIABAS\BIN`

Tested with Windows 11, EDIABAS 7.6.0, ISTA+ from BMW AOS and an ICOM Next.

## Download and usage

1. Download `ESeriesSwitch.exe` from the [**Releases**](https://github.com/BimmerDock/ESeriesSwitch/releases) page.
2. Put it anywhere (desktop, tools folder or USB stick) and run it. Confirm the UAC prompt.
3. Read the current mode on the status card.
4. Click **Switch to E-series tools** or **Switch to factory ISTA+**.
5. Restart the computer when offered. Newly started programs usually see the change right away, but a restart makes sure that every program and background service (especially ISTA+) picks it up.

> **Windows SmartScreen** may warn you on the first start because the exe is not code-signed. Click *More info* → *Run anyway*.

## How it works

The app works on the system environment variables in the registry:
`HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Environment`

| Mode | `EDIABAS_CONFIG_DIR` | `PATH` |
|---|---|---|
| **E-series tools** | set to the EDIABAS `BIN` folder | EDIABAS `BIN` folder appended to the end |
| **Factory ISTA+** | removed | all known EDIABAS `BIN` entries removed |

**Which EDIABAS folder is used:**
1. The folder in the existing `EDIABAS_CONFIG_DIR` variable, if that folder exists
2. Otherwise `c:\ec-apps\ediabas\bin`, if it exists
3. Otherwise `C:\EDIABAS\BIN`

**Every switch:**
1. Saves the current `PATH` (with its registry type) and `EDIABAS_CONFIG_DIR` to a JSON backup file.
2. Changes only the two values above.
3. Broadcasts `WM_SETTINGCHANGE` ("Environment") so that Explorer and newly started programs get the new values.
4. Offers a restart.

Environment variable names and paths are case-insensitive on Windows. The variable is written as `ediabas_config_dir`, which is the same variable as `EDIABAS_CONFIG_DIR`.

## EDIABAS interface (ICOM / ENET / K+DCAN / Offline)

The `Interface` line in `EDIABAS.INI` tells EDIABAS which diagnostic interface to use. With an ICOM this is `RPLUS:ICOM_P`. In that setting, **INPA and Tool32 look for the ICOM as soon as they start**. If no ICOM is connected, you get this error after about 20 seconds:

```
ApiInit: Error #159
NET-0009: TIMEOUT
API initialization error
```

The *EDIABAS interface* card shows the current setting (always read fresh from the INI files) and switches it with one click:

| Button | `Interface` | `LoadWin64` | When to use it |
|---|---|---|---|
| **ICOM** | `RPLUS:ICOM_P` | `1` | E-series cars with an ICOM (INPA, Tool32, NCS Expert). Reserve the ICOM in the **ESeries Link** first |
| **ENET** | `ENET` | `1` | F/G-series cars (e.g. INPA64 / Tool64) with an ENET cable or an ICOM Next |
| **K+DCAN** | `STD:OBD` | `0` | E-series cars with a K+DCAN USB cable. Set the port's latency to **1 ms** in Device Manager |
| **Offline** | `NUL` | unchanged | No interface connected. INPA / Tool32 start without the error, but cannot talk to the car |

`LoadWin64` (in `EDIABAS.INI` → `[Configuration]`) selects the 64-bit (`1`) or 32-bit (`0`) EDIABAS. The app sets it together with the interface, following the EDIABAS 7.7 configuration guide. If it does not match the selected interface (e.g. after a manual edit), the card shows a warning, and clicking the active interface button again fixes it.

**ENET connection:** in ENET mode you can also choose how the car is connected. This sets the ports in `EDIABAS.INI` → `[XEthernet]`:

| Choice | `ControlPort` | `DiagnosticPort` |
|---|---|---|
| **ENET cable** | `6811` | `6801` |
| **ICOM Next** | `50161` | `50160` |

**Connection settings:** in ICOM, ENET and K+DCAN mode a field appears under the buttons. Type the new value and click **Save** (or press Enter):

| Mode | Field | Stored in | Allowed values |
|---|---|---|---|
| ICOM | ICOM IP address | `Rplus.ini` → `[ICOM_P]` → `RemoteHost` | IPv4 address, e.g. `169.254.92.38` (shown in the ESeries Link). `0.0.0.0` means *not set* |
| ENET | Vehicle / ICOM IP | `EDIABAS.INI` → `[XEthernet]` → `RemoteHost` | `Autodetect` (default), or an IPv4 address, e.g. the ICOM's IP when using an ICOM Next |
| K+DCAN | COM port | `obd.ini` → `[OBD]` → `Port` | `COM1` … `COM256`, written as e.g. `Com3` |

All three files are in the EDIABAS `BIN` folder.

### With the ESeries Link

When the [ESeries Link](https://github.com/BimmerDock/ESeriesLink) is installed, the interface card also shows **ICOM in the ESeries Link**: the ICOMs it sees, who reserved them (*reserved by you*, or the program holding it, e.g. ISTA) and the car's battery voltage. It follows the Link live; when the Link is not running, the last state it saw is shown in grey with its time. The Switch reads this from `C:\ProgramData\BimmerDock\link-state.json` and never searches the network itself.

- If EDIABAS is on ICOM but its address differs from the ICOM you reserved in the Link, a **Use &lt;address&gt;** button writes it to `Rplus.ini` (the Link can also do this by itself on reserve; see its settings).
- With ESeries Link 0.4 or newer, a **Reserve** / **Release** button asks the Link to reserve the first free ICOM or release the one it holds. The Link logs who asked.
- Switching to **ISTA+** while the Link still holds an ICOM asks first: ISTA+ cannot use the ICOM until it is released in the Link. With Link 0.4 or newer, **Yes** releases it in the Link and then switches.

Without the ESeries Link nothing changes: the panel stays hidden.

> The MOST interface for WinKFP with an ICOM-B (`RPLUS:MOST_ASYNC`) is not managed by the app. If it is set, the card shows *Other interface*.

- The INI files are **only** changed when you click an interface button or **Save**. Switching modes never touches them.
- Only the value of that single line is replaced. The rest of the file stays byte-for-byte identical, and no lines are added or removed.
- A copy of the file is saved to the backups folder before every change.
- The change takes effect the next time INPA or Tool32 starts. No restart is needed.

## WinKFP / NFS

NFS (`C:\EC-APPS\NFS\BIN\nfs.exe`, the WinKFP flash system) has its **own** interface setting in `NFS.INI` → `[INSTANZ]`. Out of the box it points to a BMW factory OPPS interface:

```ini
[INSTANZ]
Interface= remote:OBD_ab625
MEHRKANAL= JA
Interface_1= remote:OBD_ab625
Interface_2= remote:MOST_CTRL_ab625
Interface_3= remote:MOST_ASYNC_ab625
```

Without an OPPS, NFS then fails to start. According to the NFS help, a single-instance NFS should use the same channel as EDIABAS, so the app keeps them in sync:

- **When you choose an interface**, `NFS.INI` → `[INSTANZ]` → `Interface` is set to the same value (e.g. `STD:OBD`, `RPLUS:ICOM_P`), and the WinKFP channel entries `Interface_1` … `Interface_3` are emptied. `MEHRKANAL` and the rest of the file are not changed.
- The *EDIABAS interface* card shows whether NFS matches EDIABAS. If it does not (e.g. after a manual edit or a fresh install), click **Sync**.
- `NFS.INI` is looked for in `…\EC-APPS\NFS\BIN` next to EDIABAS, then in `C:\NFS\BIN`. If it is not found, this part of the card is hidden.

For K+DCAN, the result is exactly the usual manual fix:

```ini
[INSTANZ]
Interface= STD:OBD
MEHRKANAL= JA
Interface_1=
Interface_2=
Interface_3=
```

## Desktop shortcuts (optional)

To see at a glance which mode is active, the app can hide the shortcuts of the tools that do not work in the current mode. This way you cannot start ISTA+ by mistake while E-series mode is active, or INPA while ISTA+ is. There are two lists, each with its own switch, both **off by default**:

| List | Hidden in | Preselected when you turn it on |
|---|---|---|
| **E-series shortcuts** | ISTA+ mode | Anything installed under `EC-APPS` or pointing into the `INPA`, `NCSEXPER`, `NFS` or `EDIABAS` folders, or named like INPA, Tool32, NCS, WinKFP, NFS, EDIABAS |
| **F/G-series shortcuts** | E-series mode | ISTA+ / Rheingold, BMW Group ISTA AOS Launcher, E-Sys, ESysUltra, BimmerUtility |

- Each list shows every shortcut (`.lnk`, `.url`) on **your desktop** and on the **Public desktop**, with a checkbox. Once a list is set up, collapse it; the app remembers that.
- **A shortcut belongs to one list only.** In the other list it is greyed out and marked *in the other list*.
- **ITool Radar and the ESeries Link are never preselected**, because you need them in both modes. The app's own quick-switch shortcut is never listed. **Select suggested** adds the suggested ones to a list at any time.
- Hidden shortcuts come back **to the same place on the desktop**: the app remembers each icon's position when it hides it (Windows itself would put restored icons into the first free slot). Unticking a shortcut, or turning a list off, puts it back immediately.
- **Nothing is deleted.** Hidden shortcuts are moved to `C:\ProgramData\ESeriesSwitch\HiddenShortcuts` and moved back to exactly where they came from (`manifest.json` in that folder records every move).
- If a shortcut with the same name is already back on the desktop, the app never overwrites it. It keeps the hidden copy and tells you.
- In the *partial* state nothing is changed.

## Two ISTA+ versions

ISTA+ from AOS (online, with your AOS account and licence) and ISTA+ Standalone (offline) can be installed on the same PC in different folders. They keep their settings in the same registry keys, and these override their own configuration files, so only the version whose settings are in the registry works properly.

If the app finds both, the **ISTA+ versions** card appears with one button for each, and its version number if it can be read. In ISTA+ mode click the one you want to use; the active one is highlighted. No restart is needed. In E-series mode the card only shows which version will be active.

- **Desktop shortcuts**: only the active version's shortcuts stay on the desktop; those of the other one (the program, the tools installed with it and its protocols folder) are hidden and come back when you switch. They are recognised by where they point to. You can turn this off on the card.
- The app looks for them among the installed programs, the shortcuts and on every internal drive.
- It contains no ISTA+ setting of its own: it saves what is in the registry as the active version's settings. After an AOS update the new version's settings are picked up automatically.
- If a version was installed over the settings of the other one, the app separates them, provided it had been opened before that installation with the first version alone. Without saved settings it does not guess: it says so and does not switch.
- **Before updating AOS, open the app once.** The AOS uninstaller also removes the shared settings of the Standalone version, and the app can only put them back if it has saved them.
- It does not switch while ISTA+, its background programs or the AOS installer are running.
- The app does not install, download or license ISTA+.

## Quick switch

Once everything is set up, you can switch without opening the window:

- **Taskbar:** pin the app to the taskbar (or Start), then right-click its icon and choose **Switch to E-series tools** or **Switch to factory ISTA+**.
- **Desktop shortcut:** click **Create shortcut** in the *Quick switch* card. The shortcut `E-Series - ISTA+ Switch` on your desktop toggles between the two modes with a double-click, and with the **Ctrl+Alt+S** hotkey. If you move the exe, click **Update shortcut**.
- **Command line:** `ESeriesSwitch.exe --eseries`, `--ista` or `--toggle`.

A quick switch does the same as the window: it switches the mode, hides or restores the desktop shortcuts, then offers a restart. Toggling from the *partial* state opens the window instead, so you can decide. Windows asks for administrator permission (UAC) every time, because the system environment variables change.

## What the app changes and what it does not

**Changes:**
- the system variable `EDIABAS_CONFIG_DIR`
- the EDIABAS `BIN` entry in the system `PATH`
- the `Interface` and `LoadWin64` lines in `EDIABAS.INI`, **only** when you click an interface button
- the ENET ports in `EDIABAS.INI` (`[XEthernet] ControlPort` / `DiagnosticPort`), **only** when you choose *ENET cable* or *ICOM Next*
- the `Interface` and `Interface_1` … `Interface_3` lines in `NFS.INI` (`[INSTANZ]`), **only** when you choose an interface or click *Sync*
- the position of the desktop shortcuts you selected, **only** if you turned on a *Desktop shortcuts* list; with two ISTA+ versions also the inactive one's shortcuts, unless you turn that off (moved to `C:\ProgramData\ESeriesSwitch\HiddenShortcuts` and back)
- the ICOM address in `Rplus.ini` (`[ICOM_P] RemoteHost`), the ENET address in `EDIABAS.INI` (`[XEthernet] RemoteHost`) or the K+DCAN COM port in `obd.ini` (`[OBD] Port`), **only** when you click *Save*

- with **two ISTA+ versions** installed: the registry keys `Rheingold` and `ISTA` below `SOFTWARE\BMWGroup\ISPI` (in `HKLM` and the signed-in user's `HKCU`), **only** when you click a version on the *ISTA+ versions* card

**Creates:**
- backup files, the saved ISTA+ settings (`IstaProfiles`), `settings.json` (language and shortcut selection) and the `HiddenShortcuts` folder in `C:\ProgramData\ESeriesSwitch\`
- the `E-Series - ISTA+ Switch` shortcut on your desktop, **only** when you click *Create shortcut*
- the two entries of the taskbar right-click menu (Windows jump list)

**Never touches:**
- user-level environment variables (it only reads them and warns you)
- the files of ISTA+, INPA, WinKFP and NCS Expert
- the rest of `EDIABAS.INI`, `Rplus.ini`, `obd.ini`, `NFS.INI` and `C:\EC-APPS`
- network settings, the ICOM or Windows services

**Network:** the only connection the app makes is the update check, a single request to `api.github.com` on startup that reads the latest release number. No data about you or your PC is sent, and nothing is downloaded automatically. If the PC is offline, the check is skipped silently.

## Backups and restoring

Backups are stored in `C:\ProgramData\ESeriesSwitch\Backups\`. Open this folder with the **Backups folder** button. Backups older than 30 days are removed when the app starts, but the newest 5 of every file are always kept.

The app's log is in `C:\ProgramData\ESeriesSwitch\Logs\` (**Log files** button): one file per day with the switches, every EDIABAS change (also the ones made by another program, e.g. the ESeries Link) and the commands sent to the ESeries Link. Logs older than 30 days are removed when the app starts.

- `backup_YYYYMMDD_HHMMSS.json` contains the environment **before** a switch: `Path`, `PathKind` and `EdiabasConfigDir`.
- `EDIABAS_…`, `Rplus_…`, `obd_…` and `NFS_YYYYMMDD_HHMMSS.INI` contain a copy of the file **before** an interface or connection setting change.
- `ista_registry_…json` contains the shared ISTA+ settings **before** switching between two ISTA+ versions; `ista_Standalone_…` and `ista_Aos_…json` contain earlier saved settings of a version.

**Manual restore of the environment:**
1. Open *System Properties* → *Environment Variables…* (or run `rundll32 sysdm.cpl,EditEnvironmentVariables` as administrator).
2. Under *System variables*, edit `Path`, click *Edit text…* and paste the `Path` value from the backup file.
3. Set or delete `EDIABAS_CONFIG_DIR` to match `EdiabasConfigDir` from the backup.

**Manual restore of `EDIABAS.INI` / `Rplus.ini` / `obd.ini` / `NFS.INI`:** copy the backup file back to its folder (EDIABAS `BIN`, or `NFS\BIN` for `NFS.INI`) and rename it to its original name.

## Troubleshooting

| Symptom | Cause and fix |
|---|---|
| `NET-0009: TIMEOUT` when INPA / Tool32 starts | EDIABAS is set to ICOM, but no ICOM is connected or the ICOM is still reserved by ISTA+. Connect the ICOM (ignition on) and check that the **ICOM IP address** matches the one in the ESeries Link (with the Link running, the **Use &lt;address&gt;** button fixes it), or click **Offline**. If ISTA+ was used before, release the ICOM in the ESeries Link or unplug it for about 10 seconds. |
| ISTA+ misbehaves after switching to ISTA+ mode | Restart the computer so that every process and service starts with the clean environment. |
| `IFH-0009`, `IFH-0018` or other IFH errors, a tool hangs while connecting | The EDIABAS background processes (`ebas32.exe`, `ifhsrv32.exe`…) are stuck, typically after a tool was killed during communication. Click **Restart EDIABAS** on the interface card instead of restarting the computer; they start again with the next INPA / Tool32 / NCS Expert / WinKFP. |
| A tool still sees the old setting | Programs that were already running keep their old environment. Restart the program or the computer. |
| Warning about user variables | `EDIABAS_CONFIG_DIR` or the EDIABAS folder is also set among your **user** variables, which can override the system ones. Remove it by hand under *Environment Variables* → *User variables*. |

## Building from source

- Visual Studio 2026 (".NET desktop development" workload) or the .NET 10 SDK
- WPF, .NET 10, C#

```bash
git clone https://github.com/BimmerDock/ESeriesSwitch.git
cd ESeriesSwitch
dotnet build
```

Single-file, self-contained exe (the output goes to `bin\publish\ESeriesSwitch.exe`):

```bash
dotnet publish -p:PublishProfile=FolderProfile
```

In Visual Studio: right-click the project → **Publish…** → **FolderProfile** → **Publish**.
The app requires administrator rights, so start Visual Studio as administrator to debug it with F5.

## Disclaimer

> **Use this software entirely at your own risk.**
>
> This software is provided "as is", without warranty of any kind, express or implied. BimmerDock and the contributors accept **no liability whatsoever** for any direct or indirect damage, including damage to vehicles, control units (ECUs), diagnostic interfaces, computers, software installations or data, and including loss of data or downtime, arising from the use or misuse of this software.
>
> Diagnostic, coding and programming operations on vehicles can permanently damage control units if done incorrectly. This tool only changes Windows settings, but it is your responsibility to know what the diagnostic tools you run afterwards will do. Always make your own backups.

## Trademarks

This project is an independent, unofficial tool. It is **not affiliated with, endorsed, sponsored or supported by BMW AG** or any of its subsidiaries.
BMW, MINI, ISTA, INPA, WinKFP, NCS Expert, EDIABAS, ICOM and AOS are trademarks or product names of their respective owners. They are used here for identification purposes only.
This repository contains **no** BMW software, data files or other proprietary material.

## License

[MIT](LICENSE) © 2026 [BimmerDock](https://bimmerdock.com)

## Changelog

- **1.10.0**
  - **Two ISTA+ versions on one PC**: if the AOS and the Standalone version are both installed, the app finds them on any drive, shows their versions and switches between them in ISTA+ mode. Only the active version's shortcuts stay on the desktop (can be turned off). With one ISTA+ the window is unchanged.
- **1.9.2**
  - Switching is refused while ISTA+ or an E-series tool (INPA, Tool32, NCS Expert, WinKFP / NFS, Best/2, NCS Dummy, BMW Coding Tool, ESeries Studio) is running: the app names the programs to close. This applies to the window and the quick switch, in both directions.
- **1.9.1**
  - The ICOM hints point only to the ESeries Link (ITool Radar is no longer mentioned)
- **1.9.0**
  - **Restart EDIABAS** on the interface card: stops the stuck EDIABAS background processes (IFH errors such as IFH-0009 / IFH-0018) instead of a reboot; asks first if INPA, Tool32, NCS Expert, WinKFP, ISTA+ or the ESeries Studio is running
- **1.8.1**
  - Fixed: the interface card did not follow a change made by the ESeries Link (or another program) until *Refresh*, e.g. when EDIABAS was switched to ICOM after the Link asked. The card now follows the INI files themselves.
  - Log files (`C:\ProgramData\ESeriesSwitch\Logs`, **Log files** button), kept 30 days
  - Backups older than 30 days are removed at start (the newest 5 of every file are always kept)
- **1.8.0** (the new buttons need ESeries Link 0.4 or newer)
  - Reserve / Release button in the *ICOM in the ESeries Link* panel: the Link reserves or releases the ICOM
  - Switching to ISTA+ while the Link holds an ICOM offers to release it first (Yes: release, then switch; No: switch anyway; Cancel)
- **1.7.0**
  - Works together with the [ESeries Link](https://github.com/BimmerDock/ESeriesLink): the interface card shows the ICOMs it sees (reserved by you / by ISTA, battery), and the address of the ICOM reserved in the Link is one click away
  - Switching to ISTA+ warns while the ESeries Link still holds an ICOM (ISTA+ cannot use it until it is released)
  - Offline sets `LoadWin64` back to 0, the EDIABAS default (it used to stay 1 after ICOM / ENET)
  - The EDIABAS code is shared with the other BimmerDock apps ([BimmerDock.Common](https://github.com/BimmerDock/BimmerDock.Common)); an INI file is now held exclusively while it is changed, so two apps never overwrite each other
  - The ESeries Link shortcut is never suggested for hiding (it is needed in both modes, like ITool Radar)
- **1.6.0**
  - Second shortcut list: hide the F/G-series shortcuts (ISTA+, E-Sys) in E-series mode; a shortcut can only be in one list
  - Quick switch without opening the window: taskbar jump list, desktop shortcut with Ctrl+Alt+S, command-line arguments
  - Wide two-column layout with a one-column fallback; the window no longer grows and jumps when a list is expanded, and it can be resized
- **1.5.0**: optional *Desktop shortcuts* feature: hides the selected E-series shortcuts from the desktop while ISTA+ is active and puts them back in E-series mode, at their original icon positions
- **1.4.1**: fix: on small / scaled laptop screens the window no longer extends beyond the screen. It is capped to the screen height, keeps its title bar visible, and the content scrolls
- **1.4.0**
  - WinKFP / NFS support: `NFS.INI` `[INSTANZ]` automatically follows the EDIABAS interface, so NFS starts without an OPPS
  - NFS status on the interface card, with a *Sync* button when it does not match
- **1.3.0**
  - Interface selection extended: ICOM, ENET, K+DCAN and Offline
  - ICOM IP address (`Rplus.ini`), ENET address (`EDIABAS.INI`) and K+DCAN COM port (`obd.ini`) editable in the app, always read fresh from the INI files
  - `LoadWin64` set automatically with the interface (ICOM / ENET: 1, K+DCAN: 0), with a warning if it does not match
  - ENET connection choice: ENET cable (ports 6811 / 6801) or ICOM Next (ports 50161 / 50160)
  - Setup hints for each interface (ITool Radar reservation, 1 ms latency for K+DCAN)
  - Backups of the INI files always keep the original state, even when one action changes several lines
  - Rounded toggle buttons for the language and interface selection
- **1.2.1**: moved to the [BimmerDock](https://github.com/BimmerDock) organization, BimmerDock branding and website link in the app
- **1.2.0**: update notification when a newer release is available on GitHub
- **1.1.0**
  - English and Hungarian user interface with a language switcher
  - Automatic detection of the EDIABAS folder (`c:\ec-apps\ediabas\bin` or `C:\EDIABAS\BIN`)
  - Switching to ISTA+ removes every known EDIABAS entry from `PATH`
  - About dialog with license and disclaimer
- **1.0.1**: EDIABAS interface (ICOM / Offline) display and toggle
- **1.0.0**: first release, switching between the E-series tools and ISTA+

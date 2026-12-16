# Sims 2 Mod Organizer

**v0.6.0 Beta - BugFixes Update**

### New Features and Fixes
- **Merging Fixed (Compile Merge):**
- Fixed a private group collision (`0xFFFFFFFF`) that caused various CC items and objects to disappear during compilation (each package is now assigned a unique group via CRC24, with automatic updates to `3IDR`/`RCOL` references). 
- Packages are no longer split in half between `Merge1` and `Merge2`. 
- Behavior mods/scripts (`BHAV`, `TTAB`, `GLOB`, etc.), fences (`XFNC`), and lots are now preserved in their entirety within subfolders, following the profile's priority order. 
- **Folder Installation and Drag-and-Drop:**
- Added support for installing entire folders via **Install → Install Entire Folder...** or by dragging and dropping files/folders directly into the window (with an optional auto-enable feature). 
- **DBPF Reading and Flags:**
- Fixed false-positive "corrupted package" errors in small, padded indices, as well as false conflicts involving the `0xFFFFFFFF` group. 
- Added explanatory tooltips for flags (hover over: `Overrides`, `Overridden`, `Both`, `Redundant`, `Issue`). 
- **UI Improvements (all themes):**
- Added resizable divider bars between the **Mods**, **Files/Security**, and **Log** sections. 
- Fixed text clipping in the Settings menu (for *Execution Command* and *Size Limit (MB)* fields) and increased the width of the flags column. 
- **Extras in this version:**
- Animated, transparent splash screen (with a fix for Wine compatibility), a button for automatic updates via GitHub Releases, support for "Gear Lever" (`.zsync`) in the AppImage version, and update scripts included in the portable `.zip` archives.

------------------------------------------------------------------------------------------------------------------

Created, Designed, and Compiled by: **Vinícius Sales**

A mod organizer for **The Sims 2**, inspired by Mod Organizer 2. Built in C# / .NET 8 with Avalonia.  
Runs on **Windows**, **Linux**, and **macOS (in progress)**, available in **English** and **Portuguese (Brazil)**.

> Adaptation of **g0kur**’s **Sims 3 Mod Organizer** (GNU GPL v3) for The Sims 2 package format. Not an official app by g0kur.  
> Licensed under GNU GPL v3; see [NOTICE.md](NOTICE.md) for full credits.
> 
> **Warning:** The application has limited testing with the game. Please **back up your `Downloads` folder** before using the merge feature and report any issues.

---

## Features

**Mods & Profiles**
- Mod list featuring check/uncheck toggles, batch selection, search bar, and filters.
- **Priority** ordering (the lowest in the list / last loaded wins), with raise/lower priority controls.
- Independent **profiles** to quickly switch between different mod setups.
- Create empty mods, rename, delete, and open mod folders directly in your file manager.
- Mod file subfolders: create subfolders, move, delete, and navigate back.
- Open packages in **SimPE** and inspect mod info, contents, and conflict details.
- Image resource thumbnail previews; text, PNG, and DDS file previews directly inside the mod window.

**Installation**
- Supports installing `.package`, `.sims2pack`, `.zip`, `.rar`, and `.7z` files with custom mod naming.
- Batch installation of multiple files at once.

**Conflicts**
- **Fast check:** Compares resource indices across all enabled mods.
- **Detailed check:** Compares actual resource content; identical conflicting content is marked as "redundant" (gray icon).
- Highlights conflicts between different mods and within the same mod, listing which resources overwrite or lose.

**Merge Compilation**
- Combines enabled mod packages into a few large files (`MergeN.package`), keeping only the winning resource from each conflict.
- Outputs to `<game Documents folder>/Downloads/<build folder>` (e.g., `Documents/EA Games/The Sims 2 Legacy/Downloads`); configurable folder name and size limit (default 200 MB).
- Notifies you whenever a rebuild is required.

**Speed & Security**
- **Package Cache:** The first startup reads everything and caches results; subsequent launches load instantly (even with thousands of files), re-reading only new or modified files.
- **Auto-Scan:** Watches the mods folder in real-time; automatically updates the list when files are added, removed, or changed.
- **Security Tab:** Inventory tracking file names, sizes, and dates (never contents); detects new, changed, missing, and corrupted files, exports reports, and allows accepting the current state as a baseline reference.

**Game & Maintenance**
- Launch the game directly from the program (via executable path or custom command/arguments like Steam).
- Shortcuts to open game folders, Documents, Downloads, Neighborhoods, and organizer data.
- Game cache cleaner (broom button): clears `groups.cache`, `accessory.cache`, `Cache` folder, thumbnails, `Downloads/*.bin`, logs, and neighborhood caches.

**Appearance**
- Four themes, loaded by the **S2MOLibrary** (S2MOLibrary.dll): **Horizon** (light, default), **Aurelis** (dark), **Glassmorphism** (dark glass) and **Liquid Glass / Aurora** (light glass). Pick one in the first-run setup or in Settings.
- Customizable accent color.
- Vector icons drawn by the library (they follow the theme colors).

---

## How to Install

### Windows
**Installer:** Coming soon!  
**Portable Version:** Download the `.zip`, extract it, and execute `s2mo.exe` inside **Sims 2 Mod Organizer Windows/Binaries**.  
To update automatically later, either click the **Updates** button inside the app or run `Atualizar S2MO.bat` next to the `Binaries` folder.

On first launch, specify your game executable and Sims 2 Documents folder (e.g., `Documents\EA Games\The Sims 2 Legacy` or `The Sims 2 Ultimate Collection`) if they aren't auto-detected. No .NET runtime installation required.

### Linux
**AppImage** (Recommended):
1. Download the `.AppImage` from the [Releases](../../releases) page.
2. Make it executable and run:
   ```bash
   chmod +x Sims2ModOrganizer-*.AppImage
   ./Sims2ModOrganizer-*.AppImage
   ```
   The AppImage includes embedded `gh-releases-zsync` update metadata (`Sims2ModOrganizer-*-x86_64.AppImage.zsync`) for automatic updates via **Gear Lever**, **AppImageUpdate**, or the built-in **Updates** button.

**Linux Portable** (`.zip`):
Extract `Sims 2 Mod Organizer Linux Portable.zip` and run `./Binaries/s2mo`. You can update automatically at any time via the in-app **Updates** button or by running `./atualizar-s2mo.sh`.

**Cloning & Running from Source** (Requires [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0)):
```bash
git clone https://github.com/saleszitooo/Sims-2-Mod-Organizer
cd Sims-2-Mod-Organizer
dotnet run --project src/S2MO
```

For games played via Steam/Proton, the app attempts to locate the Documents folder automatically; if using Wine, specify `WINEPREFIX` in the settings.

### macOS
The macOS version is currently **in progress**. Requires **macOS 12 (Monterey) or newer**.

---

## Configuration

| Field | Description |
|-------|-------------|
| **Executable** | The game executable inside the `TSBin` installation folder (Legacy: `...\EP9\TSBin`; Ultimate: `...\SP9\TSBin`). |
| **Documents** | `Documents/EA Games/The Sims 2 Legacy`, `...The Sims 2 Ultimate Collection`, or `...The Sims 2`. Auto-detected when possible. |
| **SimPE** | `SimPe.exe`, optional (runs via Wine on Linux/macOS). |
| **Launch Command** | Optional; replaces the game executable above. Example: `steam://rungameid/3314070`. |
| **WINEPREFIX** | Optional, for Linux/macOS users running Windows tools. |

Organizer data is stored in `%LOCALAPPDATA%\Sims2ModOrganizer` (Windows), `~/.local/share/Sims2ModOrganizer` (Linux), or `~/Library/Application Support/Sims2ModOrganizer` (macOS). Each subfolder under `Mods/` represents an individual mod.  
You can use a custom data directory via `--data-dir PATH` or the `S2MO_HOME` environment variable.

---

## What's New in v0.5.0 Beta - themes Update

- **Animated Transparent Splash Screen:** Added an SKlauncher-inspired frameless, 100% transparent splash screen (`0.0s–3.05s` choreography with `cubic-bezier(0.22, 1, 0.36, 1)` slide/mask reveal) that preloads the package cache and mod list in the background before opening the main window, including a `WS_EX_LAYERED` (`UpdateLayeredWindow`) path for transparent rendering under Wine/non-composited Win32 setups.
- **Dynamic Version Sync:** Splash screen, main window, About dialog, `--version`, and updater read version metadata dynamically from the assembly.
- **Themes & Visual Refresh (`S2MOLibrary`):** Added the Plumbob `S2MO` icon to the theme header bar while keeping the classic icon in the About dialog and taskbar; updated About/Credits and copyright details.
- **Automatic Updates (`saleszitooo/Sims-2-Mod-Organizer`):**
  - Added an **Updates** button in the main toolbar (all themes) that checks GitHub Releases and downloads/applies updates automatically for AppImage, Windows Portable, and Linux Portable.
  - Added `gh-releases-zsync` update metadata and `.zsync` generation to AppImage builds for **Gear Lever** and **AppImageUpdate**.
  - Bundled standalone portable updater scripts (`Atualizar S2MO.bat` for Windows, `atualizar-s2mo.sh` for Linux) inside the portable `.zip` packages.
- **Bug Fixes & Stability:**
  - Fixed missing Avalonia 11 namespace imports (`FlyoutBase`, `TextElement`) in `S2MOLibrary`.
  - Fixed nullable selection handling (`CS8604`/`CS8602` warnings) in `MainWindow` and unsubscribed the log event listener on window close to avoid leaks when switching themes or languages.
  - Fixed preview bitmap disposal in `ModWindow` and `ThumbnailWindow`, and added bounds guards for package conflict rows and malformed DBPF resource offsets/sizes.
  - Fixed AppDir file permissions for multi-user AppImage execution and eliminated the Wine splash black-bar rendering artifact.

---

## Credits

- **Created, Designed, and Compiled by:** Vinícius Sales
- **Sims 3 Mod Organizer** — g0kur (Base & Inspiration; GPL v3)
- **SimPE** (Ambertation / Quaxi) & DBPF format documentation via SimsWiki.
- **Mod Organizer / MO2 team** (Tannin and contributors) for UI inspiration.
- Libraries: [Avalonia](https://avaloniaui.net/) (MIT), [SharpCompress](https://github.com/adamhathcock/sharpcompress) (MIT).

---

## License

GNU General Public License v3 or later — see [LICENSE](LICENSE).

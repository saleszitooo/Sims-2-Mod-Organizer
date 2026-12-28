# Sims 2 Mod Organizer

Created, Designed, and Compiled by: **Vinícius Sales**

A mod organizer for **The Sims 2**, inspired by Mod Organizer 2. Built in C# / .NET 8 with Avalonia.  
Runs on **Windows**, **Linux**, and **macOS**, available in **all 22 official languages of The Sims 2** (with US/UK English and Brazilian/European Portuguese variants, including Right-to-Left layout for Hebrew).

- **Discord (Bug Reports & Community):** https://discord.gg/gpkTy26yNe (also accessible directly via the **"Report a Bug on Discord"** button inside the app)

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
- Supports installing `.package`, `.sims2pack`, `.zip`, `.rar`, and `.7z` files, entire **mod folders**, or **drag-and-drop** onto the main window with custom mod naming and optional auto-enable.
- Batch installation preserving subfolder structure.

**Conflicts**
- **Fast check:** Compares resource indices across all enabled mods.
- **Detailed check:** Compares actual resource content; identical conflicting content is marked as "redundant" (gray icon).
- Highlights conflicts between different mods and within the same mod, listing which resources overwrite or lose.

**Merge Compilation**
- Combines enabled CC, CAS, objects, and mods into merged packages (`Merge0001.package`, `Merge0002.package`...) directly in the build folder (DBPF `1.2` / Index `7.2`, preserving raw resource bytes untouched via CC-Merger-style behavior and keeping only the winning resource from each conflict).
- Remaps Sims 2 private `0xFFFFFFFF` groups via CRC24 (`0x7F000000`) cleanly, keeps special packages that require priority/loose loading (`XNGB`, `XFNC`, `XROF`, `NGBH`, `LTXT`, `UI`) inside `00_Preserved`, and caps each chunk at `2500` entries safely for the 32-bit engine.
- Outputs to `<game Documents folder>/Downloads/<build folder>` (e.g., `Documents/EA Games/The Sims 2 Legacy/Downloads`); configurable folder name and size limit (default 200 MB).
- Notifies you whenever a rebuild is required.

**Speed & Security**
- **Package Cache:** The first startup reads everything and caches results; subsequent launches load instantly (even with thousands of files), re-reading only new or modified files.
- **Auto-Scan:** Watches the mods folder in real-time; automatically updates the list when files are added, removed, or changed.
- **Security Tab:** Inventory tracking file names, sizes, and dates (never contents); detects new, changed, missing, and corrupted files, exports reports, and allows accepting the current state as a baseline reference.

**Game & Maintenance**
- Launch the game directly from the program (via executable path or custom command/arguments like Steam).
- Shortcuts to open game folders, Documents, Downloads, Neighborhoods, organizer data, and report bugs directly on Discord.
- Game cache cleaner (broom button): clears `groups.cache`, `accessory.cache`, `Cache` folder, thumbnails, `Downloads/*.bin`, logs, and neighborhood caches.

**Appearance & Languages**
- Four themes, loaded by the **S2MOLibrary** (S2MOLibrary.dll): **Horizon** (light, default), **Aurelis** (dark), **Glassmorphism** (dark glass) and **Liquid Glass / Aurora** (light glass). Pick one in the first-run setup or in Settings.
- Customizable accent color.
- Vector icons drawn by the library (they follow the theme colors).
- Interface available in all 22 official Sims 2 languages with automatic OS detection, RTL support for Hebrew, and automatic missing-font protection (falling back to readable ASCII names instead of blank boxes when CJK/non-Latin fonts are missing).

---

## How to Install

### Windows
**Installer:** Coming soon!  
**Portable Version:** Download the `.zip`, extract it, and execute `s2mo.exe` inside **Sims 2 Mod Organizer Windows/Binaries**.  
Updates are checked automatically over the internet directly against GitHub Releases (on startup or via the **Updates** button) — no standalone `.bat` updater scripts needed.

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
Extract `Sims 2 Mod Organizer Linux Portable.zip` and run `./Binaries/s2mo` inside **Sims 2 Mod Organizer Linux Portable**. The app checks GitHub Releases over the internet automatically on startup and via the **Updates** button (no standalone updater scripts needed).

**Cloning & Running from Source** (Requires [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0)):
```bash
git clone https://github.com/saleszitooo/Sims-2-Mod-Organizer
cd Sims-2-Mod-Organizer
dotnet run --project src/S2MO
```

For games played via Steam/Proton, the app attempts to locate the Documents folder automatically; if using Wine, specify `WINEPREFIX` in the settings.  
> **Tip on CJK languages (Linux):** If Japanese, Korean, or Chinese fonts (such as `noto-fonts-cjk`) are not installed on your distro, S2MO automatically displays readable English names (`Japanese`, `Korean`, `Chinese (Simplified)`, `Chinese (Traditional)`) in the language selector instead of `▯▯▯` boxes and warns before applying an unsupported font.

### macOS
Requires **macOS 12 (Monterey) or newer** (`osx-x64` Intel / VMs or `osx-arm64` Apple Silicon).
1. Download `Sims 2 Mod Organizer - MacOS Version.zip` from the [Releases](../../releases) page — it contains both builds inside (**Sims 2 Mod Organizer macOS For Intel Processors** for Intel Macs / x86_64 VMs, and **Sims 2 Mod Organizer macOS For Apple Processors** for Apple Silicon M-series).
2. Extract it, choose the folder for your Mac's processor (Intel or Apple Silicon), and drag `Sims 2 Mod Organizer.app` to **Applications** (or your preferred writable folder).
3. On first launch (unsigned build), right-click the `.app` and choose **Open**, or run in Terminal:
   ```bash
   xattr -cr "Sims 2 Mod Organizer.app"
   ```
   Updates are checked automatically over the internet directly against GitHub Releases once the `.app` is moved out of Downloads (App Translocation).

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

## New Features & Fixes — v0.10.0 - More BugFixes, MacOS Compatibility Fixes And More Languages Update

- **Script-Free Direct Internet Updates:** Checks GitHub Releases (`saleszitooo/Sims-2-Mod-Organizer`) directly over the internet on startup (`AutoCheckUpdates`, configurable in Settings with **Update Now / Later / Skip Version** options) and performs in-place updates across Windows Portable, Linux AppImage, Linux Portable, and macOS `.app` bundles without standalone `.bat`/`.sh`/`.command` scripts.
- **All 22 Sims 2 Languages Supported + Missing-Font Protection:** Added full UI localization for all 22 official Sims 2 languages (including US/UK English, Brazilian/European Portuguese, and RTL Hebrew), automatic OS locale detection (including macOS `AppleLocale`), automatic Avalonia `FontManager` glyph checks so missing CJK/non-Latin fonts show clean ASCII fallback names instead of `▯▯▯` boxes, and a confirmation warning before switching to an unsupported script.
- **macOS Compatibility Fixes:** Fixed `.app` bundle path detection (`ExecutableExists`), trailing-slash folder lookups (`GameFolderOf`), flexible `.app`/binary picking (`PathRow`), App Translocation detection before updating, native `ditto` + `xattr -cr` bundle replacement, universal CJK/Thai/Hebrew/Greek font fallback in the Splash screen, and automatic CrossOver/Whisky `WINEPREFIX` inference.
- **Code & UI Bugfixes:** Fixed `LaunchCommand` protocol URIs (e.g. `steam://rungameid/3314070`) launching via the OS URL handler, added primary button styling and screen fitting/RTL across dialogs (`Dialogs`, `ProfileWindow`, etc.), validated `BuildFolderName` against invalid paths (`Profiles.IsValidName`), guaranteed temporary install folder cleanup (`try/finally`), fixed preview bitmap disposal in `ModWindow`, and reset deleted subfolder paths cleanly.

### New Features & Fixes — v0.9.0 - MacOS, Bugfixes And New Features Update
- **Native macOS Builds & Integration:** Official `.app` bundles (`osx-x64` Intel / VMs and `osx-arm64` Apple Silicon), auto-detection for Aspyr Super Collection, CrossOver, and Whisky, macOS VM software rendering detection, and in-app updates.
- **Report a Bug on Discord:** Added a **"Report a Bug on Discord"** / **"Reportar Bug no Discord"** button (`https://discord.gg/gpkTy26yNe`) to the main toolbar, About dialog, and What's New popup.
- **Automatic Post-Update What's New Dialog (EN & PT-BR):** Automatically opens after an update showing **Added** and **Fixed** highlights in English and Portuguese.
- **UI & Stability Fixes:** Primary button styling in Startup/Settings/Install dialogs, screen-bounds fitting on Mod/Thumbnail/About windows, Left/Right navigation in Thumbnail Viewer, trimmed long version labels on Aurelis, responsive Glass toolbar spacing, SimPE root package picking, collision guards when moving files, and safer folder-watcher reloads.

### New Features & Fixes — v0.8.0 - CC Merger bugfixes update
- **CC Merger Overhaul (DBPF 1.2):** Rewrote the merge pipeline based on `CC-Merger 1.4.1` behavior so CAS, objects, recolors, floors, walls, and mods merge cleanly while keeping raw payloads intact.
- **Clean Output & Safety Cap:** Outputs `Merge0001.package`, `Merge0002.package`... cleanly inside `ModBuilds`, removes stale numbered subfolders, matches `GroupHash` (`0x7F000000 | CRC24`) bit-for-bit, and enforces a `2500`-entry per-package safety cap for the 32-bit Sims 2 engine.
- **Splitter & Table Improvements:** Prevented the bottom Log divider from getting stuck behind the footer across all themes and improved `ModWindow` column resizing and horizontal scrolling.

### New Features & Fixes — v0.7.0
**Merging & Gameplay**
- Fixed a bug where objects and Scenegraphs in the private group (`0xFFFFFFFF`) would break during merging, resulting in yellow placeholder (`+Y`) boxes in-game.
- Added automatic preservation for neighborhood decorations/skyboxes (`XNGB`), objects with scripts/behaviors (`BHAV`/`OBJf`/`TTAB`), floors (`XFLR`), and roofs (`XROF`).
- Fixed an issue that caused the creation of hundreds of unnecessary subfolders (`00001`..`00313`) within `Downloads/ModBuilds`; preserved and merged packages are now organized efficiently and in the correct order of priority.
- Added automatic detection to prompt for a recompile when updating to this version.

**Interface**
- Fixed the divider above the Log panel across all themes, ensuring it no longer gets stuck or obscured by the bottom bar when dragged downward.
- Enabled column resizing and horizontal scrolling for the content and conflict tables in the Mod window; also added an adjustable divider and tooltips that display full names.

---

## License

GNU General Public License v3 or later — see [LICENSE](LICENSE).

---

## Credits

- **Created, Designed, and Compiled by:** Vinícius Sales
- **Sims 3 Mod Organizer** — g0kur (Base & Inspiration; GPL v3)
- **SimPE** (Ambertation / Quaxi) & DBPF format documentation via SimsWiki.
- **S2MOLibrary Themes DLL** - Vinicius Sales
- **Mod Organizer / MO2 team** (Tannin and contributors) for UI inspiration.
- Libraries: [Avalonia](https://avaloniaui.net/) (MIT), [SharpCompress](https://github.com/adamhathcock/sharpcompress) (MIT).

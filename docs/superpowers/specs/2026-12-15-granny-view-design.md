# Granny View — Design

Date: 2026-12-15
Status: Draft, with the user's decisions included. Awaiting final approval.

## 1. Intent

Granny View is a small Windows desktop app for copying photos from an SD card or a camera to the computer. It's meant for a non-technical person. They plug in the card, a bright summer-themed window pops up showing the photos not copied yet (all selected), they untick any they don't want, and press one big **"Sync X photos"** button. They never need to open File Explorer.

**What success looks like:** the user plugs in a card, sees only the new photos, and has them in `Pictures\<today's date>` after one click. There are no error dialogs full of jargon, and no photo is ever lost or duplicated.

## 2. Goals, non-goals, anti-goals

**Goals**
- Detect SD cards (removable drives) and cameras/phones connected over USB (MTP/PTP devices).
- Show only photos that haven't been imported before, as a thumbnail grid with every photo selected by default.
- Let the user deselect or re-select photos by clicking, or by right-clicking and choosing **Select / Unselect / Edit**.
- **Edit screen:** basic adjustments with a live preview. Buttons: **Discard / Save copy / Save**.
- **Sync:** the screen behind blurs and a friendly progress overlay shows the details.
- Hebrew (right-to-left) and English, switchable.
- A **Settings** screen (gear icon) for changing the app's behavior, including the sync folder.
- Summer look: warm, simple and inviting, with big touch targets.

**Non-goals (v1)**
- Videos. Photos only (JPEG, HEIC, PNG and common RAW formats where Windows can decode them). *My call. Easy to add later through the same import service.*
- Deleting photos from the card after syncing. *My call. It's risky for the intended user.*
- Cloud sync, albums, face recognition, or browsing photos already imported.
- Cropping, filters, red-eye and other advanced editing.
- macOS/Linux.

**Anti-goals (failure even if it "works")**
- Any path that writes to or deletes from the card or camera.
- Overwriting an existing file in the Pictures folder.
- Showing photos that were already copied as "new" again the next time the card is plugged in.
- A UI that needs explanation: technical wording, small buttons, or multi-step wizards.

## 3. Constraints

- Windows 10 (19041+) and Windows 11.
- Commits in https://github.com/adirel/granny-view are authored only by `adirel`, with no co-author trailers.
- The repo is public: no personal photos, test images of real people, or machine-specific settings get committed.

## 4. Approaches considered

| Option | Summary | Trade-off |
|---|---|---|
| **A. C# / .NET + WinUI 3** (chosen) | Native Windows app. Uses the Windows photo-import service (`Windows.Media.Import`) and Win2D for editing. | Windows-only (fine). The import service has quirks with some cameras, so a fallback is needed for SD cards. |
| B. C# / .NET + WPF | Same import service, older UI framework. | Dated look needs heavy restyling. Real-time editing needs SkiaSharp. |
| C. Electron / Tauri | Web UI. The easiest way to get a polished look and right-to-left support. | Cameras need native glue code. Large install. Editing performance takes more work. |

**Chosen: A** (the user's choice). It gets SD card and camera support plus "what's new" tracking from Windows itself, and the smoothest live editing.

## 5. Technology stack

- **.NET 10 (LTS), C#**, **WinUI 3 / Windows App SDK** (latest stable 1.x).
- **MVVM** with `CommunityToolkit.Mvvm`.
- **Windows.Media.Import** (`PhotoImportManager`, `PhotoImportSource`, `PhotoImportSession`) for discovery, thumbnails, "new item" selection, and copying.
- **Win2D** (`Microsoft.Graphics.Win2D`) for the live edit preview and for rendering the saved edit.
- **DeviceWatcher** (`Windows.Devices.Enumeration`) for plug-in detection.
- **H.NotifyIcon.WinUI** (or similar) for the system tray icon.
- **Packaging: MSIX** (single-project MSIX). This gives package identity for startup tasks and clean install/uninstall. The user installs it in person on Granny's PC, with a self-signed certificate trusted once during that install. **No auto-update:** new versions are installed by hand from the GitHub release (the user's decision). Unpackaged is the fallback if MSIX causes trouble.
- **Tests:** xUnit for view-models and services. Hardware is hidden behind interfaces so the logic is testable without a card.

## 6. How it works

### 6.1 Running in the background
- Starts on sign-in (MSIX `StartupTask`, toggleable in Settings) and lives in the **system tray**, with no window.
- Tray menu: *Open*, *Settings*, *Exit*.
- Single instance: launching the app again brings the existing window forward.

### 6.2 Detecting a card or camera
- A `DeviceWatcher` watches for portable devices and removable drives. When one is added, the app waits about 2 seconds for it to settle, then calls `PhotoImportManager.FindAllSourcesAsync()` and matches the new source.
- If several sources appear at once (a camera that exposes two card slots), each is processed in turn and the grid shows them together, grouped by source name.
- **Fallback:** if the import service reports no source but a removable drive with a `DCIM` folder appeared, the app scans that folder directly (see 6.4 for how "new" works in that case).
- If the found items contain **no new photos**, the app shows only a short tray notification ("No new photos on SD card") and opens no window.

### 6.3 Main screen (photo grid)
```
┌──────────────────────────────────────────────────────┐
│  ☀ Granny View          SD Card "Canon EOS"     ⚙    │
├──────────────────────────────────────────────────────┤
│  ┌───┐ ┌───┐ ┌───┐ ┌───┐ ┌───┐ ┌───┐                 │
│  │ ✔ │ │ ✔ │ │   │ │ ✔ │ │ ✔ │ │ ✔ │   (thumbnails)  │
│  └───┘ └───┘ └───┘ └───┘ └───┘ └───┘                 │
│  ┌───┐ ┌───┐ ┌───┐ …                                 │
│                                                      │
│  [Select all]  [Unselect all]                        │
├──────────────────────────────────────────────────────┤
│              [  🌴  Sync 42 photos  ]                │
└──────────────────────────────────────────────────────┘
```
- `GridView` with **virtualization and incremental loading**. Thumbnails come from `PhotoImportItem.Thumbnail` (or `StorageFile.GetThumbnailAsync` in the fallback), loaded only for visible tiles, at about 200 px. The full image is never loaded for the grid.
- **Click** a tile to toggle it. Selected tiles show a large check badge and a warm border; unselected ones are dimmed.
- **Right-click** (and long-press) opens a menu: **Select**, **Unselect**, **Edit**. Select and Unselect show only the one that applies.
- Edited photos show a small ✏ badge.
- The bottom button reads "Sync **X** photos" and updates live. It's disabled at 0.
- The ⚙ icon in the header opens Settings.
- **Order:** photos are sorted by **date taken, newest first**, so the newest ones are always at the top (the user's decision). The grid is split by shooting day, with a small header per day such as "Tuesday, 12 December 2026". *The day headers are my call.* If a photo has no EXIF date, the file's date is used.

### 6.4 What counts as "new"
- **Our own history is the single source of truth.** *My call.* A local **SQLite** database (`%LocalAppData%\GrannyView\imports.db`) stores a key for each photo the app has handled: *file name + size*. (Originally name + size + date; the date was dropped during the build because the import service and the folder scan report dates differently and file times shift with daylight saving.) A content hash is not used because reading every file over USB is slow.
- The import service is called with `FindItemsAsync(OnlyImages, SelectAll)`, so Windows' own "already imported" record is ignored. The found items are then filtered against our database. The fallback folder scan uses the same filter. This keeps both paths consistent, and it makes "Forget import history" in Settings actually work.
- Rows are written **only after a successful copy**. Photos the user unticks are not recorded, so they **show up again** (selected by default) every time the card is inserted, until they're copied or deleted from the card (the user's decision). The newest-first sort keeps fresh photos at the top, above these older ones.

### 6.5 Edit screen
```
┌──────────────────────────────────────────────────────┐
│  ← Back                                              │
│  ┌──────────────────────────────┐  Brightness ──●── │
│  │                              │  Contrast   ──●── │
│  │        live preview          │  Saturation ──●── │
│  │                              │  Warmth     ──●── │
│  └──────────────────────────────┘  Exposure   ──●── │
│                                    ↺ Rotate  ↻       │
│                                    [Reset]           │
│      [Discard]     [Save copy]     [Save]            │
└──────────────────────────────────────────────────────┘
```
- Adjustments: **brightness, contrast, saturation, warmth (temperature), exposure, rotate 90°**. Each slider has a reset-to-center double-click, plus one **Reset** button.
- The preview uses a Win2D `CanvasControl` with an effect chain (`ExposureEffect`, `ContrastEffect`, `SaturationEffect`, `TemperatureAndTintEffect`, and brightness via `ColorMatrixEffect`). It renders from a downscaled source (about 2,000 px on the long edge) for real-time feedback.
- **The card is never written to.** An edit is stored as a recipe (a small set of numbers) attached to the photo in memory. It's applied when the photo is synced:
  - **Save:** only the edited version is written to the sync folder (same file name).
  - **Save copy:** both the original and the edited version are written. The edited one is named `<name>_edited.jpg`.
  - **Discard:** throws away changes and returns to the grid.
  - **Non-JPEG originals** (HEIC, PNG, RAW): only **Save copy** is offered, and **Save** is hidden. The original is always kept and the edit is added as `<name>_edited.jpg`, so no image data is ever thrown away. *My call.*
- Editing a photo also selects it. If the user unselects an edited photo, the edit is kept until the window closes.
- Saving an edit renders at full resolution through Win2D and writes a JPEG (quality 92), keeping the EXIF date taken and camera metadata (copied with `BitmapEncoder` property sets). *My call.*

### 6.6 Sync
- Destination: `<SyncFolder>\<yyyy-MM-dd>`, with today's date at the moment Sync is pressed. `SyncFolder` defaults to the user's **Pictures** library folder (`KnownFolders.PicturesLibrary` save folder). If the folder already exists (a second sync on the same day), files go into it.
- Copying is done by the import service: `session.DestinationFolder` is set to the dated folder, `SubfolderCreationMode = DoNotCreateSubfolders`, then `ImportItemsAsync()`. Afterwards, edits are rendered for the edited items (replacing the copied original for **Save**, or adding the `_edited` file for **Save copy**).
- **Name clashes:** an existing file is never overwritten. A suffix is added: `IMG_0001 (2).jpg`.
- **Overlay:** the main screen blurs (an acrylic/blur layer over the content) with a centered card showing:
  - a sun-themed progress bar
  - "Copying 12 of 42"
  - the current file's thumbnail and name
  - MB copied / total and a rough time remaining
  - a **Cancel** button (stops after the current file; what was already copied stays and is recorded as imported)
- **Done:** "42 photos saved ☀" with **Open folder** and **Close** buttons. The app then returns to the tray.
- **Card removed mid-sync:** stop, keep what's done, and show a friendly message listing how many photos were saved.
- **Errors** (disk full, unreadable file): skip that file, continue, and list the skipped files at the end in plain language.

### 6.7 Settings screen (⚙)
| Setting | Default |
|---|---|
| Sync folder (Browse… button) | User's Pictures folder |
| Language | Hebrew / English (default follows Windows language, otherwise Hebrew) |
| Start with Windows | On |
| Open automatically when a card is connected | On (off = tray notification only, click to open) |
| Ask before syncing / sync automatically | Ask (auto mode syncs all new photos without showing the grid) *My call, can be dropped* |
| Show "Sync complete" message | On |
| "Forget import history" (with confirmation) | — |

Settings are stored as JSON in `%LocalAppData%\GrannyView\settings.json` (or `ApplicationData.LocalSettings` when packaged).

### 6.8 Language and right-to-left
- Strings live in `.resw` resource files (`Strings/he-IL`, `Strings/en-US`). Both are complete; no hard-coded UI text.
- Switching language sets `ApplicationLanguages.PrimaryLanguageOverride` and the root `FlowDirection` (RightToLeft for Hebrew), then reloads the window. No app restart.
- Numbers in "Sync 42 photos" use proper Hebrew pluralization: "סנכרן תמונה אחת" vs. "סנכרן 42 תמונות".
- The font is Segoe UI Variable, with Hebrew coverage through the Windows fallback (Segoe UI / Arial Hebrew). *Rubik (open license) can be bundled for a rounder summer feel.*

### 6.9 Summer look
- Palette: sand/cream background (`#FFF6E5`), sunny yellow accents (`#FFC93C`), coral for the main button (`#FF7A59`), sea turquoise for selection (`#2EC4B6`), dark text (`#2B2B2B`) at accessible contrast.
- Rounded corners (12–16 px), soft shadows, large text (16 px minimum), a main button at least 56 px tall.
- Small touches: a sun icon in the header, a wave-shaped progress bar, a palm tree on the Sync button. Kept tasteful and not cluttered.
- Light theme only in v1. *My call.*

## 7. Project structure

```
granny-view/
  GrannyView.sln
  src/GrannyView/                 WinUI 3 app (MSIX single-project)
    App.xaml(.cs)                 tray, single instance, startup
    Views/                        MainWindow, PhotoGridPage, EditPage, SettingsPage, SyncOverlay
    ViewModels/                   MVVM view-models
    Services/
      DeviceWatcherService        plug-in detection
      ImportSourceService         Windows.Media.Import wrapper (IImportSource)
      FolderScanSource            fallback DCIM scanner (IImportSource)
      ImportHistory               SQLite history (Microsoft.Data.Sqlite)
      SyncService                 copy + edit rendering + naming rules
      EditRenderer                Win2D effect chain (preview + full-res)
      SettingsService, LocalizationService
    Strings/he-IL, Strings/en-US
    Assets/                       icons, illustrations
  tests/GrannyView.Tests/         xUnit
  docs/superpowers/specs/         this document
```

## 8. Repository and documentation

The repo should be well documented and show its current status at a glance.

- **README.md** (English, with a short Hebrew section) containing:
  - **A personal note near the top:** this program was made with love for our granny, to help her sync photos from her trips. ❤️ (Written warmly, in the user's words. The user can adjust the exact wording.)
  - **Status badges** (shields.io) under the title: project status (e.g. `status: in development` → `beta` → `stable`), latest release version, build (GitHub Actions), platform (`Windows 10 | 11`), .NET version, languages (`Hebrew | English`), and license.
  - Screenshots of the main grid, the edit screen and the sync overlay (added once the UI exists).
  - What it does, how to install, how to use (three steps with pictures), and how to build from source.
  - A **Roadmap / Status** checklist of features (✅ done / 🚧 in progress / ⏳ planned), kept up to date as work lands.
- **CHANGELOG.md** (Keep a Changelog format).
- **docs/**: this design, the implementation plan, and a short `ARCHITECTURE.md` (the services and how a sync flows).
- **Git tags and GitHub Releases:** semantic version tags (`v0.1.0`, …), with pre-release labels while in development (`v0.1.0-alpha`). Each release attaches the installer and its changelog section.
- **GitHub repo topics:** `windows`, `winui3`, `photo-import`, `sd-card`, `hebrew`, `rtl`, `dotnet`.
- **GitHub Actions:** build and run tests on each push, which drives the build badge.
- **LICENSE:** MIT. *My call.*
- All commits are authored by `adirel` only, with no co-author trailers.

## 9. Testing

- **Unit:** naming/conflict rules, dated-folder path, "new" detection against the history DB, selection counts, settings round-trip, Hebrew plural strings, and edit recipe → effect parameters. All of this works against fake `IImportSource` implementations.
- **Manual checklist:** a real SD card in a reader, a USB camera (MTP), a phone, re-inserting the same card (nothing new), removing the card mid-sync, a full disk, both languages, and right-to-left layout.

## 10. Open items for the builder

- Confirm early (a spike) that `PhotoImportManager` works from the packaged WinUI 3 app on this machine, with a real card and a real camera.
- **Devices that must work in v1 (the user's decision):** an SD card in a card reader **and** a camera connected by USB. Test both with the real hardware early. Phones are nice to have.
- Write a short `docs/INSTALL.md` for the in-person install: trust the certificate, install the MSIX, check that it starts with Windows.

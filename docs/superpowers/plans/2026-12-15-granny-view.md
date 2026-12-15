# Granny View Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Windows tray app that notices an SD card or USB camera being plugged in. It shows the new photos in a summer-themed Hebrew/English grid and copies the selected ones to `<SyncFolder>\yyyy-MM-dd`, with optional basic edits.

**Architecture:** All logic that can be tested without hardware or UI lives in `GrannyView.Core`: naming, history, catalog and ordering, settings, plural rules, edit recipes, the folder-scan source, and the sync orchestration. It is unit tested with xUnit. `GrannyView` is the packaged WinUI 3 app. It holds the views, the tray, device detection, the `Windows.Media.Import` source and the Win2D renderer, and talks to Core through `IImportSource` and `IEditRenderer`.

**Tech Stack:** .NET 10 (SDK 10.0.101 installed), C#, WinUI 3 / Windows App SDK (latest stable 1.x), single-project MSIX, CommunityToolkit.Mvvm, Microsoft.Data.Sqlite, MetadataExtractor (EXIF), Microsoft.Graphics.Win2D, H.NotifyIcon.WinUI, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-15-granny-view-design.md`

## Global Constraints

- Target `net10.0-windows10.0.19041.0`, minimum Windows 10 19041. x64.
- Every commit is authored by `adirel <adir@quickode.com>`. **No `Co-Authored-By` or other trailers** in any commit message.
- The repo is public: never commit photos of people, personal settings, certificates (`*.pfx`) or `imports.db`. `.gitignore` covers these.
- The card or camera is **never written to or deleted from**.
- An existing file in the sync folder is **never overwritten**. Clashes get ` (2)`, ` (3)`… before the extension.
- Destination: `<SyncFolder>\<yyyy-MM-dd>` (today's date when Sync is pressed). `SyncFolder` defaults to the user's Pictures folder.
- "New" means not in our SQLite history (`%LocalAppData%\GrannyView\imports.db`, key = file name + size + date taken (or last-write time)). Rows are written only after a successful copy. Unticked photos appear again next time, **selected by default**.
- Grid order: date taken, newest first, grouped by shooting day, newest day first.
- Photos only: `.jpg .jpeg .heic .heif .png .cr2 .cr3 .nef .arw .dng .orf .rw2 .raf`.
- Edited output is always JPEG at quality 92, with EXIF kept. Non-JPEG originals only offer **Save copy**. Copy name: `<name>_edited.jpg`.
- No hard-coded UI text: every string is in `Strings/he-IL/Resources.resw` and `Strings/en-US/Resources.resw`.
- Palette: background `#FFF6E5`, accent `#FFC93C`, main button `#FF7A59`, selection `#2EC4B6`, text `#2B2B2B`. Corner radius 12–16 px, body text ≥ 16 px, Sync button ≥ 56 px tall. Light theme only.
- README "Roadmap / Status" checklist: flip the feature's line to ✅ in the same commit that finishes it.

## Review Focus

1. **Same file name in two DCIM folders** (`100CANON\IMG_0001.JPG` and `101CANON\IMG_0001.JPG`): both are shown, both are copied, and the second becomes `IMG_0001 (2).JPG`. *Task 7 test `Sync_SameNameTwice_BothSaved`.*
2. **A photo with no EXIF date or broken EXIF:** it falls back to the file's last-write time, with no crash, and still sorts correctly. *Task 6 test `Scan_NoExif_UsesLastWriteTime`.*
3. **Card pulled out mid-sync:** stop, keep and record what was copied, and report `SourceLost` with the saved count. *Task 7 test `Sync_SourceDisconnects_KeepsDoneAndReports`.*
4. **Sync folder missing** (for example the setting points to a drive that's gone): it is created if the parent exists. Otherwise the sync fails before copying anything, with `DestinationUnavailable`. *Task 7 test `Sync_DestinationRootUnavailable_FailsBeforeCopy`.*
5. **Second sync on the same day:** it reuses the same day folder and overwrites nothing. *Task 1 test `UniquePath_ExistingFiles_AddsNextSuffix` and Task 7 test `Sync_SameDayTwice_ReusesFolderNoOverwrite`.*

---

## File Structure

```
GrannyView.sln
.gitignore  LICENSE  README.md  CHANGELOG.md
.github/workflows/build.yml
docs/ARCHITECTURE.md  docs/INSTALL.md
src/GrannyView.Core/                      class library, no WinUI
  GrannyView.Core.csproj
  Naming/DestinationPlanner.cs            day folder + unique file names
  History/PhotoKey.cs  History/ImportHistory.cs
  Photos/PhotoItem.cs  Photos/PhotoCatalog.cs  Photos/PhotoDayGroup.cs  Photos/PhotoFormats.cs
  Settings/AppSettings.cs  Settings/SettingsService.cs
  Text/PluralRules.cs
  Editing/EditRecipe.cs  Editing/EffectParameters.cs  Editing/EditOutputs.cs  Editing/IEditRenderer.cs
  Sources/IImportSource.cs  Sources/FolderScanSource.cs  Sources/ExifDateReader.cs  Sources/SourceDisconnectedException.cs
  Sync/SyncService.cs  Sync/SyncModels.cs
src/GrannyView/                           WinUI 3 app, single-project MSIX
  GrannyView.csproj  Package.appxmanifest  app.manifest
  App.xaml(.cs)                           single instance, tray, startup, wiring
  Themes/Summer.xaml                      palette + styles
  Services/LocalizationService.cs  Services/StartupService.cs
  Services/DeviceMonitor.cs  Services/SourceResolver.cs
  Services/WindowsImportSource.cs  Services/Win2DEditRenderer.cs
  ViewModels/MainViewModel.cs  ViewModels/EditViewModel.cs  ViewModels/SettingsViewModel.cs  ViewModels/SyncViewModel.cs
  Views/MainWindow.xaml  Views/PhotoGridPage.xaml  Views/EditPage.xaml  Views/SettingsPage.xaml  Views/SyncOverlay.xaml
  Strings/he-IL/Resources.resw  Strings/en-US/Resources.resw
  Assets/                                 app icons, sun, palm, wave
tests/GrannyView.Core.Tests/              xUnit, references Core only
```

---

### Task 1: Repository scaffold + destination naming

**Files:**
- Create: `GrannyView.sln`, `.gitignore`, `LICENSE` (MIT, "Copyright (c) 2026 adirel"), `CHANGELOG.md`, `README.md`, `.github/workflows/build.yml`
- Create: `src/GrannyView.Core/GrannyView.Core.csproj`, `src/GrannyView.Core/Naming/DestinationPlanner.cs`
- Test: `tests/GrannyView.Core.Tests/GrannyView.Core.Tests.csproj`, `tests/GrannyView.Core.Tests/Naming/DestinationPlannerTests.cs`

**Interfaces:**
- Produces: `static class DestinationPlanner` with `string DayFolder(string syncRoot, DateTime now)` and `string UniquePath(string folder, string fileName, Func<string, bool> exists)`.

- [ ] **Step 1: Scaffold.** `dotnet new sln -n GrannyView`, `dotnet new classlib -o src/GrannyView.Core`, `dotnet new xunit -o tests/GrannyView.Core.Tests`, add both to the sln, and add a project reference from tests to Core. Set `<TargetFramework>net10.0-windows10.0.19041.0</TargetFramework>` and `<Nullable>enable</Nullable>` in both. `.gitignore` = the standard VisualStudio gitignore plus `*.pfx`, `imports.db`, `settings.json`, `AppPackages/`.

- [ ] **Step 2: README.md.** Title "☀ Granny View". Under it, these shields.io badges: `status-in%20development-orange`, latest release (`github/v/release/adirel/granny-view?include_prereleases`), build (`github/actions/workflow/status/adirel/granny-view/build.yml`), `platform-Windows%2010%20%7C%2011-0078D6`, `.NET-10-512BD4`, `languages-Hebrew%20%7C%20English-2EC4B6`, `license-MIT-green`. Then this personal note:

  > 💛 **Made with love for our Granny.** This little app was built so Granny can bring her trip photos from the camera to the computer with one press of a button: no folders, no fuss, just her memories, safe and sorted.

  Then a short Hebrew paragraph with the same meaning (`dir="rtl"` div). Then sections: What it does, Install (link `docs/INSTALL.md`), How to use (3 steps), Build from source (`dotnet build`, `dotnet test`), **Roadmap / Status** with one ⏳ line per Task 2–14 feature, and License. `CHANGELOG.md`: Keep-a-Changelog header with `## [Unreleased]`.

- [ ] **Step 3: CI.** `.github/workflows/build.yml`, name `build`, on push/pull_request, `runs-on: windows-latest`: setup-dotnet `10.0.x`, then `dotnet test tests/GrannyView.Core.Tests -c Release`. (The app build is added in Task 2.)

- [ ] **Step 4: Write the failing tests** in `DestinationPlannerTests.cs`:

```csharp
[Fact] public void DayFolder_UsesIsoDate() =>
    Assert.Equal(Path.Combine(@"C:\Pics", "2026-12-15"),
        DestinationPlanner.DayFolder(@"C:\Pics", new DateTime(2026, 12, 15, 23, 59, 0)));

[Fact] public void UniquePath_NoClash_ReturnsName() =>
    Assert.Equal(Path.Combine(@"C:\D", "IMG_0001.JPG"),
        DestinationPlanner.UniquePath(@"C:\D", "IMG_0001.JPG", _ => false));

[Fact] public void UniquePath_ExistingFiles_AddsNextSuffix()
{
    var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { Path.Combine(@"C:\D", "IMG_0001.JPG"), Path.Combine(@"C:\D", "IMG_0001 (2).JPG") };
    Assert.Equal(Path.Combine(@"C:\D", "IMG_0001 (3).JPG"),
        DestinationPlanner.UniquePath(@"C:\D", "IMG_0001.JPG", taken.Contains));
}
```

- [ ] **Step 5: Run** `dotnet test`. Expected: FAIL (DestinationPlanner not defined).
- [ ] **Step 6: Implement** `DestinationPlanner` in `src/GrannyView.Core/Naming/DestinationPlanner.cs` (format `yyyy-MM-dd` with the invariant culture).
- [ ] **Step 7: Run** `dotnet test`. Expected: 3 passed.
- [ ] **Step 8: Commit and push.** `git add -A && git commit -m "Scaffold solution, README, CI and destination naming" && git push`. Check that the build badge turns green on GitHub.

---

### Task 2: WinUI app shell: single instance, tray, startup, summer theme, language/RTL

**Files:**
- Create: `src/GrannyView/GrannyView.csproj`, `Package.appxmanifest`, `app.manifest`, `App.xaml(.cs)`, `Themes/Summer.xaml`, `Views/MainWindow.xaml(.cs)`, `Services/LocalizationService.cs`, `Services/StartupService.cs`, `Strings/he-IL/Resources.resw`, `Strings/en-US/Resources.resw`, `Assets/*`
- Modify: `GrannyView.sln`, `.github/workflows/build.yml`, `README.md`

**Interfaces:**
- Consumes: nothing from Core yet (add a project reference to Core now).
- Produces: `LocalizationService` with `void Apply(string language)` (`"he"` | `"en"`) and `string Get(string key)` / `string Format(string key, params object[] args)`. `StartupService` with `Task<bool> IsEnabledAsync()` and `Task SetEnabledAsync(bool)`. `App.ShowMainWindow()`, `App.ShowSettings()`.

- [ ] **Step 1: Project.** Write `GrannyView.csproj` by hand: `OutputType=WinExe`, `TargetFramework=net10.0-windows10.0.19041.0`, `TargetPlatformMinVersion=10.0.19041.0`, `UseWinUI=true`, `EnableMsixTooling=true`, `Platforms=x64`, `RuntimeIdentifiers=win-x64`, `ApplicationManifest=app.manifest`. Add packages `Microsoft.WindowsAppSDK`, `Microsoft.Windows.SDK.BuildTools`, `CommunityToolkit.Mvvm`, `H.NotifyIcon.WinUI`. In the manifest: display name "Granny View", a `windows.startupTask` extension with `TaskId="GrannyViewStartup"`, `Enabled="true"`, and the capability `removableStorage`. Add the `picturesLibrary` capability too.
- [ ] **Step 2: Single instance.** In `Program`/`App` startup, use `AppInstance.FindOrRegisterForKey("GrannyView")`. A second launch redirects activation to the first and calls `ShowMainWindow()`.
- [ ] **Step 3: Tray.** `TaskbarIcon` (H.NotifyIcon) with a sun icon and a menu: Open / Settings / Exit (resw keys `Tray_Open`, `Tray_Settings`, `Tray_Exit`). Closing the window hides it; Exit quits. The app starts with no window when launched by the startup task (`AppInstance.GetActivatedEventArgs().Kind == StartupTask`).
- [ ] **Step 4: Theme.** In `Themes/Summer.xaml`, use the Global Constraints palette as `SolidColorBrush` resources (`SandBrush`, `SunBrush`, `CoralBrush`, `SeaBrush`, `InkBrush`), plus a `SyncButtonStyle` (coral, 56 px min height, radius 16, 20 px semibold) and a `CardStyle` (radius 12, soft shadow). Force `RequestedTheme="Light"`.
- [ ] **Step 5: Language.** `LocalizationService.Apply` sets `ApplicationLanguages.PrimaryLanguageOverride` (`he-IL` / `en-US`), the root content's `FlowDirection` (RightToLeft for `he`), and raises `LanguageChanged` so open pages reload their text. `Get` uses `ResourceLoader` (Windows App SDK). Create both resw files now with keys `App_Title`, `Tray_*`. Later tasks add their own keys to **both** files.
- [ ] **Step 6: CI.** Add a step: `dotnet build src/GrannyView -c Release -p:Platform=x64 -p:GenerateAppxPackageOnBuild=false`.
- [ ] **Step 7: Verify manually.** `dotnet build src/GrannyView -p:Platform=x64`, then deploy and run (F5, or `dotnet run` in packaged mode). Expected: the tray icon appears, Open shows an empty sand-colored window titled "Granny View", a second launch brings the same window forward, and switching `Apply("he")` / `Apply("en")` in a debug button flips right-to-left.
- [ ] **Step 8: Commit** with the message `Add WinUI app shell with tray, single instance and summer theme`, flip the README line, and push.

---

### Task 3: Hardware spike + Windows import source + device detection

The highest-risk piece. Prove it on real hardware before building the UI on top.

**Files:**
- Create: `src/GrannyView.Core/Sources/IImportSource.cs`, `Sources/SourceDisconnectedException.cs`, `Photos/PhotoItem.cs`, `Photos/PhotoFormats.cs`, `History/PhotoKey.cs`, `Sync/SyncModels.cs`
- Create: `src/GrannyView/Services/WindowsImportSource.cs`, `Services/DeviceMonitor.cs`, `Services/SourceResolver.cs`
- Test: `tests/GrannyView.Core.Tests/Photos/PhotoFormatsTests.cs`, `History/PhotoKeyTests.cs`

**Interfaces:**
- Produces (Core):
  - `sealed record PhotoKey(string FileName, long SizeBytes, DateTime Timestamp)` with `string ToStorageString()` → `$"{FileName.ToLowerInvariant()}|{SizeBytes}|{Timestamp:yyyyMMddHHmmss}"`.
  - `partial class PhotoItem : ObservableObject`: `string Id`, `string FileName`, `long SizeBytes`, `DateTime DateTaken`, `string SourceName`, `[ObservableProperty] bool IsSelected = true`, `[ObservableProperty] EditRecipe? Edit` (type from Task 5; until then create `Editing/EditRecipe.cs` as an empty `sealed record EditRecipe;`), `bool IsJpeg => PhotoFormats.IsJpeg(FileName)`, `PhotoKey Key => new(FileName, SizeBytes, DateTaken)`.
  - `static class PhotoFormats`: `bool IsPhoto(string fileName)`, `bool IsJpeg(string fileName)` (Global Constraints list, case-insensitive).
  - `interface IImportSource`: `string DisplayName { get; }`; `Task<IReadOnlyList<PhotoItem>> FindPhotosAsync(CancellationToken ct)`; `Task<IRandomAccessStream?> GetThumbnailAsync(PhotoItem photo, CancellationToken ct)`; `Task ImportAsync(IReadOnlyList<PhotoItem> photos, string destinationFolder, IProgress<ImportedFile> onEach, CancellationToken ct)`. Contract: one `ImportedFile` is reported per photo. `ImportAsync` never overwrites (it uses `DestinationPlanner.UniquePath`). It throws `SourceDisconnectedException` when the device goes away.
  - `Sync/SyncModels.cs`: `sealed record ImportedFile(PhotoItem Photo, string? DestinationPath, string? Error)`; `sealed record SyncProgress(int Done, int Total, long BytesDone, long BytesTotal, PhotoItem? Current)`; `enum SyncOutcome { Completed, Cancelled, SourceLost, DestinationUnavailable }`; `sealed record SyncResult(SyncOutcome Outcome, int Saved, IReadOnlyList<ImportedFile> Skipped, string DestinationFolder)`.
- Produces (app): `DeviceMonitor` raising `event EventHandler<IReadOnlyList<IImportSource>> SourcesArrived`. `SourceResolver.ResolveNewAsync()` returns the sources not seen before.

- [ ] **Step 1: Failing tests:** `PhotoFormats.IsPhoto("IMG_1.CR3") == true`, `IsPhoto("MOV_1.MP4") == false`, `IsJpeg("a.JPEG") == true`, `IsJpeg("a.heic") == false`. `new PhotoKey("IMG_1.JPG", 10, new DateTime(2026,7,1,9,30,5)).ToStorageString() == "img_1.jpg|10|20260701093005"`.
- [ ] **Step 2: Run** `dotnet test`. Expected: FAIL.
- [ ] **Step 3: Implement** the Core types above.
- [ ] **Step 4: Run** `dotnet test`. Expected: PASS.
- [ ] **Step 5: `WindowsImportSource(PhotoImportSource source)`.** `FindPhotosAsync` creates a session and calls `FindItemsAsync(PhotoImportContentTypeFilter.OnlyImages, PhotoImportItemSelectionMode.SelectAll)`. Each `PhotoImportItem` maps to a `PhotoItem` (Id = `ItemKey.ToString()`, `Date` → `DateTaken`, `SizeInBytes`, `Name`). Keep a `Dictionary<string, PhotoImportItem>` for the session. `GetThumbnailAsync` returns `item.Thumbnail.OpenReadAsync()`. `ImportAsync` sets `session.DestinationFolder` (`StorageFolder.GetFolderFromPathAsync`), `SubfolderCreationMode = DoNotCreateSubfolders` and `DestinationFileNamePrefix = ""`, selects only the requested items, and calls `ImportItemsAsync()`. In the `ItemImported` event it reports `ImportedFile(photo, Path.Combine(folder, item.ImportedFileNames[0]), null)`. Afterwards it reports `Error` for any requested item not imported. A `COMException` with the device-gone HRESULTs (`0x8007048F`, `0x80070015`) becomes `SourceDisconnectedException`. Check in the spike that Windows never overwrites; if it does, import to a temp folder inside the day folder and move with `UniquePath`.
- [ ] **Step 6: `DeviceMonitor`.** Two `DeviceWatcher`s, one on `PortableDevice.GetDeviceSelector()` and one on `StorageDevice.GetDeviceSelector()`. On `Added` after `EnumerationCompleted`, debounce 2 s, then call `SourceResolver.ResolveNewAsync()`. The resolver compares `PhotoImportManager.FindAllSourcesAsync()` ids with the ids seen at the previous call. For each new one it creates a `WindowsImportSource`. If there are none, it looks for `DriveInfo` removable drives with a `DCIM` folder not seen before and creates `FolderScanSource` (Task 6; leave a `TODO(Task 6)` hook returning empty until then). `Removed` drops the id from the seen set.
- [ ] **Step 7: Hardware check (manual, required).** Temporarily log `SourcesArrived` → `FindPhotosAsync().Count` → import 3 photos into a temp folder. Do this with (a) an SD card in a reader and (b) the USB camera. Expected: detection within about 3 s, the correct count, 3 files copied with original names, the card unchanged, and pulling the card mid-import raises `SourceDisconnectedException`. Write the findings into `docs/ARCHITECTURE.md` under "Hardware notes". **If the import service fails for the SD card, the folder scan (Task 6) becomes the primary path for removable drives. Note that and continue.**
- [ ] **Step 8: Commit** with the message `Add import source abstraction, Windows import source and device detection` and push.

---

### Task 4: Import history (SQLite)

**Files:**
- Create: `src/GrannyView.Core/History/ImportHistory.cs` (package `Microsoft.Data.Sqlite`)
- Test: `tests/GrannyView.Core.Tests/History/ImportHistoryTests.cs`

**Interfaces:**
- Consumes: `PhotoKey` (Task 3).
- Produces: `sealed class ImportHistory(string dbPath) : IDisposable` with `bool Contains(PhotoKey key)`, `void Record(PhotoKey key, string destinationPath)`, `void Clear()`, `int Count`. Table `imports(key TEXT PRIMARY KEY, destination TEXT NOT NULL, imported_utc TEXT NOT NULL)`, created on open. The parent directory is created if missing.

- [ ] **Step 1: Failing tests** (each uses a temp db path):
  - `Contains_Unknown_False`
  - `Record_ThenContains_True`
  - `Record_SameKeyTwice_NoThrow_CountOne`
  - `Persists_AcrossInstances` (record, dispose, reopen, Contains is true)
  - `Clear_RemovesAll` (Count == 0)
  - `KeyIsCaseInsensitiveOnName` (record `IMG_1.JPG`, so `img_1.jpg` with the same size and date is contained)
- [ ] **Step 2: Run** `dotnet test --filter ImportHistoryTests`. Expected: FAIL.
- [ ] **Step 3: Implement** using `INSERT OR IGNORE` and `key = PhotoKey.ToStorageString()`.
- [ ] **Step 4: Run** the tests. Expected: 6 passed.
- [ ] **Step 5: Commit** with the message `Add SQLite import history`. Flip the README line and push.

---

### Task 5: Edit recipe, effect parameters, output naming, plural rules

**Files:**
- Modify: `src/GrannyView.Core/Editing/EditRecipe.cs`
- Create: `Editing/EffectParameters.cs`, `Editing/EditOutputs.cs`, `Editing/IEditRenderer.cs`, `Text/PluralRules.cs`
- Test: `tests/GrannyView.Core.Tests/Editing/EditRecipeTests.cs`, `EditOutputsTests.cs`, `Text/PluralRulesTests.cs`

**Interfaces:**
- Produces:
  - `sealed record EditRecipe(double Brightness = 0, double Contrast = 0, double Saturation = 0, double Warmth = 0, double Exposure = 0, int QuarterTurns = 0)`. Each slider is in [-1, 1]; `QuarterTurns` is in 0..3. `bool IsIdentity`. `EditRecipe RotateRight()` / `RotateLeft()` wrap modulo 4.
  - `sealed record EffectParameters(float Exposure, float Contrast, float Saturation, float Temperature, float BrightnessOffset, int RotationDegrees)` with `static EffectParameters From(EditRecipe r)`: Exposure = `2*r.Exposure` (Win2D range ±2), Contrast = `r.Contrast`, Saturation = `1 + r.Saturation` (0..2), Temperature = `r.Warmth`, BrightnessOffset = `0.25*r.Brightness` (added to RGB in a `ColorMatrixEffect`), RotationDegrees = `90*QuarterTurns`.
  - `enum EditSaveMode { Replace, Copy }`. `static class EditOutputs`: `IReadOnlyList<EditSaveMode> AllowedModes(string fileName)` returns `[Replace, Copy]` for JPEG and `[Copy]` otherwise. `string EditedFileName(string fileName)` → `IMG_1.HEIC` → `IMG_1_edited.jpg`.
  - `interface IEditRenderer { Task RenderAsync(string sourcePath, EditRecipe recipe, string outputPath, CancellationToken ct); }`. The output is JPEG quality 92 with metadata kept.
  - `enum PluralForm { One, Other }`. `static class PluralRules { PluralForm For(int count); string SyncButtonKey(int count); }` → `"SyncButton_One"` / `"SyncButton_Other"`. Hebrew and English share these two forms.
- [ ] **Step 1: Failing tests:**
  - `new EditRecipe().IsIdentity`
  - `From(new EditRecipe(Exposure: 0.5, Saturation: -1, Brightness: 1, QuarterTurns: 3))` gives Exposure 1.0, Saturation 0, BrightnessOffset 0.25 and RotationDegrees 270
  - `new EditRecipe(QuarterTurns: 3).RotateRight().QuarterTurns == 0`
  - `AllowedModes("a.jpg")` has 2 entries and `AllowedModes("a.CR2")` is just `[Copy]`
  - `EditedFileName("IMG_1.HEIC") == "IMG_1_edited.jpg"`
  - `For(1) == One`, `For(0) == Other`, `For(42) == Other`
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit** with the message `Add edit recipe, output naming and plural rules` and push.

---

### Task 6: Folder-scan source (SD card fallback)

**Files:**
- Create: `src/GrannyView.Core/Sources/FolderScanSource.cs`, `Sources/ExifDateReader.cs` (package `MetadataExtractor`)
- Modify: `src/GrannyView/Services/SourceResolver.cs` (fill in the Task 3 hook)
- Test: `tests/GrannyView.Core.Tests/Sources/FolderScanSourceTests.cs`, plus a tiny fixture `tests/GrannyView.Core.Tests/Fixtures/exif_2024-07-01.jpg`. It's a generated 8×8 JPEG with only `DateTimeOriginal = 2024:07:01 10:00:00`, created in a test helper. **No real photos.**

**Interfaces:**
- Consumes: `IImportSource`, `PhotoItem`, `PhotoFormats`, `DestinationPlanner`, `ImportedFile`, `SourceDisconnectedException`.
- Produces: `sealed class FolderScanSource(string rootPath, string displayName) : IImportSource`. It scans `rootPath\DCIM` recursively (or `rootPath` itself if there's no DCIM). `Id` = the full path. `static class ExifDateReader { DateTime? TryRead(string path); }` reads `ExifSubIfdDirectory.TagDateTimeOriginal` and returns null on any exception.

- [ ] **Step 1: Failing tests** (temp directories):
  - `Scan_FindsPhotosOnly`: the folder has `DCIM\100\a.jpg`, `DCIM\100\b.mp4` and `DCIM\101\c.CR2`, so only a and c are found
  - `Scan_ReadsExifDate`: the fixture gives `DateTaken == 2024-07-01 10:00`
  - `Scan_NoExif_UsesLastWriteTime`: a garbage `.jpg` with LastWriteTime set to 2025-01-02 gives that date, with no throw
  - `Import_CopiesWithoutTouchingSource`: the copy exists, the source bytes and timestamps are unchanged, and one `ImportedFile` with a path is reported
  - `Import_ClashGetsSuffix`: the destination already has `a.jpg`, so the result is `a (2).jpg`
  - `Import_RootGone_ThrowsSourceDisconnected`: delete the root after the scan, then import
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.** Copy with `File.Copy(src, UniquePath(...), overwrite: false)`. A `DirectoryNotFoundException` or `IOException` while the root no longer exists becomes `SourceDisconnectedException`. Any other per-file exception is reported as `ImportedFile(photo, null, ex.Message)`. `GetThumbnailAsync` uses `StorageFile.GetFromPathAsync` → `GetThumbnailAsync(ThumbnailMode.SingleItem, 200)`.
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5:** Wire the resolver fallback (DCIM on a new removable drive → `FolderScanSource(drive.RootDirectory.FullName, drive.VolumeLabel)`).
- [ ] **Step 6: Commit** with the message `Add DCIM folder-scan source`. Flip the README line and push.

---

### Task 7: Sync service

**Files:**
- Create: `src/GrannyView.Core/Sync/SyncService.cs`
- Test: `tests/GrannyView.Core.Tests/Sync/SyncServiceTests.cs`, `tests/GrannyView.Core.Tests/Fakes/FakeImportSource.cs`, `Fakes/FakeEditRenderer.cs`

**Interfaces:**
- Consumes: `ImportHistory`, `IImportSource`, `IEditRenderer`, `EditOutputs`, `DestinationPlanner`, sync models.
- Produces: `sealed class SyncService(ImportHistory history, IEditRenderer renderer, Func<DateTime> now)` with:
  - `IReadOnlyList<PhotoItem> OnlyNew(IEnumerable<PhotoItem> found)`: drops items whose `Key` is in the history.
  - `Task<SyncResult> SyncAsync(IImportSource source, IReadOnlyList<PhotoItem> selected, string syncRoot, IProgress<SyncProgress> progress, CancellationToken ct)`.
- Behavior:
  - If `syncRoot` doesn't exist and its parent does, create it. If the parent doesn't exist either, or it can't be created, return `DestinationUnavailable` and copy nothing.
  - The day folder is `DayFolder(syncRoot, now())`, created if needed.
  - Each successful `ImportedFile` is recorded in the history right away, and progress is reported.
  - Edits: an imported photo with a non-identity `Edit` uses `photo.EditSaveMode` (add `[ObservableProperty] EditSaveMode EditMode` to `PhotoItem`). **Replace** renders to `<path>.tmp` and then moves it over the imported copy (the destination is our own fresh copy, so this is not an overwrite of an existing user file). **Copy** renders to `UniquePath(folder, EditedFileName(name))`. A render failure keeps the original and adds the photo to `Skipped` with the reason.
  - Cancel → `Cancelled`. `SourceDisconnectedException` → `SourceLost`. Both keep what's done.
- [ ] **Step 1: Failing tests** (the fake source copies byte arrays into a temp folder; the fake renderer writes `"EDITED"`):
  - `OnlyNew_FiltersRecorded`
  - `Sync_CopiesSelectedToDayFolderAndRecords` (the clock is 2026-12-15, the folder ends with `2026-12-15`, and history has the keys)
  - `Sync_UnselectedNotRecorded_ShowAgain` (only the selected ones are passed, so `OnlyNew` still returns the other ones afterwards)
  - `Sync_SameNameTwice_BothSaved`
  - `Sync_SameDayTwice_ReusesFolderNoOverwrite`
  - `Sync_SourceDisconnects_KeepsDoneAndReports` (the fake throws after 2 of 5, so Outcome is SourceLost, Saved is 2 and history has 2)
  - `Sync_Cancelled_KeepsDone`
  - `Sync_PerFileError_SkippedAndContinues`
  - `Sync_DestinationRootUnavailable_FailsBeforeCopy` (root = `Z:\nope\Pictures`, or a temp path whose parent is deleted)
  - `Sync_EditReplace_WritesEditedOverCopy` (the single file contains `"EDITED"`)
  - `Sync_EditCopy_KeepsOriginalAddsEdited` (`IMG_1.jpg` plus `IMG_1_edited.jpg`)
  - `Sync_ReportsProgressDoneEqualsTotal`
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `dotnet test`. Expected: all pass.
- [ ] **Step 5: Commit** with the message `Add sync service`. Flip the README line and push.

---

### Task 8: Settings

**Files:**
- Create: `src/GrannyView.Core/Settings/AppSettings.cs`, `Settings/SettingsService.cs`
- Test: `tests/GrannyView.Core.Tests/Settings/SettingsServiceTests.cs`

**Interfaces:**
- Produces: `sealed record AppSettings(string SyncFolder, string Language, bool StartWithWindows = true, bool AutoOpenOnConnect = true, bool AutoSync = false, bool ShowSyncComplete = true)`. `sealed class SettingsService(string jsonPath, Func<string> picturesFolder, Func<string> windowsLanguageTag)` with `AppSettings Load()` and `void Save(AppSettings s)`. Defaults: `SyncFolder = picturesFolder()`. `Language` = `"en"` if the Windows tag starts with `en`, otherwise `"he"`. A missing or corrupt file gives the defaults with no throw.
- [ ] **Step 1: Failing tests:**
  - `Load_NoFile_Defaults`
  - `Load_WindowsEnglish_En`
  - `Load_WindowsFrench_He`
  - `SaveLoad_RoundTrip`
  - `Load_CorruptJson_Defaults`
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement** with System.Text.Json.
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit** with the message `Add settings service` and push.

---

### Task 9: Main photo grid

**Files:**
- Create: `src/GrannyView.Core/Photos/PhotoCatalog.cs`, `Photos/PhotoDayGroup.cs`
- Create: `src/GrannyView/ViewModels/MainViewModel.cs`, `Views/PhotoGridPage.xaml(.cs)`
- Modify: `App.xaml.cs` (wire `DeviceMonitor` → `SyncService.OnlyNew` → show the window or a tray toast), both resw files
- Test: `tests/GrannyView.Core.Tests/Photos/PhotoCatalogTests.cs`

**Interfaces:**
- Produces: `sealed record PhotoDayGroup(DateOnly Day, IReadOnlyList<PhotoItem> Photos)`. `partial class PhotoCatalog : ObservableObject` with ctor `(IEnumerable<PhotoItem>)`, `IReadOnlyList<PhotoDayGroup> Groups`, `[ObservableProperty] int SelectedCount`, `void SelectAll()`, `void UnselectAll()` and `void SetSelected(PhotoItem p, bool selected)`. Setting `Edit` to non-identity also selects the photo. `IReadOnlyList<PhotoItem> Selected`.
- [ ] **Step 1: Failing tests:**
  - `Groups_NewestDayFirst_NewestPhotoFirst` (photos on 2026-07-01 09:00 and 18:00 and on 2026-07-03, so the groups are [07-03], [07-01: 18:00, 09:00])
  - `AllSelectedByDefault_CountEqualsTotal`
  - `UnselectAll_CountZero`
  - `TogglingUpdatesCount`
  - `EditingSelects`
- [ ] **Step 2: Run.** Expected: FAIL. **Step 3: Implement.** **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Page.** Grouped `GridView` (`CollectionViewSource IsSourceGrouped=True`), 200 px tiles, with a day header formatted with the current culture's long date (`dddd, d MMMM yyyy`). Thumbnails load lazily in `ContainerContentChanging` via `source.GetThumbnailAsync` → `BitmapImage { DecodePixelWidth = 200 }`. Selected tiles get a `SeaBrush` 4 px border and a big check badge; unselected tiles are at 50 % opacity; edited tiles show a ✏ badge. A click toggles. The `ContextFlyout` shows `Menu_Select` / `Menu_Unselect` (only the one that applies) and `Menu_Edit`. The header has a sun, `App_Title`, the source name, and a ⚙ button (`ShowSettings`). Below the grid: `Grid_SelectAll` / `Grid_UnselectAll`. At the bottom, the Sync button text is `Format(PluralRules.SyncButtonKey(n), n)`, and it's disabled at 0.
- [ ] **Step 6: Resw keys** (he / en):
  - `SyncButton_One`: "סנכרן תמונה אחת" / "Sync 1 photo"
  - `SyncButton_Other`: "סנכרן {0} תמונות" / "Sync {0} photos"
  - `Menu_Select`: "בחר" / "Select"
  - `Menu_Unselect`: "בטל בחירה" / "Unselect"
  - `Menu_Edit`: "ערוך" / "Edit"
  - `Grid_SelectAll`: "בחר הכל" / "Select all"
  - `Grid_UnselectAll`: "בטל הכל" / "Unselect all"
  - `Toast_NoNewPhotos`: "אין תמונות חדשות ב{0}" / "No new photos on {0}"
- [ ] **Step 7: Arrival flow in App.** On `SourcesArrived`: `FindPhotosAsync` → `OnlyNew`. If there are none, show the `Toast_NoNewPhotos` tray balloon. Otherwise: `AutoSync` on → start the sync directly (Task 11). `AutoOpenOnConnect` on → open the window with the catalog. Off → a balloon that opens it when clicked.
- [ ] **Step 8: Verify manually** with the SD card: the window opens, the newest day is at the top, thumbnails appear while scrolling 500+ photos with no freeze, the count updates, the right-click menu works, and in Hebrew everything is mirrored.
- [ ] **Step 9: Commit** with the message `Add photo grid with day groups and selection`. Flip the README line and push.

---

### Task 10: Edit screen (Win2D)

**Files:**
- Create: `src/GrannyView/Services/Win2DEditRenderer.cs`, `ViewModels/EditViewModel.cs`, `Views/EditPage.xaml(.cs)`
- Modify: both resw files, `PhotoGridPage` (Edit → navigate)

**Interfaces:**
- Consumes: `EditRecipe`, `EffectParameters.From`, `EditOutputs.AllowedModes`, `IEditRenderer`, `PhotoItem.Edit`, `PhotoItem.EditMode`.
- Produces: `Win2DEditRenderer : IEditRenderer`. The chain is `Transform2DEffect` (rotation) → `ExposureEffect` → `ContrastEffect` → `SaturationEffect` → `TemperatureAndTintEffect` → `ColorMatrixEffect` (offset). It writes with `BitmapEncoder` JPEG `ImageQuality = 0.92`. Metadata comes from `BitmapDecoder.BitmapProperties` (`System.Photo.DateTaken`, `/app1/ifd/exif/*`); a metadata copy failure still saves the image.
- [ ] **Step 1: Preview source.** Get a ≤ 2000 px long-edge `CanvasBitmap` from a temp copy of the photo. Getting it means copying one item to `%Temp%\GrannyView\preview` with `ImportAsync` (read-only on the source). The decode is downscaled.
- [ ] **Step 2: Page.** Left: a `CanvasControl` that redraws on every slider `ValueChanged`. Right: 5 sliders (-100..100 mapped to -1..1, double-tap resets to 0), rotate left/right, Reset. Bottom: `Edit_Discard`, `Edit_SaveCopy`, `Edit_Save`. `Edit_Save` is visible only if `AllowedModes` contains Replace. Save/SaveCopy set `photo.Edit` and `photo.EditMode` and go back. Discard goes back unchanged. The Back arrow acts as Discard.
- [ ] **Step 3: Resw keys** (he / en):
  - `Edit_Brightness`: "בהירות" / "Brightness"
  - `Edit_Contrast`: "ניגודיות" / "Contrast"
  - `Edit_Saturation`: "רוויה" / "Saturation"
  - `Edit_Warmth`: "חמימות" / "Warmth"
  - `Edit_Exposure`: "חשיפה" / "Exposure"
  - `Edit_Reset`: "איפוס" / "Reset"
  - `Edit_Discard`: "בטל שינויים" / "Discard"
  - `Edit_SaveCopy`: "שמור עותק" / "Save copy"
  - `Edit_Save`: "שמור" / "Save"
- [ ] **Step 4: Verify manually.** The sliders update the preview smoothly (no visible lag on a 24 MP JPEG). A HEIC/RAW photo shows only "Save copy". After Save the tile shows ✏. Discard leaves no badge.
- [ ] **Step 5: Commit** with the message `Add live edit screen with Win2D`. Flip the README line and push.

---

### Task 11: Sync overlay

**Files:**
- Create: `src/GrannyView/ViewModels/SyncViewModel.cs`, `Views/SyncOverlay.xaml(.cs)`, `Assets/wave-progress` (XAML path)
- Modify: `PhotoGridPage` (Sync button → overlay), both resw files

**Interfaces:**
- Consumes: `SyncService.SyncAsync`, `SyncProgress`, `SyncResult`, `AppSettings.SyncFolder`, `AppSettings.ShowSyncComplete`.
- [ ] **Step 1: Overlay.** A full-window layer: page content blurred (Composition `GaussianBlurEffect`, BlurAmount 20, via `SpriteVisual` + `CompositionEffectBrush` on a backdrop brush), with a cream `CardStyle` card in the middle. It shows a sun-wave progress bar (`Done/Total`), `Sync_Progress` "מעתיק {0} מתוך {1}" / "Copying {0} of {1}", the current thumbnail and file name, `Sync_Size` "{0} מתוך {1} MB" / "{0} of {1} MB", `Sync_TimeLeft` "נותרו כ-{0} דקות" / "About {0} min left" (from the bytes rate), and `Sync_Cancel` "עצור" / "Stop".
- [ ] **Step 2: End states:**
  - Completed: `Sync_Done` "{0} תמונות נשמרו ☀" / "{0} photos saved ☀", with `Sync_OpenFolder` "פתח תיקייה" / "Open folder" (`Launcher.LaunchFolderPathAsync`) and `Sync_Close` "סגור" / "Close"
  - SourceLost: `Sync_SourceLost` "הכרטיס נותק. {0} תמונות נשמרו." / "The card was removed. {0} photos were saved."
  - DestinationUnavailable: `Sync_NoDestination` "לא ניתן לשמור בתיקייה {0}. בדקו בהגדרות." / "Can't save to {0}. Please check Settings."
  - Skipped list: `Sync_Skipped` "{0} תמונות לא הועתקו:" / "{0} photos couldn't be copied:", followed by file names
  - After Close: hide to the tray. If `ShowSyncComplete` is off and the outcome is Completed, skip the done card.
- [ ] **Step 3: Verify manually.** Sync 100 photos: the blur and progress move smoothly and Stop keeps the partial copy. Pulling the card shows the SourceLost message. Re-inserting the card shows only the unsynced photos, newest first.
- [ ] **Step 4: Commit** with the message `Add blurred sync overlay with progress`. Flip the README line and push.

---

### Task 12: Settings page

**Files:**
- Create: `src/GrannyView/ViewModels/SettingsViewModel.cs`, `Views/SettingsPage.xaml(.cs)`
- Modify: both resw files, `App.xaml.cs` (load settings at start and apply language and startup)

**Interfaces:**
- Consumes: `SettingsService`, `LocalizationService.Apply`, `StartupService.SetEnabledAsync`, `ImportHistory.Clear`.
- [ ] **Step 1: Page** (opened from ⚙ or the tray). Each change saves at once.
  - `Settings_SyncFolder` "תיקיית שמירה" / "Save folder", with the path and `Settings_Browse` "שנה…" / "Change…" (`FolderPicker` initialized with the window handle)
  - `Settings_Language` "שפה" / "Language": עברית / English (applies immediately)
  - `Settings_StartWithWindows` "הפעל עם הדלקת המחשב" / "Start with Windows"
  - `Settings_AutoOpen` "פתח אוטומטית כשמחברים כרטיס" / "Open automatically when a card is connected"
  - `Settings_AutoSync` "סנכרן אוטומטית בלי לשאול" / "Sync automatically without asking"
  - `Settings_ShowDone` "הצג הודעה בסיום" / "Show a message when done"
  - `Settings_ForgetHistory` "שכח תמונות שכבר הועתקו" / "Forget already-copied photos", with a confirmation `ContentDialog`: `Settings_ForgetConfirm` "בפעם הבאה כל התמונות בכרטיס יופיעו כחדשות. להמשיך?" / "Next time, all photos on the card will show as new. Continue?"
- [ ] **Step 2: Verify manually.** Change the folder → the next sync lands there. Toggle the language → the whole UI flips direction without a restart. Turning off Start with Windows shows as disabled in Task Manager → Startup apps. Forget → re-inserting shows everything.
- [ ] **Step 3: Commit** with the message `Add settings page`. Flip the README line and push.

---

### Task 13: Polish pass: summer look and accessibility

**Files:**
- Modify: `Themes/Summer.xaml`, views, `Assets/*`
- [ ] **Step 1:** Add the app icon (sun) at all MSIX sizes, the palm on the Sync button, and the wave progress. Check text contrast ≥ 4.5:1 on `#FFF6E5` (`#2B2B2B` passes; white on `#FF7A59` fails, so use `#2B2B2B` text on the coral button, or darken the coral to `#E5603F` with white text and note it).
- [ ] **Step 2:** Keyboard: Tab order, Space toggles a tile, Enter opens Edit, and Esc closes Edit and Settings. Screen-reader names: each tile's `AutomationProperties.Name` = file name + date + selected state (localized).
- [ ] **Step 3: Verify manually** at 100 %, 150 % and 200 % display scaling in both languages. Take screenshots of the grid, edit screen and overlay into `docs/screenshots/` (using generated or landscape test photos only) and add them to the README.
- [ ] **Step 4: Commit** with the message `Polish summer theme, accessibility and screenshots` and push.

---

### Task 14: Packaging, install guide, first release

**Files:**
- Create: `docs/INSTALL.md`, `docs/ARCHITECTURE.md` (finish), `scripts/New-DevCert.ps1`
- Modify: `README.md`, `CHANGELOG.md`, `.github/workflows/build.yml`
- [ ] **Step 1: Certificate script.** `scripts/New-DevCert.ps1` creates a self-signed code-signing cert whose subject matches the manifest `Publisher` (`CN=adirel`) into `CurrentUser\My` and exports the `.cer`. The `.pfx` stays out of git.
- [ ] **Step 2: Package.** `dotnet publish src/GrannyView -c Release -p:Platform=x64 -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=true -p:PackageCertificateThumbprint=<thumb>` → `.msix` in `AppPackages/`.
- [ ] **Step 3: `docs/INSTALL.md`** (English and Hebrew). This is for the person installing at Granny's: (1) double-click `GrannyView.cer` → Install Certificate → Local Machine → "Trusted People"; (2) double-click the `.msix` → Install; (3) check the tray sun icon and Task Manager → Startup apps; (4) plug in the card to test. Plus how to update (install the newer `.msix` over it) and how to uninstall.
- [ ] **Step 4: Verify on a clean Windows user account** (or a VM): install, reboot (the app starts in the tray), plug in the SD card and the camera, sync, edit, settings. Full checklist from spec section 9.
- [ ] **Step 5: Release.** CHANGELOG `## [0.1.0-alpha] - <date>`. Set the README status badge to `status-alpha-yellow` and confirm every Roadmap line is ✅. Commit with the message `Release v0.1.0-alpha`. Then run `git tag -a v0.1.0-alpha -m "v0.1.0-alpha"`, `git push --follow-tags`, and `gh release create v0.1.0-alpha --prerelease --title "Granny View 0.1.0-alpha" --notes-file <changelog section>` with the `.msix` and `.cer` attached. Set the repo topics: `gh repo edit --add-topic windows,winui3,photo-import,sd-card,hebrew,rtl,dotnet`.

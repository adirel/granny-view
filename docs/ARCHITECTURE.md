# Granny View: Architecture

## Projects

| Project | What lives there |
|---|---|
| `src/GrannyView.Core` | All logic that can be tested without hardware or UI: naming, import history, photo catalog, settings, plural rules, edit recipes, the DCIM folder-scan source and the sync engine. |
| `src/GrannyView` | The WinUI 3 app (MSIX): windows and pages, tray icon, device detection, the Windows import-service source and the Win2D edit renderer. |
| `tests/GrannyView.Core.Tests` | xUnit tests for Core. |

## How Granny View starts

Two independent ways, so a card is never missed:

1. **Always running.** A startup task starts the app hidden at sign-in (tray icon). Device watchers notice
   a card or camera being plugged in and open the photo grid. Because built-in card readers often raise
   no device event when a card is pushed in, the list of removable drives with a `DCIM` folder is also
   checked every two seconds (`DeviceMonitor`, `ChangeDetector`). Removals are recorded too
   (`PresenceTracker`), so the same card counts as new when it is plugged back in. Cards already inserted
   when Windows starts the app are ignored (so a card left in the reader does not pop up at every boot),
   but opening the window from the Start menu or the tray looks at every connected card again.
   Detection steps are written to `detection.log`.
3. **Which reader is used.** A card with a drive letter is read straight from its `DCIM` folder
   (`FolderScanSource`): thumbnails come from the Windows shell, the edit preview opens the file in place
   (read only), and the scan reports a running count. The Windows import service (`WindowsImportSource`)
   is used only for cameras and phones that have no drive letter.
2. **Windows AutoPlay.** The package registers as an AutoPlay handler (`Package.appxmanifest`):
   - memory cards: content event `ShowPicturesOnArrival` (a volume with a `DCIM` folder), started with `--autoplay`.
   - Cameras are **not** registered with AutoPlay: Windows rejects `windows.autoPlayDevice` for full-trust
     (desktop) apps and the whole install fails with `0x80070032`. A desktop app could only do it with a COM
     `IHWEventHandler` (`desktop3:Device`). Cameras are found by the always-running device watcher instead.

   If the app was not running, it starts and looks at the connected card at once (`DeviceMonitor.StartAsync(includePresent: true)`).
   If it was running, the launch is redirected to it; when nothing is on screen for the card, it scans all
   connected sources again (`DeviceMonitor.RescanAll`). The user can make Granny View the default in
   *Settings → Bluetooth & devices → AutoPlay*.

## How a sync flows

```
DeviceWatcher (WPD + removable storage)
   └─► SourceResolver.ResolveNewAsync()          new import-service sources, or a DCIM folder scan
         └─► IImportSource.FindPhotosAsync()     every photo on the card
               └─► SyncService.OnlyNew()         drop photos already in imports.db
                     └─► PhotoCatalog            newest first, grouped by shooting day, all selected
                           └─► SyncService.SyncAsync()
                                 ├─ IImportSource.ImportAsync() → Pictures\yyyy-MM-dd (never overwrites)
                                 ├─ ImportHistory.Record()      one row per copied photo
                                 └─ IEditRenderer.RenderAsync() for edited photos (Save / Save copy)
```

The card or camera is only ever read. Photos the user unticks are not recorded, so they show up again
next time.

## Hardware notes

To be filled in from the real-device check (SD card in a reader, USB camera):

- Detection time after plug-in: _pending_
- Import service works for the SD card: _pending_
- Import service works for the camera: _pending_
- Behavior when the card is pulled mid-import: _pending_
- AutoPlay offers Granny View for the SD card: _pending_

# Granny View: Architecture

## Projects

| Project | What lives there |
|---|---|
| `src/GrannyView.Core` | All logic that can be tested without hardware or UI: naming, import history, photo catalog, settings, plural rules, edit recipes, the DCIM folder-scan source and the sync engine. |
| `src/GrannyView` | The WinUI 3 app (MSIX): windows and pages, tray icon, device detection, the Windows import-service source and the Win2D edit renderer. |
| `tests/GrannyView.Core.Tests` | xUnit tests for Core. |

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

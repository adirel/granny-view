# Changelog

All notable changes to Granny View are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.7-alpha] - 2026-12-15

### Changed
- Photo tiles appear much faster for cards in a card reader: each tile uses the small preview the camera
  stores in the first kilobytes of the JPEG instead of decoding the full photo. Portrait (rotated) photos and
  files without a preview still use Windows's thumbnail, so they are shown the right way up.

## [0.1.6-alpha] - 2026-12-15

### Fixed
- The app sometimes closed a few seconds after the photos appeared (`0xc000027b` in `Microsoft.UI.Xaml.dll`).
  Thumbnail loading read the grid's event arguments after waiting for the image, when they are no longer
  valid, and an error there closed the app without reaching `crash.log`. The tile is now checked through
  its container, and any error while loading a thumbnail is logged instead.
- A card in a card reader was read through the Windows import service (shown as "Camera", ~80 s for 3,000
  photos) when the import service noticed it before the drive check did. A card with a drive letter is now
  always read straight from its files.

## [0.1.5-alpha] - 2026-12-15

### Fixed
- Ticking a day's checkbox in the photo grid did nothing when none (or only some) of that day's photos
  were selected: the checkbox echoed the half-way "partly selected" state back, which undid the
  selection. The day is now counted once, after all its photos have changed.

## [0.1.4-alpha] - 2026-12-15

### Added
- The version number is shown at the bottom of the home and settings screens.

## [0.1.3-alpha] - 2026-12-15

### Added
- While a card is being scanned, the window shows "Looking for photos on …" with a spinner and a running
  count of the photos found so far.
- Each shooting day in the photo grid has a checkbox: tick it to select every photo taken that day,
  untick it to unselect them. The header also shows how many of the day's photos are selected.

### Fixed
- Photos showed as empty tiles in the grid, and the edit screen showed no photo:
  - a card with a drive letter (SD card in a reader) is now read straight from its `DCIM` folder, so
    thumbnails and the edit preview come from the files themselves;
  - camera thumbnails are copied into memory before they are shown;
  - the edit preview uses the app's own temp folder (a real path the import service can write to) and
    shows a message if a photo cannot be opened.
- Thumbnail, scan and edit-preview failures are written to `detection.log`.
- Photos copied from a camera ended up in a hidden `.granny-import-…` folder with sub-folders inside the
  date folder. Each photo is now found wherever the import service put it and moved straight into the
  date folder (`Pictures\yyyy-MM-dd\photo.jpg`); anything left over is moved there too, never overwriting.

## [0.1.2-alpha] - 2026-12-15

### Fixed
- A card was not always noticed when plugged in:
  - putting the same card back in after removing it was ignored (removals were never recorded);
  - cards pushed into a card reader built into the PC often raise no device event, so the drive list is
    now also checked every two seconds;
  - a card that was already in when the app was opened from the Start menu or the tray was ignored.
- "No new photos on the card" is now shown in the window when it is open, not only as a tray message.

### Added
- `detection.log` next to `crash.log`, recording what was plugged in and what was found.

## [0.1.1-alpha] - 2026-12-15

### Fixed
- Installation failed with `0x80073CF6` / `0x80070032`: Windows does not support camera AutoPlay
  (`windows.autoPlayDevice`) for desktop apps. Removed it; AutoPlay for memory cards stays, and cameras
  are still detected by the running app.

## [0.1.0-alpha] - 2026-12-15

First alpha, for installing on Granny's PC and testing with her SD card and camera.

### Added
- Project scaffold, README, CI build and destination folder naming.
- Tray app with single instance, start with Windows and a summer theme; Hebrew/English with right-to-left.
- Detection of SD cards and USB cameras (Windows import service), with a DCIM folder-scan fallback.
- Import history (SQLite) so only new photos are shown; unticked photos come back next time.
- Photo grid: newest first, grouped by shooting day, all selected, right-click Select / Unselect / Edit.
- Live edit screen (brightness, contrast, saturation, warmth, exposure, rotate) with Discard / Save copy / Save.
- Sync to `Pictures\yyyy-MM-dd` with a blurred progress overlay, Stop, card-removed and error handling.
- Settings screen: save folder, language, start with Windows, auto-open, auto-sync, done message, forget history.
- Windows AutoPlay integration: Granny View is offered when a memory card or camera is connected.
- Self-contained, signed MSIX package with a one-click installer (Install.cmd), certificate script and install guide (English/Hebrew).

[Unreleased]: https://github.com/adirel/granny-view/compare/v0.1.7-alpha...HEAD
[0.1.7-alpha]: https://github.com/adirel/granny-view/compare/v0.1.6-alpha...v0.1.7-alpha
[0.1.6-alpha]: https://github.com/adirel/granny-view/compare/v0.1.5-alpha...v0.1.6-alpha
[0.1.5-alpha]: https://github.com/adirel/granny-view/compare/v0.1.4-alpha...v0.1.5-alpha
[0.1.4-alpha]: https://github.com/adirel/granny-view/compare/v0.1.3-alpha...v0.1.4-alpha
[0.1.3-alpha]: https://github.com/adirel/granny-view/compare/v0.1.2-alpha...v0.1.3-alpha
[0.1.2-alpha]: https://github.com/adirel/granny-view/compare/v0.1.1-alpha...v0.1.2-alpha
[0.1.1-alpha]: https://github.com/adirel/granny-view/compare/v0.1.0-alpha...v0.1.1-alpha
[0.1.0-alpha]: https://github.com/adirel/granny-view/releases/tag/v0.1.0-alpha

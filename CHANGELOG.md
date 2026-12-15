# Changelog

All notable changes to Granny View are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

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

[Unreleased]: https://github.com/adirel/granny-view/compare/v0.1.0-alpha...HEAD
[0.1.0-alpha]: https://github.com/adirel/granny-view/releases/tag/v0.1.0-alpha

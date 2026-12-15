<div align="center">

# ☀ Granny View

**Plug in the camera card. See the new photos. Press one button. Done.**

![status](https://img.shields.io/badge/status-in%20development-orange)
![release](https://img.shields.io/github/v/release/adirel/granny-view?include_prereleases)
![build](https://img.shields.io/github/actions/workflow/status/adirel/granny-view/build.yml)
![platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6)
![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![languages](https://img.shields.io/badge/languages-Hebrew%20%7C%20English-2EC4B6)
![license](https://img.shields.io/badge/license-MIT-green)

</div>

> 💛 **Made with love for our Granny.**
> This little app was built so Granny can bring her trip photos from the camera to the computer
> with one press of a button: no folders, no fuss, just her memories, safe and sorted.

<div dir="rtl">

> 💛 **נבנה באהבה בשביל סבתא שלנו.**
> האפליקציה הקטנה הזו נבנתה כדי שסבתא תוכל להעביר את התמונות מהטיולים שלה מהמצלמה למחשב
> בלחיצת כפתור אחת: בלי תיקיות ובלי בלגן, רק הזיכרונות שלה, שמורים ומסודרים.

</div>

## What it does

Granny View lives quietly next to the clock (in the system tray). When an **SD card** or a **camera** is
connected, it pops up a bright, summery window showing only the photos that were **not copied yet**,
newest first and grouped by the day they were taken. Everything is selected; untick what you don't
want and press **"Sync X photos"**. The photos are copied to `Pictures\<today's date>`.

- Right-click a photo to **Select**, **Unselect** or **Edit** it.
- Basic editing with a live preview: brightness, contrast, saturation, warmth, exposure, rotate.
  **Save**, **Save copy** or **Discard**. The card itself is never changed.
- Hebrew and English, with full right-to-left support.
- A ⚙ settings screen: save folder, language, start with Windows, auto-open, and more.

## Install

See [docs/INSTALL.md](docs/INSTALL.md).

## How to use

1. Plug in the SD card or connect the camera.
2. Look at the photos. Untick the ones you don't want.
3. Press **Sync**. The photos are in your Pictures folder under today's date.

## Build from source

Requires Windows 10/11 and the .NET 10 SDK.

```powershell
dotnet build
dotnet test tests/GrannyView.Core.Tests
```

## Roadmap / Status

- ✅ Project scaffold, CI and destination naming
- ✅ App shell: tray, start with Windows, summer theme, Hebrew/English
- ⏳ Detect SD cards and cameras (Windows import service)
- ✅ Remember already-copied photos
- ✅ Edit recipe, file naming and plural texts
- ✅ SD card folder-scan fallback
- ✅ Sync engine (copy, edits, cancel, card removed)
- ✅ Settings storage
- ✅ Photo grid with day groups and selection
- ✅ Live edit screen
- ✅ Blurred sync progress overlay
- ✅ Settings screen
- ✅ Summer polish and accessibility
- 🚧 Installer and first release (package and install guide ready; release after real-device testing)

## Documentation

- [Design](docs/superpowers/specs/2026-12-15-granny-view-design.md)
- [Implementation plan](docs/superpowers/plans/2026-12-15-granny-view.md)
- [Changelog](CHANGELOG.md)

## License

[MIT](LICENSE)

# DPlayer — by Muhammad Daud

Official product page: https://www.ddownloader.tech/dplayer

Version 0.1.0 Windows x64 development preview. DPlayer is a Windows-only product; no Linux, macOS or Android DPlayer installer or release is offered. Independent WinForms frontend using libmpv, with local audio/video playback, playlist, drag and drop, seek, volume, speed, fullscreen, audio and subtitle tracks, and a standalone per-user installer. The desktop shortcut is selected by default.

The app checks for new versions at startup and every five minutes while running, linking to the official site. No push service or unverified automatic installation. Upstream mpv code and notices are preserved.

## Build
Windows CI compiles the .NET 8 frontend and uses the MSYS2 UCRT64 mpv runtime to validate playback and installer/shortcut creation. Run scripts/icon.ps1 from the repository root before publishing locally. See docs/RELEASE.md for release gates. This preview is not a cleared public release.

Frontend license: GPL-2.0-or-later; see NOTICE.md and upstream licenses.

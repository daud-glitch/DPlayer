# Independent release and integration
Official page: https://www.ddownloader.tech/dplayer.
Proposed feed: /dplayer/updates/latest.json with JSON {"version":"1.0.0"} only after actual publication. Proposed assets: /dplayer/files/vX.Y.Z/DPlayer-Setup-X.Y.Z-x64.exe, portable ZIP, SHA256SUMS, signed manifest and corresponding sources. Publish feed last. Use short caching.

DDownloader should optionally install DPlayer independently from the official website after validating the authenticated manifest and installer. Keep current DDownloader torrent streaming until tested. Resolve installed DPlayer executable for completed local files. No DDownloader or Android change is part of this preview.

Release gates: pin runtime dependencies, license/provenance audit, exact corresponding sources, sign releases, Windows 10/11 GUI playback tests (video, audio, subtitles, seeking, hardware and software decoding), installer/uninstall, desktop shortcut, upgrade and website feed tests. Persistent history, media library, PiP and authenticated in-app install remain future work. Confirm name/trademark availability.

Preview CI now produces installer, portable package, runtime package inventory and SHA256SUMS as a restricted-duration Actions artifact after audio/video timeline smoke tests and install/uninstall checks. These checks do not establish GPU output, full GUI quality, Authenticode signing, or redistribution compliance. The site must not serve preview artifacts as a production update. The upstream OSS-Fuzz workflow is scoped to changes outside the independent frontend; the fork is not an OSS-Fuzz project registration.

Installed GUI smoke test starts the real Windows form and requires video dimensions and timeline progress. Manual visual, GPU, subtitle and upgrade acceptance remain required. A website staging helper refuses unsigned installers and missing manifest, signature or corresponding-source archives. It does not verify the separate manifest signature or publish a feed: release operator must verify these independently. The installer uses a per-user location; DDownloader can offer the official product page and preserve its integrated streaming player. Never auto-execute an unsigned download.

## Supported platform
DPlayer ships only for Windows x64. Do not publish DPlayer packages or offer its installation on Linux, macOS or Android. Inherited mpv source and its engine maintenance workflows remain available for actual engine changes; frontend-only changes do not need the upstream cross-platform build or OSS-Fuzz jobs. The independent DPlayer Windows workflow and lint remain active.

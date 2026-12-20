# ScrollSnap plan
Commit and verify each milestone in order.
1. Scaffold repository, then solution, tray and global shortcut.
2. Select physical screen coordinates and capture a frame.
3. Scroll and settle with cancellation and safety limits.
4. Stitch vertical frames and test synthetic reconstructions.
5. Preview, edit and export.
6. Persist preferences and startup registration.
7. Publish self-contained x64 and package per user.
8. Build static Astro site with release metadata.
9. Validate pull requests and publish releases and Pages.
Prefer local processing. Defer horizontal scrolling and ARM64 pending native runtime support.
Local verification uses SDK 11 targeting .NET 8 and self-contained win-x64 tests because the shared .NET 8 runtime is absent.

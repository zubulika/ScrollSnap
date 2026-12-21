# Scroll Snapper

Windows 10 1903+ and Windows 11, x64. Scroll Snapper captures and stitches local vertical screenshots.

Open Scroll Snapper from the Start menu to show its desktop window; the tray icon stays available for quick access. Press Ctrl+Shift+S or choose Capture from the tray menu. Scrollable areas exposed through Windows UI Automation are highlighted while selecting; click a highlighted pane or drag a custom region. Auto mode scrolls for you. Choose Wheel to scroll the page yourself, then choose Finish to review the stitched image or Discard to abandon it. Esc cancels selection or finishes a running capture. Keep the pointer over the target while capturing. Review supports Mark, Crop, Reset, Copy, and PNG/JPEG/PDF export. Optional locally generated capture chimes can be disabled in Settings.

## Development

Install the .NET 8 SDK, Visual Studio's desktop C++ redistributable (x64), Node 24 and the pinned Velopack CLI (`dotnet tool install --global vpk --version 1.2.161`). Open app\ScrollSnap.sln in Visual Studio or use PowerShell from the repository root.

For the development shell, run `.\dev.ps1` from the repository root in PowerShell. This starts the app under the .NET SDK's `dotnet watch` in Debug mode. Supported C# edits are applied with Hot Reload; edits that cannot be applied to the running process trigger a rebuild and app restart. WPF XAML Hot Reload is available when running under Visual Studio with its debugger attached; from the shell, XAML and other rebuild-required edits restart the app. A restart resets the app's in-memory state. Press Ctrl+C in the shell to stop the watcher and app. To launch once without watching, use `dotnet run --project app\ScrollSnap.App`. Debug builds run as `Scroll Snapper Dev` (`ScrollSnap.Dev.exe`), use `Ctrl+Shift+D`, and store settings/logs and the Windows startup entry separately from the installed release.

    dotnet build app
    dotnet test app
    .\installer\build.ps1 -Version 0.1.0
    Set-Location website
    npm ci
    npm run dev

The Velopack installer is written to `artifacts\velopack`. For a local app smoke test, run `dotnet test app`, then `dotnet run --project app\ScrollSnap.App`; use a long, ordinary web page, try both Auto and Wheel modes, Finish and Discard, and verify review, copy, and export. These checks exercise real Windows capture and input and should be repeated on the Windows versions, DPI scales, and target apps you plan to support. The current automated suite covers stitching and core capture-session state, not interactive UI, installation, or end-to-end screenshots, so a successful build/test run alone does not establish production readiness.

The dev site uses http://localhost:48371. Run `npm run build` for static output. GitHub Actions verifies pull requests and pushes to `main` with .NET tests, CodeQL, NuGet/npm dependency audits, and a website build; any NuGet vulnerability and high/critical npm advisory blocks a release. Pushing a `vX.Y.Z` tag runs the same gates, then builds and publishes the Windows Velopack installer, full package, update feed and (when a prior Velopack release is available) delta package before deploying GitHub Pages. Configure GitHub Pages to use Actions before the first tagged release. Release downloads include a SHA256 checksum. The first Velopack release establishes the delta base; if no prior Velopack package exists, users receive the full update instead. Users of the previous Inno Setup installer must install the first Velopack release manually before future updates can be automatic.

## Limits

Capture reads visible pixels. Keep other windows off the target and avoid private material. Windows Graphics Capture uses a monitor session on Windows 10 2004+, with BitBlt for older builds, cross-monitor selections and failures. Protected surfaces can appear black. Elevated apps, nested panes and custom-rendered scrollbars may ignore input. UI Automation takes precedence over wheel injection and message delivery. The app leaves the document scrolled.

Scrollable-pane highlighting depends on the target app exposing UI Automation scroll patterns; otherwise drag the region manually. Sticky headers, footers and narrow scrollbars are detected heuristically. Animation, repeating rows, blank space, hover effects or large scroll steps can create seams or stop capture. Safety limits are 300 steps, 30,000 rows or about 90 megapixels. Large images require ample memory. Horizontal scrolling and native ARM64 builds are deferred.

No telemetry. Velopack-installed releases check the Vercel-hosted update endpoint at startup and from the About page; it looks up the latest GitHub release with a server-side token. The app asks before downloading and restarting, and Velopack uses a delta when available with a full-package fallback. Vercel Production must have the sensitive `GITHUB_TOKEN` environment variable set. Versions 1.0.0–1.0.2 use the old direct GitHub check and must install 1.0.3 once manually to switch to the new endpoint. Previous Inno Setup users must also install a Velopack release manually before future updates can be automatic. Installed-release settings and logs are in `%LOCALAPPDATA%\ScrollSnap`; Debug settings and logs are in `%LOCALAPPDATA%\ScrollSnap-Dev`. Clipboard history and sync follow Windows preferences. Unsigned preview installers may trigger SmartScreen.

MIT. Third-party dependencies retain their own licenses.

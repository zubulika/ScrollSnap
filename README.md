# ScrollSnap

Windows 10 1903+ and Windows 11, x64. Local vertical scrolling screenshots.

Run ScrollSnap.App, right-click its navy tray icon for Settings or press Ctrl+Shift+S. Drag inside the scrolling pane or click a window. Leave the pointer still during capture. Esc cancels selection or finishes a running scan. Mark draws a rectangle. Crop keeps the region you drag. Reset restores the original.

## Development

Install .NET 8 SDK, Visual Studio's desktop C++ redistributable (x64), Node 24 and Inno Setup 6. Open app/ScrollSnap.sln in Visual Studio or use PowerShell from the repository root.

    dotnet build app
    dotnet test app
    dotnet run --project app/ScrollSnap.App
    ./installer/build.ps1 -Version 0.1.0
    Set-Location website
    npm ci
    npm run dev

The installer is written to artifacts. The dev site uses http://localhost:48371. Run npm run build for static output. Configure GitHub Pages to deploy from Actions before pushing a vX.Y.Z tag. Release builds supply the exact installer link and SHA256. Development links to the latest release.

## Limits

Capture reads visible pixels. Keep other windows off the target and avoid private material. Windows Graphics Capture uses a monitor session on Windows 10 2004+, with BitBlt for older builds, cross-monitor selections and failures. Protected surfaces can appear black. Elevated apps, nested panes and custom-rendered scrollbars may ignore input. UI Automation takes precedence over wheel injection and message delivery. The app leaves the document scrolled.

Sticky headers, footers and narrow scrollbars are detected heuristically. Animation, repeating rows, blank space, hover effects or large scroll steps can create seams or stop capture. Safety limits are 300 steps, 30,000 rows or about 90 megapixels. Large images require ample memory. Horizontal scrolling and native ARM64 builds are deferred.

No telemetry or updater. Settings and diagnostic logs are in %LOCALAPPDATA%/ScrollSnap. Clipboard history and sync follow Windows preferences. Unsigned preview installers may trigger SmartScreen.

MIT. Third-party dependencies retain their own licenses.

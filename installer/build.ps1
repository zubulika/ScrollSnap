param([ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version='0.1.0')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
dotnet publish app/ScrollSnap.App -c Release -r win-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -p:Version=$Version -p:DebugType=None -o artifacts/publish
if($LASTEXITCODE){throw 'Publish failed'}
$vpk=Get-Command vpk -ErrorAction SilentlyContinue
if(!$vpk){throw 'Install the pinned Velopack CLI first: dotnet tool install --global vpk --version 1.2.161'}
vpk pack --packId ScrollSnap --packVersion $Version --packDir artifacts/publish --mainExe ScrollSnap.App.exe --packTitle 'Scroll Snapper' --icon app/ScrollSnap.App/snap.ico --outputDir artifacts/velopack --channel win --runtime win-x64
if($LASTEXITCODE){throw 'Velopack packaging failed'}
Get-FileHash "artifacts/velopack/ScrollSnap-win-Setup.exe" -Algorithm SHA256

param([ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version='0.1.0')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
dotnet publish app/ScrollSnap.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Version=$Version -p:DebugType=None -o artifacts/publish
if($LASTEXITCODE){throw 'Publish failed'}
$iscc="${env:ProgramFiles(x86)}/Inno Setup 6/ISCC.exe"
if(!(Test-Path $iscc)){$iscc=(Get-Command ISCC.exe).Source}
& $iscc /Qp "/DVersion=$Version" installer/ScrollSnap.iss
if($LASTEXITCODE){throw 'Installer failed'}
Get-FileHash "artifacts/ScrollSnap-Setup-$Version.exe"

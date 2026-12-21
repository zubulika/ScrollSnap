$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'app\ScrollSnap.App'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error 'The .NET 8 SDK is required. Install it, then run this script again.'
    exit 1
}

& dotnet watch --non-interactive --project $project run
exit $LASTEXITCODE

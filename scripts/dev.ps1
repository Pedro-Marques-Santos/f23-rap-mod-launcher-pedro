param([ValidateSet('build','run','test')][string]$Action = 'run')
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskDotnet = if (Get-Command dotnet -ErrorAction SilentlyContinue) { (Get-Command dotnet).Source }
    else { Join-Path $env:LOCALAPPDATA 'F123Launcher\dotnet\dotnet.exe' }
if (!(Test-Path -LiteralPath $taskDotnet)) { throw 'Instale o SDK .NET 10 para Windows x64.' }
Push-Location $taskRoot
try {
    switch ($Action) {
        build { & $taskDotnet build F123Launcher.slnx }
        run { & $taskDotnet run --project src/F123Launcher.App }
        test { & $taskDotnet run --project tests/F123Launcher.SmokeTests }
    }
    if ($LASTEXITCODE -ne 0) { throw "dotnet terminou com código $LASTEXITCODE" }
} finally { Pop-Location }

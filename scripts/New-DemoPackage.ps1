param([string]$OutputDirectory = (Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts'))
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$taskStaging = Join-Path ([IO.Path]::GetTempPath()) ('F123Demo-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Join-Path $taskStaging 'content') | Out-Null
try {
    $taskPayload = Join-Path $taskStaging 'content\demo.txt'
    Set-Content -LiteralPath $taskPayload -Value 'Pacote fictício para testar a biblioteca; não instalar no jogo.' -Encoding utf8
    $taskManifest = @{
        schemaVersion = 1; id = 'example.demo'; name = 'Demonstração local'; author = 'Seu nome';
        version = '0.1.0'; game = 'f1-23'; description = 'Pacote sintético, sem arquivos do jogo.';
        files = @(@{source = 'content/demo.txt'; target = 'launcher_demo/demo.txt'; sha256 = (Get-FileHash -LiteralPath $taskPayload -Algorithm SHA256).Hash.ToLowerInvariant()})
    }
    $taskManifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskStaging 'manifest.json') -Encoding utf8
    $taskZip = Join-Path $OutputDirectory 'example.demo.zip'
    Compress-Archive -Path (Join-Path $taskStaging '*') -DestinationPath $taskZip -Force
    Write-Output $taskZip
} finally {
    # This directory was created above under the OS temp directory with a unique GUID.
    if ((Split-Path $taskStaging -Parent) -ne [IO.Path]::GetTempPath().TrimEnd('\')) { throw 'Pasta temporária inesperada.' }
    Remove-Item -LiteralPath $taskStaging -Recurse -Force
}

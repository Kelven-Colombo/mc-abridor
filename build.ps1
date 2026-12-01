# Compila o MC Abridor e coloca o .exe em dist\
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet build MC-Abridor.csproj -c Release -nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Falha na compilacao.' }
New-Item -ItemType Directory -Force dist | Out-Null
Copy-Item 'bin\Release\net48\MC-Abridor.exe' 'dist\MC-Abridor.exe' -Force
Write-Host "Pronto: $(Resolve-Path dist\MC-Abridor.exe)"

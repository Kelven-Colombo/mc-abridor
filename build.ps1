# Compila o MC Launcher e coloca o .exe em dist\
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet build MC-Launcher.csproj -c Release -nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Falha na compilacao.' }
New-Item -ItemType Directory -Force dist | Out-Null
Copy-Item 'bin\Release\net48\MC-Launcher.exe' 'dist\MC-Launcher.exe' -Force
# Mesmo arquivo com o nome antigo: o MC Abridor 1.1 so se atualiza baixando "MC-Abridor.exe" da release.
# Publique os dois na release enquanto houver PC com a versao antiga.
Copy-Item 'dist\MC-Launcher.exe' 'dist\MC-Abridor.exe' -Force
Write-Host "Pronto: $(Resolve-Path dist\MC-Launcher.exe) (+ MC-Abridor.exe, para quem tem a versao antiga)"

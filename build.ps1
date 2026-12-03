# Compila o MC Launcher e coloca o .exe em dist\
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet build MC-Launcher.csproj -c Release -nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Falha na compilacao.' }
New-Item -ItemType Directory -Force dist | Out-Null
Copy-Item 'bin\Release\net48\MC-Launcher.exe' 'dist\MC-Launcher.exe' -Force
# Mesmo arquivo com o nome antigo: o botao de download do MC Hub ainda baixa "MC-Abridor.exe".
# Publique os dois na release enquanto o MC Hub nao apontar para MC-Launcher.exe.
Copy-Item 'dist\MC-Launcher.exe' 'dist\MC-Abridor.exe' -Force
Write-Host "Pronto: $(Resolve-Path dist\MC-Launcher.exe) (+ MC-Abridor.exe, para o link do MC Hub)"

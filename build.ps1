# Construit l'exécutable autonome puis l'installateur. À lancer dans PowerShell sous Windows 10/11.
# Prérequis : SDK .NET 10 (https://dotnet.microsoft.com/download), Inno Setup 6 (pour l'installateur).
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

Write-Host '1/3 Auto-test du noyau couleur...'
dotnet run --project tests/CoreSelfTest -c Release
if ($LASTEXITCODE -ne 0) { throw 'Auto-test en échec : build interrompu.' }

Write-Host '2/3 Publication (autonome, fichier unique, win-x64)...'
dotnet publish src/TacticalColor/TacticalColor.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
if ($LASTEXITCODE -ne 0) { throw 'Publication en échec.' }

Write-Host '3/3 Installateur...'
$iscc = @("$env:ProgramFiles(x86)\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) { & $iscc installer/TacticalColor.iss; Write-Host 'Installateur : dist\TacticalColor-Setup-1.0.0.exe' }
else { Write-Warning 'Inno Setup 6 introuvable : seul publish\TacticalColor.exe a été produit.' }

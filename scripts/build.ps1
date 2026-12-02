# Clean-room build: chạy trên máy sạch có .NET 8 SDK.
$ErrorActionPreference = "Stop"
Set-Location (Split-Path $PSScriptRoot -Parent)
dotnet restore
dotnet build -c Release --no-restore
dotnet test tests/PianoTiles.Core.Tests -c Release --no-build
dotnet publish src/PianoTiles.App -c Release -r win-x64 --self-contained false -o publish
Write-Host "OK -> publish/PianoTiles.App.exe"

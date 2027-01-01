# Builds and tests, then copies the mod to the game's local mods folder. Close the game first.
$ErrorActionPreference = 'Stop'
if (Get-Process Cities -ErrorAction SilentlyContinue) { throw 'Close Cities: Skylines first.' }
& "$PSScriptRoot\build.ps1"
& powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\test.ps1"
if ($LASTEXITCODE -ne 0) { throw 'The tests failed. Nothing was installed.' }
$source = "$PSScriptRoot\bin\CS1_CityCheck\CS1_CityCheck.dll"
$target = Join-Path $env:LOCALAPPDATA 'Colossal Order\Cities_Skylines\Addons\Mods\CS1_CityCheck\CS1_CityCheck.dll'
New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
Copy-Item $source $target -Force
if ((Get-FileHash $source).Hash -ne (Get-FileHash $target).Hash) { throw "$target differs from the build." }
Write-Output "INSTALLED $target"

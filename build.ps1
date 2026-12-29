# Builds the mod with the .NET 3.5 compiler in Windows, against the game's own assemblies.
# -ToShare builds it with the version for the Workshop, in bin\share\Content.
param([string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines', [switch]$ToShare)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'Cities_Data\Managed'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
$refs = 'mscorlib', 'System', 'System.Core', 'System.Xml', 'UnityEngine', 'ICities', 'ColossalManaged', 'Assembly-CSharp', 'Assembly-CSharp-firstpass' |
    ForEach-Object { "/reference:$managed\$_.dll" }
$out = Join-Path $PSScriptRoot 'bin\CS1_CityCheck'
if ($ToShare) { $out = Join-Path $PSScriptRoot 'bin\share\Content'; $refs = @($refs) + '/define:WORKSHOP' }
New-Item -ItemType Directory -Force $out | Out-Null
& $csc /nologo /noconfig /nostdlib /target:library /optimize+ /warn:4 $refs "/out:$out\CS1_CityCheck.dll" "$PSScriptRoot\src\CityCheck\*.cs"
if ($LASTEXITCODE -ne 0) { throw "The build failed with exit code $LASTEXITCODE" }
Get-Item "$out\CS1_CityCheck.dll" | Select-Object Name, Length

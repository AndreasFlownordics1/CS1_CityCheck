# Runs the checks that need no game to run.
param([string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines')
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
$bin = "$PSScriptRoot\bin"
$s = "$PSScriptRoot\src\CityCheck"
New-Item -ItemType Directory -Force $bin | Out-Null
& $csc /nologo /optimize+ /warn:4 "/out:$bin\Tests.exe" "$s\Kinds.cs" "$s\Settings.cs" "$s\Reach.cs" "$s\LogLine.cs" "$s\Memory.cs" "$s\Text.cs" "$PSScriptRoot\tests\Tests.cs"
if ($LASTEXITCODE -ne 0) { throw 'The tests did not build.' }
& "$bin\Tests.exe"
exit $LASTEXITCODE

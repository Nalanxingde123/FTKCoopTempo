param([string]$OutputDir = (Join-Path $PSScriptRoot 'bin'))
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$root = Split-Path -Parent $PSScriptRoot
$files = @('Tempo.cs','SceneTimings.cs','PartySync.cs','TempoPanel.cs','InputGuard.cs','Plugin.cs','tests\GuiStubs.cs','tests\Stubs.cs','tests\Simulation.cs','tests\PanelChecks.cs') | ForEach-Object {Join-Path $root $_}
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
$exe = Join-Path $OutputDir 'Simulation.exe'
& $compiler /nologo /target:exe /reference:System.Drawing.dll /codepage:65001 /warn:4 "/out:$exe" $files
if($LASTEXITCODE -ne 0) { throw 'Tests did not compile' }
& $exe
if($LASTEXITCODE -ne 0) {throw 'Simulation failed'}

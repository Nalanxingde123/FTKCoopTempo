param(
    [Parameter(Mandatory=$true)][string]$GameDir,
    [string]$OutputDir = (Join-Path $PSScriptRoot 'bin')
)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$managed = Join-Path $GameDir 'FTK_Data\Managed'
$refs = @('mscorlib','System','System.Core','UnityEngine','UnityEngine.CoreModule',
          'UnityEngine.InputModule','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','UnityEngine.UI','UnityEngine.UIModule',
          'Assembly-CSharp','Assembly-CSharp-firstpass','Photon3Unity3D') | ForEach-Object { Join-Path $managed "$_.dll" }
$refs += Join-Path $GameDir 'BepInEx\core\BepInEx.dll'
$refArgs = foreach ($ref in $refs) {
    if (!(Test-Path -LiteralPath $ref -PathType Leaf)) { throw "Missing reference $ref" }
    "/reference:$ref"
}
$files = @('Tempo.cs','SceneTimings.cs','PartySync.cs','TempoPanel.cs','InputGuard.cs','Plugin.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
$dll = Join-Path $OutputDir 'FTKCoopTempo.dll'
# Use the game's actual Mono 2.0 API surface, including mscorlib. No NuGet restore.
& $compiler /nologo /noconfig /nostdlib+ /target:library /platform:anycpu /optimize+ /codepage:65001 /warn:4 "/out:$dll" $refArgs $files
if ($LASTEXITCODE -ne 0) { throw "Compiler exit code $LASTEXITCODE" }
Get-FileHash -LiteralPath $dll

# Windows PowerShell 5.1, .NET Framework 4.x, Windows SDK 10
[CmdletBinding()]
param(
    [string]$AssetRoot,
    [string]$WindowsMetadata,
    [switch]$Test
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    throw 'The x64 .NET Framework C# compiler is required.'
}
if (!$WindowsMetadata) {
    $sdk = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\UnionMetadata'
    $version = Get-ChildItem -Directory -Path $sdk -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^\d+\.\d+\.\d+\.\d+$' -and
            (Test-Path -LiteralPath (Join-Path $_.FullName 'Windows.winmd')) } |
        Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
    if (!$version) { throw 'Install the Windows 10/11 SDK or pass -WindowsMetadata <path to Windows.winmd>.' }
    $WindowsMetadata = Join-Path $version.FullName 'Windows.winmd'
}
$WindowsMetadata = (Resolve-Path -LiteralPath $WindowsMetadata).Path
$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$flags = @('/nologo', '/unsafe', '/optimize+', '/platform:x64',
    "/r:$WindowsMetadata", '/r:System.Runtime.dll', '/r:System.Runtime.WindowsRuntime.dll')
$files = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Recurse -File -Filter '*.cs' |
    Sort-Object FullName | ForEach-Object { $_.FullName })

if (!$AssetRoot) {
    # Compile the complete source tree but only run headless, asset-free checks.
    $check = Join-Path $out 'SourceCheck.exe'
    & $compiler @flags /target:exe /main:SourceCheck "/out:$check" @files
    if ($LASTEXITCODE) { throw 'Source compilation failed.' }
    & $check
    if ($LASTEXITCODE) { throw 'Source checks failed.' }
    return
}

$resources = [ordered]@{
    'song.pcm' = 'pcm'
    'track.fp' = 'fp'
    'anim_hd_q.bin' = 'clips'
    'timing.bin' = 'timing'
    'dance.bin' = 'dance'
    'mon_true.pcm' = 'mon_pcm'
    'mon_true.fp' = 'mon_fp'
    'mon.bin' = 'mon_bin'
    'sfx_v49.bin' = 'sfx_bin'
    'costumes.bin' = 'costumes'
    'teal.fp' = 'teal_fp'
    'ice.fp' = 'ice_fp'
    'duo.bin' = 'shrine'
    'duet.fp' = 'duo_fp'
    'rain.fp' = 'rain_fp'
    'focus.bin' = 'focus'
}
$AssetRoot = (Resolve-Path -LiteralPath $AssetRoot).Path
$missing = @((@('miku.ico') + @($resources.Keys)) | Where-Object {
    !(Test-Path -LiteralPath (Join-Path $AssetRoot $_) -PathType Leaf)
})
if ($missing.Count) { throw ('Missing local resources: ' + ($missing -join ', ')) }
$flags += '/win32icon:' + (Join-Path $AssetRoot 'miku.ico')
foreach ($key in $resources.Keys) {
    $flags += '/resource:' + (Join-Path $AssetRoot $key) + ',' + $resources[$key]
}
$app = Join-Path $out 'MIKU-Stage-4.9.20.exe'
& $compiler @flags /target:winexe /main:Pet "/out:$app" @files
if ($LASTEXITCODE) { throw 'Application compilation failed.' }
Write-Host "Built $app"
if ($Test) {
    $log = Join-Path $out 'test.log'
    $errors = Join-Path $out 'test-errors.log'
    $p = Start-Process -FilePath $app -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput $log -RedirectStandardError $errors
    Get-Content -LiteralPath $log, $errors
    if ($p.ExitCode) { throw "Self-test failed ($($p.ExitCode))." }
}

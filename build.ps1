# Windows PowerShell 5.1, .NET Framework 4.x, Windows SDK 10
[CmdletBinding()]
param(
    [string]$AssetRoot,
    [string]$WindowsMetadata,
    [switch]$PlayerOnly,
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
$flags += '/resource:' + (Join-Path $PSScriptRoot 'LICENSE') + ',LICENSE'
$files = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Recurse -File -Filter '*.cs' |
    Sort-Object FullName | ForEach-Object { $_.FullName })

if (!$AssetRoot) {
    if ($PlayerOnly) { throw 'Pass -AssetRoot with -PlayerOnly.' }
    # Compile the complete source tree but only run headless, asset-free checks.
    $check = Join-Path $out 'SourceCheck.exe'
    & $compiler @flags /target:exe /main:SourceCheck "/out:$check" @files
    if ($LASTEXITCODE) { throw 'Source compilation failed.' }
    & $check
    if ($LASTEXITCODE) { throw 'Source checks failed.' }
    return
}
$filename = 'MIKU-Stage-4.9.20.exe'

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
if ($PlayerOnly) {
    $filename = 'MIKU-Stage-4.9.20-win-x64.exe'
    $flags += '/define:PLAYER_ONLY'
    foreach ($file in @('song.pcm','mon_true.pcm','sfx_v49.bin')) { $resources.Remove($file) }
}
$AssetRoot = (Resolve-Path -LiteralPath $AssetRoot).Path
$missing = @((@('miku.ico') + @($resources.Keys)) | Where-Object {
    !(Test-Path -LiteralPath (Join-Path $AssetRoot $_) -PathType Leaf)
})
if ($missing.Count) { throw ('Missing local resources: ' + ($missing -join ', ')) }
$flags += '/win32icon:' + (Join-Path $AssetRoot 'miku.ico')
foreach ($key in $resources.Keys) {
    $path = Join-Path $AssetRoot $key
    if ($PlayerOnly -and $key -eq 'focus.bin') {
        # Preserve cue metadata and transparent character frames. Exclude the
        # recorded picture-in-picture feed from the standalone distribution.
        $clean = Join-Path $out 'focus-player.bin'
        $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($path))
        try {
            $writer = [IO.BinaryWriter]::new([IO.File]::Create($clean))
            try {
                $count = $reader.ReadInt32()
                $writer.Write($count)
                for ($i = 0; $i -lt $count; $i++) {
                    $writer.Write($reader.ReadBytes(40))
                    $face = $reader.ReadInt32()
                    if ($face -lt 0 -or $face -gt ($reader.BaseStream.Length - $reader.BaseStream.Position)) {
                        throw "Invalid face at cue $i"
                    }
                    $writer.Write($face)
                    if ($face) { $writer.Write($reader.ReadBytes($face)) }
                    $panel = $reader.ReadInt32()
                    if ($panel -lt 0 -or $panel -gt ($reader.BaseStream.Length - $reader.BaseStream.Position)) {
                        throw "Invalid panel at cue $i"
                    }
                    $reader.BaseStream.Position += $panel
                    $writer.Write([int]0)
                }
                if ($reader.BaseStream.Position -ne $reader.BaseStream.Length) { throw 'Invalid focus.bin length.' }
            } finally { $writer.Dispose() }
        } finally { $reader.Dispose() }
        $path = $clean
    }
    $flags += '/resource:' + $path + ',' + $resources[$key]
}
$app = Join-Path $out $filename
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

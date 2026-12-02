param(
    [string]$Configuration = "Release",
    [switch]$SkipPck,
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$SrcDir = Join-Path $RepoRoot "src"
$TestsProj = Join-Path $RepoRoot "tests\XueGod.Tests\XueGod.Tests.csproj"
$GameRoot = Split-Path -Parent (Split-Path -Parent $RepoRoot)
$TargetModDir = Join-Path $GameRoot "mods\XueGod"
$GodotConsole = "D:\Tools\Godot_mono\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64_console.exe"

if (-not $SkipTests) {
    Write-Host "==> Running unit tests..." -ForegroundColor Cyan
    dotnet test $TestsProj -c $Configuration --nologo
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

Write-Host "==> Building XueGod.dll ($Configuration)..." -ForegroundColor Cyan
dotnet build (Join-Path $SrcDir "XueGod.csproj") -c $Configuration --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not $SkipPck) {
    if (-not (Test-Path $GodotConsole)) {
        throw "Godot 4.5.1 Mono console executable not found at: $GodotConsole"
    }
    New-Item -ItemType Directory -Force -Path $TargetModDir | Out-Null
    $PckOut = Join-Path $TargetModDir "XueGod.pck"

    Write-Host "==> Importing Godot resources (headless)..." -ForegroundColor Cyan
    Push-Location $SrcDir
    try {
        & $GodotConsole --headless --path . --import --quit
        Write-Host "==> Exporting XueGod.pck -> $PckOut" -ForegroundColor Cyan
        & $GodotConsole --headless --path . --export-pack "BasicExport" $PckOut
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
    finally {
        Pop-Location
    }
}

Write-Host "==> Deployed mod artifacts in ${TargetModDir}:" -ForegroundColor Green
Get-ChildItem $TargetModDir | Select-Object Name, Length, LastWriteTime | Format-Table -AutoSize

param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [bool]$SelfContained = $true,
    [bool]$LauncherSingleFile = $true,
    [bool]$OverlaySingleFile = $true
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$launcherProject = Join-Path $repoRoot "src/CatAgent.Launcher/CatAgent.Launcher.csproj"
$overlayProject = Join-Path $repoRoot "src/CatAgent.Overlay/CatAgent.Overlay.csproj"
$launcherPublishDir = Join-Path $repoRoot "src/CatAgent.Launcher/bin/$Configuration/net8.0/$Runtime/publish"
$overlayRuntimeDir = Join-Path $repoRoot "src/CatAgent.Overlay/bin/$Configuration/net8.0-windows/$Runtime"
$overlayPublishDir = Join-Path $overlayRuntimeDir "publish"
$bundleDir = Join-Path $repoRoot "dist/$Runtime"

if (-not (Test-Path $launcherProject)) {
    throw "Launcher project not found: $launcherProject"
}

if (-not (Test-Path $overlayProject)) {
    throw "Overlay project not found: $overlayProject"
}

if (Test-Path $launcherPublishDir) {
    Remove-Item -LiteralPath $launcherPublishDir -Recurse -Force
}

if (Test-Path $overlayPublishDir) {
    Remove-Item -LiteralPath $overlayPublishDir -Recurse -Force
}

if (Test-Path $bundleDir) {
    Remove-Item -LiteralPath $bundleDir -Recurse -Force
}

New-Item -ItemType Directory -Path $bundleDir -Force | Out-Null

$launcherPublishArgs = @(
    "publish",
    "-c", $Configuration,
    "-r", $Runtime,
    "-p:PublishSingleFile=$LauncherSingleFile",
    "-p:SelfContained=$SelfContained"
)

$overlayPublishArgs = @(
    "publish",
    "-c", $Configuration,
    "-r", $Runtime,
    "-p:PublishSingleFile=$OverlaySingleFile",
    "-p:SelfContained=$SelfContained"
)

Write-Host "[bundle] publish launcher..."
dotnet @launcherPublishArgs $launcherProject

Write-Host "[bundle] publish overlay..."
dotnet @overlayPublishArgs $overlayProject

$launcherExe = Join-Path $launcherPublishDir "CatAgent.Launcher.exe"
$overlayExe = Join-Path $overlayPublishDir "CatAgent.Overlay.exe"
$overlayImages = Join-Path $overlayPublishDir "catimages"

if (-not (Test-Path $launcherExe)) {
    throw "Launcher exe not found: $launcherExe"
}

if (-not (Test-Path $overlayExe)) {
    throw "Overlay exe not found: $overlayExe"
}

if (-not (Test-Path $overlayImages)) {
    throw "Overlay catimages directory not found: $overlayImages"
}

Write-Host "[bundle] copy launcher + overlay + assets into dist..."
Copy-Item -LiteralPath $launcherExe -Destination (Join-Path $bundleDir "catagent.exe") -Force
Copy-Item -LiteralPath $overlayExe -Destination (Join-Path $bundleDir "CatAgent.Overlay.exe") -Force
Copy-Item -LiteralPath $overlayImages -Destination (Join-Path $bundleDir "catimages") -Recurse -Force

$requiredDlls = @(
    "D3DCompiler_47_cor3.dll",
    "PenImc_cor3.dll",
    "PresentationNative_cor3.dll",
    "vcruntime140_cor3.dll",
    "wpfgfx_cor3.dll"
)

foreach ($dll in $requiredDlls) {
    $source = $null
    $candidatePaths = @(
        (Join-Path $overlayPublishDir $dll),
        (Join-Path $overlayRuntimeDir $dll)
    )

    foreach ($candidate in $candidatePaths) {
        if (Test-Path $candidate) {
            $source = $candidate
            break
        }
    }

    if ($null -eq $source) {
        throw "Required overlay runtime DLL not found: $dll"
    }

    Copy-Item -LiteralPath $source -Destination (Join-Path $bundleDir $dll) -Force
}

$readmePath = Join-Path $bundleDir "README.txt"
$readme = @(
    "CatAgent Bundle"
    ""
    "Run install script from repository root:"
    "  powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1"
    ""
    "Bundle contents:"
    "  - catagent.exe"
    "  - CatAgent.Overlay.exe"
    "  - catimages\*"
)
[System.IO.File]::WriteAllText(
    $readmePath,
    [string]::Join([Environment]::NewLine, $readme),
    [System.Text.UTF8Encoding]::new($false))

$requiredOutputs = @(
    (Join-Path $bundleDir "catagent.exe"),
    (Join-Path $bundleDir "CatAgent.Overlay.exe"),
    (Join-Path $bundleDir "catimages")
)

foreach ($required in $requiredOutputs) {
    if (-not (Test-Path $required)) {
        throw "Bundle output missing: $required"
    }
}

Write-Host "[bundle] done"
Write-Host "[bundle] output: $bundleDir"

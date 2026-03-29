param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [switch]$SkipBuild,
    [string]$InstallRoot = (Join-Path $env:LOCALAPPDATA "Programs\CatAgent"),
    [string]$BinRoot = (Join-Path $env:LOCALAPPDATA "CatAgent\bin")
)

$ErrorActionPreference = "Stop"

function Write-Utf8NoBomFile {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Content
    )

    [System.IO.File]::WriteAllText($Path, $Content, [System.Text.UTF8Encoding]::new($false))
}

function Ensure-UserPathContains {
    param([Parameter(Mandatory = $true)][string]$TargetPath)

    function Normalize-PathText {
        param([Parameter(Mandatory = $true)][string]$PathText)

        try {
            return [System.IO.Path]::GetFullPath($PathText).TrimEnd('\').ToLowerInvariant()
        }
        catch {
            return $PathText.TrimEnd('\').ToLowerInvariant()
        }
    }

    $userPath = [Environment]::GetEnvironmentVariable("Path", "User")
    if ($null -eq $userPath) {
        $userPath = ""
    }

    $segments = @($userPath -split ";" | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $targetNormalized = Normalize-PathText -PathText $TargetPath
    $exists = $segments | Where-Object { (Normalize-PathText -PathText $_) -eq $targetNormalized }

    if (-not $exists) {
        $newUserPath = if ([string]::IsNullOrWhiteSpace($userPath)) {
            $TargetPath
        }
        else {
            "$userPath;$TargetPath"
        }

        [Environment]::SetEnvironmentVariable("Path", $newUserPath, "User")
        Write-Host "[install] user PATH updated with: $TargetPath"
    }
    else {
        Write-Host "[install] user PATH already contains: $TargetPath"
    }
}

if (-not [System.Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([System.Runtime.InteropServices.OSPlatform]::Windows)) {
    throw "This installer currently supports Windows only."
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$bundleScript = Join-Path $PSScriptRoot "publish-bundle.ps1"
$bundleDir = Join-Path $repoRoot "dist/$Runtime"

if (-not $SkipBuild) {
    Write-Host "[install] building bundle..."
    & $bundleScript -Configuration $Configuration -Runtime $Runtime
}

$requiredBundlePaths = @(
    (Join-Path $bundleDir "catagent.exe"),
    (Join-Path $bundleDir "CatAgent.Overlay.exe"),
    (Join-Path $bundleDir "catimages")
)

foreach ($path in $requiredBundlePaths) {
    if (-not (Test-Path $path)) {
        throw "Bundle artifact missing: $path"
    }
}

$stagingRoot = "$InstallRoot.new"

if (Test-Path $stagingRoot) {
    Remove-Item -LiteralPath $stagingRoot -Recurse -Force
}

New-Item -ItemType Directory -Path $stagingRoot -Force | Out-Null
Copy-Item -Path (Join-Path $bundleDir "*") -Destination $stagingRoot -Recurse -Force

if (Test-Path $InstallRoot) {
    Remove-Item -LiteralPath $InstallRoot -Recurse -Force
}

Move-Item -LiteralPath $stagingRoot -Destination $InstallRoot -Force

New-Item -ItemType Directory -Path $BinRoot -Force | Out-Null

$shimPath = Join-Path $BinRoot "catagent.cmd"
$launcherPath = Join-Path $InstallRoot "catagent.exe"
$shimContent = "@echo off`r`n`"$launcherPath`" %*`r`n"
Write-Utf8NoBomFile -Path $shimPath -Content $shimContent

Ensure-UserPathContains -TargetPath $BinRoot

$envPathSegments = @($env:PATH -split ";" | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
$binNormalized = [System.IO.Path]::GetFullPath($BinRoot).TrimEnd('\').ToLowerInvariant()
$alreadyInSessionPath = $envPathSegments | Where-Object {
    try {
        [System.IO.Path]::GetFullPath($_).TrimEnd('\').ToLowerInvariant() -eq $binNormalized
    }
    catch {
        $_.TrimEnd('\').ToLowerInvariant() -eq $binNormalized
    }
}
if (-not $alreadyInSessionPath) {
    $env:PATH = "$env:PATH;$BinRoot"
}

Write-Host "[install] installed to: $InstallRoot"
Write-Host "[install] shim path: $shimPath"

$codexCommand = Get-Command codex -ErrorAction SilentlyContinue
if ($null -ne $codexCommand) {
    $codexVersionOutput = & codex --version 2>$null
    if ($LASTEXITCODE -eq 0 -and -not [string]::IsNullOrWhiteSpace($codexVersionOutput)) {
        Write-Host "[install] codex check: $codexVersionOutput"
    }
    else {
        Write-Warning "codex CLI is installed but `codex --version` failed. Run it directly and fix before using catagent."
    }
}
else {
    Write-Warning "codex CLI was not found or is not runnable. Run `codex --version` and install/login before using catagent."
}

Write-Host "[install] complete. Open a new terminal and run: catagent -- --help"

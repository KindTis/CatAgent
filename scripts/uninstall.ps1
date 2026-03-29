param(
    [string]$InstallRoot = (Join-Path $env:LOCALAPPDATA "Programs\CatAgent"),
    [string]$BinRoot = (Join-Path $env:LOCALAPPDATA "CatAgent\bin")
)

$ErrorActionPreference = "Stop"

function Remove-UserPathEntry {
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
    if ([string]::IsNullOrWhiteSpace($userPath)) {
        return
    }

    $segments = @($userPath -split ";" | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $targetNormalized = Normalize-PathText -PathText $TargetPath
    $filtered = @($segments | Where-Object { (Normalize-PathText -PathText $_) -ne $targetNormalized })
    $newUserPath = [string]::Join(";", $filtered)
    [Environment]::SetEnvironmentVariable("Path", $newUserPath, "User")
}

if (-not [System.Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([System.Runtime.InteropServices.OSPlatform]::Windows)) {
    throw "This uninstaller currently supports Windows only."
}

$shimPath = Join-Path $BinRoot "catagent.cmd"

if (Test-Path $shimPath) {
    Remove-Item -LiteralPath $shimPath -Force
    Write-Host "[uninstall] removed shim: $shimPath"
}

if (Test-Path $InstallRoot) {
    Remove-Item -LiteralPath $InstallRoot -Recurse -Force
    Write-Host "[uninstall] removed install directory: $InstallRoot"
}

if (Test-Path $BinRoot) {
    $remaining = Get-ChildItem -LiteralPath $BinRoot -Force
    if ($remaining.Count -eq 0) {
        Remove-Item -LiteralPath $BinRoot -Force
        Write-Host "[uninstall] removed empty bin directory: $BinRoot"
    }
}

Remove-UserPathEntry -TargetPath $BinRoot
Write-Host "[uninstall] user PATH updated"
Write-Host "[uninstall] complete"

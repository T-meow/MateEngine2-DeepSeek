[CmdletBinding()]
param(
    [string]$GameDir,
    [switch]$PurgeConfig
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'deepseek-common.ps1')

$manifestName = '.mateengine2-deepseek-install.json'
$resolvedGameDir = Resolve-MateEngineDir -RequestedDir $GameDir
$manifestPath = Join-Path $resolvedGameDir $manifestName

if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    throw "No MateEngine2-DeepSeek installation manifest was found under '$resolvedGameDir'."
}
if (Test-MateEngineRunning) {
    throw 'MateEngineX is running. Exit the app completely before uninstalling.'
}

$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($null -eq $manifest.files) {
    throw 'The installation manifest does not contain a file list.'
}

$removed = 0
$preservedConfigFiles = New-Object System.Collections.Generic.List[string]
$touchedDirectories = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)

foreach ($relativeValue in @($manifest.files)) {
    $relative = ([string]$relativeValue).Replace('/', '\')
    $target = Join-Path $resolvedGameDir $relative
    if (-not (Test-PathWithinRoot -Root $resolvedGameDir -Candidate $target)) {
        throw "The install manifest contains a path outside the game directory: '$relativeValue'."
    }

    if ($relative.StartsWith('UserData\', [StringComparison]::OrdinalIgnoreCase)) {
        if (Test-Path -LiteralPath $target -PathType Leaf) {
            $preservedConfigFiles.Add(([string]$relativeValue).Replace('\', '/'))
        }
        continue
    }

    if (Test-Path -LiteralPath $target -PathType Leaf) {
        Remove-Item -LiteralPath $target -Force
        $removed++
        $directory = [IO.Path]::GetDirectoryName($target)
        while ($directory -and $directory.Length -gt $resolvedGameDir.Length) {
            [void]$touchedDirectories.Add($directory)
            $directory = [IO.Path]::GetDirectoryName($directory)
        }
    }
}

# MelonLoader writes these two log locations during normal use. They are not in the
# archive manifest, but belong to the loader being removed. User configuration lives
# under UserData and is deliberately untouched by the default uninstall.
$loaderRoot = Join-Path $resolvedGameDir 'MelonLoader'
if (Test-Path -LiteralPath $loaderRoot -PathType Container) {
    foreach ($generated in @((Join-Path $loaderRoot 'Latest.log'))) {
        if (Test-Path -LiteralPath $generated -PathType Leaf) {
            Remove-Item -LiteralPath $generated -Force
        }
    }
    $logsDirectory = Join-Path $loaderRoot 'Logs'
    if (Test-Path -LiteralPath $logsDirectory -PathType Container) {
        foreach ($log in @(Get-ChildItem -LiteralPath $logsDirectory -File -Force -ErrorAction SilentlyContinue)) {
            Remove-Item -LiteralPath $log.FullName -Force
        }
    }
}

$purgedLoaderConfig = $false
$purgedPreferences = $false
if ($PurgeConfig) {
    $loaderConfig = Join-Path $resolvedGameDir 'UserData\Loader.cfg'
    if (Test-Path -LiteralPath $loaderConfig -PathType Leaf) {
        Remove-Item -LiteralPath $loaderConfig -Force
        $purgedLoaderConfig = $true
    }

    $preferences = Join-Path $resolvedGameDir 'UserData\MelonPreferences.cfg'
    if (Test-Path -LiteralPath $preferences -PathType Leaf) {
        $kept = New-Object System.Collections.Generic.List[string]
        $insideDeepSeek = $false
        foreach ($line in @(Get-Content -LiteralPath $preferences)) {
            if ($line -match '^\s*\[([^\]]+)\]\s*$') {
                $insideDeepSeek = [string]::Equals($Matches[1], 'DeepSeek', [StringComparison]::Ordinal)
            }
            if (-not $insideDeepSeek) {
                $kept.Add([string]$line)
            }
        }

        if (($kept -join '').Trim().Length -eq 0) {
            Remove-Item -LiteralPath $preferences -Force
        } else {
            [IO.File]::WriteAllText($preferences, (($kept -join "`r`n").TrimEnd() + "`r`n"), (New-Object Text.UTF8Encoding($false)))
        }
        $purgedPreferences = $true
    }
}

Remove-Item -LiteralPath $manifestPath -Force

# Remove only directories that are now empty. A player-added file in Mods or another
# unexpected location is left alone and is never deleted implicitly.
$userDataDirectory = Join-Path $resolvedGameDir 'UserData'
if (Test-Path -LiteralPath $userDataDirectory -PathType Container) {
    [void]$touchedDirectories.Add($userDataDirectory)
}
$allDirectories = New-Object System.Collections.Generic.List[string]
foreach ($directory in $touchedDirectories) {
    $allDirectories.Add($directory)
    if (Test-Path -LiteralPath $directory -PathType Container) {
        foreach ($child in @(Get-ChildItem -LiteralPath $directory -Directory -Recurse -Force -ErrorAction SilentlyContinue)) {
            if (-not $allDirectories.Contains($child.FullName)) {
                $allDirectories.Add($child.FullName)
            }
        }
    }
}
foreach ($directory in ($allDirectories | Select-Object -Unique | Sort-Object { $_.Length } -Descending)) {
    if ((Test-Path -LiteralPath $directory -PathType Container) -and
        @(Get-ChildItem -LiteralPath $directory -Force).Count -eq 0) {
        Remove-Item -LiteralPath $directory -Force
    }
}

Write-Host "Removed $removed registered loader and mod files from $resolvedGameDir"
if ($PurgeConfig) {
    Write-Host $(if ($purgedPreferences) { 'The DeepSeek preferences, including any DPAPI-protected key, were removed.' } else { 'No DeepSeek preferences file remained to purge.' })
    if ($purgedLoaderConfig) {
        Write-Host 'The loader configuration created by this mod was also removed.'
    }
} else {
    Write-Host 'Configuration was preserved, including any DPAPI-protected DeepSeek key in UserData\MelonPreferences.cfg.'
    Write-Host 'Run uninstall.ps1 -PurgeConfig to remove the DeepSeek preferences and encrypted key.'
}
Write-Host 'Original MateEngine files were not changed.'

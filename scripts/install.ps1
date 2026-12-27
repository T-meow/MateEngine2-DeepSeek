[CmdletBinding()]
param(
    [string]$GameDir,
    [switch]$AllowUntestedBuild
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'deepseek-common.ps1')

$packageVersion = '1.1.0'
$loaderVersion = '0.7.5'
$testedBuildId = '27681907'
$manifestName = '.mateengine2-deepseek-install.json'
$payload = Join-Path $PSScriptRoot 'payload'

if (-not (Test-Path -LiteralPath $payload -PathType Container)) {
    throw "Release payload is missing: '$payload'. Extract the complete release archive before installing."
}

$resolvedGameDir = Resolve-MateEngineDir -RequestedDir $GameDir
$buildId = Get-MateEngineBuildId -GameDir $resolvedGameDir
if ($buildId -ne $testedBuildId -and -not $AllowUntestedBuild) {
    $actual = if ($null -eq $buildId) { '<unknown>' } else { $buildId }
    throw "This release was validated only on MateEngine build $testedBuildId; detected $actual. Use -AllowUntestedBuild only if you accept the compatibility risk."
}

if (Test-MateEngineRunning) {
    throw 'MateEngineX is running. Exit the app completely before installing.'
}

$manifestPath = Join-Path $resolvedGameDir $manifestName
if (Test-Path -LiteralPath $manifestPath -PathType Leaf) {
    throw 'A MateEngine2-DeepSeek installation is already registered here. Run uninstall.ps1 first.'
}

$loaderEntries = @('winhttp.dll', 'MelonLoader', 'BepInEx', 'doorstop_config.ini', '.doorstop_version', 'version.dll', 'dobby.dll')
$conflicts = @()
foreach ($entry in $loaderEntries) {
    if (Test-Path -LiteralPath (Join-Path $resolvedGameDir $entry)) {
        $conflicts += $entry
    }
}
foreach ($modFolder in @('Mods', 'Plugins')) {
    $folderPath = Join-Path $resolvedGameDir $modFolder
    if ((Test-Path -LiteralPath $folderPath -PathType Container) -and @(Get-ChildItem -LiteralPath $folderPath -Recurse -File -Force).Count -gt 0) {
        $conflicts += $modFolder
    }
}
if ($conflicts.Count -gt 0) {
    throw "Existing loader or mod files were found ($($conflicts -join ', ')). Installation stopped so they are not overwritten."
}

$sourceFiles = @(Get-ChildItem -LiteralPath $payload -Recurse -File -Force)
if ($sourceFiles.Count -eq 0) {
    throw 'Release payload is empty.'
}

$installed = New-Object System.Collections.Generic.List[string]
$created = New-Object System.Collections.Generic.List[string]
try {
    foreach ($source in $sourceFiles) {
        $relative = $source.FullName.Substring($payload.Length).TrimStart('\')
        $destination = Join-Path $resolvedGameDir $relative
        if (-not (Test-PathWithinRoot -Root $resolvedGameDir -Candidate $destination)) {
            throw "Refusing to write outside the game directory: '$relative'."
        }

        $parent = [IO.Path]::GetDirectoryName($destination)
        if (-not (Test-Path -LiteralPath $parent -PathType Container)) {
            New-Item -ItemType Directory -Path $parent -Force | Out-Null
        }

        $normalized = $relative.Replace('\', '/')
        if ($normalized -ieq 'UserData/Loader.cfg' -and (Test-Path -LiteralPath $destination -PathType Leaf)) {
            # Preserved from an earlier install: keep the player's other loader prefs,
            # but require the compatibility switch that makes MelonLoader boot here.
            $text = Get-Content -LiteralPath $destination -Raw
            $updated = [regex]::Replace($text, '(?m)^mono_bleeding_edge_environment_patches\s*=.*$', 'mono_bleeding_edge_environment_patches = true')
            if ($updated -notmatch '(?m)^mono_bleeding_edge_environment_patches\s*=\s*true\s*$') {
                throw "Could not enable mono_bleeding_edge_environment_patches in '$destination'."
            }
            if ($updated -ne $text) {
                [IO.File]::WriteAllText($destination, $updated, (New-Object Text.UTF8Encoding($false)))
            }
            $installed.Add($normalized)
            continue
        }

        Copy-Item -LiteralPath $source.FullName -Destination $destination
        $created.Add($normalized)
        $installed.Add($normalized)
    }

    $manifest = [ordered]@{
        schema = 2
        pluginGuid = 'com.frostforge.mateengine2.deepseek'
        packageVersion = $packageVersion
        loader = 'MelonLoader'
        loaderVersion = $loaderVersion
        testedBuildId = $testedBuildId
        installedBuildId = $buildId
        installedAtUtc = [DateTime]::UtcNow.ToString('o')
        configFiles = @('UserData/Loader.cfg')
        files = $installed.ToArray()
    }
    $manifest | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
} catch {
    foreach ($relative in $created.ToArray()) {
        $createdPath = Join-Path $resolvedGameDir $relative
        if (Test-Path -LiteralPath $createdPath -PathType Leaf) {
            Remove-Item -LiteralPath $createdPath -Force -ErrorAction SilentlyContinue
        }
    }
    throw
}

Write-Host "Installed MateEngine2-DeepSeek $packageVersion with MelonLoader $loaderVersion to $resolvedGameDir"
Write-Host "Files registered: $($installed.Count). Original MateEngine DLLs were not modified."
Write-Host 'Launch MateEngine through Steam, open AI settings, select DEEPSEEK API, then enter your own key.'

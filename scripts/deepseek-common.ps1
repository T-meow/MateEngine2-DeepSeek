Set-StrictMode -Version Latest

function Resolve-MateEngineDir {
    param([string]$RequestedDir)

    if (-not [string]::IsNullOrWhiteSpace($RequestedDir)) {
        $full = [IO.Path]::GetFullPath($RequestedDir)
        if (-not (Test-Path -LiteralPath (Join-Path $full 'MateEngineX.exe') -PathType Leaf)) {
            throw "MateEngineX.exe was not found under '$full'."
        }
        return $full
    }

    $steamKey = Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue
    if ($null -eq $steamKey -or [string]::IsNullOrWhiteSpace([string]$steamKey.steamPath)) {
        throw 'Steam is not registered for the current Windows user. Pass -GameDir explicitly.'
    }

    $steamRoot = ([string]$steamKey.steamPath).Replace('/', '\')
    $vdf = Join-Path $steamRoot 'steamapps\libraryfolders.vdf'
    if (-not (Test-Path -LiteralPath $vdf -PathType Leaf)) {
        throw "Steam library index was not found at '$vdf'. Pass -GameDir explicitly."
    }

    $libraries = @($steamRoot)
    $content = Get-Content -LiteralPath $vdf -Raw
    foreach ($match in [regex]::Matches($content, '(?m)^\s*"path"\s+"([^"]+)"')) {
        $path = $match.Groups[1].Value.Replace('\\', '\')
        if (-not ($libraries | Where-Object { $_ -ieq $path })) {
            $libraries += $path
        }
    }

    foreach ($library in $libraries) {
        $candidate = Join-Path $library 'steamapps\common\MateEngine'
        if (Test-Path -LiteralPath (Join-Path $candidate 'MateEngineX.exe') -PathType Leaf) {
            return [IO.Path]::GetFullPath($candidate)
        }
    }

    throw 'MateEngine was not found in any registered Steam library. Pass -GameDir explicitly.'
}

function Get-MateEngineBuildId {
    param([Parameter(Mandatory = $true)][string]$GameDir)

    $common = [IO.Path]::GetDirectoryName($GameDir)
    $steamApps = [IO.Path]::GetDirectoryName($common)
    $manifest = Join-Path $steamApps 'appmanifest_3625270.acf'
    if (-not (Test-Path -LiteralPath $manifest -PathType Leaf)) {
        return $null
    }

    $text = Get-Content -LiteralPath $manifest -Raw
    $match = [regex]::Match($text, '(?m)^\s*"buildid"\s+"(\d+)"')
    return $(if ($match.Success) { $match.Groups[1].Value } else { $null })
}

function Test-MateEngineRunning {
    return $null -ne (Get-Process -Name 'MateEngineX' -ErrorAction SilentlyContinue)
}

function Test-PathWithinRoot {
    param([string]$Root, [string]$Candidate)

    $rootFull = [IO.Path]::GetFullPath($Root).TrimEnd('\') + '\'
    $candidateFull = [IO.Path]::GetFullPath($Candidate)
    return $candidateFull.StartsWith($rootFull, [StringComparison]::OrdinalIgnoreCase)
}

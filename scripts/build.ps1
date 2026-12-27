[CmdletBinding()]
param(
    [string]$GameDir,
    [switch]$SkipPackage
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'deepseek-common.ps1')

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$resolvedGameDir = Resolve-MateEngineDir -RequestedDir $GameDir
$project = Join-Path $projectRoot 'src\MateEngine2.DeepSeek\MateEngine2.DeepSeek.csproj'

& dotnet build $project -c Release "-p:GameDir=$resolvedGameDir" --nologo
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE."
}

if ($SkipPackage) {
    return
}

$version = '1.1.0'
$loaderVersion = '0.7.5'
$runtime = Join-Path $projectRoot "vendor\melonloader\$loaderVersion"
if (-not (Test-Path -LiteralPath (Join-Path $runtime 'winhttp.dll') -PathType Leaf) -or
    -not (Test-Path -LiteralPath (Join-Path $runtime 'MelonLoader') -PathType Container)) {
    throw "Official MelonLoader $loaderVersion runtime was not found under '$runtime'."
}

$releaseRoot = [IO.Path]::GetFullPath((Join-Path $projectRoot 'release'))
$stageName = "MateEngine2-DeepSeek-$version"
$stage = [IO.Path]::GetFullPath((Join-Path $releaseRoot $stageName))
if (-not (Test-PathWithinRoot -Root $releaseRoot -Candidate $stage)) {
    throw 'Release staging path escaped the release directory.'
}
if (Test-Path -LiteralPath $stage -PathType Container) {
    Remove-Item -LiteralPath $stage -Recurse -Force
}

$payload = Join-Path $stage 'payload'
New-Item -ItemType Directory -Path $payload -Force | Out-Null

foreach ($scriptName in @('install.ps1', 'uninstall.ps1', 'deepseek-common.ps1')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $scriptName) -Destination (Join-Path $stage $scriptName)
}

# Ship the official extracted MelonLoader release without modifying its binaries.
Copy-Item -LiteralPath (Join-Path $runtime 'winhttp.dll') -Destination (Join-Path $payload 'winhttp.dll')
Copy-Item -LiteralPath (Join-Path $runtime 'MelonLoader') -Destination (Join-Path $payload 'MelonLoader') -Recurse

$modsDirectory = Join-Path $payload 'Mods'
New-Item -ItemType Directory -Path $modsDirectory -Force | Out-Null
$binDirectory = Join-Path $projectRoot 'src\MateEngine2.DeepSeek\bin\Release\net472'
foreach ($artifact in @('MateEngine2.DeepSeek.dll', 'MateEngine2.DeepSeek.pdb')) {
    Copy-Item -LiteralPath (Join-Path $binDirectory $artifact) -Destination (Join-Path $modsDirectory $artifact)
}

# This is our loader configuration, not part of the upstream MelonLoader archive.
# The environment patches are required on Unity 6000.2.6f2's stripped Mono BCL.
$userDataDirectory = Join-Path $payload 'UserData'
New-Item -ItemType Directory -Path $userDataDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $projectRoot 'packaging\Loader.cfg') -Destination (Join-Path $userDataDirectory 'Loader.cfg')

foreach ($doc in @('README.md', 'THIRD_PARTY_NOTICES.md', 'LICENSE')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot $doc) -Destination (Join-Path $stage $doc)
}
foreach ($doc in @('TESTED_BUILD.md', 'MATESDK_REVIEW.md')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot "docs\$doc") -Destination (Join-Path $stage $doc)
}

$licenseDirectory = Join-Path $stage 'licenses'
New-Item -ItemType Directory -Path $licenseDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $runtime 'MelonLoader\Documentation\LICENSE.md') -Destination (Join-Path $licenseDirectory 'MelonLoader-LICENSE.md')
Copy-Item -LiteralPath (Join-Path $runtime 'MelonLoader\Documentation\NOTICE.txt') -Destination (Join-Path $licenseDirectory 'MelonLoader-NOTICE.txt')

$zip = Join-Path $releaseRoot "$stageName.zip"
if (Test-Path -LiteralPath $zip -PathType Leaf) {
    Remove-Item -LiteralPath $zip -Force
}
Compress-Archive -LiteralPath $stage -DestinationPath $zip -CompressionLevel Optimal
$hash = Get-FileHash -LiteralPath $zip -Algorithm SHA256
Set-Content -LiteralPath "$zip.sha256" -Value "$($hash.Hash.ToLowerInvariant())  $stageName.zip" -Encoding ASCII

Write-Host "Release archive: $zip"
Write-Host "SHA-256: $($hash.Hash.ToLowerInvariant())"

param(
    [Parameter(Mandatory = $true)][string]$ProjectRoot,
    [switch]$Apply
)

$root = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\')
$assets = Join-Path $root 'Assets'
if (-not (Test-Path -LiteralPath $assets -PathType Container)) { throw 'Unity Assets folder missing.' }
$retiredIds = @('D02', 'D03', 'D04', 'A02', 'A03')
$paths = New-Object System.Collections.Generic.List[string]

foreach ($id in $retiredIds) {
    $paths.AddRange([string[]]@(Get-ChildItem (Join-Path $assets 'Prefabs') -File -Filter "$id`_*.prefab" | ForEach-Object FullName))
    $paths.AddRange([string[]]@(Get-ChildItem (Join-Path $assets 'Resources\Aircraft') -File -Filter "$id`_*.prefab" | ForEach-Object FullName))
    $paths.AddRange([string[]]@(Get-ChildItem (Join-Path $assets 'Textures') -File -Filter "$id`_*.png" | ForEach-Object FullName))
    $paths.AddRange([string[]]@(Get-ChildItem (Join-Path $assets 'Materials') -File -Filter "$id`_*.mat" | ForEach-Object FullName))
    $profile = Join-Path $assets "Resources\Profiles\$id.asset"
    if (Test-Path -LiteralPath $profile) { $paths.Add($profile) }
}
foreach ($relative in @(
    'Scenes\Countryside.unity', 'Scenes\TrainingCenter.unity',
    'Materials\Environment\CountryWater.mat',
    'Models\Environment\Generated\CountrysideTerrain.asset',
    'Models\Environment\Generated\CountryRoad.asset',
    'Models\Environment\Generated\River.asset',
    'Prefabs\Environment\Gate.prefab'
)) {
    $path = Join-Path $assets $relative
    if (Test-Path -LiteralPath $path) { $paths.Add($path) }
}

$candidate = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
foreach ($path in $paths) {
    $full = [IO.Path]::GetFullPath($path)
    if (-not $full.StartsWith($assets + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Unsafe path: $full" }
    [void]$candidate.Add($full)
}

$guids = @{}
foreach ($path in $candidate) {
    $meta = $path + '.meta'
    if (-not (Test-Path -LiteralPath $meta)) { throw "Missing metadata for $path" }
    $match = [regex]::Match([IO.File]::ReadAllText($meta), '(?m)^guid: ([0-9a-f]{32})$')
    if (-not $match.Success) { throw "Missing GUID in $meta" }
    $guids[$match.Groups[1].Value] = $path
}

$references = New-Object System.Collections.Generic.List[string]
foreach ($file in Get-ChildItem $assets -Recurse -File) {
    if ($candidate.Contains($file.FullName) -or $file.Extension -notin @('.prefab', '.unity', '.mat', '.asset')) { continue }
    $text = [IO.File]::ReadAllText($file.FullName)
    foreach ($match in [regex]::Matches($text, '(?i)\b[0-9a-f]{32}\b')) {
        $guid = $match.Value.ToLowerInvariant()
        if ($guids.ContainsKey($guid)) { $references.Add("$($file.FullName) -> $($guids[$guid])") }
    }
}
if ($references.Count -gt 0) {
    $references | Select-Object -Unique | ForEach-Object { Write-Output "STILL_REFERENCED $_" }
    throw 'Some candidate assets are referenced by retained assets.'
}

Write-Output "UNUSED_ASSET_COUNT $($candidate.Count)"
if ($Apply) {
    foreach ($path in $candidate) {
        Remove-Item -LiteralPath $path
        Remove-Item -LiteralPath ($path + '.meta')
    }
    Write-Output "DELETED_UNUSED_ASSETS $($candidate.Count)"
}

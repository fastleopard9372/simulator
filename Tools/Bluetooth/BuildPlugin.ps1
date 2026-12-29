param(
    [string]$AndroidSdk = "$env:LOCALAPPDATA\Android\Sdk"
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$output = Join-Path $PSScriptRoot 'build'
$androidJar = Join-Path $AndroidSdk 'platforms/android-24/android.jar'
if (-not (Test-Path -LiteralPath $androidJar)) {
    $androidJar = Join-Path $AndroidSdk 'platforms/android-36/android.jar'
}
if (-not (Test-Path -LiteralPath $androidJar)) {
    throw 'Android API 24 or 36 platform JAR is required.'
}
New-Item -ItemType Directory -Force -Path $output | Out-Null
$localJar = Join-Path $output 'android.jar'
Copy-Item -LiteralPath $androidJar -Destination $localJar -Force
try {
    $sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'Tools/Bluetooth/src/com/uavsimulator/bluetooth') -Filter '*.java' | ForEach-Object { $_.FullName })
    & javac -source 7 -target 7 -cp $localJar -d $output @sources
    if ($LASTEXITCODE -ne 0) { throw 'Java plugin compilation failed.' }
    & javac -source 7 -target 7 -cp $output -d $output (Join-Path $PSScriptRoot 'PacketTest.java')
    if ($LASTEXITCODE -ne 0) { throw 'Packet test compilation failed.' }
    & java -cp $output PacketTest
    if ($LASTEXITCODE -ne 0) { throw 'Packet tests failed.' }
    & jar cf (Join-Path $root 'Assets/Plugins/Android/uav-spp.jar') -C $output com
    if ($LASTEXITCODE -ne 0) { throw 'JAR packaging failed.' }
} finally {
    Remove-Item -LiteralPath $localJar -ErrorAction SilentlyContinue
}

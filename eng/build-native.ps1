param(
    [string]$RuntimeIdentifier = "",
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$DjvuLibreRoot = "",
    [string]$DjvuLibreBin = "",
    [string]$DjvuLibreInclude = "",
    [string]$DjvuLibreLibrary = ""
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrEmpty($RuntimeIdentifier)) {
    $RuntimeIdentifier = if ($env:OS -eq "Windows_NT") { "win-x64" } else { "linux-x64" }
}

$shimDir = Join-Path $root "native/Saraff.DjVu.Shim"
$buildDir = Join-Path $shimDir "build/$RuntimeIdentifier"
$outputDir = Join-Path $root "src/Saraff.DjVu/runtimes/$RuntimeIdentifier/native"

$cmakeArguments = @(
    "-S", $shimDir,
    "-B", $buildDir,
    "-DSARAFF_DJVU_WITH_DJVULIBRE=ON",
    "-DCMAKE_BUILD_TYPE=$Configuration"
)
if (-not [string]::IsNullOrEmpty($DjvuLibreRoot)) {
    $cmakeArguments += "-DCMAKE_PREFIX_PATH=$DjvuLibreRoot"
}
if (-not [string]::IsNullOrEmpty($DjvuLibreInclude)) {
    $cmakeArguments += "-DDJVULIBRE_INCLUDE_DIR=$DjvuLibreInclude"
}
if (-not [string]::IsNullOrEmpty($DjvuLibreLibrary)) {
    $cmakeArguments += "-DDJVULIBRE_LIBRARY=$DjvuLibreLibrary"
}

& cmake @cmakeArguments
if ($LASTEXITCODE -ne 0) {
    throw "CMake configuration failed."
}

& cmake --build $buildDir --config $Configuration
if ($LASTEXITCODE -ne 0) {
    throw "CMake build failed."
}

$library = $null
foreach ($candidateDir in @((Join-Path $buildDir $Configuration), $buildDir)) {
    if (-not (Test-Path -LiteralPath $candidateDir -PathType Container)) {
        continue
    }
    $library = Get-ChildItem -LiteralPath $candidateDir -File |
        Where-Object { $_.Name -in @("saraff_djvu_shim.dll", "libsaraff_djvu_shim.so", "libsaraff_djvu_shim.dylib") } |
        Select-Object -First 1
    if ($null -ne $library) {
        break
    }
}
if ($null -eq $library) {
    throw "The shim library was not found under '$buildDir'."
}

$machine = $null
if ($library.Extension -eq ".dll") {
    $bytes = [System.IO.File]::ReadAllBytes($library.FullName)
    $peOffset = [System.BitConverter]::ToInt32($bytes, 0x3C)
    $machine = [System.BitConverter]::ToUInt16($bytes, $peOffset + 4)
} elseif ($library.Extension -eq ".so") {
    $bytes = [System.IO.File]::ReadAllBytes($library.FullName)
    $machine = [System.BitConverter]::ToUInt16($bytes, 0x12)
}
$expected = switch ($RuntimeIdentifier) {
    "win-x64" { 0x8664 }
    "win-x86" { 0x014C }
    "win-arm64" { 0xAA64 }
    "linux-x64" { 0x003E }
    "linux-arm64" { 0x00B7 }
    default { $null }
}
if ($null -ne $machine -and $null -ne $expected -and $machine -ne $expected) {
    throw "The shim binary architecture (0x$($machine.ToString('X4'))) does not match '$RuntimeIdentifier'."
}

New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
Copy-Item -LiteralPath $library.FullName -Destination (Join-Path $outputDir $library.Name) -Force

if (-not [string]::IsNullOrEmpty($DjvuLibreBin)) {
    foreach ($name in @("libdjvulibre.dll", "libjpeg.dll", "libdjvulibre.so", "libdjvulibre.dylib")) {
        $candidate = Join-Path $DjvuLibreBin $name
        if (Test-Path -LiteralPath $candidate) {
            Copy-Item -LiteralPath $candidate -Destination (Join-Path $outputDir $name) -Force
        }
    }
}

Write-Output "Native assets written to $outputDir"
Get-ChildItem -LiteralPath $outputDir | Select-Object Name, Length

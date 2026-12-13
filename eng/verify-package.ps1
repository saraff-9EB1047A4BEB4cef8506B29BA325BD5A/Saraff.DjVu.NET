param(
    [string]$Version = "0.1.0-local-$(Get-Date -Format yyyyMMddHHmmss)",
    [ValidateSet("Debug", "Release")][string]$Configuration = "Release",
    [ValidateSet("ManagedOnly", "Native", "Release")][string]$Mode = "ManagedOnly",
    [string]$RuntimeSmokeOutput = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src/Saraff.DjVu/Saraff.DjVu.csproj"
$tiffProject = Join-Path $root "src/Saraff.DjVu.Tiff/Saraff.DjVu.Tiff.csproj"
$artifacts = Join-Path $root "artifacts"
$onWindows = $env:OS -eq "Windows_NT"
$architecture = [System.Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString().ToLowerInvariant()
$rid = if ($onWindows) { "win-$architecture" } else { "linux-$architecture" }
$nativeFiles = if ($onWindows) { @("libdjvulibre.dll", "libjpeg.dll", "saraff_djvu_shim.dll") } else { @("libsaraff_djvu_shim.so") }
$releaseNativeFiles = [ordered]@{
    "win-x64" = @("libdjvulibre.dll", "libjpeg.dll", "saraff_djvu_shim.dll")
    "linux-x64" = @("libsaraff_djvu_shim.so")
}
$consumerMode = if ($Mode -eq "ManagedOnly") { "ManagedOnly" } else { "Native" }
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("saraff-djvu-consumer-" + [guid]::NewGuid().ToString("N"))
$packTemp = Join-Path ([System.IO.Path]::GetTempPath()) ("saraff-djvu-pack-" + [guid]::NewGuid().ToString("N"))
$tiffPackTemp = Join-Path ([System.IO.Path]::GetTempPath()) ("saraff-djvu-tiff-pack-" + [guid]::NewGuid().ToString("N"))
if ($RuntimeSmokeOutput -and ($onWindows -or $Mode -eq "ManagedOnly")) {
    throw "RuntimeSmokeOutput is only supported for Linux native and release verification."
}
if ($RuntimeSmokeOutput) {
    $RuntimeSmokeOutput = [System.IO.Path]::GetFullPath($RuntimeSmokeOutput)
}

New-Item -ItemType Directory -Path $artifacts, $temp, $packTemp, $tiffPackTemp -Force | Out-Null
try {
    & dotnet pack $project -c $Configuration -o $artifacts --artifacts-path $packTemp `
        -p:Version=$Version -p:ContinuousIntegrationBuild=true
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack failed." }

    & dotnet pack $tiffProject -c $Configuration -o $artifacts --artifacts-path $tiffPackTemp `
        -p:Version=$Version -p:ContinuousIntegrationBuild=true
    if ($LASTEXITCODE -ne 0) { throw "dotnet pack of Saraff.DjVu.Tiff failed." }

    $package = Join-Path $artifacts "Saraff.DjVu.$Version.nupkg"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::OpenRead($package)
    try {
        $entries = @($archive.Entries | ForEach-Object { $_.FullName })
        $required = @("lib/netstandard2.0/Saraff.DjVu.dll", "lib/net10.0/Saraff.DjVu.dll", `
            "buildTransitive/Saraff.DjVu.targets", "COPYING", "README.md")
        if ($onWindows) { $required += "lib/net48/Saraff.DjVu.dll" }
        if ($Mode -eq "Native") {
            $required += @($nativeFiles | ForEach-Object { "runtimes/$rid/native/$_" })
        }
        elseif ($Mode -eq "Release") {
            foreach ($releaseRid in $releaseNativeFiles.Keys) {
                $required += @($releaseNativeFiles[$releaseRid] | ForEach-Object { "runtimes/$releaseRid/native/$_" })
            }
        }
        foreach ($entry in $required) {
            if ($entries -cnotcontains $entry) { throw "Package is missing '$entry'." }
        }
        if ($entries -match '\.gitkeep$') { throw "Package contains .gitkeep files." }
        if ($Mode -eq "ManagedOnly" -and ($entries -match '^runtimes/[^/]+/native/[^/]+$')) {
            throw "Managed-only verification requires a package with no native assets."
        }
        $nuspecStream = $archive.GetEntry("Saraff.DjVu.nuspec").Open()
        try {
            $nuspec = New-Object System.Xml.XmlDocument
            $nuspec.Load($nuspecStream)
            $license = $nuspec.SelectSingleNode("//*[local-name()='license']")
            if (!$license -or $license.GetAttribute("type") -cne "expression" -or $license.InnerText -cne "GPL-2.0-or-later") {
                throw "Unexpected NuGet license metadata."
            }
        }
        finally { $nuspecStream.Dispose() }
    }
    finally { $archive.Dispose() }

    $tiffPackage = Join-Path $artifacts "Saraff.DjVu.Tiff.$Version.nupkg"
    $tiffArchive = [System.IO.Compression.ZipFile]::OpenRead($tiffPackage)
    try {
        $tiffEntries = @($tiffArchive.Entries | ForEach-Object { $_.FullName })
        $tiffRequired = @("lib/netstandard2.0/Saraff.DjVu.Tiff.dll", `
            "lib/net10.0/Saraff.DjVu.Tiff.dll", "COPYING", "README.md")
        if ($onWindows) { $tiffRequired += "lib/net48/Saraff.DjVu.Tiff.dll" }
        foreach ($entry in $tiffRequired) {
            if ($tiffEntries -cnotcontains $entry) { throw "Saraff.DjVu.Tiff package is missing '$entry'." }
        }
        if ($tiffEntries -match '\.gitkeep$') { throw "Saraff.DjVu.Tiff package contains .gitkeep files." }
        $tiffNuspecStream = $tiffArchive.GetEntry("Saraff.DjVu.Tiff.nuspec").Open()
        try {
            $tiffNuspec = New-Object System.Xml.XmlDocument
            $tiffNuspec.Load($tiffNuspecStream)
            $tiffLicense = $tiffNuspec.SelectSingleNode("//*[local-name()='license']")
            if (!$tiffLicense -or $tiffLicense.GetAttribute("type") -cne "expression" -or `
                $tiffLicense.InnerText -cne "GPL-2.0-or-later") {
                throw "Unexpected Saraff.DjVu.Tiff NuGet license metadata."
            }
            $tiffDependencies = @($tiffNuspec.SelectNodes("//*[local-name()='dependency']"))
            $expectedDependencies = [ordered]@{
                "Saraff.DjVu" = $Version
                "Saraff.Tiff" = "2.3.0"
                "Saraff.Tiff.Compression.Ccitt" = "2.2.0"
            }
            foreach ($dependencyId in $expectedDependencies.Keys) {
                $dependency = $tiffDependencies |
                    Where-Object { $_.GetAttribute("id") -ceq $dependencyId } | Select-Object -First 1
                if (!$dependency) { throw "Saraff.DjVu.Tiff package is missing the '$dependencyId' dependency." }
                if ($dependency.GetAttribute("version") -notmatch [regex]::Escape($expectedDependencies[$dependencyId])) {
                    throw "Unexpected '$dependencyId' dependency version '$($dependency.GetAttribute("version"))'."
                }
            }
        }
        finally { $tiffNuspecStream.Dispose() }
    }
    finally { $tiffArchive.Dispose() }

    # net8.0 is a .NET executable TFM that selects this package's netstandard2.0 asset.
    $frameworks = if ($onWindows) { "net10.0;net48" } else { "net10.0;net8.0" }
    $projectFile = Join-Path $temp "Consumer.csproj"
    Set-Content -LiteralPath $projectFile -Encoding UTF8 -Value @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFrameworks>$frameworks</TargetFrameworks>
    <LangVersion>latest</LangVersion>
    <RollForward>Major</RollForward>
    <UseAppHost Condition="'`$(TargetFramework)' != 'net48'">false</UseAppHost>
    <PlatformTarget Condition="'`$(TargetFramework)' == 'net48'">$architecture</PlatformTarget>
    <Prefer32Bit>false</Prefer32Bit>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Saraff.DjVu" Version="[$Version]" />
    <PackageReference Include="Saraff.DjVu.Tiff" Version="[$Version]" />
  </ItemGroup>
</Project>
"@

    $localSource = [System.Security.SecurityElement]::Escape($artifacts)
    Set-Content -LiteralPath (Join-Path $temp "NuGet.Config") -Encoding UTF8 -Value @"
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$localSource" />
    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Saraff.DjVu" /><package pattern="Saraff.DjVu.Tiff" /></packageSource>
    <packageSource key="nuget"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@
    Set-Content -LiteralPath (Join-Path $temp "Program.cs") -Encoding UTF8 -Value @'
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Versioning;
using Saraff.DjVu;

_ = typeof(Saraff.DjVu.Tiff.DjVuToTiffOptions);
_ = typeof(Saraff.DjVu.Tiff.TiffToDjVuOptions);

var framework = typeof(DjVuDocument).Assembly.GetCustomAttribute<TargetFrameworkAttribute>().FrameworkName;
if (framework != args[0]) {
    throw new Exception("Unexpected package assembly: " + framework);
}

if (args[1] == "Native") {
    var pattern = Enumerable.Range(0, 32).Select(i => (byte)(i % 4 < 2 ? 0xF0 : 0x0F)).ToArray();
    var bitmap = new DjVuBitmap(16, 16, 2, DjVuPixelFormat.BilevelMsb, pattern);
    var encoder = new DjVuEncoder(new DjVuEncoderOptions {
        BackendPreference = DjVuBackendPreference.Native,
        AllowCliFallback = false
    });
    byte[] encoded = encoder.EncodePage(bitmap, new DjVuEncodeOptions { Dpi = 300, Lossless = true });
    using var document = DjVuDocument.Open(new MemoryStream(encoded));
    var rendered = document.RenderPage(0, new DjVuRenderOptions { PixelFormat = DjVuPixelFormat.BilevelMsb });
    if (rendered.Width != 16 || rendered.Height != 16 || !pattern.SequenceEqual(rendered.Data)) {
        throw new Exception("Native encoding/rendering did not round-trip the bitonal test pattern.");
    }
} else {
    using var stream = new MemoryStream();
    using (var writer = DjVuWriter.Create(stream)) {
        writer.WriteHeader(DjVuChunkIds.FormDjVu);
        writer.WriteChunk(DjVuChunkIds.Info, DjVuPageInfo.Create(10, 20, 300).ToByteArray());
        writer.WriteChunk(DjVuChunkIds.Sjbz, new byte[] { 1, 2, 3 });
        writer.Complete();
    }
    using var document = DjVuDocument.Open(new MemoryStream(stream.ToArray()));
    var page = document.ReadPageInfo(0);
    if (document.PageCount != 1 || page.Width != 10 || page.Height != 20) {
        throw new Exception("Managed container smoke test failed.");
    }
}
Console.WriteLine("OK " + framework + " " + args[1]);
'@

    $previousLibraryDirectory = $env:SARAFF_DJVU_LIBRARY_DIR
    $env:SARAFF_DJVU_LIBRARY_DIR = $null
    try {
        & dotnet restore $projectFile --packages (Join-Path $temp "packages") --configfile (Join-Path $temp "NuGet.Config")
        if ($LASTEXITCODE -ne 0) { throw "Consumer restore failed." }
        foreach ($tfm in $frameworks.Split(';')) {
            $publishRoot = if ($RuntimeSmokeOutput) { $RuntimeSmokeOutput } else { Join-Path $temp "out" }
            $output = Join-Path $publishRoot $tfm
            & dotnet publish $projectFile -f $tfm -c $Configuration -o $output --no-restore
            if ($LASTEXITCODE -ne 0) { throw "$tfm consumer publish failed." }
            if ($Mode -eq "Native") {
                foreach ($file in $nativeFiles) {
                    if (!(Test-Path -LiteralPath (Join-Path $output $file)) -and `
                        !(Test-Path -LiteralPath (Join-Path $output "runtimes/$rid/native/$file"))) {
                        throw "$tfm publish is missing '$file'."
                    }
                }
            }
            if ($RuntimeSmokeOutput) { continue }
            switch ($tfm) {
                "net48" { & (Join-Path $output "Consumer.exe") ".NETFramework,Version=v4.8" $consumerMode }
                "net10.0" { & dotnet (Join-Path $output "Consumer.dll") ".NETCoreApp,Version=v10.0" $consumerMode }
                "net8.0" { & dotnet (Join-Path $output "Consumer.dll") ".NETStandard,Version=v2.0" $consumerMode }
            }
            if ($LASTEXITCODE -ne 0) { throw "$tfm consumer failed." }
        }
    }
    finally { $env:SARAFF_DJVU_LIBRARY_DIR = $previousLibraryDirectory }

    if ($RuntimeSmokeOutput) {
        Write-Output "Verified package and published consumers to '$RuntimeSmokeOutput'; runtime execution is deferred."
    } else {
        Write-Output "Package verification succeeded ($Mode): $package, $tiffPackage"
    }
}
finally { Remove-Item -LiteralPath $temp, $packTemp, $tiffPackTemp -Recurse -Force -ErrorAction SilentlyContinue }

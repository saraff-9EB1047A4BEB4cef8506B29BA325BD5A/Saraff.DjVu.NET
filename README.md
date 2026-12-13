# Saraff.DjVu.NET

`Saraff.DjVu.NET` is a standalone C# library for reading and writing DjVu
documents at a low level, with native DjVuLibre integration for page rendering.

The project is licensed under **GPL-2.0-or-later** as a whole. See
[`COPYING`](COPYING) and [`docs/licensing.md`](docs/licensing.md).

## Status

Phases 0–5 are implemented:

- multi-target solution (`netstandard2.0`, `net48` on Windows, `net10.0`);
- managed IFF container reader/writer (`FORM:DJVU`, nested forms, big-endian
  chunk lengths, even-byte padding);
- chunk tree model (`DjVuDocument`, `DjVuChunkNode`), page counting for bundled
  and single-page documents, and `INFO` page metadata parsing
  (`DjVuPageInfo`: size, version, DPI, gamma, rotation);
- configurable limits (`MaxChunkBytes`, `MaxDocumentBytes`, `MaxDepth`,
  `MaxPages`) and `DjVuFormatException`;
- raw bitmap model (`DjVuBitmap`) without `System.Drawing`;
- chunk codec registry (`IDjVuChunkCodec`, `DjVuCodecRegistry`);
- PNM (`P4`/`P5`/`P6`) codec for CLI fallback;
- native page rendering through `ddjvuapi`: file and stream documents, DPI or
  scale, rotation, colour/black/mask/foreground/background modes, RGB24, BGR24,
  Grey8, and bilevel output, with timeouts and cancellation;
- indirect (`FORM:DJVM` with external `INCL` files) read support from a file
  path: page count, page info, page type, rendering, text, and annotations;
- hidden text and page annotation reading through `ddjvuapi`/`miniexp`
  (`GetPageText`, `GetPageAnnotations`; raw `djvused` s-expressions);
- structured hidden text (`DjVuPageText`, `DjVuTextLine`, `DjVuTextWord`,
  `GetPageTextInfo`, `GetPagePlainText`, `SetPageText`);
- hidden text and annotation writing through `djvused`
  (`SetPageText`, `SetPageAnnotations`, `RemovePageText`,
  `RemovePageAnnotations`);
- page and document metadata reading (`GetPageMetadata`,
  `GetDocumentMetadata`) and writing/removal (`SetMetadata`, `RemoveMetadata`);
- document outline reading (`GetOutline`) and writing/removal (`SetOutline`,
  `RemoveOutline`);
- structured bookmark model (`DjVuBookmark`, `GetBookmarks`, `SetBookmarks`)
  with nested entries and page-number targets;
- structured hyperlink/annotation model (`DjVuPageAnnotations`, `DjVuLink`,
  `DjVuLinkArea`, `GetPageAnnotationsInfo`, `GetLinks`,
  `GetBackgroundColor`, `SetLinks`) with rect/oval/poly/text/line areas;
- thumbnail rendering (`RenderThumbnail`) and writing/removal
  (`SetThumbnails`, `RemoveThumbnails`);
- bitonal encoding (`DjVuEncoder.EncodePage`) with `INFO` + `Sjbz` assembly,
  lossless/lossy/clean profiles, DPI handling, and MSB/LSB bilevel input;
- native JB2 encoder in the C++ shim (connected components, reading order,
  lossy tiny-component filtering) with a managed `INFO`+`Sjbz` wrapper;
- native IW44 encoder in the C++ shim (`GPixmap`/`IW44Image`) returning
  `BG44`/`FG44` chunk data;
- native `FGbz` palette encoder in the C++ shim (colour connected components,
  `DjVuPalette`, small same-colour component merging, large-component grid
  splitting, background `BG44`);
- native hidden-text encoding (`TXTz`) from the structured text model;
- native metadata encoding (`ANTz`) that preserves existing background/links;
- native hyperlink/annotation encoding (`ANTz`) from `DjVuPageAnnotations`,
  including page-local edits that leave inherited shared `FORM:DJVI`
  annotations untouched, plus external shared-annotation files through
  path-based APIs;
- native metadata/annotation removal for page-local data, with explicit
  external shared-file APIs for shared components;
- native outline encoding (`NAVM`) for bundled and single-page documents
  (single pages are wrapped in a native `DIRM`+`NAVM` bundle);
- native multipage page editing for page-local text/annotations/metadata:
  `SetPageText`, `SetPageAnnotations`, `SetPageAnnotationsInfo`, `SetLinks`,
  and `SetMetadata` accept a page index and regenerate `DIRM` offsets/sizes;
- native multipage `FORM:DJVM` assembly (`EncodeDocument`) and indirect document
  writing (`EncodeIndirectDocument`) through native `DIRM`/`DjVmDir`;
- native removal of outline, thumbnails, metadata, and page annotations, with
  CLI fallback for shared or unsupported cases;
- raw outline setters are parsed into bookmarks and written natively when the
  shim is available;
- photo/photo-grey encoding (`DjVuEncoder.EncodePhotoPage`) with native IW44 or
  `c44`, producing `INFO` + `BG44`;
- compound encoding (`DjVuEncoder.EncodeCompoundPage`) with `Sjbz` + `BG44` +
  `FG44` layers;
- palette encoding (`DjVuEncoder.EncodePalettePage`) through the native shim
  (`Sjbz` + `FGbz` + `BG44`) or `cpaldjvu` fallback;
- multipage bundling (`DjVuEncoder.EncodeDocument`) through `djvm -create`;
- indirect document writing (`DjVuEncoder.EncodeIndirectDocument`) through
  `djvm` + `djvused`, returning the main document and referenced page files;
- page extraction and composition (`ExtractPage`, `ReorderPages`,
  `RemovePages`, `InsertPage`) through `djvused save-page-with` and `djvm`,
  including path-based extraction from indirect documents;
- CLI backends for `cjb2`, `c44`, `cpaldjvu`, `djvm`, and `djvused` with PNM
  exchange, safe argument quoting, process timeouts, cancellation, and temp
  cleanup;
- native P/Invoke scaffolding (`ddjvuapi`, `saraff_djvu_shim`) and a buildable
  C++ shim with JB2, IW44, and palette encoders;
- single GPL package with `runtimes/<rid>/native` assets, `buildTransitive`
  copy targets for `net48`, native build scripts, and an end-to-end package
  verification script;
- standalone `Saraff.DjVu.Tiff` bridge package for TIFF ↔ DjVu conversion,
  including multipage bundled documents, DPI/orientation/inversion mapping,
  CCITT RLE/G3/G4 through `Saraff.Tiff.Compression.Ccitt`, 16-bit/palette/
  CMYK/YCbCr input, strips/tiles, planar RGB, memory-safe multipage output,
  metadata/sidecar, indirect output, and core `INCL`/reparse path checks. See
  [`docs/tiff-djvu-bridge-plan.md`](docs/tiff-djvu-bridge-plan.md).

All planned reader/writer features are implemented. Possible future work:
additional object-model helpers and non-native fallbacks for unusual DjVu
variants.

## Supported targets and operating systems

| Target | Windows | Linux |
| --- | --- | --- |
| `netstandard2.0` | yes | yes |
| `net48` | yes | no |
| `net10.0` | yes | yes |

`net48` is built only on Windows because the TFM itself exists only for .NET
Framework on Windows.

## Quick start: writing a minimal DjVu page

```csharp
using System.IO;
using Saraff.DjVu;

using var output = new MemoryStream();

using (var writer = DjVuWriter.Create(output)) {
    writer.WriteHeader(DjVuChunkIds.FormDjVu);
    writer.WriteChunk(DjVuChunkIds.Info, infoBytes);
    writer.WriteChunk(DjVuChunkIds.Sjbz, jb2Bytes);
    writer.Complete();
}

byte[] djVuBytes = output.ToArray();
```

The writer patches `FORM` lengths when `EndForm`/`Complete` is called. Chunks
are padded to even byte boundaries automatically.

## Quick start: reading the container

```csharp
using System.IO;
using Saraff.DjVu;

using var input = new MemoryStream(djVuBytes);
using var document = DjVuDocument.Open(input);

foreach (DjVuChunkNode page in document.FindForms(DjVuChunkIds.FormDjVu)) {
    Console.WriteLine($"page at {page.HeaderOffset}, {page.DataLength} bytes");
}

for (int i = 0; i < document.PageCount; i++) {
    DjVuPageInfo info = document.ReadPageInfo(i);
    Console.WriteLine($"{info.Width}x{info.Height} @ {info.Dpi}dpi, rotation {info.Rotation}");
}

DjVuChunkNode infoChunk = document.FindChunks(DjVuChunkIds.Info).First();
byte[] infoData = document.ReadChunkData(infoChunk);
```

The low-level `DjVuReader` returns chunks in depth-first order. After a `FORM`
chunk, the next call returns its first child. `ReadChunkData` works for
non-FORM chunks; use `SkipForm` to ignore a form's children.

## Quick start: rendering a page

```csharp
using Saraff.DjVu;

using var document = DjVuDocument.Open("page.djvu");

DjVuPage page = document.OpenPage(0);
DjVuBitmap bitmap = page.Render(new DjVuRenderOptions {
    PixelFormat = DjVuPixelFormat.Rgb24,
    Scale = 1.0,
    Timeout = TimeSpan.FromSeconds(30)
});

Console.WriteLine($"{bitmap.Width}x{bitmap.Height}, stride {bitmap.Stride}");
```

Rendering requires DjVuLibre. Use `DjVuRenderOptions.Dpi` to render at a target
resolution, `Rotation` to rotate the page, and `MaxPixels`, `Timeout`, or
`CancellationToken` to bound the work.

Indirect documents (where pages live in sibling `INCL` files) must be opened
from a file path; `Open(Stream)` rejects them because the included files cannot
be resolved. `DjVuDocument.IsIndirect` and `DocumentType.Indirect` expose this
mode.

## Text and annotations

```csharp
string? text = document.GetPageText(0);
string? annotations = document.GetPageAnnotations(0);

DjVuPageText? structured = document.GetPageTextInfo(0);
string? plain = document.GetPagePlainText(0);
```

`GetPageText`/`GetPageAnnotations` return raw `djvused` s-expressions (UTF-8),
or `null` when the page has no corresponding data. `GetPageTextInfo` parses
the hidden text into `DjVuPageText` → `DjVuTextLine` → `DjVuTextWord`; the
model exposes `X`, `Y`, `Width`, `Height` derived from the `xmin/ymin/xmax/ymax`
coordinates (origin at the bottom-left). They require DjVuLibre and work for
bundled, single-page, and indirect documents.

Text and annotations can be written to a single-page `FORM:DJVU` document with
`djvused`:

```csharp
byte[] withText = encoder.SetPageText(pageBytes,
    "(page 0 0 24 16 (line 0 0 24 16 (word 1 1 12 10 \"Hello\")))");

byte[] withStructuredText = encoder.SetPageText(pageBytes, new DjVuPageText(
    0, 0, 24, 16, new[] {
        new DjVuTextLine(0, 0, 24, 16, new[] {
            new DjVuTextWord("Hello", 1, 1, 10, 8)
        })
    }));

byte[] withAnnotations = encoder.SetPageAnnotations(pageBytes,
    "(background #FFFFFF) (maparea \"https://example.com\" () (rect 1 1 10 10))");

byte[] cleared = encoder.RemovePageText(withText);
```

The input and output are raw page bytes; `djvused` must be installed or the
`DjVuCliOptions` tool directory must contain it. When the native shim is available, `SetPageText(DjVuPageText)`, `SetMetadata`,
`SetPageAnnotations`, `SetPageAnnotationsInfo`, `SetLinks`, and `SetBookmarks`
encode `TXTz`/`ANTz`/`NAVM` natively. The page-indexed overloads edit exactly
the selected page in a multipage bundled document; `DIRM` entries keep their
original identifiers, names, titles and order. Inherited shared `FORM:DJVI`
annotations are preserved. External shared-annotation files are edited natively
by path:

```csharp
encoder.SetExternalSharedAnnotations("document.djvu", annotationText);
encoder.SetExternalSharedMetadata("document.djvu", new Dictionary<string, string> {
    { "title", "Updated" }
});
encoder.RemoveExternalSharedMetadata("document.djvu");
encoder.RemoveExternalSharedAnnotations("document.djvu");
```

These APIs update the external shared annotation file and rebuild the main
`DIRM` when its size changes. Raw s-expression setters use `djvused`. Native
outlines are supported for single-page and bundled documents. Native
`EncodeDocument`/`EncodeIndirectDocument` do not require `djvm`/`djvused`.

DjVuLibre may keep indirect-document handles open until the process exits, so
avoid deleting or renaming the main indirect document in the same process.

## Metadata, outline, and thumbnails

```csharp
IReadOnlyDictionary<string, string> metadata = document.GetPageMetadata(0);
IReadOnlyDictionary<string, string> documentMetadata = document.GetDocumentMetadata();
string? outline = document.GetOutline();
IReadOnlyList<DjVuBookmark> bookmarks = document.GetBookmarks();
DjVuPageAnnotations annotations = document.GetPageAnnotationsInfo(0);
IReadOnlyList<DjVuLink> links = document.GetLinks(0);
string? background = document.GetBackgroundColor(0);

DjVuBitmap? thumbnail = document.RenderThumbnail(0, new DjVuRenderOptions {
    ThumbnailSize = 128
});

byte[] withMetadata = encoder.SetMetadata(pageBytes, new Dictionary<string, string> {
    { "title", "My Title" },
    { "author", "Jane Doe" }
});
byte[] withBookmarks = encoder.SetBookmarks(pageBytes, new[] {
    new DjVuBookmark("Chapter 1", "#1", new[] {
        new DjVuBookmark("Section 1.1", "#1")
    }),
    new DjVuBookmark("Website", "https://example.com")
});
byte[] withLinks = encoder.SetLinks(pageBytes, new[] {
    new DjVuLink("https://example.com", "Example",
        new[] { DjVuLinkArea.Rect(1, 2, 10, 6) }, "_blank")
}, "#EEEEEE");
byte[] withThumbnails = encoder.SetThumbnails(pageBytes, 64);
```

`DjVuBookmark.PageNumber` returns the 1-based page number for `#N` targets and
`null` for external URLs. `DjVuLinkArea` supports rect, oval, poly, text, and
line areas with bottom-left pixel coordinates. Reading uses `ddjvuapi`; writing
uses the native shim where available and `djvused` otherwise
(`set-meta`, `set-outline`, `set-ant`, `set-thumbnails`). Removal methods are
`RemoveMetadata`, `RemoveOutline`, and `RemoveThumbnails`.

## Quick start: encoding a bitonal page

```csharp
using Saraff.DjVu;
using Saraff.DjVu.Cli;

var encoder = new DjVuEncoder(new DjVuEncoderOptions {
    BackendPreference = DjVuBackendPreference.Auto,
    Cli = new DjVuCliOptions { ToolDirectory = @"C:\Program Files (x86)\DjVuLibre" }
});

byte[] page = encoder.EncodePage(bitmap, new DjVuEncodeOptions {
    Dpi = 300,
    Lossless = true
});
```

The encoder tries the native shim first and falls back to CLI tools when the
shim is unavailable or rejects the operation. The native shim implements JB2
and IW44; `cjb2`/`c44` remain the full-featured lossy and multi-chunk paths.
The CLI exchange uses PNM in a temporary directory that is removed afterwards.

### Photo, compound, and multipage

```csharp
byte[] photo = encoder.EncodePhotoPage(rgbBitmap, new DjVuEncodeOptions {
    Dpi = 300,
    Quality = 90
});

byte[] compound = encoder.EncodeCompoundPage(
    background,
    foreground,
    mask,
    new DjVuEncodeOptions { Dpi = 300, Quality = 90 });

byte[] palette = encoder.EncodePalettePage(rgbBitmap, new DjVuEncodeOptions {
    Dpi = 300,
    PaletteColors = 8
});

byte[] document = encoder.EncodeDocument(
    new[] { bitonalPage, photo },
    new DjVuEncodeOptions { Timeout = TimeSpan.FromMinutes(2) });
```

`EncodeDocument` requires the `djvm` tool for multipage bundling. Native
encoding requires the shim library; CLI fallback requires the corresponding
DjVuLibre tools.

Indirect documents are written to a directory:

```csharp
DjVuIndirectDocumentResult indirect = encoder.EncodeIndirectDocument(
    @"C:\output",
    "document.djvu",
    new[] { bitonalPage, photoPage });

using DjVuDocument document = indirect.Open();
foreach (string file in indirect.AssociatedFiles) {
    Console.WriteLine(file);
}
```

`EncodeIndirectDocument` requires `djvm` and `djvused`. The returned
`DocumentPath` points at the main `FORM:DJVM` document; `AssociatedFiles`
lists the referenced page files.

## Page extraction and composition

```csharp
byte[] page = encoder.ExtractPage(documentBytes, 0);
byte[] reordered = encoder.ReorderPages(documentBytes, new[] { 1, 0 });
byte[] withoutFirst = encoder.RemovePages(documentBytes, new[] { 0 });
byte[] withInserted = encoder.InsertPage(documentBytes, 0, page);
byte[] fromIndirect = encoder.ExtractPage("document.djvu", 1);
```

Extraction uses `djvused save-page-with` to resolve imported data into a
standalone `FORM:DJVU`; composition uses `djvm`. Byte-array operations work for
single-page and bundled documents; the path overload supports indirect
documents.

## PNM

`PnmCodec` reads and writes binary PBM/PGM/PPM images and converts them to and
from `DjVuBitmap`. It is used by the future CLI fallback (`cjb2`, `c44`,
`cpaldjvu`) and is independent of native libraries.

## Native integration

`NativeLibraryLoader` probes `libdjvulibre` (`ddjvuapi`) and
`saraff_djvu_shim`. It searches the application directory, the system library
path, and an optional directory configured with
`NativeLibraryLoader.ConfigureDirectory(path)` or the
`SARAFF_DJVU_LIBRARY_DIR` environment variable.

Page rendering uses `ddjvuapi` message jobs with a synchronous facade,
timeouts, and cancellation. Stream-opened documents are copied to a temporary
file for DjVuLibre and cleaned up on dispose. Indirect documents that reference
sibling files are not supported yet.

The C++ shim can be built as a stub or linked against DjVuLibre. With
DjVuLibre it provides the real JB2 encoder; without it, all encoding functions
return `-1` and the managed encoder falls back to `cjb2`. Stub build:

```powershell
cmake -S native/Saraff.DjVu.Shim -B native/Saraff.DjVu.Shim/build
cmake --build native/Saraff.DjVu.Shim/build --config Release
```

Native build (Linux). The distribution `libdjvulibre-dev` package does not ship
the private C++ headers used by the shim; `eng/build-native.sh` downloads the
pinned DjVuLibre source, builds a static library, and stages the shim. Install
`build-essential`, `autoconf`, `automake`, `libtool`, `cmake`, `curl`, and
`xz-utils` first:

```bash
sudo apt-get install -y build-essential autoconf automake libtool cmake curl xz-utils
bash eng/build-native.sh linux-x64
```

For a manual build, point CMake at a DjVuLibre source/build tree that contains
`libdjvu/JB2Image.h` and `config.h`.

For CLI fallback, install DjVuLibre tools (`cjb2`, `c44`, `cpaldjvu`) or set
`DjVuCliOptions.ToolDirectory` / `SARAFF_DJVU_TOOL_DIR`.

## Packaging and native assets

The package is a single `Saraff.DjVu` package. Native files are packed from
`src/Saraff.DjVu/runtimes/<rid>/native` into
`runtimes/<rid>/native` inside the `.nupkg`. Build and stage them with:

```powershell
pwsh eng/build-native.ps1 -DjvuLibreRoot C:\path\to\djvulibre -DjvuLibreBin C:\path\to\bin
```

```bash
bash eng/build-native.sh
```

The Windows script can also copy `libdjvulibre.dll`/`libjpeg.dll` into the
`win-x64` runtime directory. The Linux script links a static DjVuLibre built
from the pinned source archive; runtime consumers still need
`libdjvulibre21`, which `NativeLibraryLoader` finds through its versioned
SONAME.

`buildTransitive/Saraff.DjVu.targets` copies Windows native assets to the
output for `net48` builds. NuGet runtime assets handle publish, and the
`NativeLibraryLoader` search paths (`native`, `runtimes/<rid>/native`,
`native/<rid>`, `SARAFF_DJVU_LIBRARY_DIR`) cover modern .NET and `net48`.

Verify the packed package end-to-end. `ManagedOnly` requires a package with no
native assets; `Native` requires the full native set and runs a native
encode/render round-trip from the consumer. `Release` requires both `win-x64`
and `linux-x64` native assets in one package and is used by the publish
workflow:

```powershell
pwsh eng/verify-package.ps1 -Mode ManagedOnly
pwsh eng/verify-package.ps1 -Mode Native
pwsh eng/verify-package.ps1 -Mode Release -Version 0.2.0
```

The Windows shim uses the MSVC runtime, so Windows consumers need the Microsoft
Visual C++ 2015-2022 Redistributable (x64).

## Publishing to NuGet

Releases are published by `.github/workflows/djvu-publish.yml`. Pushing a tag
such as `v0.2.0` builds the `win-x64` and `linux-x64` native assets, runs the
tests, packs the `Saraff.DjVu` and `Saraff.DjVu.Tiff` packages with symbols,
verifies them in `Release` mode, and pushes them to nuget.org. A manual run
accepts an explicit version and a `dry_run` switch.

Windows native assets are built from the pinned
[DjVuLibre x64 fork](https://github.com/majkimester/DjVuLibre) at commit
`c7857e8d8e55c63894b69cb5b3ed66c897cc0e1b` plus libjpeg 6b; Linux builds the
shim from the pinned DjVuLibre source archive.

Publishing uses NuGet trusted publishing through GitHub OIDC:

1. On nuget.org create a trusted publishing policy for this repository, the
   workflow file `djvu-publish.yml`, and the environment `release`; grant it
   the scope needed to publish new packages for `Saraff.DjVu` and
   `Saraff.DjVu.Tiff`.
2. Add a repository secret `NUGET_USER` with the nuget.org username of the
   policy creator (not the email address).
3. Optionally protect the `release` environment with required reviewers.

The workflow exchanges the GitHub OIDC token for a short-lived NuGet key with
`NuGet/login@v1`; no long-lived NuGet API key is stored in the repository.

## Building and testing

```powershell
dotnet build Saraff.DjVu.sln
dotnet test Saraff.DjVu.sln
dotnet pack src/Saraff.DjVu/Saraff.DjVu.csproj -c Release -o artifacts
```

On Linux, the solution builds `netstandard2.0` and `net10.0`. On Windows, it
also builds and tests `net48`.

Native rendering tests are skipped when DjVuLibre is not available. Install
DjVuLibre system-wide, place `libdjvulibre` under
`tests/Saraff.DjVu.Tests/native/<rid>`, or set `SARAFF_DJVU_LIBRARY_DIR`. Build
the real shim and place it in the same directory to run native encoder tests.
CI is defined in the repository root at `.github/workflows/djvu-ci.yml`.
Windows runs `net10.0` and `net48` with the CLI tools required and verifies a
managed-only package. Linux installs `libdjvulibre21` and `djvulibre-bin`, builds
the shim from pinned DjVuLibre source, requires native/CLI/shim, and runs the
published consumers on a runtime image without `libdjvulibre-dev`. NuGet
publishing is defined in `.github/workflows/djvu-publish.yml`.

## Repository layout

```
src/Saraff.DjVu/              managed library, native P/Invoke, CLI scaffolding
tests/Saraff.DjVu.Tests/      tests, DjVu assets, local native binaries
benchmarks/                   BenchmarkDotNet project
native/Saraff.DjVu.Shim/      C++ shim (stub, CMake)
docs/                         licensing and design notes
```

## License

GPL-2.0-or-later. DjVuLibre is also GPL-2.0-or-later. Applications that
redistribute this library must comply with the GPL, including source
availability and source-offer obligations. See [`docs/licensing.md`](docs/licensing.md)
for details and the LizardTech patent grant notice.

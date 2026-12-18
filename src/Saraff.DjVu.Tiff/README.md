# Saraff.DjVu.Tiff

TIFF ↔ DjVu bridge for [Saraff.DjVu](https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.DjVu.NET).

The package is licensed under GPL-2.0-or-later. It references `Saraff.DjVu`
(GPL), `Saraff.Tiff` 2.3.0, and `Saraff.Tiff.Compression.Ccitt` 2.2.0
(both LGPL), plus `System.Text.Json` for the metadata sidecar.

## Features

- DjVu page/document rendering to TIFF:
  - bilevel, 8-bit gray, RGB24;
  - uncompressed, PackBits, LZW, Adobe Deflate/Deflate, CCITT RLE/RLEW,
    Group 3, and Group 4 strips/tiles where supported;
  - TIFF strips or tiles, including edge tiles;
  - DPI and page orientation in TIFF tags, with normalized or preserved
    orientation modes;
  - cancellation and progress reporting (`CancellationToken`,
    `IProgress<DjVuToTiffProgress>`) for page, document, stream and file
    conversion;
  - page subset conversion in requested order with `ConvertPages` and
    `ConvertFilePages`, aligned TIFF `PageNumber` tags, metadata, outline
    pages and sidecar indexes; atomic file publishing with rollback on
    cancellation or sidecar failures;
  - normalized TIFF-to-`DjVuBitmap` decoding via `TiffPageDecoder` and
    single-page TIFF encoding via `TiffPageEncoder` for preview and editing
    workflows, with SubIFD support consistent with `IncludeReducedImages`.
- TIFF to DjVu:
  - bilevel via JB2; gray/RGB via IW44;
  - `NONE`, `PACKBITS`, `LZW`, Deflate, CCITT RLE/RLEW/G3/G4 input;
  - `PhotometricInterpretation`, `FillOrder`, horizontal predictor, and
    multiple strips, including `TiffCodecBlockInfo` for CCITT multistrip pages;
  - 16-bit unsigned gray/RGB (downconverted to 8-bit), palette 1/2/4/8-bit,
    CMYK, YCbCr, and RGBA (alpha ignored);
  - `PlanarConfiguration = 2` for RGB strips and tile-based TIFF for
    uncompressed/PackBits/LZW/Deflate data;
  - orientation normalization or preservation, DPI selection, and bilevel
    inversion.
- Multipage TIFF IFD ↔ bundled `FORM:DJVM` documents; opt-in `SubIFD` traversal via `IncludeReducedImages`/`MaxSubIfdDepth`.
- Memory-safe multipage output: `ConvertDocument(tiff, djvuOutput)` and
  `ConvertDocumentToFile` encode one page at a time into temp files and stream
  the bundled document; `TempDirectory` and `MaxTotalBytes` control staging.
- Opt-in indirect DjVu output with safe file-name validation.
- Core indirect policy with `IndirectRoot`, `MaxIndirectFiles`,
  `MaxIndirectBytes`, and `AllowReparsePoints`; `INCL` and reparse-point
  checks run before DjVuLibre opens the document.
- Versioned metadata sidecar (`saraff.djvu.tiff.metadata`, version 1) with
  document/page metadata, text, annotations, and outline; direct TIFF tags
  are written for `DocumentName`, `ImageDescription`, `Artist`, `Software`,
  and `DateTime`. Use `WriteSidecar`/`ReadSidecar` and `SidecarPath`.
- Limits for pages, pixels, decoded bytes, strips, tiles, and indirect output
  paths.
- Quality infrastructure: net10.0/net48 bridge tests, deterministic fuzz
  smoke tests, optional external-tool interop tests, and BenchmarkDotNet
  TIFF↔DjVu benchmarks.

CCITT-compressed tiles, planar tiles, and tiled/planar CMYK/YCbCr/RGBA are
rejected with `NotSupportedException`. YCbCr is decoded only as 4:4:4; an
explicit subsampling factor other than 1x1 or a non-default
`ReferenceBlackWhite` is rejected instead of being decoded incorrectly. Alpha
is ignored, not composited. Sidecar `Shared` entries are recorded for
diagnostics but are not reconstructed on TIFF-to-DjVu conversion.


## Basic usage

```csharp
using Saraff.DjVu;
using Saraff.DjVu.Tiff;

using DjVuDocument document = DjVuDocument.Open("input.djvu");
using var output = File.Create("output.tif");
new DjVuToTiffConverter(new DjVuToTiffOptions {
    Compression = Saraff.Tiff.Core.TiffCompression.LZW
}).ConvertDocument(document, output);
```

```csharp
using Saraff.DjVu;
using Saraff.DjVu.Tiff;

using var input = File.OpenRead("input.tif");
using var output = File.Create("output.djvu");
new TiffToDjVuConverter().ConvertDocument(input, output);
```

The converter options use `TiffDjVuCodecs.CreateRegistry()` by default, which
registers the built-in TIFF codecs and the CCITT codecs. If you supply a custom
`TiffCodecRegistry`, call `CcittCodecs.Register` on it before using G4.

Text, annotations, outlines, shared dictionaries, and `INCL` files cannot be
represented in TIFF. DjVu-to-TIFF conversion renders pages and drops those
structures; TIFF-to-DjVu conversion never creates `INCL` files.

See `docs/tiff-djvu-bridge-plan.md` in the repository for the full design.

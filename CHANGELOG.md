# Changelog

All notable changes to this project are documented in this file.

## [0.3.0] - 2026-12-18

### Added

- `DjVuToTiffConverter` cancellation and progress support:
  - `CancellationToken` and `IProgress<DjVuToTiffProgress>` overloads for
    page, document, stream and file conversion;
  - cancellation is observed during rendering, between pages, and between
    TIFF strips/tiles, with TIFF handles released on cancellation;
  - `DjVuToTiffProgress` reports source/output page indexes and stages.
- Page subset conversion with `ConvertPages` and `ConvertFilePages`:
  - preserves requested page order, validates indexes and duplicates;
  - aligns TIFF `PageNumber`, metadata and sidecar indexes with output pages;
  - cleans temporary files, publishes TIFF and sidecar transactionally with
    rollback on cancellation or sidecar commit errors, and checks cancellation
    between publishes.
- `TiffPageDecoder` (normalized TIFF-to-`DjVuBitmap` decoding with
  `IncludeReducedImages`/SubIFD support consistent with the converter) and
  `TiffPageEncoder` (single-page TIFF encoding) helpers for scan preview and
  image editing workflows.
- `DjVuBookmarks` is now a public API for parsing and serializing outlines.

## [0.2.0] - 2026-12-13

### Added

- `Saraff.DjVu.Tiff` bridge package for TIFF ↔ DjVu conversion:
  - DjVu pages and documents rendered to TIFF with NONE/PackBits/LZW/Deflate
    strips or tiles, CCITT RLE/RLEW/G3/G4 strips, bilevel/gray/RGB output,
    DPI, orientation, and page tags;
  - TIFF strips/tiles assembled into JB2/IW44 pages with NONE/PackBits/LZW/
    Deflate/CCITT input, `FillOrder`, horizontal predictor, photometric
    inversion, orientation normalization or preservation, 16-bit unsigned
    gray/RGB, palette, CMYK, YCbCr, and RGBA (alpha ignored);
  - `PlanarConfiguration = 2` for RGB strips and TIFF tile output/input for
    supported compression types;
  - opt-in SubIFD/reduced-image traversal via
    `TiffReader.ReadImageFileDirectoryAt` (`IncludeReducedImages`,
    `MaxSubIfdDepth`) using Saraff.Tiff 2.3.0;
  - multipage TIFF IFD ↔ bundled `FORM:DJVM`, opt-in indirect output, and
    indirect `INCL` documents flattened to TIFF pages;
  - `Saraff.Tiff` 2.3.0 and `Saraff.Tiff.Compression.Ccitt` 2.2.0 integration
    with per-strip `TiffCodecBlockInfo`, plus render/encode rotation options;
  - memory-safe multipage output via `ConvertDocument(Stream, Stream)` /
    `ConvertDocumentToFile`, temp-file staging, and
    `DjVuEncoder.EncodeDocumentToStream`;
  - core indirect path policy with `IndirectRoot`, file/byte limits,
    reparse-point checks, and `INCL` validation before native opening;
  - versioned metadata sidecar with document/page metadata, text,
    annotations, outline, TIFF metadata tag mapping, and `WriteSidecar`/
    `ReadSidecar` options;
  - bridge tests for raster round-trips, G4/G3/RLE, orientation preserve,
    16-bit/palette, tiles, planar RGB, color spaces, endianness, indirect
    paths, streaming, metadata/sidecar, limits, and native conversion;
  - bridge quality infrastructure: net10.0/net48 test targets, deterministic
    fuzz smoke tests, optional external-tool interop tests, and
    BenchmarkDotNet TIFF↔DjVu benchmarks.
- NuGet publishing of both `Saraff.DjVu` and `Saraff.DjVu.Tiff` packages,
  with package verification extended to the bridge package and a consumer
  compile check for both packages.

## [0.1.0] - 2026-12-12

### Fixed

- Bundled edits now rebuild `DIRM` from the original records, preserving page
  identifiers, names, titles, order, and thumbnail entries; adding an outline or
  editing OCR no longer leaves stale page offsets.
- Page-indexed annotation and metadata writes are page-local, validate the page
  index first, and no longer rewrite inherited shared `FORM:DJVI` annotations.
  `SetLinks` preserves unrelated annotations and metadata on both backends.
- Indirect document publication stages all components and validates the
  manifest before replacing the index; external shared edits restore the
  original sidecar when the index update fails.
- Linux CLI arguments use `ProcessStartInfo.ArgumentList`/runtime-compatible quoting,
  Linux resolves the versioned `libdjvulibre.so.21` SONAME, and the Linux shim
  build uses pinned DjVuLibre source with private headers, including autotools
  regeneration when the archive does not ship `configure`.
- Native session creation and disposal share one lock; metadata no longer frees
  a DjVuLibre-allocated array with the CRT, and expression trees are released
  after copying.
- Stream-backed native rendering stages only the parsed document range and
  supports embedded documents at odd offsets.
- DjVu hidden-text parsing accepts nested OCR zones, preserves leaf strings,
  and serializes `xmax`/`ymax` correctly.
- Native `Lossless` encoding ignores cleaning and loss levels, encoder options
  are no longer mutated, and bitmap encoders honor pre-cancellation.
- Bundled page order follows `DIRM` records rather than physical form order.
- NuGet verification requires the expected native files, runs a native
  encode/render round-trip, and separates managed-only from native packaging.

### Added

- NuGet publishing workflow with tag-driven versioning, pinned `win-x64` and
  `linux-x64` native asset builds, `Release` package verification, symbol
  packages, and OIDC trusted publishing (`NUGET_USER`).
- Initial standalone `Saraff.DjVu.NET` solution targeting
  `netstandard2.0`, `net48` (Windows), and `net10.0`.
- Managed IFF container reader and writer with big-endian lengths, nested
  `FORM` chunks, even-byte padding, and configurable limits.
- `DjVuDocument` and `DjVuChunkNode` chunk-tree model with page counting for
  single-page and bundled documents.
- `DjVuPageInfo` parser for the `INFO` chunk (dimensions, version, DPI, gamma,
  rotation) and `DjVuDocument.ReadPageInfo`.
- Page classification (`DjVuPage.Type` / `DjVuDocument.GetPageType`) for
  bitonal, photo, and compound pages.
- Native DjVuLibre page rendering through `ddjvuapi`: `DjVuDocument.OpenPage`,
  `DjVuPage.Render`, `DjVuDocument.RenderPage`, scale/DPI, rotation, render
  modes, RGB24/BGR24/Grey8/bilevel output, timeouts, and cancellation.
- `NativeLibraryLoader` with explicit library-directory configuration
  (`NativeLibraryLoader.ConfigureDirectory`, `SARAFF_DJVU_LIBRARY_DIR`) and
  platform-specific resolution for `net48`/`net10.0`.
- Native interop tests against generated DjVu assets, with dynamic skipping when
  DjVuLibre is unavailable.
- `DjVuEncoder.EncodePage` for bitonal pages: `INFO` + `Sjbz` assembly,
  lossless/lossy/clean profiles, DPI handling, MSB/LSB input, and native-to-CLI
  fallback.
- Native JB2 encoder in the C++ shim: connected-component analysis,
  reading-order shape/blit construction, tiny-component filtering for lossy
  profiles, and `Sjbz` output. CMake can build it against DjVuLibre
  (`SARAFF_DJVU_WITH_DJVULIBRE=ON`).
- Serialized native calls (`DjVuNativeGate`) to make DjVuLibre rendering and
  shim encoding safe across threads and documents.
- Native encoder tests for exact lossless round-trip, lossy output, all-white
  pages, and concurrent rendering.
- Native IW44 encoder in the C++ shim (`GPixmap`/`IW44Image`) returning
  `BG44`/`FG44` chunk data.
- `DjVuEncoder.EncodePhotoPage` for grey and RGB photos, with native IW44 or
  `c44` fallback.
- `DjVuEncoder.EncodeCompoundPage` producing `Sjbz` + `BG44` + `FG44` layers.
- `DjVuEncoder.EncodePalettePage` through `cpaldjvu`, producing `FGbz` palette
  pages with `Sjbz` and optional `BG44` chunks.
- Native `FGbz` palette encoder in the C++ shim: `DjVuPalette` quantization,
  colour connected components, `colordata`, `Sjbz` + `FGbz` + `BG44` output.
- `DjVuEncoder.EncodeDocument` for multipage `FORM:DJVM` bundling through
  `djvm -create`.
- `c44` and `djvm` CLI backends, including `SARAFF_DJVU_TOOL_DIR` resolution and
  temp-file cleanup.
- Photo, compound, and multipage interop tests for native and CLI backends.
- Indirect (`FORM:DJVM` + external `INCL`) read support from a file path:
  native page count, page info, page type, rendering, text, and annotations.
  `Open(Stream)` rejects indirect documents because included files cannot be
  resolved.
- `DjVuDocument.GetPageText` and `GetPageAnnotations` through
  `ddjvuapi`/`miniexp`, returning raw `djvused` s-expressions.
- Text, annotation, and indirect-document test assets and interop tests.
- Hidden text and annotation writing through `djvused`
  (`SetPageText`, `SetPageAnnotations`, `RemovePageText`,
  `RemovePageAnnotations`) with s-expression round-trip tests.
- Indirect document writing (`DjVuEncoder.EncodeIndirectDocument`) through
  `djvm` + `djvused`, returning `DjVuIndirectDocumentResult` with the main
  document path and associated page files, plus end-to-end render tests.
- Page/document metadata reading through `ddjvuapi` miniexp metadata APIs
  (`GetPageMetadata`, `GetDocumentMetadata`) and writing/removal through
  `djvused` (`SetMetadata`, `RemoveMetadata`).
- Document outline reading (`GetOutline`) and writing/removal (`SetOutline`,
  `RemoveOutline`).
- Thumbnail rendering through `ddjvu_thumbnail_status`/`ddjvu_thumbnail_render`
  (`RenderThumbnail`, `DjVuRenderOptions.ThumbnailSize`) and thumbnail
  writing/removal through `djvused` (`SetThumbnails`, `RemoveThumbnails`).
- Cross-platform `NativeMemory.Free` for DjVuLibre-allocated metadata key
  arrays.
- Structured bookmark model (`DjVuBookmark`, `GetBookmarks`, `SetBookmarks`)
  with nested entries, page-number targets, and a managed s-expression
  parser/serializer for outlines.
- Structured hyperlink/annotation model (`DjVuPageAnnotations`, `DjVuLink`,
  `DjVuLinkArea`, `GetPageAnnotationsInfo`, `GetLinks`,
  `GetBackgroundColor`, `SetLinks`) for maparea links with rect/oval/poly/
  text/line areas and background colour.
- Structured hidden text model (`DjVuPageText`, `DjVuTextLine`, `DjVuTextWord`,
  `GetPageTextInfo`, `GetPagePlainText`) with xmin/ymin/xmax/ymax to
  X/Y/Width/Height conversion, plain-text extraction, and `SetPageText`
  overload.
- Native hidden-text encoding (`TXTz`) from the structured text model, with
  `djvused` fallback.
- Native metadata encoding (`ANTz`) that merges new metadata into existing
  annotation text while preserving background and links.
- Native outline encoding (`NAVM`) for bundled documents, with `djvused`
  fallback for single-page documents; NAVM is inserted after `DIRM`.
- Native outline encoding for single-page documents: a native one-page `DIRM`
  is generated, the page offset is patched, and the result is assembled as
  `FORM:DJVM` with `NAVM`.
- Native hyperlink/annotation encoding from `DjVuPageAnnotations`
  (`saraff_djvu_encode_annotation_text`), preserving metadata when available;
  documents with shared `FORM:DJVI` annotations fall back to `djvused`.
- Palette colour-CC tuning: tiny same-colour components are merged on a grid
  and large components are split into grid cells before JB2/palette encoding.
- Native page editing in multipage bundled documents via page-indexed
  `SetPageText`, `SetPageAnnotations`, `SetPageAnnotationsInfo`, `SetLinks`,
  and `SetMetadata`; page forms are rebuilt and `DIRM` offsets/sizes are
  regenerated.
- Native multipage `FORM:DJVM` assembly (`EncodeDocument`) and native indirect
  document writing (`EncodeIndirectDocument`) using `DjVmDir` `DIRM` payloads.
- Native removal of outline (`NAVM`), thumbnails (`FORM:THUM`), metadata
  (`ANTz` stripping), and page annotations for supported single-page/bundled
  cases, with CLI fallback for shared/multipage cases.
- Native shared `FORM:DJVI` annotation and metadata updates: the shared form is
  rebuilt, a native `DIRM` with a `SHARED_ANNO` entry is generated, and page/
  shared offsets are patched. Embedded shared annotations no longer require
  `djvused`; external shared-annotation files still fall back to CLI.
- Native removal of metadata and annotations for multipage page-local and
  embedded shared annotations, including `DIRM` rebuild.
- Native external shared-annotation editing through path-based
  `SetExternalSharedAnnotations` and `SetExternalSharedMetadata`: the external
  `FORM:DJVI` file is updated, and bundled documents get a rebuilt `DIRM`;
  indirect documents keep their zero-size DIRM entries.
- Native removal for external shared annotations:
  `RemoveExternalSharedMetadata` (preserving links/background) and
  `RemoveExternalSharedAnnotations`, both updating the external `FORM:DJVI`
  file in place.
- Raw outline setters (`SetOutline(string)`) parse into bookmarks and use the
  native `NAVM` writer when available.
- Container chunk replacement (`DjVuContainerEditor`) for `TXTz`/`ANTz`/`NAVM`
  in single-page and one-page bundled documents.
- Page extraction and composition:
  - `ExtractPage` from document bytes or a file path (including indirect
    documents);
  - `ReorderPages`, `RemovePages`, and `InsertPage` through `djvused
    save-page-with` and `djvm`.
- Single-package native asset layout (`runtimes/<rid>/native`), with
  `buildTransitive` copy targets for `net48` and loader probing for
  `runtimes/<rid>/native`, `native/<rid>`, and `SARAFF_DJVU_LIBRARY_DIR`.
- `eng/build-native.ps1` and `eng/build-native.sh` for producing shim assets.
- `eng/verify-package.ps1` end-to-end package verification for `net10.0` and
  `net48`, including native asset copying and native availability.
- CI pack jobs for Windows and Linux, and Linux native asset staging.
- CLI encoding backend with PBM exchange, safe argument quoting, process timeouts,
  cancellation, and temporary-directory cleanup.
- `DjVuPageInfo.Create` and `ToByteArray` for writing `INFO` chunks.
- `SARAFF_DJVU_TOOL_DIR` support and `.exe` resolution for DjVuLibre tools.
- CLI encoding interop tests, including lossless render round-trip.
- `DjVuBitmap` raw raster model for bilevel, grey, RGB, and BGR data.
- `IDjVuChunkCodec` and `DjVuCodecRegistry` extension points.
- Binary PNM (`P4`/`P5`/`P6`) reader and writer.
- Native P/Invoke scaffolding for `ddjvuapi` and `saraff_djvu_shim`, plus a
  buildable CMake shim with optional DjVuLibre JB2 encoding.
- Unit tests for the container, document model, bitmap, codec registry, and
  PNM codec.
- GPL-2.0-or-later licensing files and CI workflow.

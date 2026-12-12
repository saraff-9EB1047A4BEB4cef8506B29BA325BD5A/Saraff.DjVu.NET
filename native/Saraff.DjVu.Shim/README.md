# Saraff.DjVu native shim

This directory contains the C ABI shim used by `Saraff.DjVu` for operations
that are not exposed by `ddjvuapi`, primarily DjVu encoding.

The JB2 encoder is implemented in `src/shim_encode_jb2.cpp`. It performs
connected-component analysis, builds a `JB2Image`, and returns raw `Sjbz`
chunk data. The IW44 encoder is implemented in `src/shim_encode_iw44.cpp`; it
builds a `GPixmap` and returns raw `BG44`/`FG44` chunk data. The palette encoder
in `src/shim_encode_palette.cpp` quantizes colours with `DjVuPalette`, builds a
colour-component JB2 mask and `colordata`, merges small same-colour components
on a grid, splits large components into grid cells, and returns `Sjbz` +
`FGbz` + `BG44`. The managed encoder wraps these chunks with `INFO` and
assembles `FORM:DJVU`.

Metadata, text, and outline writers return BZZ-compressed `ANTz`, `TXTz`, and
`NAVM` payloads:
`src/shim_write_text.cpp`, `src/shim_write_metadata.cpp`,
`src/shim_write_outline.cpp`. `src/shim_write_annotation_text.cpp` wraps raw
annotation s-expressions into `ANTz`. `src/shim_write_dirm.cpp` creates bundled
or indirect `DIRM` payloads for one or many pages, a shared-annotation variant
with a `SHARED_ANNO` entry, and decodes/updates existing `DIRM` entries.
`src/shim_write_metadata.cpp` also exposes `saraff_djvu_strip_metadata` for
native metadata removal. Managed code replaces chunks and regenerates `DIRM`
offsets/sizes for multipage page editing, embedded shared annotations, and
external shared-annotation files.

Compound pages are orchestrated in managed code from `Sjbz` + `BG44` + `FG44`.
The shim still exposes stubs for the unused `saraff_djvu_encode_compound` entry
point and for chunk-level decoding.

## Building without DjVuLibre (stub)

```powershell
cmake -S . -B build
cmake --build build --config Release
```

The resulting library exposes all ABI functions; `saraff_djvu_encode_jb2`
returns `-1` with an error message.

## Building with DjVuLibre

Linux (Debian/Ubuntu) requires `libdjvulibre-dev`:

```bash
sudo apt-get install -y libdjvulibre-dev
cmake -S . -B build -DSARAFF_DJVU_WITH_DJVULIBRE=ON -DCMAKE_BUILD_TYPE=Release
cmake --build build --config Release
```

The build expects `libdjvu/JB2Image.h` and `libdjvulibre`. The CMake option
defines `SARAFF_DJVU_WITH_DJVULIBRE=1` and, by default, `HAVE_NAMESPACES=1`,
matching the usual DjVuLibre builds. If your DjVuLibre was built without C++
namespaces, pass `-DSARAFF_DJVU_NAMESPACES=OFF`.

Windows builds require the DjVuLibre C++ headers, an import library for
`libdjvulibre.dll`, and a matching compiler. The stub build does not need any
of them.

The resulting library is `saraff_djvu_shim` (`saraff_djvu_shim.dll`,
`libsaraff_djvu_shim.so`).

# Local native libraries for tests

Place `libdjvulibre` binaries here to run native interop tests locally without
installing DjVuLibre system-wide:

- Windows x64: `native/win-x64/libdjvulibre.dll`, its `libjpeg.dll` dependency,
  and an optional `saraff_djvu_shim.dll` build;
- Linux x64: `native/linux-x64/libdjvulibre.so` and
  `native/linux-x64/libsaraff_djvu_shim.so`.

The test project copies these files to the output directory. Linux CI installs
`libdjvulibre-dev` and builds the shim with CMake. You can also set
`SARAFF_DJVU_LIBRARY_DIR` to a directory containing the libraries.

These binaries are GPL-2.0-or-later and are intentionally ignored by Git.

# Licensing

## Project license

`Saraff.DjVu.NET` is licensed under the **GNU General Public License, version 2
or (at your option) any later version** (`GPL-2.0-or-later`). The full license
text is in [`COPYING`](../COPYING).

The whole project is distributed under one license: the managed library, the
P/Invoke layer, the C++ shim, native runtime assets, tests, and packaging. There
is no separate LGPL or permissively licensed core.

## Why GPL

DjVuLibre is released under GPL-2.0-or-later. This project links to and ships
DjVuLibre-based native code, so the combined work is distributed under the same
GPL terms instead of splitting the project into differently licensed parts.

## What this means for applications

If you redistribute an application together with this library, the GPL applies
to that distribution. In particular:

- the complete corresponding source code must be made available under the GPL;
- recipients must receive the license text and a written offer or equivalent
  access to the source;
- any modifications to the GPL-covered code must be released under the GPL.

Using the library internally without distributing it does not trigger the
distribution obligations.

## DjVuLibre and patents

DjVuLibre is Copyright (c) 2002 Leon Bottou and Yann Le Cun, Copyright (c)
2001 AT&T, and is distributed under GPL-2.0-or-later. The DjVu Reference
Library was released by LizardTech under the GPL. LizardTech grants a
worldwide, royalty-free, non-exclusive patent license for the LIZARDTECH
ORIGINAL CODE and programs derived from it, when used in compliance with the
GPL. The full notice is present in the DjVuLibre source headers and must be
preserved in distributions of the native code.

## Native binary distribution

Release packages may contain `runtimes/<rid>/native` binaries:
`libdjvulibre`, `libjpeg`, and the `saraff_djvu_shim` library. These binaries
are GPL-2.0-or-later. Anyone distributing them must provide the corresponding
complete source code (including the exact DjVuLibre version and build scripts)
and the GPL license text, or a valid written offer to provide the source.
Build scripts in `eng/` and `native/` document the expected build inputs.

## CLI tools

The CLI fallback invokes external tools such as `cjb2`, `c44`, `cpaldjvu`, and
`djvumake`. Those tools are separate GPL programs. Invoking them as processes
is a technical isolation measure; it does not change the GPL obligations for
the tools themselves or for this library. The tools are not required at build
time and are looked up in `PATH` or a configured directory by default.

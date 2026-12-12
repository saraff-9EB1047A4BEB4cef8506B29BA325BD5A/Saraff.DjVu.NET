#!/usr/bin/env bash
set -euo pipefail

rid="${1:-linux-x64}"
configuration="${2:-Release}"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
shim_dir="$root/native/Saraff.DjVu.Shim"
build_dir="$shim_dir/build/$rid/$configuration"
output_dir="$root/src/Saraff.DjVu/runtimes/$rid/native"
jobs="${BUILD_JOBS:-$(nproc)}"

case "$(uname -s):$(uname -m):$rid" in
    Linux:x86_64:linux-x64|Linux:aarch64:linux-arm64) ;;
    *) echo "Unsupported host or RID '$rid'; this script does not cross-compile." >&2; exit 1 ;;
esac

# The distribution development package does not provide the private C++ headers.
# Build the archive and use its own headers and generated configuration.
archive_name=djvulibre_3.5.30.1.orig.tar.xz
archive="$build_dir/$archive_name"
source_dir="$build_dir/djvulibre"
mkdir -p "$source_dir"
if [[ ! -f "$archive" ]]; then
    curl --fail --location --retry 3 --output "$archive.part" \
        "https://deb.debian.org/debian/pool/main/d/djvulibre/$archive_name"
    mv "$archive.part" "$archive"
fi
printf '%s  %s\n' e38eae20427fa7b17787482f1dd00e88b173913d59f5f8bc5175ee40a02872f2 "$archive" | sha256sum --check
tar -xf "$archive" -C "$source_dir" --strip-components=1
(
    cd "$source_dir"
    if [[ ! -x ./configure ]]; then
        # Debian's orig archive ships autotools input without the generated script.
        autoreconf -fi
    fi
    CFLAGS="-O2 -fPIC" CXXFLAGS="-O2 -fPIC" ./configure \
        --disable-shared --enable-static --disable-desktopfiles --disable-xmltools \
        --without-jpeg --without-tiff
    make -C libdjvu -j "$jobs"
)

cmake -S "$shim_dir" -B "$build_dir/shim" \
    -DSARAFF_DJVU_WITH_DJVULIBRE=ON \
    -DDJVULIBRE_INCLUDE_DIR="$source_dir" \
    -DDJVULIBRE_LIBRARY="$source_dir/libdjvu/.libs/libdjvulibre.a" \
    -DCMAKE_CXX_FLAGS="-include \"$source_dir/config.h\"" \
    -DCMAKE_SHARED_LINKER_FLAGS="-Wl,--exclude-libs,ALL -Wl,-z,defs" \
    -DCMAKE_BUILD_TYPE="$configuration"
cmake --build "$build_dir/shim" --config "$configuration" --parallel "$jobs"

mkdir -p "$output_dir"
cp "$build_dir/shim/libsaraff_djvu_shim.so" "$output_dir/"

echo "Native assets written to $output_dir"
ls -l "$output_dir"

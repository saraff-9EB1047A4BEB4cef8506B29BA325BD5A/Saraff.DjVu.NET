// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

#include "saraff_djvu_shim.h"
#include "shim_internal.h"

#include <cstdlib>
#include <cstring>

namespace {

thread_local char g_lastError[512] = {0};

void set_error(const char* message) {
    saraff_djvu_set_error(message);
}

void clear_buffer(saraff_djvu_buffer* out) {
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
}

int not_implemented(saraff_djvu_buffer* out, const char* operation) {
    clear_buffer(out);
    set_error(operation);
    return -1;
}

}

extern "C" {

void saraff_djvu_set_error(const char* message) {
    if (message == nullptr) {
        g_lastError[0] = '\0';
        return;
    }
    std::strncpy(g_lastError, message, sizeof(g_lastError) - 1);
    g_lastError[sizeof(g_lastError) - 1] = '\0';
}

int saraff_djvu_abi_version(void) {
#if defined(SARAFF_DJVU_WITH_DJVULIBRE)
    return SARAFF_DJVU_ABI_VERSION;
#else
    // The stub exports the ABI symbol but implements no operations. Report zero
    // so the managed loader treats it as unavailable instead of selecting it.
    return 0;
#endif
}

const char* saraff_djvu_last_error(void) {
    return g_lastError;
}

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_encode_jb2(
    const unsigned char* bits,
    int width,
    int height,
    int rowstride,
    int dpi,
    int losslevel,
    int clean,
    saraff_djvu_buffer* out) {

    (void)bits;
    (void)width;
    (void)height;
    (void)rowstride;
    (void)dpi;
    (void)losslevel;
    (void)clean;
    return not_implemented(out, "JB2 encoding is not implemented in the stub shim.");
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_encode_iw44(
    const unsigned char* pixels,
    int width,
    int height,
    int rowstride,
    int dpi,
    int chroma,
    int quality,
    saraff_djvu_buffer* out) {

    (void)pixels;
    (void)width;
    (void)height;
    (void)rowstride;
    (void)dpi;
    (void)chroma;
    (void)quality;
    return not_implemented(out, "IW44 encoding is not implemented in the stub shim.");
}
#endif

int saraff_djvu_encode_compound(
    const unsigned char* background,
    const unsigned char* foreground,
    const unsigned char* mask,
    int width,
    int height,
    int dpi,
    int quality,
    saraff_djvu_buffer* out) {

    (void)background;
    (void)foreground;
    (void)mask;
    (void)width;
    (void)height;
    (void)dpi;
    (void)quality;
    return not_implemented(out, "Compound encoding is not implemented in the stub shim.");
}

int saraff_djvu_decode_chunk(
    const char* chunk_id,
    const unsigned char* data,
    size_t size,
    int width,
    int height,
    saraff_djvu_buffer* out) {

    (void)chunk_id;
    (void)data;
    (void)size;
    (void)width;
    (void)height;
    return not_implemented(out, "Chunk decoding is not implemented in the stub shim.");
}

int saraff_djvu_compose_page(
    const unsigned char* background,
    const unsigned char* foreground,
    const unsigned char* mask,
    int width,
    int height,
    unsigned char* out,
    int out_stride) {

    (void)background;
    (void)foreground;
    (void)mask;
    (void)width;
    (void)height;
    (void)out;
    (void)out_stride;
    set_error("Page compositing is not implemented in the stub shim.");
    return -1;
}

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_encode_palette(
    const unsigned char* pixels,
    int width,
    int height,
    int rowstride,
    int dpi,
    int colors,
    saraff_djvu_buffer* sjbz,
    saraff_djvu_buffer* fgbz,
    saraff_djvu_buffer* bg44) {

    (void)pixels;
    (void)width;
    (void)height;
    (void)rowstride;
    (void)dpi;
    (void)colors;
    if (sjbz != nullptr) { sjbz->data = nullptr; sjbz->size = 0; }
    if (fgbz != nullptr) { fgbz->data = nullptr; fgbz->size = 0; }
    if (bg44 != nullptr) { bg44->data = nullptr; bg44->size = 0; }
    set_error("Palette encoding is not implemented in the stub shim.");
    return -1;
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_encode_text(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out) {

    (void)data;
    (void)size;
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    set_error("Text encoding is not implemented in the stub shim.");
    return -1;
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_encode_metadata(
    const unsigned char* existing,
    size_t existing_size,
    int existing_bzz,
    const unsigned char* metadata,
    size_t metadata_size,
    saraff_djvu_buffer* out) {

    (void)existing;
    (void)existing_size;
    (void)existing_bzz;
    (void)metadata;
    (void)metadata_size;
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    set_error("Metadata encoding is not implemented in the stub shim.");
    return -1;
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_encode_outline(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out) {

    (void)data;
    (void)size;
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    set_error("Outline encoding is not implemented in the stub shim.");
    return -1;
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_encode_dirm(
    const int* sizes,
    int count,
    int bundled,
    const char* prefix,
    saraff_djvu_buffer* out) {
    (void)sizes;
    (void)count;
    (void)bundled;
    (void)prefix;
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    set_error("Directory encoding is not implemented in the stub shim.");
    return -1;
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_encode_annotation_text(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out) {
    (void)data;
    (void)size;
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    set_error("Annotation encoding is not implemented in the stub shim.");
    return -1;
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_strip_metadata(
    const unsigned char* existing,
    size_t existing_size,
    int existing_bzz,
    saraff_djvu_buffer* out) {
    (void)existing;
    (void)existing_size;
    (void)existing_bzz;
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    set_error("Metadata stripping is not implemented in the stub shim.");
    return -1;
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_encode_dirm_shared(
    const int* page_sizes,
    int page_count,
    int shared_size,
    const char* shared_name,
    saraff_djvu_buffer* out) {
    (void)page_sizes;
    (void)page_count;
    (void)shared_size;
    (void)shared_name;
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    set_error("Shared directory encoding is not implemented in the stub shim.");
    return -1;
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_decode_dirm_files(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out) {
    (void)data;
    (void)size;
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    set_error("Directory decoding is not implemented in the stub shim.");
    return -1;
}

int saraff_djvu_update_dirm_size(
    const unsigned char* data,
    size_t size,
    int bundled,
    const char* name,
    int new_size,
    saraff_djvu_buffer* out) {
    (void)data;
    (void)size;
    (void)bundled;
    (void)name;
    (void)new_size;
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    set_error("Directory updating is not implemented in the stub shim.");
    return -1;
}
#endif

#if !defined(SARAFF_DJVU_WITH_DJVULIBRE)
int saraff_djvu_remove_dirm_thumbnails(const unsigned char*, size_t, saraff_djvu_buffer* out) {
    return not_implemented(out, "Thumbnail directory editing is not implemented in the stub shim.");
}
#endif

void saraff_djvu_buffer_free(saraff_djvu_buffer* buffer) {
    if (buffer != nullptr) {
        std::free(buffer->data);
        buffer->data = nullptr;
        buffer->size = 0;
    }
}

}

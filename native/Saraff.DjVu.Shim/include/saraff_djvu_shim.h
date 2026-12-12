/* SPDX-License-Identifier: GPL-2.0-or-later */
/* Copyright (c) SARAFF SOFTWARE 2026 */

#ifndef SARAFF_DJVU_SHIM_H
#define SARAFF_DJVU_SHIM_H

#include <stddef.h>

#if defined(_WIN32)
#  if defined(SARAFF_DJVU_SHIM_EXPORTS)
#    define SARAFF_DJVU_API __declspec(dllexport)
#  else
#    define SARAFF_DJVU_API __declspec(dllimport)
#  endif
#else
#  define SARAFF_DJVU_API __attribute__((visibility("default")))
#endif

#ifdef __cplusplus
extern "C" {
#endif

#define SARAFF_DJVU_ABI_VERSION 1

typedef struct saraff_djvu_buffer {
    unsigned char* data;
    size_t size;
} saraff_djvu_buffer;

SARAFF_DJVU_API int saraff_djvu_abi_version(void);

SARAFF_DJVU_API const char* saraff_djvu_last_error(void);

SARAFF_DJVU_API int saraff_djvu_encode_jb2(
    const unsigned char* bits,
    int width,
    int height,
    int rowstride,
    int dpi,
    int losslevel,
    int clean,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_encode_iw44(
    const unsigned char* pixels,
    int width,
    int height,
    int rowstride,
    int dpi,
    int chroma,
    int quality,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_encode_palette(
    const unsigned char* pixels,
    int width,
    int height,
    int rowstride,
    int dpi,
    int colors,
    saraff_djvu_buffer* sjbz,
    saraff_djvu_buffer* fgbz,
    saraff_djvu_buffer* bg44);

SARAFF_DJVU_API int saraff_djvu_encode_text(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_encode_metadata(
    const unsigned char* existing,
    size_t existing_size,
    int existing_bzz,
    const unsigned char* metadata,
    size_t metadata_size,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_strip_metadata(
    const unsigned char* existing,
    size_t existing_size,
    int existing_bzz,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_encode_outline(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_encode_dirm(
    const int* sizes,
    int count,
    int bundled,
    const char* prefix,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_encode_dirm_shared(
    const int* page_sizes,
    int page_count,
    int shared_size,
    const char* shared_name,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_decode_dirm_files(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_update_dirm_size(
    const unsigned char* data,
    size_t size,
    int bundled,
    const char* name,
    int new_size,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_remove_dirm_thumbnails(
    const unsigned char* data, size_t size, saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_encode_annotation_text(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_encode_compound(
    const unsigned char* background,
    const unsigned char* foreground,
    const unsigned char* mask,
    int width,
    int height,
    int dpi,
    int quality,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_decode_chunk(
    const char* chunk_id,
    const unsigned char* data,
    size_t size,
    int width,
    int height,
    saraff_djvu_buffer* out);

SARAFF_DJVU_API int saraff_djvu_compose_page(
    const unsigned char* background,
    const unsigned char* foreground,
    const unsigned char* mask,
    int width,
    int height,
    unsigned char* out,
    int out_stride);

SARAFF_DJVU_API void saraff_djvu_buffer_free(saraff_djvu_buffer* buffer);

#ifdef __cplusplus
}
#endif

#endif

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

#ifndef NOMINMAX
#define NOMINMAX
#endif

#include "saraff_djvu_shim.h"
#include "shim_internal.h"

#if defined(SARAFF_DJVU_WITH_DJVULIBRE)

#include <libdjvu/BSByteStream.h>
#include <libdjvu/ByteStream.h>
#include <libdjvu/GException.h>

#include <cstdlib>
#include <cstring>
#include <exception>

#ifdef HAVE_NAMESPACES
using namespace DJVU;
#endif

namespace {

int copy_stream(ByteStream& stream, saraff_djvu_buffer* out) {
    long size = stream.size();
    if (size <= 0 || size > 0x40000000L) {
        return -1;
    }

    unsigned char* data = (unsigned char*)std::malloc((size_t)size);
    if (data == nullptr) {
        return -1;
    }

    stream.seek(0);
    size_t read = stream.readall(data, (size_t)size);
    if (read != (size_t)size) {
        std::free(data);
        return -1;
    }

    out->data = data;
    out->size = (size_t)size;
    return 0;
}

int write_annotation_text(const unsigned char* data, size_t size, saraff_djvu_buffer* out) {
    if (data == nullptr || out == nullptr) {
        saraff_djvu_set_error("Invalid annotation encoder argument.");
        return -1;
    }

    out->data = nullptr;
    out->size = 0;

    GP<ByteStream> payload = ByteStream::create();
    {
        GP<ByteStream> compressed = BSByteStream::create(payload, 100);
        compressed->write((const char*)data, (int)size);
    }

    if (copy_stream(*payload, out) != 0) {
        saraff_djvu_set_error("The annotation encoder produced an invalid stream.");
        return -1;
    }
    return 0;
}

}

extern "C" int saraff_djvu_encode_annotation_text(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out) {

    try {
        return write_annotation_text(data, size, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the annotation encoder.");
    }
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
    return -1;
}

#endif

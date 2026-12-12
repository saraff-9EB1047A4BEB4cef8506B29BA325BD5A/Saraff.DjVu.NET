// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

#ifndef NOMINMAX
#define NOMINMAX
#endif

#include "saraff_djvu_shim.h"
#include "shim_internal.h"

#if defined(SARAFF_DJVU_WITH_DJVULIBRE)

#include <libdjvu/ByteStream.h>
#include <libdjvu/GException.h>
#include <libdjvu/GPixmap.h>
#include <libdjvu/IW44Image.h>

#include <algorithm>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <exception>
#include <vector>

#ifdef HAVE_NAMESPACES
using namespace DJVU;
#endif

namespace {

int encode_iw44(
    const unsigned char* pixels,
    int width,
    int height,
    int rowstride,
    int dpi,
    int chroma,
    int quality,
    saraff_djvu_buffer* out) {

    if (pixels == nullptr || out == nullptr) {
        saraff_djvu_set_error("Invalid IW44 encoder argument.");
        return -1;
    }
    if (width <= 0 || height <= 0 || width > 65535 || height > 65535) {
        saraff_djvu_set_error("Unsupported IW44 image dimensions.");
        return -1;
    }
    if (rowstride < width * 3) {
        saraff_djvu_set_error("The IW44 row stride is too small.");
        return -1;
    }
    if (dpi < 25 || dpi > 6000) {
        saraff_djvu_set_error("Unsupported IW44 resolution.");
        return -1;
    }
    if (quality < 0 || quality > 100) {
        saraff_djvu_set_error("IW44 quality must be in the range 0 to 100.");
        return -1;
    }
    if ((long long)width * height > 200000000LL) {
        saraff_djvu_set_error("The IW44 image has too many pixels.");
        return -1;
    }

    out->data = nullptr;
    out->size = 0;

    size_t pixelBytes = (size_t)width * (size_t)height * 3;
    char header[64];
    int headerLength = std::snprintf(header, sizeof(header), "P6\n%d %d\n255\n", width, height);
    if (headerLength <= 0) {
        saraff_djvu_set_error("Could not create the IW44 input header.");
        return -1;
    }

    std::vector<unsigned char> ppm((size_t)headerLength + pixelBytes);
    std::memcpy(ppm.data(), header, (size_t)headerLength);
    for (int y = 0; y < height; y++) {
        const unsigned char* source = pixels + (size_t)y * rowstride;
        unsigned char* target = ppm.data() + headerLength + (size_t)y * width * 3;
        std::memcpy(target, source, (size_t)width * 3);
    }

    GP<ByteStream> input = ByteStream::create(ppm.data(), ppm.size());
    GP<GPixmap> pixmap = GPixmap::create(*input);

    IW44Image::CRCBMode mode = IW44Image::CRCBnormal;
    switch (chroma) {
        case 0:
            mode = IW44Image::CRCBnone;
            break;
        case 2:
            mode = IW44Image::CRCBhalf;
            break;
        case 3:
            mode = IW44Image::CRCBfull;
            break;
        default:
            mode = IW44Image::CRCBnormal;
            break;
    }

    GP<IW44Image> image = IW44Image::create_encode(*pixmap, GP<GBitmap>(), mode);
    IWEncoderParms parameters;
    parameters.bytes = 0;
    parameters.decibels = 0;
    parameters.slices = quality <= 0
        ? 99
        : std::max(1, std::min(140, (quality * 140 + 50) / 100));

    GP<ByteStream> stream = ByteStream::create();
    image->encode_chunk(stream, parameters);
    image->close_codec();

    long size = stream->size();
    if (size <= 0 || size > 0x40000000L) {
        saraff_djvu_set_error("The IW44 encoder produced an invalid stream size.");
        return -1;
    }

    unsigned char* data = (unsigned char*)std::malloc((size_t)size);
    if (data == nullptr) {
        saraff_djvu_set_error("The IW44 encoder could not allocate the output buffer.");
        return -1;
    }

    stream->seek(0);
    size_t read = stream->readall(data, (size_t)size);
    if (read != (size_t)size) {
        std::free(data);
        saraff_djvu_set_error("The IW44 encoder could not read the output stream.");
        return -1;
    }

    out->data = data;
    out->size = (size_t)size;
    return 0;
}

}

extern "C" int saraff_djvu_encode_iw44(
    const unsigned char* pixels,
    int width,
    int height,
    int rowstride,
    int dpi,
    int chroma,
    int quality,
    saraff_djvu_buffer* out) {

    try {
        return encode_iw44(pixels, width, height, rowstride, dpi, chroma, quality, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the IW44 encoder.");
    }
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
    return -1;
}

#endif

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

#ifndef NOMINMAX
#define NOMINMAX
#endif

#include "saraff_djvu_shim.h"
#include "shim_internal.h"

#if defined(SARAFF_DJVU_WITH_DJVULIBRE)

#include <libdjvu/ByteStream.h>
#include <libdjvu/DjVmNav.h>
#include <libdjvu/GException.h>
#include <libdjvu/GString.h>

#include <cstdlib>
#include <cstring>
#include <exception>

#ifdef HAVE_NAMESPACES
using namespace DJVU;
#endif

namespace {

class Reader {
public:
    Reader(const unsigned char* data, size_t size)
        : data_(data), size_(size), position_(0), ok_(data != nullptr) {
    }

    bool ok() const { return ok_; }

    int get_int() {
        if (!ok_ || position_ + 4 > size_) {
            ok_ = false;
            return 0;
        }
        int value = (int)data_[position_]
            | ((int)data_[position_ + 1] << 8)
            | ((int)data_[position_ + 2] << 16)
            | ((int)data_[position_ + 3] << 24);
        position_ += 4;
        return value;
    }

    const unsigned char* get_bytes(int length) {
        if (!ok_ || length < 0 || position_ + (size_t)length > size_) {
            ok_ = false;
            return nullptr;
        }
        const unsigned char* result = data_ + position_;
        position_ += (size_t)length;
        return result;
    }

private:
    const unsigned char* data_;
    size_t size_;
    size_t position_;
    bool ok_;
};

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

bool append_bookmarks(GP<DjVmNav> navigation, Reader& reader, int count) {
    if (count < 0 || count > 65535) {
        return false;
    }

    for (int i = 0; i < count; i++) {
        int titleLength = reader.get_int();
        const unsigned char* title = reader.get_bytes(titleLength);
        int targetLength = reader.get_int();
        const unsigned char* target = reader.get_bytes(targetLength);
        int childCount = reader.get_int();
        if (!reader.ok() || childCount < 0 || childCount > 65535) {
            return false;
        }

        GP<DjVmNav::DjVuBookMark> bookmark = DjVmNav::DjVuBookMark::create(
            (unsigned short)childCount,
            GUTF8String((const char*)title, (unsigned int)titleLength),
            GUTF8String((const char*)target, (unsigned int)targetLength));
        navigation->append(bookmark);

        if (childCount > 0 && !append_bookmarks(navigation, reader, childCount)) {
            return false;
        }
    }
    return true;
}

int write_outline(const unsigned char* data, size_t size, saraff_djvu_buffer* out) {
    if (data == nullptr || out == nullptr) {
        saraff_djvu_set_error("Invalid outline encoder argument.");
        return -1;
    }

    out->data = nullptr;
    out->size = 0;

    Reader reader(data, size);
    int count = reader.get_int();
    if (!reader.ok() || count < 0 || count > 65535) {
        saraff_djvu_set_error("Invalid outline data.");
        return -1;
    }

    GP<DjVmNav> navigation = DjVmNav::create();
    if (!append_bookmarks(navigation, reader, count)) {
        saraff_djvu_set_error("Invalid outline bookmark data.");
        return -1;
    }
    if (!reader.ok()) {
        saraff_djvu_set_error("Invalid outline data.");
        return -1;
    }
    if (!navigation->isValidBookmark()) {
        saraff_djvu_set_error("The outline bookmark tree is invalid.");
        return -1;
    }

    GP<ByteStream> payload = ByteStream::create();
    navigation->encode(payload);

    if (copy_stream(*payload, out) != 0) {
        saraff_djvu_set_error("The outline encoder produced an invalid stream.");
        return -1;
    }
    return 0;
}

}

extern "C" int saraff_djvu_encode_outline(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out) {

    try {
        return write_outline(data, size, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the outline encoder.");
    }
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
    return -1;
}

#endif

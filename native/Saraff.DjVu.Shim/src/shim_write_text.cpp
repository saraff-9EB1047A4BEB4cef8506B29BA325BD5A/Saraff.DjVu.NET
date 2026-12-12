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
#include <libdjvu/DjVuText.h>
#include <libdjvu/GException.h>
#include <libdjvu/GRect.h>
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

GRect make_rect(int xmin, int ymin, int xmax, int ymax) {
    if (xmin > xmax) {
        int swap = xmin;
        xmin = xmax;
        xmax = swap;
    }
    if (ymin > ymax) {
        int swap = ymin;
        ymin = ymax;
        ymax = swap;
    }
    return GRect(
        xmin,
        ymin,
        (unsigned int)(xmax - xmin),
        (unsigned int)(ymax - ymin));
}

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

int write_text(const unsigned char* data, size_t size, saraff_djvu_buffer* out) {
    if (data == nullptr || out == nullptr) {
        saraff_djvu_set_error("Invalid text encoder argument.");
        return -1;
    }

    out->data = nullptr;
    out->size = 0;

    Reader reader(data, size);
    int pageXmin = reader.get_int();
    int pageYmin = reader.get_int();
    int pageXmax = reader.get_int();
    int pageYmax = reader.get_int();
    int lineCount = reader.get_int();
    if (!reader.ok() || lineCount < 0 || lineCount > 1000000) {
        saraff_djvu_set_error("Invalid text page data.");
        return -1;
    }

    GP<DjVuTXT> text = DjVuTXT::create();
    text->page_zone.ztype = DjVuTXT::PAGE;
    text->page_zone.rect = make_rect(pageXmin, pageYmin, pageXmax, pageYmax);

    for (int lineIndex = 0; lineIndex < lineCount; lineIndex++) {
        int xmin = reader.get_int();
        int ymin = reader.get_int();
        int xmax = reader.get_int();
        int ymax = reader.get_int();
        int wordCount = reader.get_int();
        if (!reader.ok() || wordCount < 0 || wordCount > 1000000) {
            saraff_djvu_set_error("Invalid text line data.");
            return -1;
        }

        DjVuTXT::Zone* line = text->page_zone.append_child();
        line->ztype = DjVuTXT::LINE;
        line->rect = make_rect(xmin, ymin, xmax, ymax);

        for (int wordIndex = 0; wordIndex < wordCount; wordIndex++) {
            int wordXmin = reader.get_int();
            int wordYmin = reader.get_int();
            int wordXmax = reader.get_int();
            int wordYmax = reader.get_int();
            int textLength = reader.get_int();
            const unsigned char* wordText = reader.get_bytes(textLength);
            if (!reader.ok()) {
                saraff_djvu_set_error("Invalid text word data.");
                return -1;
            }

            DjVuTXT::Zone* word = line->append_child();
            word->ztype = DjVuTXT::WORD;
            word->rect = make_rect(wordXmin, wordYmin, wordXmax, wordYmax);
            word->text_start = (int)text->textUTF8.length();
            word->text_length = textLength;
            text->textUTF8 += GUTF8String(
                (const char*)wordText,
                (unsigned int)textLength);
        }
    }

    if (!reader.ok()) {
        saraff_djvu_set_error("Invalid text page data.");
        return -1;
    }

    text->normalize_text();

    GP<ByteStream> payload = ByteStream::create();
    {
        GP<ByteStream> compressed = BSByteStream::create(payload, 1000);
        text->encode(compressed);
    }

    if (copy_stream(*payload, out) != 0) {
        saraff_djvu_set_error("The text encoder produced an invalid stream.");
        return -1;
    }
    return 0;
}

}

extern "C" int saraff_djvu_encode_text(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out) {

    try {
        return write_text(data, size, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the text encoder.");
    }
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
    return -1;
}

#endif

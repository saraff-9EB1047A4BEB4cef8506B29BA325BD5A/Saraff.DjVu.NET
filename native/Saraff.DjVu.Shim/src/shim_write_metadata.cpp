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

#include <cctype>
#include <cstdlib>
#include <cstring>
#include <exception>
#include <string>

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

std::string read_all(ByteStream& stream) {
    std::string result;
    char buffer[1024];
    int read;
    while ((read = stream.read(buffer, (int)sizeof(buffer))) > 0) {
        result.append(buffer, (size_t)read);
    }
    return result;
}

std::string strip_metadata(const std::string& raw) {
    std::string result;
    size_t index = 0;
    while (index < raw.size()) {
        if (raw[index] != '(') {
            result.push_back(raw[index++]);
            continue;
        }

        size_t start = index;
        size_t token_start = index + 1;
        while (token_start < raw.size() && std::isspace((unsigned char)raw[token_start])) {
            token_start++;
        }
        size_t token_end = token_start;
        while (token_end < raw.size()) {
            char c = raw[token_end];
            if (std::isspace((unsigned char)c) || c == '(' || c == ')') {
                break;
            }
            token_end++;
        }
        std::string token = raw.substr(token_start, token_end - token_start);

        int depth = 0;
        bool in_string = false;
        bool escape = false;
        size_t end = start;
        for (; end < raw.size(); end++) {
            char c = raw[end];
            if (in_string) {
                if (escape) {
                    escape = false;
                } else if (c == '\\') {
                    escape = true;
                } else if (c == '"') {
                    in_string = false;
                }
                continue;
            }
            if (c == '"') {
                in_string = true;
            } else if (c == '(') {
                depth++;
            } else if (c == ')') {
                depth--;
                if (depth == 0) {
                    end++;
                    break;
                }
            }
        }

        if (token == "metadata") {
            index = end;
            continue;
        }
        result.append(raw, start, end - start);
        index = end;
    }
    return result;
}

int write_metadata(
    const unsigned char* existing,
    size_t existing_size,
    int existing_bzz,
    const unsigned char* metadata,
    size_t metadata_size,
    saraff_djvu_buffer* out) {

    if (metadata == nullptr || out == nullptr) {
        saraff_djvu_set_error("Invalid metadata encoder argument.");
        return -1;
    }

    out->data = nullptr;
    out->size = 0;

    std::string raw;
    if (existing != nullptr && existing_size > 0) {
        GP<ByteStream> input = ByteStream::create(existing, existing_size);
        input->seek(0);
        if (existing_bzz) {
            GP<ByteStream> compressed = BSByteStream::create(input);
            raw = read_all(*compressed);
        } else {
            raw = read_all(*input);
        }
        raw = strip_metadata(raw);
    }

    std::string metadataText((const char*)metadata, metadata_size);
    std::string combined = raw;
    if (!combined.empty() && combined[combined.size() - 1] != '\n') {
        combined.push_back('\n');
    }
    combined += metadataText;

    GP<ByteStream> payload = ByteStream::create();
    {
        GP<ByteStream> compressed = BSByteStream::create(payload, 100);
        compressed->write(combined.data(), (int)combined.size());
    }

    if (copy_stream(*payload, out) != 0) {
        saraff_djvu_set_error("The metadata encoder produced an invalid stream.");
        return -1;
    }
    return 0;
}

}

extern "C" int saraff_djvu_encode_metadata(
    const unsigned char* existing,
    size_t existing_size,
    int existing_bzz,
    const unsigned char* metadata,
    size_t metadata_size,
    saraff_djvu_buffer* out) {

    try {
        return write_metadata(
            existing,
            existing_size,
            existing_bzz,
            metadata,
            metadata_size,
            out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the metadata encoder.");
    }
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
    return -1;
}

extern "C" int saraff_djvu_strip_metadata(
    const unsigned char* existing,
    size_t existing_size,
    int existing_bzz,
    saraff_djvu_buffer* out) {

    try {
        if (out == nullptr) {
            saraff_djvu_set_error("Invalid metadata strip argument.");
            return -1;
        }
        out->data = nullptr;
        out->size = 0;
        if (existing == nullptr || existing_size == 0) {
            return 0;
        }

        GP<ByteStream> input = ByteStream::create(existing, existing_size);
        input->seek(0);
        std::string raw;
        if (existing_bzz) {
            GP<ByteStream> compressed = BSByteStream::create(input);
            raw = read_all(*compressed);
        } else {
            raw = read_all(*input);
        }

        std::string stripped = strip_metadata(raw);
        if (stripped.find_first_not_of(" \t\r\n") == std::string::npos) {
            return 0;
        }

        GP<ByteStream> payload = ByteStream::create();
        {
            GP<ByteStream> compressed = BSByteStream::create(payload, 100);
            compressed->write(stripped.data(), (int)stripped.size());
        }
        if (copy_stream(*payload, out) != 0) {
            saraff_djvu_set_error("The metadata stripper produced an invalid stream.");
            return -1;
        }
        return 0;
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the metadata stripper.");
    }
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
    return -1;
}
#endif


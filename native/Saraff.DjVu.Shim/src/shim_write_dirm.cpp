// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

#ifndef NOMINMAX
#define NOMINMAX
#endif

#include "saraff_djvu_shim.h"
#include "shim_internal.h"

#if defined(SARAFF_DJVU_WITH_DJVULIBRE)

#include <libdjvu/ByteStream.h>
#include <libdjvu/DjVmDir.h>
#include <libdjvu/GException.h>
#include <libdjvu/GString.h>

#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <exception>
#include <vector>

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

int write_dirm(
    const int* sizes,
    int count,
    int bundled,
    const char* prefix,
    saraff_djvu_buffer* out) {

    if (out == nullptr || sizes == nullptr || count <= 0 || count > 65535) {
        saraff_djvu_set_error("Invalid directory encoder argument.");
        return -1;
    }
    for (int i = 0; i < count; i++) {
        if (sizes[i] <= 0 || sizes[i] > 0xffffff) {
            saraff_djvu_set_error("Invalid page size for the directory.");
            return -1;
        }
    }

    out->data = nullptr;
    out->size = 0;

    const char* namePrefix = (prefix != nullptr && prefix[0] != '\0')
        ? prefix
        : "page";

    GP<DjVmDir> directory = DjVmDir::create();
    for (int i = 0; i < count; i++) {
        char name[512];
        int written = std::snprintf(name, sizeof(name), "%s%04d.djvu", namePrefix, i + 1);
        if (written <= 0 || written >= (int)sizeof(name)) {
            saraff_djvu_set_error("The page name is too long.");
            return -1;
        }

        GP<DjVmDir::File> page = DjVmDir::File::create(
            GUTF8String(name),
            GUTF8String(name),
            GUTF8String(name),
            DjVmDir::File::PAGE);
        page->offset = bundled ? 0xffffffff : 0;
        page->size = sizes[i];
        directory->insert_file(page);
    }

    GP<ByteStream> payload = ByteStream::create();
    directory->encode(payload, bundled != 0, false);

    if (copy_stream(*payload, out) != 0) {
        saraff_djvu_set_error("The directory encoder produced an invalid stream.");
        return -1;
    }
    return 0;
}


int write_dirm_shared(
    const int* page_sizes,
    int page_count,
    int shared_size,
    const char* shared_name,
    saraff_djvu_buffer* out) {

    if (out == nullptr || page_sizes == nullptr || page_count <= 0
        || page_count >= 65535 || shared_size <= 0 || shared_size > 0xffffff
        || shared_name == nullptr) {
        saraff_djvu_set_error("Invalid shared directory encoder argument.");
        return -1;
    }

    out->data = nullptr;
    out->size = 0;

    GP<DjVmDir> directory = DjVmDir::create();
    for (int i = 0; i < page_count; i++) {
        if (page_sizes[i] <= 0 || page_sizes[i] > 0xffffff) {
            saraff_djvu_set_error("Invalid page size for the directory.");
            return -1;
        }
        char name[64];
        std::snprintf(name, sizeof(name), "page%04d.djvu", i + 1);
        GP<DjVmDir::File> page = DjVmDir::File::create(
            GUTF8String(name),
            GUTF8String(name),
            GUTF8String(name),
            DjVmDir::File::PAGE);
        page->offset = 0xffffffff;
        page->size = page_sizes[i];
        directory->insert_file(page);
    }

    GP<DjVmDir::File> shared = DjVmDir::File::create(
        GUTF8String(shared_name),
        GUTF8String(shared_name),
        GUTF8String(shared_name),
        DjVmDir::File::SHARED_ANNO);
    shared->offset = 0xffffffff;
    shared->size = shared_size;
    directory->insert_file(shared);

    GP<ByteStream> payload = ByteStream::create();
    directory->encode(payload, true, false);

    if (copy_stream(*payload, out) != 0) {
        saraff_djvu_set_error("The shared directory encoder produced an invalid stream.");
        return -1;
    }
    return 0;
}
}

extern "C" int saraff_djvu_encode_dirm(
    const int* sizes,
    int count,
    int bundled,
    const char* prefix,
    saraff_djvu_buffer* out) {

    try {
        return write_dirm(sizes, count, bundled, prefix, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the directory encoder.");
    }
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
    return -1;
}

extern "C" int saraff_djvu_encode_dirm_shared(
    const int* page_sizes,
    int page_count,
    int shared_size,
    const char* shared_name,
    saraff_djvu_buffer* out) {

    try {
        return write_dirm_shared(page_sizes, page_count, shared_size, shared_name, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the shared directory encoder.");
    }
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
    return -1;
}
namespace {

void append32(std::vector<unsigned char>& data, int value) {
    data.push_back((unsigned char)(value >> 24));
    data.push_back((unsigned char)(value >> 16));
    data.push_back((unsigned char)(value >> 8));
    data.push_back((unsigned char)value);
}

int decode_dirm_files(const unsigned char* data, size_t size, saraff_djvu_buffer* out) {
    if (data == nullptr || out == nullptr) {
        saraff_djvu_set_error("Invalid directory decoder argument.");
        return -1;
    }
    out->data = nullptr;
    out->size = 0;

    GP<ByteStream> input = ByteStream::create(data, size);
    input->seek(0);
    GP<DjVmDir> directory = DjVmDir::create();
    directory->decode(input);

    GPList<DjVmDir::File> files = directory->get_files_list();
    std::vector<unsigned char> result;
    append32(result, files.size());

    for (GPosition pos = files; pos; ++pos) {
        GP<DjVmDir::File> file = files[pos];
        GUTF8String name = file->get_load_name();
        int nameLength = name.length();
        append32(result, nameLength);
        result.insert(result.end(), (const unsigned char*)(const char*)name,
            (const unsigned char*)(const char*)name + nameLength);

        int type = 0;
        if (file->is_page()) {
            type = 1;
        } else if (file->is_thumbnails()) {
            type = 2;
        } else if (file->is_shared_anno()) {
            type = 3;
        }
        append32(result, type);
        append32(result, file->size);
    }

    unsigned char* payload = (unsigned char*)std::malloc(result.size());
    if (payload == nullptr) {
        saraff_djvu_set_error("The directory decoder could not allocate memory.");
        return -1;
    }
    std::memcpy(payload, result.data(), result.size());
    out->data = payload;
    out->size = result.size();
    return 0;
}

int update_dirm_size(
    const unsigned char* data,
    size_t size,
    int bundled,
    const char* name,
    int newSize,
    saraff_djvu_buffer* out) {

    if (data == nullptr || name == nullptr || out == nullptr || newSize <= 0 || newSize > 0xffffff) {
        saraff_djvu_set_error("Invalid directory updater argument.");
        return -1;
    }
    out->data = nullptr;
    out->size = 0;

    GP<ByteStream> input = ByteStream::create(data, size);
    input->seek(0);
    GP<DjVmDir> directory = DjVmDir::create();
    directory->decode(input);

    bool found = false;
    GPList<DjVmDir::File> files = directory->get_files_list();
    for (GPosition pos = files; pos; ++pos) {
        GP<DjVmDir::File> file = files[pos];
        if (file->get_load_name() == GUTF8String(name)) {
            file->size = newSize;
            found = true;
            break;
        }
    }
    if (!found) {
        saraff_djvu_set_error("The directory entry was not found.");
        return -1;
    }

    GP<ByteStream> payload = ByteStream::create();
    directory->encode(payload, bundled != 0, false);
    if (copy_stream(*payload, out) != 0) {
        saraff_djvu_set_error("The directory updater produced an invalid stream.");
        return -1;
    }
    return 0;
}

}

extern "C" int saraff_djvu_decode_dirm_files(
    const unsigned char* data,
    size_t size,
    saraff_djvu_buffer* out) {
    try {
        return decode_dirm_files(data, size, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the directory decoder.");
    }
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    return -1;
}

extern "C" int saraff_djvu_update_dirm_size(
    const unsigned char* data,
    size_t size,
    int bundled,
    const char* name,
    int new_size,
    saraff_djvu_buffer* out) {
    try {
        return update_dirm_size(data, size, bundled, name, new_size, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the directory updater.");
    }
    if (out != nullptr) { out->data = nullptr; out->size = 0; }
    return -1;
}

extern "C" int saraff_djvu_remove_dirm_thumbnails(
    const unsigned char* data, size_t size, saraff_djvu_buffer* out) {
    if (out == nullptr) {
        return -1;
    }
    out->data = nullptr;
    out->size = 0;
    try {
        GP<ByteStream> input = ByteStream::create(data, size);
        input->seek(0);
        GP<DjVmDir> directory = DjVmDir::create();
        directory->decode(input);
        GPList<DjVmDir::File> files = directory->get_files_list();
        std::vector<GUTF8String> thumbnails;
        for (GPosition pos = files; pos; ++pos) {
            if (files[pos]->is_thumbnails()) {
                thumbnails.push_back(files[pos]->get_load_name());
            }
        }
        for (size_t i = 0; i < thumbnails.size(); i++) {
            directory->delete_file(thumbnails[i]);
        }
        GP<ByteStream> payload = ByteStream::create();
        directory->encode(payload, true, false);
        return copy_stream(*payload, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error while removing thumbnail records.");
    }
    return -1;
}
#endif




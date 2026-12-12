// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

#ifndef NOMINMAX
#define NOMINMAX
#endif

#include "saraff_djvu_shim.h"
#include "shim_internal.h"

#if defined(SARAFF_DJVU_WITH_DJVULIBRE)

#include <libdjvu/ByteStream.h>
#include <libdjvu/GBitmap.h>
#include <libdjvu/GException.h>
#include <libdjvu/JB2Image.h>

#include <algorithm>
#include <cstdlib>
#include <cstring>
#include <exception>
#include <vector>

#ifdef HAVE_NAMESPACES
using namespace DJVU;
#endif

namespace {

struct Run {
    int y;
    int x1;
    int x2;
};

struct Component {
    int minX;
    int maxX;
    int minY;
    int maxY;
    long pixels;
    std::vector<int> runs;
};

int find_root(std::vector<int>& parent, int index) {
    int root = index;
    while (parent[root] != root) {
        root = parent[root];
    }
    while (parent[index] != root) {
        int next = parent[index];
        parent[index] = root;
        index = next;
    }
    return root;
}

void unite(std::vector<int>& parent, int left, int right) {
    int leftRoot = find_root(parent, left);
    int rightRoot = find_root(parent, right);
    if (leftRoot != rightRoot) {
        parent[rightRoot] = leftRoot;
    }
}

void clear_buffer(saraff_djvu_buffer* out) {
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
}

bool bit_is_set(const unsigned char* bits, int rowstride, int x, int y) {
    return (bits[(long)y * rowstride + (x >> 3)] & (0x80 >> (x & 7))) != 0;
}

int encode_jb2(
    const unsigned char* bits,
    int width,
    int height,
    int rowstride,
    int dpi,
    int losslevel,
    int clean,
    saraff_djvu_buffer* out) {

    if (bits == nullptr || out == nullptr) {
        saraff_djvu_set_error("Invalid JB2 encoder argument.");
        return -1;
    }
    if (width <= 0 || height <= 0 || width > 65535 || height > 65535) {
        saraff_djvu_set_error("Unsupported JB2 image dimensions.");
        return -1;
    }
    if (rowstride < (width + 7) / 8) {
        saraff_djvu_set_error("The JB2 row stride is too small.");
        return -1;
    }
    if (dpi < 25 || dpi > 1200) {
        saraff_djvu_set_error("Unsupported JB2 resolution.");
        return -1;
    }

    clear_buffer(out);

    if (clean && losslevel <= 0) {
        losslevel = 1;
    }

    std::vector<Run> runs;
    std::vector<int> parent;
    std::vector<int> previous;

    for (int y = 0; y < height; y++) {
        std::vector<int> current;
        int x = 0;
        while (x < width) {
            while (x < width && !bit_is_set(bits, rowstride, x, y)) {
                x++;
            }
            if (x >= width) {
                break;
            }
            int first = x;
            while (x < width && bit_is_set(bits, rowstride, x, y)) {
                x++;
            }
            int index = (int)runs.size();
            Run run;
            run.y = y;
            run.x1 = first;
            run.x2 = x - 1;
            runs.push_back(run);
            parent.push_back(index);
            current.push_back(index);
        }

        size_t previousIndex = 0;
        for (size_t i = 0; i < current.size(); i++) {
            int index = current[i];
            const Run& run = runs[index];
            while (previousIndex < previous.size()
                && runs[previous[previousIndex]].x2 < run.x1 - 1) {
                previousIndex++;
            }
            for (size_t j = previousIndex; j < previous.size(); j++) {
                const Run& candidate = runs[previous[j]];
                if (candidate.x1 > run.x2 + 1) {
                    break;
                }
                if (candidate.x2 >= run.x1 - 1) {
                    unite(parent, index, previous[j]);
                }
            }
        }

        previous.swap(current);
    }

    std::vector<std::vector<int> > groups(runs.size());
    for (size_t i = 0; i < runs.size(); i++) {
        int root = find_root(parent, (int)i);
        groups[root].push_back((int)i);
    }

    std::vector<Component> components;
    int tinyLimit = losslevel > 0 ? std::max(0, dpi * dpi / 20000 - 1) : -1;

    for (size_t i = 0; i < groups.size(); i++) {
        if (groups[i].empty()) {
            continue;
        }

        Component component;
        component.minX = width;
        component.maxX = -1;
        component.minY = height;
        component.maxY = -1;
        component.pixels = 0;
        component.runs = groups[i];

        for (size_t j = 0; j < component.runs.size(); j++) {
            const Run& run = runs[component.runs[j]];
            component.minX = std::min(component.minX, run.x1);
            component.maxX = std::max(component.maxX, run.x2);
            component.minY = std::min(component.minY, run.y);
            component.maxY = std::max(component.maxY, run.y);
            component.pixels += run.x2 - run.x1 + 1;
        }

        if (tinyLimit >= 0 && component.pixels <= tinyLimit) {
            continue;
        }
        components.push_back(component);
    }

    std::sort(
        components.begin(),
        components.end(),
        [](const Component& left, const Component& right) {
            if (left.minY != right.minY) {
                return left.minY < right.minY;
            }
            return left.minX < right.minX;
        });

    GP<JB2Image> image = JB2Image::create();
    image->set_dimension(width, height);

    for (size_t i = 0; i < components.size(); i++) {
        const Component& component = components[i];
        int shapeRows = component.maxY - component.minY + 1;
        int shapeColumns = component.maxX - component.minX + 1;
        GP<GBitmap> shapeBitmap = GBitmap::create(shapeRows, shapeColumns);

        for (size_t j = 0; j < component.runs.size(); j++) {
            const Run& run = runs[component.runs[j]];
            int shapeRow = component.maxY - run.y;
            unsigned char* row = (*shapeBitmap)[shapeRow];
            for (int x = run.x1; x <= run.x2; x++) {
                row[x - component.minX] = 1;
            }
        }

        JB2Shape shape;
        shape.parent = -1;
        shape.bits = shapeBitmap;
        shape.userdata = 0;
        int shapeNumber = image->add_shape(shape);

        JB2Blit blit;
        blit.shapeno = (unsigned int)shapeNumber;
        blit.left = (unsigned short)component.minX;
        blit.bottom = (unsigned short)(height - 1 - component.maxY);
        image->add_blit(blit);
    }

    GP<ByteStream> stream = ByteStream::create();
    image->encode(stream);

    long size = stream->size();
    if (size <= 0 || size > 0x40000000L) {
        saraff_djvu_set_error("The JB2 encoder produced an invalid stream size.");
        return -1;
    }

    unsigned char* data = (unsigned char*)std::malloc((size_t)size);
    if (data == nullptr) {
        saraff_djvu_set_error("The JB2 encoder could not allocate the output buffer.");
        return -1;
    }

    stream->seek(0);
    size_t read = stream->readall(data, (size_t)size);
    if (read != (size_t)size) {
        std::free(data);
        saraff_djvu_set_error("The JB2 encoder could not read the output stream.");
        return -1;
    }

    out->data = data;
    out->size = (size_t)size;
    return 0;
}

}

extern "C" int saraff_djvu_encode_jb2(
    const unsigned char* bits,
    int width,
    int height,
    int rowstride,
    int dpi,
    int losslevel,
    int clean,
    saraff_djvu_buffer* out) {

    try {
        return encode_jb2(bits, width, height, rowstride, dpi, losslevel, clean, out);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the JB2 encoder.");
    }
    if (out != nullptr) {
        out->data = nullptr;
        out->size = 0;
    }
    return -1;
}

#endif

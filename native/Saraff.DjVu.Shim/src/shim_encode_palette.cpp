// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

#ifndef NOMINMAX
#define NOMINMAX
#endif

#include "saraff_djvu_shim.h"
#include "shim_internal.h"

#if defined(SARAFF_DJVU_WITH_DJVULIBRE)

#include <libdjvu/ByteStream.h>
#include <libdjvu/DjVuPalette.h>
#include <libdjvu/GException.h>
#include <libdjvu/GBitmap.h>
#include <libdjvu/GPixmap.h>
#include <libdjvu/IW44Image.h>
#include <libdjvu/JB2Image.h>

#include <algorithm>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <exception>
#include <map>
#include <tuple>
#include <vector>

#ifdef HAVE_NAMESPACES
using namespace DJVU;
#endif

namespace {

struct Run {
    int y;
    int x1;
    int x2;
    int color;
};

struct Component {
    int minX;
    int maxX;
    int minY;
    int maxY;
    int color;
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

void clear_buffers(
    saraff_djvu_buffer* sjbz,
    saraff_djvu_buffer* fgbz,
    saraff_djvu_buffer* bg44) {

    if (sjbz != nullptr) {
        sjbz->data = nullptr;
        sjbz->size = 0;
    }
    if (fgbz != nullptr) {
        fgbz->data = nullptr;
        fgbz->size = 0;
    }
    if (bg44 != nullptr) {
        bg44->data = nullptr;
        bg44->size = 0;
    }
}

void free_buffers(
    saraff_djvu_buffer* sjbz,
    saraff_djvu_buffer* fgbz,
    saraff_djvu_buffer* bg44) {

    if (sjbz != nullptr && sjbz->data != nullptr) {
        std::free(sjbz->data);
        sjbz->data = nullptr;
        sjbz->size = 0;
    }
    if (fgbz != nullptr && fgbz->data != nullptr) {
        std::free(fgbz->data);
        fgbz->data = nullptr;
        fgbz->size = 0;
    }
    if (bg44 != nullptr && bg44->data != nullptr) {
        std::free(bg44->data);
        bg44->data = nullptr;
        bg44->size = 0;
    }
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

GP<GPixmap> create_pixmap(
    const unsigned char* pixels,
    int width,
    int height,
    int rowstride) {

    size_t pixelBytes = (size_t)width * (size_t)height * 3;
    char header[64];
    int headerLength = std::snprintf(header, sizeof(header), "P6\n%d %d\n255\n", width, height);
    if (headerLength <= 0) {
        return nullptr;
    }

    std::vector<unsigned char> ppm((size_t)headerLength + pixelBytes);
    std::memcpy(ppm.data(), header, (size_t)headerLength);
    for (int y = 0; y < height; y++) {
        const unsigned char* source = pixels + (size_t)y * rowstride;
        unsigned char* target = ppm.data() + headerLength + (size_t)y * width * 3;
        std::memcpy(target, source, (size_t)width * 3);
    }

    GP<ByteStream> input = ByteStream::create(ppm.data(), ppm.size());
    return GPixmap::create(*input);
}

int encode_palette(
    const unsigned char* pixels,
    int width,
    int height,
    int rowstride,
    int dpi,
    int colors,
    saraff_djvu_buffer* sjbz,
    saraff_djvu_buffer* fgbz,
    saraff_djvu_buffer* bg44) {

    if (pixels == nullptr || sjbz == nullptr || fgbz == nullptr || bg44 == nullptr) {
        saraff_djvu_set_error("Invalid palette encoder argument.");
        return -1;
    }
    if (width <= 0 || height <= 0 || width > 65535 || height > 65535) {
        saraff_djvu_set_error("Unsupported palette image dimensions.");
        return -1;
    }
    if (rowstride < width * 3) {
        saraff_djvu_set_error("The palette row stride is too small.");
        return -1;
    }
    if (dpi < 25 || dpi > 6000) {
        saraff_djvu_set_error("Unsupported palette resolution.");
        return -1;
    }
    if (colors < 2 || colors > 256) {
        saraff_djvu_set_error("Palette colors must be in the range 2 to 256.");
        return -1;
    }
    if ((long long)width * height > 200000000LL) {
        saraff_djvu_set_error("The palette image has too many pixels.");
        return -1;
    }

    clear_buffers(sjbz, fgbz, bg44);

    GP<GPixmap> pixmap = create_pixmap(pixels, width, height, rowstride);
    if (!pixmap) {
        saraff_djvu_set_error("Could not create the palette input pixmap.");
        return -1;
    }

    GP<DjVuPalette> palette = DjVuPalette::create();
    int backgroundIndex = palette->compute_pixmap_palette(*pixmap, colors);

    std::vector<Run> runs;
    std::vector<int> parent;
    std::vector<int> previous;

    for (int y = 0; y < height; y++) {
        const GPixel* row = (*pixmap)[height - 1 - y];
        std::vector<int> line(width);
        for (int x = 0; x < width; x++) {
            line[x] = palette->color_to_index(row[x]);
        }

        std::vector<int> current;
        int x = 0;
        while (x < width) {
            int first = x;
            int color = line[x++];
            while (x < width && line[x] == color) {
                x++;
            }
            if (color == backgroundIndex) {
                continue;
            }

            int index = (int)runs.size();
            Run run;
            run.y = y;
            run.x1 = first;
            run.x2 = x - 1;
            run.color = color;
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
                if (candidate.color == run.color && candidate.x2 >= run.x1 - 1) {
                    unite(parent, index, previous[j]);
                }
            }
        }

        previous.swap(current);
    }

    std::vector<std::vector<int> > groups(runs.size());
    for (size_t i = 0; i < runs.size(); i++) {
        groups[find_root(parent, (int)i)].push_back((int)i);
    }

    std::vector<Component> components;
    for (size_t i = 0; i < groups.size(); i++) {
        if (groups[i].empty()) {
            continue;
        }

        Component component;
        component.minX = width;
        component.maxX = -1;
        component.minY = height;
        component.maxY = -1;
        component.color = runs[groups[i][0]].color;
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
        components.push_back(component);
    }

    int tinyLimit = std::max(0, dpi * dpi / 20000 - 1);
    int mergeGrid = std::max(8, dpi / 10);
    if (tinyLimit > 0 && !components.empty()) {
        std::map<std::tuple<int, int, int>, int> groups;
        std::vector<bool> removed(components.size(), false);

        for (size_t i = 0; i < components.size(); i++) {
            Component& component = components[i];
            if (component.pixels > tinyLimit) {
                continue;
            }

            std::tuple<int, int, int> key(
                component.minX / mergeGrid,
                component.minY / mergeGrid,
                component.color);
            std::map<std::tuple<int, int, int>, int>::iterator found = groups.find(key);
            if (found == groups.end()) {
                groups[key] = (int)i;
                continue;
            }

            Component& target = components[found->second];
            for (size_t j = 0; j < component.runs.size(); j++) {
                int index = component.runs[j];
                runs[index].color = target.color;
                target.runs.push_back(index);
            }
            target.minX = std::min(target.minX, component.minX);
            target.maxX = std::max(target.maxX, component.maxX);
            target.minY = std::min(target.minY, component.minY);
            target.maxY = std::max(target.maxY, component.maxY);
            target.pixels += component.pixels;
            removed[i] = true;
        }

        if (std::find(removed.begin(), removed.end(), true) != removed.end()) {
            std::vector<Component> tuned;
            tuned.reserve(components.size());
            for (size_t i = 0; i < components.size(); i++) {
                if (!removed[i]) {
                    tuned.push_back(components[i]);
                }
            }
            components.swap(tuned);
        }
    }

    int splitSize = std::max(64, dpi / 2);
    std::vector<Component> splitComponents;
    splitComponents.reserve(components.size());
    for (size_t i = 0; i < components.size(); i++) {
        const Component& component = components[i];
        if (component.maxX - component.minX + 1 <= splitSize
            && component.maxY - component.minY + 1 <= splitSize) {
            splitComponents.push_back(component);
            continue;
        }

        std::map<std::tuple<int, int, int>, int> cellMap;
        for (size_t j = 0; j < component.runs.size(); j++) {
            Run run = runs[component.runs[j]];
            int cellY = run.y / splitSize;
            int start = run.x1;
            while (start <= run.x2) {
                int cellX = start / splitSize;
                int cellEnd = std::min(run.x2, (cellX + 1) * splitSize - 1);

                Run segment = run;
                segment.x1 = start;
                segment.x2 = cellEnd;
                int segmentIndex = (int)runs.size();
                runs.push_back(segment);

                std::tuple<int, int, int> key(cellX, cellY, run.color);
                std::map<std::tuple<int, int, int>, int>::iterator found = cellMap.find(key);
                if (found == cellMap.end()) {
                    Component cell;
                    cell.minX = start;
                    cell.maxX = cellEnd;
                    cell.minY = run.y;
                    cell.maxY = run.y;
                    cell.color = run.color;
                    cell.pixels = cellEnd - start + 1;
                    cell.runs.push_back(segmentIndex);
                    splitComponents.push_back(cell);
                    cellMap[key] = (int)splitComponents.size() - 1;
                } else {
                    Component& cell = splitComponents[found->second];
                    cell.minX = std::min(cell.minX, start);
                    cell.minY = std::min(cell.minY, run.y);
                    cell.maxY = std::max(cell.maxY, run.y);
                    cell.maxX = std::max(cell.maxX, cellEnd);
                    cell.pixels += cellEnd - start + 1;
                    cell.runs.push_back(segmentIndex);
                }

                start = cellEnd + 1;
            }
        }
    }
    components.swap(splitComponents);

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
        int blitNumber = image->add_blit(blit);

        palette->colordata.touch(blitNumber);
        palette->colordata[blitNumber] = (short)component.color;
    }

    GP<ByteStream> sjbzStream = ByteStream::create();
    image->encode(sjbzStream);
    GP<ByteStream> fgbzStream = ByteStream::create();
    palette->encode(fgbzStream);

    GPixel backgroundColor;
    palette->index_to_color(backgroundIndex, backgroundColor);
    int backgroundWidth = std::max(1, (width + 11) / 12);
    int backgroundHeight = std::max(1, (height + 11) / 12);
    GP<GPixmap> backgroundPixmap = GPixmap::create(
        backgroundHeight,
        backgroundWidth,
        &backgroundColor);
    GP<IW44Image> background = IW44Image::create_encode(*backgroundPixmap);
    IWEncoderParms parameters;
    parameters.bytes = 0;
    parameters.decibels = 0;
    parameters.slices = 97;
    GP<ByteStream> bg44Stream = ByteStream::create();
    background->encode_chunk(bg44Stream, parameters);
    background->close_codec();

    if (copy_stream(*sjbzStream, sjbz) != 0
        || copy_stream(*fgbzStream, fgbz) != 0
        || copy_stream(*bg44Stream, bg44) != 0) {
        free_buffers(sjbz, fgbz, bg44);
        saraff_djvu_set_error("The palette encoder produced an invalid stream.");
        return -1;
    }

    return 0;
}

}

extern "C" int saraff_djvu_encode_palette(
    const unsigned char* pixels,
    int width,
    int height,
    int rowstride,
    int dpi,
    int colors,
    saraff_djvu_buffer* sjbz,
    saraff_djvu_buffer* fgbz,
    saraff_djvu_buffer* bg44) {

    try {
        return encode_palette(pixels, width, height, rowstride, dpi, colors, sjbz, fgbz, bg44);
    } catch (GException& exception) {
        saraff_djvu_set_error(exception.get_cause());
    } catch (std::exception& exception) {
        saraff_djvu_set_error(exception.what());
    } catch (...) {
        saraff_djvu_set_error("Unknown error in the palette encoder.");
    }
    free_buffers(sjbz, fgbz, bg44);
    return -1;
}

#endif

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    internal static class OrientationTransform {

        internal static DjVuBitmap Apply(DjVuBitmap source, TiffOrientation orientation, bool allowMirror) {
            int value = (int)orientation;
            if (value == 1) {
                return source;
            }
            if (value < 1 || value > 8) {
                throw new NotSupportedException($"Unsupported TIFF orientation value {(ushort)orientation}.");
            }
            if (!allowMirror && (value == 2 || value == 4 || value == 5 || value == 7)) {
                throw new NotSupportedException(
                    $"TIFF orientation {(ushort)orientation} requires mirroring, which is disabled.");
            }

            bool swap = value >= 5;
            int width = swap ? source.Height : source.Width;
            int height = swap ? source.Width : source.Height;
            int stride = DjVuBitmap.GetStride(width, source.PixelFormat);
            var data = new byte[checked(stride * height)];

            int bytesPerPixel = GetBytesPerPixel(source.PixelFormat);
            for (int y = 0; y < source.Height; y++) {
                for (int x = 0; x < source.Width; x++) {
                    int dx;
                    int dy;
                    Map(value, source.Width, source.Height, x, y, out dx, out dy);
                    CopyPixel(source, x, y, data, dx, dy, stride, bytesPerPixel);
                }
            }

            return new DjVuBitmap(
                width,
                height,
                stride,
                source.PixelFormat,
                data,
                source.Dpi);
        }

        internal static TiffOrientation FromDjVuRotation(DjVuRotation rotation) {
            switch (rotation) {
                case DjVuRotation.Rotate90:
                    return TiffOrientation.LEFTBOT;
                case DjVuRotation.Rotate180:
                    return TiffOrientation.BOTRIGHT;
                case DjVuRotation.Rotate270:
                    return TiffOrientation.RIGHTTOP;
                default:
                    return TiffOrientation.TOPLEFT;
            }
        }

        private static void Map(
            int orientation,
            int width,
            int height,
            int x,
            int y,
            out int dx,
            out int dy) {

            switch (orientation) {
                case 2:
                    dx = width - 1 - x;
                    dy = y;
                    break;
                case 3:
                    dx = width - 1 - x;
                    dy = height - 1 - y;
                    break;
                case 4:
                    dx = x;
                    dy = height - 1 - y;
                    break;
                case 5:
                    dx = y;
                    dy = x;
                    break;
                case 6:
                    dx = height - 1 - y;
                    dy = x;
                    break;
                case 7:
                    dx = height - 1 - y;
                    dy = width - 1 - x;
                    break;
                case 8:
                    dx = y;
                    dy = width - 1 - x;
                    break;
                default:
                    dx = x;
                    dy = y;
                    break;
            }
        }

        private static int GetBytesPerPixel(DjVuPixelFormat format) {
            switch (format) {
                case DjVuPixelFormat.BilevelMsb:
                case DjVuPixelFormat.BilevelLsb:
                    return 0;
                case DjVuPixelFormat.Grey8:
                    return 1;
                case DjVuPixelFormat.Rgb24:
                case DjVuPixelFormat.Bgr24:
                    return 3;
                default:
                    throw new NotSupportedException($"Unsupported pixel format {format}.");
            }
        }

        private static void CopyPixel(
            DjVuBitmap source,
            int sx,
            int sy,
            byte[] destination,
            int dx,
            int dy,
            int destinationStride,
            int bytesPerPixel) {

            if (bytesPerPixel == 0) {
                int sourceByte = sy * source.Stride + (sx >> 3);
                int destinationByte = dy * destinationStride + (dx >> 3);
                byte destinationMask = (byte)(0x80 >> (dx & 7));
                bool set;
                if (source.PixelFormat == DjVuPixelFormat.BilevelLsb) {
                    set = (source.Data[sourceByte] & (1 << (sx & 7))) != 0;
                } else {
                    set = (source.Data[sourceByte] & (0x80 >> (sx & 7))) != 0;
                }
                if (set) {
                    destination[destinationByte] |= destinationMask;
                }
                return;
            }

            int sourceOffset = sy * source.Stride + sx * bytesPerPixel;
            int destinationOffset = dy * destinationStride + dx * bytesPerPixel;
            destination[destinationOffset] = source.Data[sourceOffset];
            if (bytesPerPixel == 3) {
                destination[destinationOffset + 1] = source.Data[sourceOffset + 1];
                destination[destinationOffset + 2] = source.Data[sourceOffset + 2];
            }
        }
    }
}

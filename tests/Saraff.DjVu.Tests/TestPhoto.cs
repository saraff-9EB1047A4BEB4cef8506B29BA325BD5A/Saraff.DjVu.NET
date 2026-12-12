// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;

namespace Saraff.DjVu.Tests {

    internal static class TestPhoto {

        public const int Width = 16;
        public const int Height = 16;

        public static DjVuBitmap CreateRgb() {
            int stride = Width * 3;
            var data = new byte[stride * Height];
            for (int y = 0; y < Height; y++) {
                for (int x = 0; x < Width; x++) {
                    int offset = y * stride + x * 3;
                    if (x < 8 && y < 8) {
                        data[offset] = 230;
                        data[offset + 1] = 30;
                        data[offset + 2] = 30;
                    } else if (x >= 8 && y < 8) {
                        data[offset] = 30;
                        data[offset + 1] = 200;
                        data[offset + 2] = 40;
                    } else if (x < 8) {
                        data[offset] = 40;
                        data[offset + 1] = 40;
                        data[offset + 2] = 210;
                    } else {
                        data[offset] = 220;
                        data[offset + 1] = 220;
                        data[offset + 2] = 220;
                    }
                }
            }
            return new DjVuBitmap(Width, Height, stride, DjVuPixelFormat.Rgb24, data, 300);
        }

        public static DjVuBitmap CreateGrey() {
            int stride = Width;
            var data = new byte[stride * Height];
            for (int y = 0; y < Height; y++) {
                for (int x = 0; x < Width; x++) {
                    byte value;
                    if (x < 8 && y < 8) {
                        value = 0;
                    } else if (x >= 8 && y < 8) {
                        value = 64;
                    } else if (x < 8) {
                        value = 192;
                    } else {
                        value = 255;
                    }
                    data[y * stride + x] = value;
                }
            }
            return new DjVuBitmap(Width, Height, stride, DjVuPixelFormat.Grey8, data, 300);
        }

        public static DjVuBitmap CreateHalfMask() {
            int stride = (Width + 7) / 8;
            var data = new byte[stride * Height];
            for (int y = 0; y < Height; y++) {
                for (int x = 0; x < Width / 2; x++) {
                    data[y * stride + x / 8] |= (byte)(0x80 >> (x % 8));
                }
            }
            return new DjVuBitmap(Width, Height, stride, DjVuPixelFormat.BilevelMsb, data, 300);
        }

        public static DjVuBitmap CreateForeground() {
            int stride = Width * 3;
            var data = new byte[stride * Height];
            for (int y = 0; y < Height; y++) {
                for (int x = 0; x < Width; x++) {
                    int offset = y * stride + x * 3;
                    if (x < Width / 2) {
                        data[offset] = 240;
                        data[offset + 1] = 20;
                        data[offset + 2] = 20;
                    } else {
                        data[offset] = 20;
                        data[offset + 1] = 240;
                        data[offset + 2] = 20;
                    }
                }
            }
            return new DjVuBitmap(Width, Height, stride, DjVuPixelFormat.Rgb24, data, 300);
        }

        public static DjVuBitmap CreateWhiteBackground() {
            int stride = Width * 3;
            var data = new byte[stride * Height];
            for (int i = 0; i < data.Length; i++) {
                data[i] = 255;
            }
            return new DjVuBitmap(Width, Height, stride, DjVuPixelFormat.Rgb24, data, 300);
        }

        public static ByteSample Sample(DjVuBitmap bitmap, int x, int y) {
            int offset = y * bitmap.Stride + x * 3;
            return new ByteSample(
                bitmap.Data[offset],
                bitmap.Data[offset + 1],
                bitmap.Data[offset + 2]);
        }

        public static void AssertDominant(DjVuBitmap bitmap, int x, int y, int channel) {
            ByteSample sample = Sample(bitmap, x, y);
            byte[] values = { sample.R, sample.G, sample.B };
            byte dominant = values[channel];
            byte other1 = values[(channel + 1) % 3];
            byte other2 = values[(channel + 2) % 3];

            if (dominant <= 120 || dominant - other1 <= 50 || dominant - other2 <= 50) {
                throw new InvalidOperationException(
                    $"Channel {channel} is not dominant at ({x},{y}): "
                    + $"{sample.R},{sample.G},{sample.B}.");
            }
        }

        public sealed class ByteSample {

            public ByteSample(byte r, byte g, byte b) {
                this.R = r;
                this.G = g;
                this.B = b;
            }

            public byte R { get; }

            public byte G { get; }

            public byte B { get; }
        }
    }
}

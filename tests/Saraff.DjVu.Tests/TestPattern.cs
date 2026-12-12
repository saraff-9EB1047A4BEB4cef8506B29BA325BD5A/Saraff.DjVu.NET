// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

namespace Saraff.DjVu.Tests {

    internal static class TestPattern {

        public const int Width = 24;
        public const int Height = 16;

        public static bool IsBlack(int x, int y) {
            return x == 2 || y == 4 || ((x - y) == 5 && x < 21);
        }

        public static byte[] BuildBits() {
            return BuildBits(Width, Height);
        }

        public static byte[] BuildBits(int width, int height) {
            int stride = (width + 7) / 8;
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    if (IsBlack(x, y)) {
                        data[y * stride + x / 8] |= (byte)(0x80 >> (x % 8));
                    }
                }
            }
            return data;
        }

        public static byte[] BuildLsbBits() {
            byte[] msb = BuildBits();
            int stride = (Width + 7) / 8;
            var data = new byte[msb.Length];
            for (int y = 0; y < Height; y++) {
                for (int x = 0; x < stride; x++) {
                    data[y * stride + x] = ReverseBits(msb[y * stride + x]);
                }
            }
            return data;
        }

        public static DjVuBitmap CreateBitmap(DjVuPixelFormat format = DjVuPixelFormat.BilevelMsb, int dpi = 300) {
            int stride = (Width + 7) / 8;
            byte[] data = format == DjVuPixelFormat.BilevelLsb
                ? BuildLsbBits()
                : BuildBits();
            return new DjVuBitmap(Width, Height, stride, format, data, dpi);
        }

        private static byte ReverseBits(byte value) {
            value = (byte)(((value & 0xF0) >> 4) | ((value & 0x0F) << 4));
            value = (byte)(((value & 0xCC) >> 2) | ((value & 0x33) << 2));
            return (byte)(((value & 0xAA) >> 1) | ((value & 0x55) << 1));
        }
    }
}

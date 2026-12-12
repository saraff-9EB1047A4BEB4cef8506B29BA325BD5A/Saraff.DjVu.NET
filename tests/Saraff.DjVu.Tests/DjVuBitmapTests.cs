// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class DjVuBitmapTests {

        [Theory]
        [InlineData(9, DjVuPixelFormat.BilevelMsb, 2)]
        [InlineData(8, DjVuPixelFormat.BilevelLsb, 1)]
        [InlineData(9, DjVuPixelFormat.Grey8, 9)]
        [InlineData(2, DjVuPixelFormat.Rgb24, 6)]
        [InlineData(3, DjVuPixelFormat.Bgr24, 9)]
        public void ComputesStride(int width, DjVuPixelFormat format, int expected) {
            Assert.Equal(expected, DjVuBitmap.GetStride(width, format));
        }

        [Fact]
        public void RejectsTooSmallStride() {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new DjVuBitmap(9, 2, 1, DjVuPixelFormat.Grey8, new byte[18]));
        }

        [Fact]
        public void RejectsTooSmallBuffer() {
            Assert.Throws<ArgumentException>(
                () => new DjVuBitmap(9, 2, 9, DjVuPixelFormat.Grey8, new byte[10]));
        }

        [Fact]
        public void CloneCopiesTheBuffer() {
            var bitmap = new DjVuBitmap(2, 2, 6, DjVuPixelFormat.Rgb24, new byte[24], 300);
            DjVuBitmap copy = bitmap.Clone();

            bitmap.Data[0] = 42;

            Assert.Equal(0, copy.Data[0]);
            Assert.Equal(300, copy.Dpi);
            Assert.Equal(bitmap.Width, copy.Width);
            Assert.Equal(bitmap.Height, copy.Height);
        }
    }
}

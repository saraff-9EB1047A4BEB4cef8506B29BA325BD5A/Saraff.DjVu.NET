// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Text;
using Saraff.DjVu;
using Saraff.DjVu.Cli;

namespace Saraff.DjVu.Tests {

    public sealed class PnmCodecTests {

        [Fact]
        public void PbmRoundTripsMsb() {
            byte[] data = { 0xAA, 0x80, 0x55, 0x40 };
            var bitmap = new DjVuBitmap(10, 2, 2, DjVuPixelFormat.BilevelMsb, data);

            using (var stream = new MemoryStream()) {
                PnmCodec.Write(stream, bitmap);
                stream.Position = 0;
                PnmImage image = PnmCodec.Read(stream);

                Assert.Equal(PnmFormat.Pbm, image.Format);
                Assert.Equal(10, image.Width);
                Assert.Equal(2, image.Height);
                Assert.Equal(data, image.Data);
            }
        }

        [Fact]
        public void PbmReversesLsbBits() {
            var bitmap = new DjVuBitmap(8, 1, 1, DjVuPixelFormat.BilevelLsb, new byte[] { 0x0F });

            using (var stream = new MemoryStream()) {
                PnmCodec.Write(stream, bitmap);
                stream.Position = 0;
                PnmImage image = PnmCodec.Read(stream);

                Assert.Equal(new byte[] { 0xF0 }, image.Data);
            }
        }

        [Fact]
        public void PgmWritesRowsWithoutStridePadding() {
            byte[] data = new byte[3 * 8];
            for (int y = 0; y < 3; y++) {
                for (int x = 0; x < 5; x++) {
                    data[y * 8 + x] = (byte)(y * 10 + x);
                }
                data[y * 8 + 5] = 0xFF;
            }

            var bitmap = new DjVuBitmap(5, 3, 8, DjVuPixelFormat.Grey8, data);

            using (var stream = new MemoryStream()) {
                PnmCodec.Write(stream, bitmap);
                stream.Position = 0;
                PnmImage image = PnmCodec.Read(stream);

                Assert.Equal(PnmFormat.Pgm, image.Format);
                Assert.Equal(5, image.Width);
                Assert.Equal(3, image.Height);
                Assert.Equal(5, image.Stride);

                for (int y = 0; y < 3; y++) {
                    for (int x = 0; x < 5; x++) {
                        Assert.Equal(data[y * 8 + x], image.Data[y * 5 + x]);
                    }
                }
            }
        }

        [Fact]
        public void PpmRoundTripsRgb() {
            byte[] data = {
                1, 2, 3, 4, 5, 6,
                7, 8, 9, 10, 11, 12
            };
            var bitmap = new DjVuBitmap(2, 2, 6, DjVuPixelFormat.Rgb24, data);

            using (var stream = new MemoryStream()) {
                PnmCodec.Write(stream, bitmap);
                stream.Position = 0;
                PnmImage image = PnmCodec.Read(stream);

                Assert.Equal(PnmFormat.Ppm, image.Format);
                Assert.Equal(data, image.Data);
            }
        }

        [Fact]
        public void PpmSwapsBgrToRgb() {
            byte[] data = {
                30, 20, 10, 60, 50, 40
            };
            var bitmap = new DjVuBitmap(2, 1, 6, DjVuPixelFormat.Bgr24, data);

            using (var stream = new MemoryStream()) {
                PnmCodec.Write(stream, bitmap);
                stream.Position = 0;
                PnmImage image = PnmCodec.Read(stream);

                Assert.Equal(new byte[] { 10, 20, 30, 40, 50, 60 }, image.Data);
            }
        }

        [Fact]
        public void HeaderSupportsCommentsAndCrLf() {
            byte[] header = Encoding.ASCII.GetBytes("P5\r\n# a comment\r\n2 2\r\n255\r\n");
            byte[] payload = { 1, 2, 3, 4 };
            byte[] bytes = new byte[header.Length + payload.Length];
            Buffer.BlockCopy(header, 0, bytes, 0, header.Length);
            Buffer.BlockCopy(payload, 0, bytes, header.Length, payload.Length);

            using (var stream = new MemoryStream(bytes)) {
                PnmImage image = PnmCodec.Read(stream);
                Assert.Equal(PnmFormat.Pgm, image.Format);
                Assert.Equal(payload, image.Data);
            }
        }

        [Fact]
        public void UnknownMagicIsRejected() {
            byte[] bytes = Encoding.ASCII.GetBytes("P9\n1 1\n255\n\0");
            using (var stream = new MemoryStream(bytes)) {
                Assert.Throws<DjVuFormatException>(() => PnmCodec.Read(stream));
            }
        }

        [Fact]
        public void PixelLimitIsEnforced() {
            byte[] bytes = Encoding.ASCII.GetBytes("P5\n10 10\n255\n");
            using (var stream = new MemoryStream(bytes)) {
                Assert.Throws<DjVuLimitExceededException>(() => PnmCodec.Read(stream, 99));
            }
        }

        [Fact]
        public void SixteenBitSamplesAreRejected() {
            byte[] bytes = Encoding.ASCII.GetBytes("P5\n1 1\n65535\n\0\0");
            using (var stream = new MemoryStream(bytes)) {
                Assert.Throws<NotSupportedException>(() => PnmCodec.Read(stream));
            }
        }
    }
}

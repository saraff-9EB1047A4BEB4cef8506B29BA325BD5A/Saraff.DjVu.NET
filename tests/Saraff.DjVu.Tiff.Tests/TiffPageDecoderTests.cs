// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Reflection;
using System.Threading;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class TiffPageDecoderTests {

        [Fact]
        public void DecodeFileReadsPageAndLeavesFileAccessible() {
            DjVuBitmap source = CreateBilevel(12, 8);
            byte[] tiff = WriteSinglePageTiff(source, TiffOrientation.TOPLEFT);
            string path = Path.Combine(
                Path.GetTempPath(),
                "saraff-decode-" + Guid.NewGuid().ToString("N") + ".tif");
            try {
                File.WriteAllBytes(path, tiff);
                DjVuBitmap decoded = TiffPageDecoder.DecodeFile(path, 0);
                Assert.Equal(source.Width, decoded.Width);
                Assert.Equal(source.Height, decoded.Height);
                Assert.Equal(source.Data, decoded.Data);
                Assert.Throws<ArgumentOutOfRangeException>(() => TiffPageDecoder.DecodeFile(path, 1));
            } finally {
                File.Delete(path);
            }
        }

        [Fact]
        public void DecodePageNormalizesOrientationWhenPreserveRequested() {
            DjVuBitmap source = CreateBilevel(12, 8);
            byte[] tiff = WriteSinglePageTiff(source, TiffOrientation.RIGHTTOP);
            using (var stream = new MemoryStream(tiff)) {
                DjVuBitmap expected = TiffPageDecoder.DecodePage(stream);
                stream.Position = 0;
                DjVuBitmap actual = TiffPageDecoder.DecodePage(
                    stream,
                    0,
                    new TiffToDjVuOptions { OrientationHandling = DjVuOrientationHandling.Preserve });

                Assert.Equal(8, expected.Width);
                Assert.Equal(12, expected.Height);
                Assert.Equal(expected.Width, actual.Width);
                Assert.Equal(expected.Height, actual.Height);
                Assert.Equal(expected.Data, actual.Data);
            }
        }

        [Fact]
        public void DecodePageEnforcesMaxPagesAcrossDirectories() {
            byte[] tiff = WriteTwoPageTiff();
            using (var stream = new MemoryStream(tiff)) {
                Assert.Throws<DjVuLimitExceededException>(() => TiffPageDecoder.DecodePage(
                    stream,
                    1,
                    new TiffToDjVuOptions { MaxPages = 1 }));
                stream.Position = 0;
                DjVuBitmap page = TiffPageDecoder.DecodePage(
                    stream,
                    0,
                    new TiffToDjVuOptions { MaxPages = 1 });
                Assert.Equal(8, page.Width);
                Assert.Equal(8, page.Height);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DecodePageObservesCancellationDuringChunkDecoding(bool tiled) {
            byte[] tiff = WriteSegmentedTiff(tiled);
            long cancelOffset = FindSecondChunkOffset(tiff, tiled);
            using (var inner = new MemoryStream(tiff))
            using (var cancellation = new CancellationTokenSource())
            using (var stream = new CancelingStream(inner, cancellation, cancelOffset)) {
                Assert.Throws<OperationCanceledException>(() => TiffPageDecoder.DecodePage(
                    stream,
                    0,
                    new TiffToDjVuOptions(),
                    cancellation.Token));
            }
        }

        private static byte[] WriteTwoPageTiff() {
            var options = new DjVuToTiffOptions { Compression = TiffCompression.LZW };
            using (var stream = new MemoryStream()) {
                using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions {
                    LeaveOpen = true,
                    Codecs = options.Codecs
                })) {
                    TiffHandle owner = writer.WriteHeader();
                    owner = TiffPageWriter.WritePage(writer, owner, CreateBilevel(8, 8), options, 0, 2);
                    TiffPageWriter.WritePage(writer, owner, CreateBilevel(8, 8), options, 1, 2);
                    writer.Flush();
                }
                return stream.ToArray();
            }
        }

        private static byte[] WriteSinglePageTiff(DjVuBitmap bitmap, TiffOrientation orientation) {
            var options = new DjVuToTiffOptions { Compression = TiffCompression.LZW };
            using (var stream = new MemoryStream()) {
                using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions {
                    LeaveOpen = true,
                    Codecs = options.Codecs
                })) {
                    TiffHandle owner = writer.WriteHeader();
                    TiffPageWriter.WritePage(writer, owner, bitmap, options, 0, 1, orientation);
                    writer.Flush();
                }
                return stream.ToArray();
            }
        }

        private static byte[] WriteSegmentedTiff(bool tiled) {
            int width = tiled ? 48 : 16;
            int height = tiled ? 16 : 8;
            var options = new DjVuToTiffOptions {
                Compression = TiffCompression.LZW,
                Layout = tiled ? TiffOutputLayout.Tiles : TiffOutputLayout.Strips
            };
            if (tiled) {
                options.TileWidth = 16;
                options.TileLength = 16;
            } else {
                options.MaxStripBytes = DjVuBitmap.GetStride(width, DjVuPixelFormat.BilevelMsb);
            }
            using (var stream = new MemoryStream()) {
                using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions {
                    LeaveOpen = true,
                    Codecs = options.Codecs
                })) {
                    TiffHandle owner = writer.WriteHeader();
                    TiffPageWriter.WritePage(writer, owner, CreateBilevel(width, height), options, 0, 1);
                    writer.Flush();
                }
                return stream.ToArray();
            }
        }

        private static long FindSecondChunkOffset(byte[] tiff, bool tiled) {
            using (var stream = new MemoryStream(tiff))
            using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                LeaveOpen = true,
                Codecs = TiffDjVuCodecs.CreateRegistry()
            })) {
                reader.ReadHeader();
                TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                Assert.NotNull(page);
                using (page) {
                    if (tiled) {
                        Assert.True(page.TileOffsets.Count > 1);
                        return GetHandleOffset(page.TileOffsets[1]);
                    }
                    Assert.True(page.StripOffsets.Count > 1);
                    return GetHandleOffset(page.StripOffsets[1]);
                }
            }
        }

        private static long GetHandleOffset(TiffHandle handle) {
            PropertyInfo? property = typeof(TiffHandle).GetProperty(
                "Offset",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(property);
            return (long)property.GetValue(handle)!;
        }

        private static DjVuBitmap CreateBilevel(int width, int height) {
            int stride = DjVuBitmap.GetStride(width, DjVuPixelFormat.BilevelMsb);
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    if ((x / 2 + y / 3) % 2 == 0) {
                        data[y * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }
            return new DjVuBitmap(width, height, stride, DjVuPixelFormat.BilevelMsb, data, 300);
        }

        private sealed class CancelingStream : Stream {

            private readonly Stream _inner;
            private readonly CancellationTokenSource _cancellation;
            private readonly long _cancelOffset;
            private bool _canceled;

            public CancelingStream(Stream inner, CancellationTokenSource cancellation, long cancelOffset) {
                this._inner = inner;
                this._cancellation = cancellation;
                this._cancelOffset = cancelOffset;
            }

            public override bool CanRead => this._inner.CanRead;

            public override bool CanSeek => this._inner.CanSeek;

            public override bool CanWrite => this._inner.CanWrite;

            public override long Length => this._inner.Length;

            public override long Position {
                get => this._inner.Position;
                set => this._inner.Position = value;
            }

            public override void Flush() {
                this._inner.Flush();
            }

            public override int Read(byte[] buffer, int offset, int count) {
                long start = this._inner.Position;
                int read = this._inner.Read(buffer, offset, count);
                if (!this._canceled
                    && read > 0
                    && start <= this._cancelOffset
                    && start + read > this._cancelOffset) {
                    this._canceled = true;
                    this._cancellation.Cancel();
                }
                return read;
            }

            public override long Seek(long offset, SeekOrigin origin) {
                return this._inner.Seek(offset, origin);
            }

            public override void SetLength(long value) {
                this._inner.SetLength(value);
            }

            public override void Write(byte[] buffer, int offset, int count) {
                this._inner.Write(buffer, offset, count);
            }

            protected override void Dispose(bool disposing) {
                if (disposing) {
                    this._inner.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}

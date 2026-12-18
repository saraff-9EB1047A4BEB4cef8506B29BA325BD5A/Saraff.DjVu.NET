// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Threading;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class TiffPageEncoderTests {

        [Fact]
        public void EncodePageRoundTripsThroughDecoder() {
            DjVuBitmap source = CreateBilevel(16, 8);
            var options = new DjVuToTiffOptions { Compression = TiffCompression.LZW };
            using (var stream = new MemoryStream()) {
                TiffPageEncoder.EncodePage(source, stream, options, CancellationToken.None);
                Assert.True(stream.Length > 0);
                stream.Position = 0;
                DjVuBitmap decoded = TiffPageDecoder.DecodePage(stream, 0, new TiffToDjVuOptions());
                Assert.Equal(source.Width, decoded.Width);
                Assert.Equal(source.Height, decoded.Height);
                Assert.Equal(source.Data, decoded.Data);
            }
        }

        [Fact]
        public void EncodePageObservesCancellationDuringStripWriting() {
            DjVuBitmap source = CreateBilevel(16, 16);
            var options = new DjVuToTiffOptions {
                Compression = TiffCompression.NONE,
                Layout = TiffOutputLayout.Strips,
                MaxStripBytes = DjVuBitmap.GetStride(source.Width, DjVuPixelFormat.BilevelMsb)
            };
            using (var inner = new MemoryStream())
            using (var cancellation = new CancellationTokenSource())
            using (var stream = new CancelingWriteStream(inner, cancellation, 8)) {
                Assert.Throws<OperationCanceledException>(() => TiffPageEncoder.EncodePage(
                    source,
                    stream,
                    options,
                    cancellation.Token));
            }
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

        private sealed class CancelingWriteStream : Stream {

            private readonly Stream _inner;
            private readonly CancellationTokenSource _cancellation;
            private readonly long _cancelOffset;
            private bool _canceled;

            public CancelingWriteStream(Stream inner, CancellationTokenSource cancellation, long cancelOffset) {
                this._inner = inner;
                this._cancellation = cancellation;
                this._cancelOffset = cancelOffset;
            }

            public override bool CanRead => false;

            public override bool CanSeek => this._inner.CanSeek;

            public override bool CanWrite => true;

            public override long Length => this._inner.Length;

            public override long Position {
                get => this._inner.Position;
                set => this._inner.Position = value;
            }

            public override void Flush() {
                this._inner.Flush();
            }

            public override int Read(byte[] buffer, int offset, int count) {
                throw new NotSupportedException();
            }

            public override long Seek(long offset, SeekOrigin origin) {
                return this._inner.Seek(offset, origin);
            }

            public override void SetLength(long value) {
                this._inner.SetLength(value);
            }

            public override void Write(byte[] buffer, int offset, int count) {
                this._inner.Write(buffer, offset, count);
                if (!this._canceled && this._inner.Position > this._cancelOffset) {
                    this._canceled = true;
                    this._cancellation.Cancel();
                }
            }
        }
    }
}

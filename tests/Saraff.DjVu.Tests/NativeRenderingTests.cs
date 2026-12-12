// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Threading;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class NativeRenderingTests {

        private const int Width = TestPattern.Width;
        private const int Height = TestPattern.Height;

        [SkippableFact]
        public void RendersBitonalPageFromFile() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(NativeTestEnvironment.Asset("pattern.djvu"))) {
                Assert.Equal(DjVuDocumentType.SinglePage, document.DocumentType);
                Assert.Equal(1, document.PageCount);

                DjVuPageInfo info = document.ReadPageInfo(0);
                Assert.Equal(Width, info.Width);
                Assert.Equal(Height, info.Height);
                Assert.Equal(300, info.Dpi);
                Assert.Equal(DjVuRotation.None, info.Rotation);

                DjVuPage page = document.OpenPage(0);
                Assert.Equal(DjVuPageType.Bitonal, page.Type);
                DjVuBitmap bitmap = page.Render(new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });

                Assert.Equal(Width, bitmap.Width);
                Assert.Equal(Height, bitmap.Height);
                Assert.Equal(3, bitmap.Stride);
                Assert.Equal(BuildBits(Width, Height), bitmap.Data);
            }
        }

        [SkippableFact]
        public void RendersBitonalPageFromStream() {
            NativeTestEnvironment.Require();

            using (var stream = File.OpenRead(NativeTestEnvironment.Asset("pattern.djvu")))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuBitmap bitmap = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });

                Assert.Equal(BuildBits(Width, Height), bitmap.Data);
            }
        }

        [SkippableFact]
        public void StagesOnlyTheEmbeddedDocumentAndRestoresStreamPosition() {
            NativeTestEnvironment.Require();

            byte[] data = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            using (var stream = new StagingStream()) {
                const int start = 33;
                stream.Position = start;
                stream.Write(data, 0, data.Length);
                stream.SetLength(stream.Position + 8192);
                stream.Position = start;

                using (DjVuDocument document = DjVuDocument.Open(stream, new DjVuReaderOptions {
                    MaxDocumentBytes = data.Length + 1,
                    LeaveOpen = true
                })) {
                    stream.Guard(document.Header);
                    long saved = stream.Length - 1;
                    stream.Position = saved;

                    stream.FailNextRead = true;
                    Assert.Throws<IOException>(() => document.RenderPage(0));
                    Assert.Equal(saved, stream.Position);

                    DjVuBitmap bitmap = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.BilevelMsb
                    });
                    Assert.Equal(BuildBits(Width, Height), bitmap.Data);
                    Assert.Equal(saved, stream.Position);
                    Assert.Equal(document.Header.EndOffset - start, stream.BytesRead);
                }
            }
        }

        [SkippableFact]
        public async Task ConcurrentFirstNativeReadsStageTheStreamOnce() {
            NativeTestEnvironment.Require();

            byte[] data = File.ReadAllBytes(NativeTestEnvironment.Asset("metadata.djvu"));
            using (var stream = new StagingStream()) {
                stream.Write(data, 0, data.Length);
                stream.Position = 0;
                using (DjVuDocument document = DjVuDocument.Open(stream, new DjVuReaderOptions { LeaveOpen = true })) {
                    stream.Guard(document.Header);
                    var start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    Task<string?> text = Task.Run(async () => {
                        await start.Task;
                        return document.GetPageText(0);
                    });
                    Task<string> title = Task.Run(async () => {
                        await start.Task;
                        return document.GetDocumentMetadata()["title"];
                    });
                    Task<DjVuBitmap> render = Task.Run(async () => {
                        await start.Task;
                        return document.RenderPage(0, new DjVuRenderOptions {
                            PixelFormat = DjVuPixelFormat.BilevelMsb
                        });
                    });
                    start.SetResult(true);
                    await Task.WhenAll(text, title, render);

                    Assert.Null(await text);
                    Assert.Equal("My Title", await title);
                    Assert.Equal(BuildBits(Width, Height), (await render).Data);
                    Assert.Equal(document.Header.EndOffset, stream.BytesRead);

                    for (int i = 0; i < 32; i++) {
                        Assert.Equal("Jane Doe", document.GetPageMetadata(0)["author"]);
                        Assert.Contains("My Title", document.GetPageAnnotations(0));
                    }
                    document.Dispose();
                    Assert.Throws<ObjectDisposedException>(() => document.GetPageText(0));
                    Assert.Throws<ObjectDisposedException>(() => document.GetDocumentMetadata());
                }
            }
        }

        [SkippableFact]
        public void ScalesPage() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(NativeTestEnvironment.Asset("pattern.djvu"))) {
                DjVuPage page = document.OpenPage(0);

                DjVuBitmap scaled = page.Render(new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb,
                    Scale = 2.0
                });
                Assert.Equal(Width * 2, scaled.Width);
                Assert.Equal(Height * 2, scaled.Height);
                Assert.True(IsBlackAt(scaled, 4, 0));
                Assert.False(IsBlackAt(scaled, 8, 0));
                Assert.True(CountBits(scaled.Data) > CountBits(BuildBits(Width, Height)));

                DjVuBitmap byDpi = page.Render(new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb,
                    Dpi = 600
                });
                Assert.Equal(Width * 2, byDpi.Width);
                Assert.Equal(Height * 2, byDpi.Height);
                Assert.Equal(scaled.Data, byDpi.Data);
            }
        }

        [SkippableFact]
        public void RendersGreyAndRgb() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(NativeTestEnvironment.Asset("pattern.djvu"))) {
                DjVuBitmap grey = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.Grey8
                });
                Assert.Equal(Width, grey.Width);
                Assert.Equal(Height, grey.Height);

                DjVuBitmap rgb = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.Rgb24
                });
                Assert.Equal(Width, rgb.Width);
                Assert.Equal(Height, rgb.Height);
                Assert.Equal(Width * 3, rgb.Stride);

                for (int y = 0; y < Height; y++) {
                    for (int x = 0; x < Width; x++) {
                        byte expected = IsBlack(x, y) ? (byte)0 : (byte)255;
                        byte greyValue = grey.Data[y * grey.Stride + x];
                        Assert.Equal(expected, greyValue);

                        int offset = y * rgb.Stride + x * 3;
                        Assert.Equal(expected, rgb.Data[offset]);
                        Assert.Equal(expected, rgb.Data[offset + 1]);
                        Assert.Equal(expected, rgb.Data[offset + 2]);
                    }
                }
            }
        }

        [SkippableFact]
        public void RendersMaskOnly() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(NativeTestEnvironment.Asset("pattern.djvu"))) {
                DjVuBitmap mask = document.RenderPage(0, new DjVuRenderOptions {
                    Mode = DjVuRenderMode.MaskOnly,
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });

                Assert.Equal(BuildBits(Width, Height), mask.Data);
            }
        }

        [SkippableFact]
        public void RendersBundledPages() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(NativeTestEnvironment.Asset("bundled.djvu"))) {
                Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                Assert.Equal(2, document.PageCount);
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(1));

                DjVuBitmap first = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(BuildBits(Width, Height), first.Data);

                DjVuBitmap second = document.RenderPage(1, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.Rgb24
                });
                Assert.Equal(16, second.Width);
                Assert.Equal(16, second.Height);
                AssertDominant(second, 4, 4, 0);
                AssertDominant(second, 12, 4, 1);
            }
        }

        [SkippableFact]
        public void RendersPhotoPage() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(NativeTestEnvironment.Asset("photo.djvu"))) {
                DjVuPageInfo info = document.ReadPageInfo(0);
                Assert.Equal(16, info.Width);
                Assert.Equal(16, info.Height);
                Assert.Equal(DjVuPageType.Photo, document.OpenPage(0).Type);

                DjVuBitmap rgb = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.Rgb24
                });
                Assert.Equal(16, rgb.Width);
                Assert.Equal(16, rgb.Height);

                AssertDominant(rgb, 4, 4, 0);
                AssertDominant(rgb, 12, 4, 1);
                AssertDominant(rgb, 4, 12, 2);

                ByteSample light = Sample(rgb, 12, 12);
                Assert.True(light.R > 150 && light.G > 150 && light.B > 150);

                DjVuBitmap grey = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.Grey8
                });
                Assert.Equal(16, grey.Width);
                Assert.Equal(16, grey.Height);
                Assert.Equal(16, grey.Stride);
            }
        }

        [SkippableFact]
        public void ConcurrentRenderingIsSerialized() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(NativeTestEnvironment.Asset("pattern.djvu"))) {
                Task<DjVuBitmap> first = Task.Run(() => document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                }));
                Task<DjVuBitmap> second = Task.Run(() => document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                }));

                Task.WaitAll(first, second);
                Assert.Equal(TestPattern.BuildBits(), first.Result.Data);
                Assert.Equal(TestPattern.BuildBits(), second.Result.Data);
            }
        }

        [SkippableFact]
        public void RotatesPage() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(NativeTestEnvironment.Asset("pattern.djvu"))) {
                DjVuBitmap rotated = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb,
                    Rotation = DjVuRotation.Rotate90
                });

                Assert.Equal(Height, rotated.Width);
                Assert.Equal(Width, rotated.Height);
                Assert.Equal(CountBits(BuildBits(Width, Height)), CountBits(rotated.Data));
            }
        }

        [SkippableFact]
        public void HonorsCancellation() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(NativeTestEnvironment.Asset("pattern.djvu"))) {
                using (var source = new CancellationTokenSource()) {
                    source.Cancel();
                    Assert.Throws<OperationCanceledException>(() => document.RenderPage(
                        0,
                        new DjVuRenderOptions {
                            PixelFormat = DjVuPixelFormat.BilevelMsb,
                            CancellationToken = source.Token
                        }));
                }
            }
        }

        [Fact]
        public void MissingFileThrows() {
            Assert.Throws<FileNotFoundException>(() => {
                using (DjVuDocument document = DjVuDocument.Open(
                    Path.Combine(Path.GetTempPath(), "saraff-djvu-missing-file.djvu"))) {
                }
            });
        }

        private static bool IsBlack(int x, int y) {
            return TestPattern.IsBlack(x, y);
        }

        private static byte[] BuildBits(int width, int height) {
            return TestPattern.BuildBits(width, height);
        }

        private static bool IsBlackAt(DjVuBitmap bitmap, int x, int y) {
            return (bitmap.Data[y * bitmap.Stride + x / 8] & (0x80 >> (x % 8))) != 0;
        }

        private sealed class StagingStream : MemoryStream {

            private DjVuHeader? _header;

            public bool FailNextRead { get; set; }

            public long BytesRead { get; private set; }

            public void Guard(DjVuHeader header) {
                this._header = header;
            }

            public override int Read(byte[] buffer, int offset, int count) {
                if (this._header == null) {
                    return base.Read(buffer, offset, count);
                }
                if (this.FailNextRead) {
                    this.FailNextRead = false;
                    throw new IOException("Injected staging read failure.");
                }
                Assert.InRange(this.Position, this._header.StartOffset, this._header.EndOffset);
                Assert.InRange(this.Position + count, this._header.StartOffset, this._header.EndOffset);
                int read = base.Read(buffer, offset, count);
                this.BytesRead += read;
                return read;
            }
        }

        private sealed class ByteSample {

            public ByteSample(byte r, byte g, byte b) {
                this.R = r;
                this.G = g;
                this.B = b;
            }

            public byte R { get; }

            public byte G { get; }

            public byte B { get; }
        }

        private static ByteSample Sample(DjVuBitmap bitmap, int x, int y) {
            int offset = y * bitmap.Stride + x * 3;
            return new ByteSample(
                bitmap.Data[offset],
                bitmap.Data[offset + 1],
                bitmap.Data[offset + 2]);
        }

        private static void AssertDominant(DjVuBitmap bitmap, int x, int y, int channel) {
            ByteSample sample = Sample(bitmap, x, y);
            byte[] values = { sample.R, sample.G, sample.B };
            byte dominant = values[channel];
            byte other1 = values[(channel + 1) % 3];
            byte other2 = values[(channel + 2) % 3];

            Assert.True(dominant > 120, $"Channel {channel} is too dark: {dominant}.");
            Assert.True(
                dominant - other1 > 50 && dominant - other2 > 50,
                $"Channel {channel} is not dominant: {sample.R},{sample.G},{sample.B}.");
        }

        private static int CountBits(byte[] data) {
            int count = 0;
            for (int i = 0; i < data.Length; i++) {
                byte value = data[i];
                while (value != 0) {
                    count += value & 1;
                    value >>= 1;
                }
            }
            return count;
        }
    }
}

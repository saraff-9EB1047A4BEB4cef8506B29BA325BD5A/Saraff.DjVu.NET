// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Threading;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class NativeEncoderTests {

        [SkippableFact]
        public void EncodesBitonalWithShim() {
            NativeTestEnvironment.RequireShim();

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] page = encoder.EncodePage(
                TestPattern.CreateBitmap(),
                new DjVuEncodeOptions { Dpi = 300, Lossless = true });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(1, document.PageCount);
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));

                DjVuPageInfo info = document.ReadPageInfo(0);
                Assert.Equal(TestPattern.Width, info.Width);
                Assert.Equal(TestPattern.Height, info.Height);
                Assert.Equal(300, info.Dpi);

                if (NativeTestEnvironment.Available) {
                    DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.BilevelMsb
                    });
                    Assert.Equal(TestPattern.BuildBits(), rendered.Data);
                }
            }
        }

        [SkippableFact]
        public void LosslessJb2PreservesIsolatedPixelDespiteCleaningRequest() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });
            const int stride = TestPhoto.Width / 8;
            var bits = new byte[stride * TestPhoto.Height];
            bits[4 * stride] = 0x08;
            var bitmap = new DjVuBitmap(
                TestPhoto.Width, TestPhoto.Height, stride, DjVuPixelFormat.BilevelMsb, bits, 300);
            var options = new DjVuEncodeOptions { Lossless = true, LossLevel = 100, Clean = true };

            byte[] page = encoder.EncodePage(bitmap, options);
            byte[] compound = encoder.EncodeCompoundPage(
                TestPhoto.CreateWhiteBackground(), TestPhoto.CreateForeground(), bitmap, options);

            using (var stream = new MemoryStream(page))
            using (var compoundStream = new MemoryStream(compound))
            using (DjVuDocument document = DjVuDocument.Open(stream))
            using (DjVuDocument compoundDocument = DjVuDocument.Open(compoundStream)) {
                DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(bits, rendered.Data);
                Assert.Equal(
                    document.ReadChunkData(Assert.Single(document.FindChunks(DjVuChunkIds.Sjbz))),
                    compoundDocument.ReadChunkData(Assert.Single(compoundDocument.FindChunks(DjVuChunkIds.Sjbz))));
            }

            Assert.True(options.Lossless);
            Assert.True(options.Clean);
            Assert.Equal(100, options.LossLevel);
        }

        [Fact]
        public void PreCanceledOptionsStopAllBitmapEncoders() {
            using var source = new CancellationTokenSource();
            source.Cancel();
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });
            var options = new DjVuEncodeOptions { CancellationToken = source.Token };
            DjVuBitmap bitmap = TestPattern.CreateBitmap();
            DjVuBitmap photo = TestPhoto.CreateRgb();

            Assert.Equal(source.Token, Assert.Throws<OperationCanceledException>(
                () => encoder.EncodePage(bitmap, options)).CancellationToken);
            Assert.Equal(source.Token, Assert.Throws<OperationCanceledException>(
                () => encoder.EncodePhotoPage(photo, options)).CancellationToken);
            Assert.Equal(source.Token, Assert.Throws<OperationCanceledException>(
                () => encoder.EncodePalettePage(photo, options)).CancellationToken);
            Assert.Equal(source.Token, Assert.Throws<OperationCanceledException>(
                () => encoder.EncodeCompoundPage(photo, photo, TestPhoto.CreateHalfMask(), options)).CancellationToken);
        }

        [SkippableFact]
        public void EncodesLossyWithShim() {
            NativeTestEnvironment.RequireShim();

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            DjVuBitmap bitmap = TestPattern.CreateBitmap();
            var options = new DjVuEncodeOptions { Dpi = 300, Lossless = false };
            byte[] page = encoder.EncodePage(bitmap, options);
            Assert.Equal(0, options.LossLevel);
            Assert.Equal(
                encoder.EncodePage(bitmap, new DjVuEncodeOptions { Dpi = 300, Lossless = false, LossLevel = 100 }),
                page);

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(1, document.PageCount);
                Assert.Equal(TestPattern.Width, document.ReadPageInfo(0).Width);
                Assert.Equal(TestPattern.Height, document.ReadPageInfo(0).Height);
            }
        }

        [SkippableFact]
        public void EncodesPhotoWithShim() {
            NativeTestEnvironment.RequireShim();

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] page = encoder.EncodePhotoPage(
                TestPhoto.CreateRgb(),
                new DjVuEncodeOptions { Dpi = 300, Quality = 90 });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(1, document.PageCount);
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(0));

                DjVuPageInfo info = document.ReadPageInfo(0);
                Assert.Equal(TestPhoto.Width, info.Width);
                Assert.Equal(TestPhoto.Height, info.Height);

                int bg44 = 0;
                foreach (DjVuChunkNode chunk in document.FindChunks(DjVuChunkIds.Bg44)) {
                    bg44++;
                }
                Assert.True(bg44 >= 1);

                if (NativeTestEnvironment.Available) {
                    DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.Rgb24
                    });
                    TestPhoto.AssertDominant(rendered, 4, 4, 0);
                    TestPhoto.AssertDominant(rendered, 12, 4, 1);
                    TestPhoto.AssertDominant(rendered, 4, 12, 2);

                    TestPhoto.ByteSample light = TestPhoto.Sample(rendered, 12, 12);
                    Assert.True(light.R > 150 && light.G > 150 && light.B > 150);
                }
            }
        }

        [SkippableFact]
        public void EncodesGreyPhotoWithShim() {
            NativeTestEnvironment.RequireShim();

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] page = encoder.EncodePhotoPage(
                TestPhoto.CreateGrey(),
                new DjVuEncodeOptions { Dpi = 300, Quality = 95 });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(0));

                if (NativeTestEnvironment.Available) {
                    DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.Grey8
                    });
                    Assert.InRange(rendered.Data[4 * rendered.Stride + 4], 0, 40);
                    Assert.InRange(rendered.Data[4 * rendered.Stride + 12], 30, 100);
                    Assert.InRange(rendered.Data[12 * rendered.Stride + 4], 160, 220);
                    Assert.InRange(rendered.Data[12 * rendered.Stride + 12], 220, 255);
                }
            }
        }

        [SkippableFact]
        public void EncodesCompoundWithShim() {
            NativeTestEnvironment.RequireShim();

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] page = encoder.EncodeCompoundPage(
                TestPhoto.CreateWhiteBackground(),
                TestPhoto.CreateForeground(),
                TestPhoto.CreateHalfMask(),
                new DjVuEncodeOptions { Dpi = 300, Quality = 90, Lossless = true });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuPageType.Compound, document.GetPageType(0));

                if (NativeTestEnvironment.Available) {
                    DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.Rgb24
                    });
                    TestPhoto.AssertDominant(rendered, 4, 4, 0);

                    TestPhoto.ByteSample background = TestPhoto.Sample(rendered, 12, 4);
                    Assert.True(background.R > 150 && background.G > 150 && background.B > 150);
                }
            }
        }

        [SkippableFact]
        public void EncodesPaletteWithShim() {
            NativeTestEnvironment.RequireShim();

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] page = encoder.EncodePalettePage(
                TestPhoto.CreateRgb(),
                new DjVuEncodeOptions { Dpi = 300, PaletteColors = 8 });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuPageType.Compound, document.GetPageType(0));

                int fgbz = 0;
                foreach (DjVuChunkNode chunk in document.FindChunks(DjVuChunkIds.Fgbz)) {
                    fgbz++;
                }
                Assert.Equal(1, fgbz);

                if (NativeTestEnvironment.Available) {
                    DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.Rgb24
                    });
                    TestPhoto.AssertDominant(rendered, 4, 4, 0);
                    TestPhoto.AssertDominant(rendered, 12, 4, 1);
                    TestPhoto.AssertDominant(rendered, 4, 12, 2);
                }
            }
        }

        [SkippableFact]
        public void EncodesAllWhitePaletteWithShim() {
            NativeTestEnvironment.RequireShim();

            int stride = TestPhoto.Width * 3;
            var white = new byte[stride * TestPhoto.Height];
            for (int i = 0; i < white.Length; i++) {
                white[i] = 255;
            }
            var bitmap = new DjVuBitmap(
                TestPhoto.Width,
                TestPhoto.Height,
                stride,
                DjVuPixelFormat.Rgb24,
                white,
                300);

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] page = encoder.EncodePalettePage(bitmap, new DjVuEncodeOptions { PaletteColors = 8 });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(1, document.PageCount);

                if (NativeTestEnvironment.Available) {
                    DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.Rgb24
                    });
                    for (int i = 0; i < rendered.Data.Length; i++) {
                        Assert.Equal(255, rendered.Data[i]);
                    }
                }
            }
        }

        [SkippableFact]
        public void EncodesLargePaletteWithShim() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            const int width = 400;
            const int height = 200;
            int stride = width * 3;
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    int offset = y * stride + x * 3;
                    if (x < width / 2 && y < height / 2) {
                        data[offset] = 230;
                        data[offset + 1] = 30;
                        data[offset + 2] = 30;
                    } else if (x >= width / 2 && y < height / 2) {
                        data[offset] = 30;
                        data[offset + 1] = 200;
                        data[offset + 2] = 40;
                    } else if (x < width / 2) {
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
            var bitmap = new DjVuBitmap(width, height, stride, DjVuPixelFormat.Rgb24, data, 300);

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] page = encoder.EncodePalettePage(bitmap, new DjVuEncodeOptions { PaletteColors = 8 });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.Rgb24,
                    MaxPixels = 200_000
                });

                TestPhoto.AssertDominant(rendered, 50, 50, 0);
                TestPhoto.AssertDominant(rendered, 350, 50, 1);
                TestPhoto.AssertDominant(rendered, 50, 150, 2);
            }
        }

        [SkippableFact]
        public void EncodesAllWhitePageWithShim() {
            NativeTestEnvironment.RequireShim();

            var bitmap = new DjVuBitmap(
                TestPattern.Width,
                TestPattern.Height,
                (TestPattern.Width + 7) / 8,
                DjVuPixelFormat.BilevelMsb,
                new byte[((TestPattern.Width + 7) / 8) * TestPattern.Height],
                300);

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] page = encoder.EncodePage(bitmap, new DjVuEncodeOptions { Lossless = true });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(1, document.PageCount);

                if (NativeTestEnvironment.Available) {
                    DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.BilevelMsb
                    });
                    Assert.Equal(new byte[rendered.Data.Length], rendered.Data);
                }
            }
        }

        [SkippableFact]
        public void NativeBackendRejectsMissingShim() {
            if (NativeTestEnvironment.ShimAvailable) {
                return;
            }

            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            Assert.Throws<DjVuBackendUnavailableException>(
                () => encoder.EncodePage(TestPattern.CreateBitmap()));
        }
    }
}

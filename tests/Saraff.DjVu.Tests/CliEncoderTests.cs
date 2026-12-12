// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Threading;
using Saraff.DjVu;
using Saraff.DjVu.Cli;

namespace Saraff.DjVu.Tests {

    public sealed class CliEncoderTests {

        [SkippableFact]
        public void EncodesBitonalLossless() {
            CliTestEnvironment.RequireCjb2();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            DjVuBitmap bitmap = TestPattern.CreateBitmap();

            byte[] page = encoder.EncodePage(bitmap, new DjVuEncodeOptions {
                Dpi = 300,
                Lossless = true
            });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuDocumentType.SinglePage, document.DocumentType);
                Assert.Equal(1, document.PageCount);
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));

                DjVuPageInfo info = document.ReadPageInfo(0);
                Assert.Equal(TestPattern.Width, info.Width);
                Assert.Equal(TestPattern.Height, info.Height);
                Assert.Equal(300, info.Dpi);

                int sjbzCount = 0;
                foreach (DjVuChunkNode chunk in document.FindChunks(DjVuChunkIds.Sjbz)) {
                    sjbzCount++;
                }
                Assert.Equal(1, sjbzCount);

                if (NativeTestEnvironment.Available) {
                    DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.BilevelMsb
                    });
                    Assert.Equal(TestPattern.BuildBits(), rendered.Data);
                }
            }
        }

        [SkippableFact]
        public void EncodesLsbBitmap() {
            CliTestEnvironment.RequireCjb2();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            DjVuBitmap bitmap = TestPattern.CreateBitmap(DjVuPixelFormat.BilevelLsb);

            byte[] page = encoder.EncodePage(bitmap, new DjVuEncodeOptions { Lossless = true });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                if (NativeTestEnvironment.Available) {
                    DjVuBitmap rendered = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.BilevelMsb
                    });
                    Assert.Equal(TestPattern.BuildBits(), rendered.Data);
                }
            }
        }

        [SkippableFact]
        public void RespectsDpi() {
            CliTestEnvironment.RequireCjb2();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            byte[] page = encoder.EncodePage(
                TestPattern.CreateBitmap(),
                new DjVuEncodeOptions { Dpi = 600, Lossless = true });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(600, document.ReadPageInfo(0).Dpi);
            }
        }

        [SkippableFact]
        public void EncodesPhotoWithC44() {
            CliTestEnvironment.RequireC44();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            byte[] page = encoder.EncodePhotoPage(
                TestPhoto.CreateRgb(),
                new DjVuEncodeOptions { Dpi = 300, Quality = 90 });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(0));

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
                }
            }
        }

        [SkippableFact]
        public void EncodesCompoundWithCli() {
            CliTestEnvironment.RequireCjb2();
            CliTestEnvironment.RequireC44();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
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
        public void EncodesPaletteWithCpaldjvu() {
            CliTestEnvironment.RequireCpaldjvu();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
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
        public void BundlesDocumentWithDjvm() {
            CliTestEnvironment.RequireCjb2();
            CliTestEnvironment.RequireC44();
            CliTestEnvironment.RequireDjvm();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            byte[] bitonal = encoder.EncodePage(
                TestPattern.CreateBitmap(),
                new DjVuEncodeOptions { Lossless = true });
            byte[] photo = encoder.EncodePhotoPage(
                TestPhoto.CreateRgb(),
                new DjVuEncodeOptions { Quality = 90 });

            byte[] bundled = encoder.EncodeDocument(
                new[] { bitonal, photo },
                new DjVuEncodeOptions { Timeout = TimeSpan.FromMinutes(2) });

            using (var stream = new MemoryStream(bundled))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                Assert.Equal(2, document.PageCount);
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(1));

                if (NativeTestEnvironment.Available) {
                    DjVuBitmap first = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.BilevelMsb
                    });
                    Assert.Equal(TestPattern.BuildBits(), first.Data);

                    DjVuBitmap second = document.RenderPage(1, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.Rgb24
                    });
                    TestPhoto.AssertDominant(second, 4, 4, 0);
                }
            }
        }

        [SkippableFact]
        public void EncodesLossyPage() {
            CliTestEnvironment.RequireCjb2();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            byte[] page = encoder.EncodePage(
                TestPattern.CreateBitmap(),
                new DjVuEncodeOptions { Lossless = false, LossLevel = 100 });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuPageInfo info = document.ReadPageInfo(0);
                Assert.Equal(TestPattern.Width, info.Width);
                Assert.Equal(TestPattern.Height, info.Height);
            }
        }

        [SkippableFact]
        public void AutoBackendProducesValidPage() {
            CliTestEnvironment.RequireCjb2();

            DjVuEncoder encoder = new DjVuEncoder(
                CliTestEnvironment.CreateEncoderOptions(DjVuBackendPreference.Auto));
            byte[] page = encoder.EncodePage(
                TestPattern.CreateBitmap(),
                new DjVuEncodeOptions { Lossless = true });

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(1, document.PageCount);
            }
        }

        [SkippableFact]
        public void HonorsCancellation() {
            CliTestEnvironment.RequireCjb2();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            using (var source = new CancellationTokenSource()) {
                source.Cancel();
                Assert.Throws<OperationCanceledException>(() => encoder.EncodePage(
                    TestPattern.CreateBitmap(),
                    new DjVuEncodeOptions { CancellationToken = source.Token }));
            }
        }

        [Fact]
        public void RejectsColorBitmap() {
            var encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            var bitmap = new DjVuBitmap(2, 2, 6, DjVuPixelFormat.Rgb24, new byte[24]);

            Assert.Throws<NotSupportedException>(() => encoder.EncodePage(bitmap));
        }

        [Fact]
        public void MissingCjb2Throws() {
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Cli,
                AllowCliFallback = false,
                Cli = new DjVuCliOptions {
                    Cjb2FileName = "saraff-missing-cjb2-tool"
                }
            });

            Assert.Throws<DjVuBackendUnavailableException>(
                () => encoder.EncodePage(TestPattern.CreateBitmap()));
        }
    }
}

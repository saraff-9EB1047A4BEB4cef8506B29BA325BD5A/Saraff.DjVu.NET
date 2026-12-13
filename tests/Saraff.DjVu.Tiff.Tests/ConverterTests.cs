// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class ConverterTests {

        [SkippableTheory]
        [InlineData(TiffCompression.LZW)]
        [InlineData(TiffCompression.CCITTFAX4)]
        public void EncodesBilevelTiffAsDjVu(TiffCompression compression) {
            BridgeTestEnvironment.RequireShim();

            DjVuBitmap source = CreateBilevel(33, 17);
            using (MemoryStream tiff = WriteTiff(source, compression)) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                byte[] data = converter.ConvertPage(tiff, 0, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });

                using (var stream = new MemoryStream(data))
                using (DjVuDocument document = DjVuDocument.Open(stream)) {
                    Assert.Equal(1, document.PageCount);
                    DjVuPage page = document.OpenPage(0);
                    Assert.Equal(DjVuPageType.Bitonal, page.Type);
                    Assert.Equal(33, page.Info.Width);
                    Assert.Equal(17, page.Info.Height);
                    Assert.Equal(300, page.Info.Dpi);
                    DjVuBitmap decoded = document.RenderPage(0, new DjVuRenderOptions {
                        Mode = DjVuRenderMode.MaskOnly,
                        PixelFormat = DjVuPixelFormat.BilevelMsb,
                        Dpi = 300
                    });
                    Assert.Equal(source.Data, decoded.Data);
                }
            }
        }

        [SkippableFact]
        public void EncodesPhotoTiffAsDjVu() {
            BridgeTestEnvironment.RequireShim();

            DjVuBitmap source = CreateRgb(19, 9);
            using (MemoryStream tiff = WriteTiff(source, TiffCompression.ADOBE_DEFLATE)) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                byte[] data = converter.ConvertPage(tiff, 0, new DjVuEncodeOptions {
                    Dpi = 300,
                    Quality = 80
                });

                using (var stream = new MemoryStream(data))
                using (DjVuDocument document = DjVuDocument.Open(stream)) {
                    Assert.Equal(1, document.PageCount);
                    DjVuPage page = document.OpenPage(0);
                    Assert.Equal(DjVuPageType.Photo, page.Type);
                    Assert.Equal(19, page.Info.Width);
                    Assert.Equal(9, page.Info.Height);
                }
            }
        }

        [SkippableFact]
        public void EncodesGreyTiffAsDjVu() {
            BridgeTestEnvironment.RequireShim();

            DjVuBitmap source = CreateGray(21, 7);
            using (MemoryStream tiff = WriteTiff(source, TiffCompression.LZW)) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                byte[] data = converter.ConvertPage(tiff, 0, new DjVuEncodeOptions {
                    Dpi = 300,
                    Quality = 80
                });

                using (var stream = new MemoryStream(data))
                using (DjVuDocument document = DjVuDocument.Open(stream)) {
                    Assert.Equal(DjVuPageType.Photo, document.OpenPage(0).Type);
                    Assert.Equal(21, document.OpenPage(0).Info.Width);
                    Assert.Equal(7, document.OpenPage(0).Info.Height);
                }
            }
        }

        [SkippableFact]
        public void EncodesMultipageTiffAsBundledDjVu() {
            BridgeTestEnvironment.RequireShim();

            using (MemoryStream tiff = WriteMultipageTiff()) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                byte[] data = converter.ConvertDocument(tiff, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });

                using (var stream = new MemoryStream(data))
                using (DjVuDocument document = DjVuDocument.Open(stream)) {
                    Assert.Equal(2, document.PageCount);
                    Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                    Assert.Equal(11, document.OpenPage(0).Info.Width);
                    Assert.Equal(13, document.OpenPage(1).Info.Width);
                    Assert.Equal(DjVuPageType.Photo, document.OpenPage(1).Type);
                }
            }
        }

        [SkippableTheory]
        [InlineData(TiffCompression.LZW)]
        [InlineData(TiffCompression.CCITTFAX4)]
        public void ConvertsBilevelDjVuToTiff(TiffCompression compression) {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("pattern.djvu"))) {
                var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = compression
                });
                using (var output = new MemoryStream()) {
                    converter.ConvertPage(document, 0, output);
                    output.Position = 0;
                    using (TiffReader reader = TiffReader.Create(output, new TiffReaderOptions { LeaveOpen = true, Codecs = TiffDjVuCodecs.CreateRegistry() })) {
                        reader.ReadHeader();
                        TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                        Assert.NotNull(page);
                        using (page) {
                            DjVuPage source = document.OpenPage(0);
                            Assert.Equal(source.Info.Width, page.Width);
                            Assert.Equal(source.Info.Height, page.Height);
                            Assert.Equal(compression, page.Compression!.Value);
                            Assert.Equal(TiffPhotoMetric.WhiteIsZero, page.PhotometricInterpretation!.Value);
                            Assert.Equal(TiffOrientation.TOPLEFT, page.Orientation!.Value);
                            DjVuBitmap bitmap = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                            Assert.Equal(DjVuPixelFormat.BilevelMsb, bitmap.PixelFormat);
                            Assert.Equal(CreatePatternBits(24, 16), bitmap.Data);
                        }
                    }
                }
            }
        }

        [SkippableFact]
        public void PreservesDjVuRotationInTiff() {
            BridgeTestEnvironment.RequireShim();

            DjVuBitmap source = CreateBilevel(24, 16);
            var encoder = new DjVuEncoder(CreateNativeEncoderOptions());
            byte[] djvu = encoder.EncodePage(source, new DjVuEncodeOptions {
                Dpi = 300,
                Lossless = true,
                Rotation = DjVuRotation.Rotate90
            });

            using (var stream = new MemoryStream(djvu))
            using (DjVuDocument document = DjVuDocument.Open(stream))
            using (var output = new MemoryStream()) {
                var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = TiffCompression.LZW,
                    OrientationHandling = DjVuOrientationHandling.Preserve
                });
                converter.ConvertPage(document, 0, output);
                output.Position = 0;
                using (TiffReader reader = TiffReader.Create(output, new TiffReaderOptions {
                    LeaveOpen = true,
                    Codecs = TiffDjVuCodecs.CreateRegistry()
                })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal(TiffOrientation.LEFTBOT, page.Orientation!.Value);
                        Assert.Equal(24, page.Width);
                        Assert.Equal(16, page.Height);
                        DjVuBitmap bitmap = TiffRasterBuilder.Build(
                            page,
                            reader,
                            new TiffToDjVuOptions { OrientationHandling = DjVuOrientationHandling.Preserve },
                            out DjVuRotation rotation);
                        Assert.Equal(DjVuRotation.Rotate90, rotation);
                        Assert.Equal(source.Data, bitmap.Data);
                    }
                }
            }
        }

        [SkippableFact]
        public void PreservesTiffOrientationInDjVu() {
            BridgeTestEnvironment.RequireShim();

            DjVuBitmap source = CreateBilevel(24, 16);
            using (MemoryStream tiff = WriteTiff(source, TiffCompression.LZW, TiffOrientation.RIGHTTOP)) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    EncoderOptions = CreateNativeEncoderOptions(),
                    OrientationHandling = DjVuOrientationHandling.Preserve
                });
                byte[] djvu = converter.ConvertPage(tiff, 0, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });

                using (var stream = new MemoryStream(djvu))
                using (DjVuDocument document = DjVuDocument.Open(stream)) {
                    DjVuPage page = document.OpenPage(0);
                    Assert.Equal(DjVuRotation.Rotate270, page.Info.Rotation);
                    Assert.Equal(24, page.Info.Width);
                    Assert.Equal(16, page.Info.Height);
                    DjVuBitmap raw = document.RenderPage(0, new DjVuRenderOptions {
                        Mode = DjVuRenderMode.MaskOnly,
                        PixelFormat = DjVuPixelFormat.BilevelMsb,
                        Dpi = 300,
                        ApplyInitialRotation = false
                    });
                    Assert.Equal(source.Data, raw.Data);
                }
            }
        }

        [SkippableFact]
        public void ConvertsPhotoDjVuToTiffWithoutPixelDamage() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("photo.djvu"))) {
                DjVuPage source = document.OpenPage(0);
                var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = TiffCompression.ADOBE_DEFLATE,
                    Predictor = true
                });
                using (var output = new MemoryStream()) {
                    converter.ConvertPage(document, 0, output);
                    output.Position = 0;
                    using (TiffReader reader = TiffReader.Create(output, new TiffReaderOptions { LeaveOpen = true, Codecs = TiffDjVuCodecs.CreateRegistry() })) {
                        reader.ReadHeader();
                        TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                        Assert.NotNull(page);
                        using (page) {
                            DjVuBitmap actual = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                            DjVuBitmap expected = document.RenderPage(0, new DjVuRenderOptions {
                                Mode = DjVuRenderMode.Color,
                                PixelFormat = DjVuPixelFormat.Rgb24,
                                Dpi = source.Info.Dpi
                            });
                            Assert.Equal(expected.Width, actual.Width);
                            Assert.Equal(expected.Height, actual.Height);
                            Assert.Equal(expected.Data, actual.Data);
                        }
                    }
                }
            }
        }

        [SkippableFact]
        public void WritesTiffAtBaseOffset() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("pattern.djvu")))
            using (var output = new MemoryStream()) {
                output.Write(new byte[] { 1, 2, 3, 4, 5 }, 0, 5);
                var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = TiffCompression.LZW,
                    BaseOffset = 5
                });
                converter.ConvertPage(document, 0, output);

                using (TiffReader reader = TiffReader.Create(output, new TiffReaderOptions {
                    LeaveOpen = true,
                    BaseOffset = 5
                })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal(24, page.Width);
                        Assert.Equal(16, page.Height);
                    }
                }
            }
        }

        [SkippableFact]
        public void ConvertsIndirectDjVuFileToTiff() {
            BridgeTestEnvironment.Require();

            using (var output = new MemoryStream()) {
                new DjVuToTiffConverter(new DjVuToTiffOptions { Compression = TiffCompression.LZW })
                    .ConvertFile(BridgeTestEnvironment.Asset(Path.Combine("indirect", "document.djvu")), output);
                output.Position = 0;
                Assert.Equal(2, CountPages(output));
            }
        }

        [SkippableFact]
        public void CreatesIndirectDjVuFromMultipageTiff() {
            BridgeTestEnvironment.RequireShim();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-djvu-bridge-" + Guid.NewGuid().ToString("N"));
            try {
                using (MemoryStream tiff = WriteMultipageTiff()) {
                    var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                        EncoderOptions = CreateNativeEncoderOptions()
                    });
                    DjVuIndirectDocumentResult result = converter.ConvertDocument(
                        directory,
                        "index.djvu",
                        tiff,
                        new DjVuEncodeOptions { Dpi = 300, Lossless = true });

                    Assert.True(File.Exists(result.DocumentPath));
                    Assert.Equal(2, result.AssociatedFiles.Count);
                    foreach (string file in result.AssociatedFiles) {
                        Assert.True(File.Exists(file));
                    }
                }
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [Fact]
        public void RejectsUnsafeIndirectDocumentName() {
            using (MemoryStream tiff = WriteMultipageTiff()) {
                var converter = new TiffToDjVuConverter();
                Assert.Throws<ArgumentException>(() => converter.ConvertDocument(
                    Path.GetTempPath(),
                    @"..\index.djvu",
                    tiff));
            }
        }

        [SkippableFact]
        public void ConvertsPhotoDjVuToGreyTiff() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("photo.djvu")))
            using (var output = new MemoryStream()) {
                DjVuPage source = document.OpenPage(0);
                var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                    PixelFormat = DjVuTiffPixelFormat.Grey8,
                    Compression = TiffCompression.LZW
                });
                converter.ConvertPage(document, 0, output);
                output.Position = 0;
                using (TiffReader reader = TiffReader.Create(output, new TiffReaderOptions { LeaveOpen = true, Codecs = TiffDjVuCodecs.CreateRegistry() })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal(TiffPhotoMetric.BlackIsZero, page.PhotometricInterpretation!.Value);
                        Assert.Equal(8, page.BitsPerSample[0]);
                        DjVuBitmap actual = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        DjVuBitmap expected = document.RenderPage(0, new DjVuRenderOptions {
                            Mode = DjVuRenderMode.Color,
                            PixelFormat = DjVuPixelFormat.Grey8,
                            Dpi = source.Info.Dpi
                        });
                        Assert.Equal(expected.Data, actual.Data);
                    }
                }
            }
        }

        [SkippableFact]
        public void ConvertsMultipageDjVuToMultipageTiff() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("bundled.djvu"))) {
                var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = TiffCompression.LZW
                });
                using (var output = new MemoryStream()) {
                    converter.ConvertDocument(document, output);
                    output.Position = 0;
                    Assert.Equal(document.PageCount, CountPages(output));
                }
            }
        }

        private static void DeleteDirectoryWithRetry(string directory) {
            for (int attempt = 0; attempt < 20; attempt++) {
                try {
                    if (Directory.Exists(directory)) {
                        Directory.Delete(directory, true);
                    }
                    return;
                } catch (IOException) when (attempt < 19) {
                    System.Threading.Thread.Sleep(50);
                } catch (UnauthorizedAccessException) when (attempt < 19) {
                    System.Threading.Thread.Sleep(50);
                }
            }
        }

        private static int CountPages(Stream stream) {
            using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions { LeaveOpen = true, Codecs = TiffDjVuCodecs.CreateRegistry() })) {
                reader.ReadHeader();
                int count = 0;
                while (true) {
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    if (page == null) {
                        return count;
                    }
                    using (page) {
                        count++;
                    }
                }
            }
        }

        private static MemoryStream WriteMultipageTiff() {
            var stream = new MemoryStream();
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions { LeaveOpen = true })) {
                TiffHandle owner = writer.WriteHeader();
                var options = new DjVuToTiffOptions { Compression = TiffCompression.LZW };
                owner = TiffPageWriter.WritePage(writer, owner, CreateBilevel(11, 5), options, 0, 2);
                TiffPageWriter.WritePage(writer, owner, CreateRgb(13, 6), options, 1, 2);
                writer.Flush();
            }
            stream.Position = 0;
            return stream;
        }

        private static MemoryStream WriteTiff(
            DjVuBitmap bitmap,
            TiffCompression compression,
            TiffOrientation orientation = TiffOrientation.TOPLEFT) {
            var stream = new MemoryStream();
            var options = new DjVuToTiffOptions {
                Compression = compression,
                Predictor = true
            };
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions {
                LeaveOpen = true,
                Codecs = options.Codecs
            })) {
                TiffHandle owner = writer.WriteHeader();
                TiffPageWriter.WritePage(
                    writer,
                    owner,
                    bitmap,
                    options,
                    0,
                    1,
                    orientation);
                writer.Flush();
            }
            stream.Position = 0;
            return stream;
        }

        private static DjVuEncoderOptions CreateNativeEncoderOptions() {
            return new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            };
        }

        private static DjVuBitmap CreateBilevel(int width, int height) {
            int stride = DjVuBitmap.GetStride(width, DjVuPixelFormat.BilevelMsb);
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    if ((x / 4 + y / 3) % 2 == 0) {
                        data[y * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }
            return new DjVuBitmap(width, height, stride, DjVuPixelFormat.BilevelMsb, data, 300);
        }

        private static byte[] CreatePatternBits(int width, int height) {
            int stride = (width + 7) / 8;
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    bool black = x == 2 || y == 4 || x - y == 5 && x < 21;
                    if (black) {
                        data[y * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }
            return data;
        }

        private static DjVuBitmap CreateGray(int width, int height) {
            var data = new byte[width * height];
            for (int i = 0; i < data.Length; i++) {
                data[i] = (byte)(i * 29);
            }
            return new DjVuBitmap(width, height, width, DjVuPixelFormat.Grey8, data, 300);
        }

        private static DjVuBitmap CreateRgb(int width, int height) {
            var data = new byte[width * height * 3];
            for (int i = 0; i < data.Length; i++) {
                data[i] = (byte)(i * 23);
            }
            return new DjVuBitmap(width, height, width * 3, DjVuPixelFormat.Rgb24, data, 300);
        }
    }
}

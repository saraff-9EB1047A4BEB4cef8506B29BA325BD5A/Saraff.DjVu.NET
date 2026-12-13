// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class TiffRoundTripTests {

        [Theory]
        [InlineData(TiffCompression.NONE, 0u)]
        [InlineData(TiffCompression.PACKBITS, 3u)]
        [InlineData(TiffCompression.CCITTRLE, 0u)]
        [InlineData(TiffCompression.CCITTRLEW, 3u)]
        [InlineData(TiffCompression.CCITTFAX3, 0u)]
        [InlineData(TiffCompression.CCITTFAX3, 3u)]
        [InlineData(TiffCompression.CCITTFAX4, 0u)]
        [InlineData(TiffCompression.CCITTFAX4, 3u)]
        [InlineData(TiffCompression.LZW, 0u)]
        [InlineData(TiffCompression.ADOBE_DEFLATE, 3u)]
        [InlineData(TiffCompression.DEFLATE, 0u)]
        public void RoundTripsBilevel(TiffCompression compression, uint rowsPerStrip) {
            DjVuBitmap source = CreateBilevel(37, 19);
            using (var stream = WriteTiff(source, compression, rowsPerStrip)) {
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions { LeaveOpen = true, Codecs = TiffDjVuCodecs.CreateRegistry() })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal(37, page.Width);
                        Assert.Equal(19, page.Height);
                        Assert.Equal(compression, page.Compression!.Value);
                        Assert.Equal(TiffPhotoMetric.WhiteIsZero, page.PhotometricInterpretation!.Value);
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        Assert.Equal(source.Width, result.Width);
                        Assert.Equal(source.Height, result.Height);
                        Assert.Equal(DjVuPixelFormat.BilevelMsb, result.PixelFormat);
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        [Fact]
        public void RoundTripsCcittG3TwoDimensionalWithFillBits() {
            DjVuBitmap source = CreateBilevel(37, 19);
            using (var stream = WriteTiff(
                source,
                TiffCompression.CCITTFAX3,
                3,
                false,
                TiffGroup4Options._2DENCODING | TiffGroup4Options.FILLBITS)) {
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                    LeaveOpen = true,
                    Codecs = TiffDjVuCodecs.CreateRegistry()
                })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal(
                            TiffGroup4Options._2DENCODING | TiffGroup4Options.FILLBITS,
                            page.T4Options!.Value);
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        [Fact]
        public void RoundTripsGrayWithPredictorAndStrips() {
            DjVuBitmap source = CreateGray(31, 11);
            using (var stream = WriteTiff(source, TiffCompression.LZW, 4)) {
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions { LeaveOpen = true, Codecs = TiffDjVuCodecs.CreateRegistry() })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal(TiffPredictor.HORIZONTAL, (TiffPredictor)(page.Predictor ?? 1));
                        Assert.Equal(4L, page.RowsPerStrip!.Value);
                        Assert.Equal(300L, TiffDirectoryReader.ToInt64(page.XResolution!.Value));
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        Assert.Equal(DjVuPixelFormat.Grey8, result.PixelFormat);
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        [Fact]
        public void RoundTripsRgbWithDeflate() {
            DjVuBitmap source = CreateRgb(13, 7);
            using (var stream = WriteTiff(source, TiffCompression.ADOBE_DEFLATE, 3)) {
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions { LeaveOpen = true, Codecs = TiffDjVuCodecs.CreateRegistry() })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal(TiffPhotoMetric.RGB, page.PhotometricInterpretation!.Value);
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        Assert.Equal(DjVuPixelFormat.Rgb24, result.PixelFormat);
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        [Theory]
        [InlineData(TiffCompression.NONE)]
        [InlineData(TiffCompression.LZW)]
        [InlineData(TiffCompression.ADOBE_DEFLATE)]
        public void RoundTripsBilevelTiles(TiffCompression compression) {
            DjVuBitmap source = CreateBilevel(37, 19);
            using (var stream = WriteTiledTiff(source, compression, 8, 4)) {
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                    LeaveOpen = true,
                    Codecs = TiffDjVuCodecs.CreateRegistry()
                })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.True(page.HasTiles);
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        [Fact]
        public void RoundTripsGrayTiles() {
            DjVuBitmap source = CreateGray(31, 11);
            using (var stream = WriteTiledTiff(source, TiffCompression.LZW, 16, 8)) {
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                    LeaveOpen = true,
                    Codecs = TiffDjVuCodecs.CreateRegistry()
                })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        [Fact]
        public void RoundTripsRgbTiles() {
            DjVuBitmap source = CreateRgb(13, 7);
            using (var stream = WriteTiledTiff(source, TiffCompression.ADOBE_DEFLATE, 8, 4)) {
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                    LeaveOpen = true,
                    Codecs = TiffDjVuCodecs.CreateRegistry()
                })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        [Theory]
        [InlineData(TiffCompression.NONE, 0u)]
        [InlineData(TiffCompression.LZW, 3u)]
        [InlineData(TiffCompression.ADOBE_DEFLATE, 4u)]
        public void RoundTripsPlanarRgb(TiffCompression compression, uint rowsPerStrip) {
            DjVuBitmap source = CreateRgb(13, 7);
            using (var stream = WriteTiff(source, compression, rowsPerStrip, false, 0, true)) {
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                    LeaveOpen = true,
                    Codecs = TiffDjVuCodecs.CreateRegistry()
                })) {
                    reader.ReadHeader();
                    var options = new TiffToDjVuOptions { AllowSeparatePlanes = true };
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, options);
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal(TiffPlanarConfig.SEPARATE, page.PlanarConfiguration!.Value);
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, options);
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        [Fact]
        public void RoundTripsBigEndianRgb() {
            DjVuBitmap source = CreateRgb(17, 5);
            using (var stream = WriteTiff(source, TiffCompression.LZW, 0, true)) {
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions { LeaveOpen = true, Codecs = TiffDjVuCodecs.CreateRegistry() })) {
                    reader.ReadHeader();
                    Assert.Equal(TiffByteOrder.BigEndian, reader.ByteOrder);
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        [Fact]
        public void RoundTripsCcittG4WithLsbFillOrder() {
            DjVuBitmap source = CreateBilevel(37, 19);
            var lsb = new byte[source.Data.Length];
            for (int i = 0; i < lsb.Length; i++) {
                lsb[i] = ReverseBits(source.Data[i]);
            }

            var options = new DjVuToTiffOptions { Compression = TiffCompression.CCITTFAX4 };
            var codecs = options.Codecs;
            using (var stream = new MemoryStream()) {
                using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions {
                    LeaveOpen = true,
                    Codecs = codecs
                })) {
                    TiffHandle header = writer.WriteHeader();
                    var context = new TiffCodecContext(
                        TiffByteOrder.LittleEndian,
                        new Dictionary<TiffTags, object> {
                            [TiffTags.ImageWidth] = 37,
                            [TiffTags.ImageLength] = 19,
                            [TiffTags.BitsPerSample] = new[] { 1 },
                            [TiffTags.SamplesPerPixel] = 1,
                            [TiffTags.PlanarConfiguration] = 1,
                            [TiffTags.RowsPerStrip] = 19,
                            [TiffTags.FillOrder] = TiffFillOrder.LSB2MSB
                        },
                        0,
                        new TiffCodecBlockInfo(19, 0));
                    long start = writer.BaseStream.Position;
                    TiffHandle data = writer.WriteData(lsb, TiffCompression.CCITTFAX4, context);
                    long end = writer.BaseStream.Position;
                    writer.WriteImageFileDirectory(header, new Collection<ITag> {
                        Tag<uint>.Create(TiffTags.ImageWidth, 37),
                        Tag<uint>.Create(TiffTags.ImageLength, 19),
                        Tag<ushort>.Create(TiffTags.BitsPerSample, 1),
                        Tag<TiffCompression>.Create(TiffTags.Compression, TiffCompression.CCITTFAX4),
                        Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, TiffPhotoMetric.WhiteIsZero),
                        Tag<TiffHandle>.Create(TiffTags.StripOffsets, data),
                        Tag<ushort>.Create(TiffTags.SamplesPerPixel, 1),
                        Tag<uint>.Create(TiffTags.RowsPerStrip, 19),
                        Tag<uint>.Create(TiffTags.StripByteCounts, (uint)(end - start)),
                        Tag<TiffFillOrder>.Create(TiffTags.FillOrder, TiffFillOrder.LSB2MSB),
                        Tag<TiffRational>.Create(TiffTags.XResolution, new TiffRational(300, 1)),
                        Tag<TiffRational>.Create(TiffTags.YResolution, new TiffRational(300, 1)),
                        Tag<TiffResolutionUnit>.Create(TiffTags.ResolutionUnit, TiffResolutionUnit.INCH)
                    });
                    writer.Flush();
                }

                stream.Position = 0;
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                    LeaveOpen = true,
                    Codecs = codecs
                })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal(TiffFillOrder.LSB2MSB, page.FillOrder!.Value);
                        DjVuBitmap result = TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                        Assert.Equal(source.Data, result.Data);
                    }
                }
            }
        }

        private static byte ReverseBits(byte value) {
            value = (byte)(((value & 0xF0) >> 4) | ((value & 0x0F) << 4));
            value = (byte)(((value & 0xCC) >> 2) | ((value & 0x33) << 2));
            return (byte)(((value & 0xAA) >> 1) | ((value & 0x55) << 1));
        }

        [Fact]
        public void WritesMultiplePages() {
            DjVuBitmap first = CreateBilevel(9, 5);
            DjVuBitmap second = CreateBilevel(11, 6);
            using (var stream = new MemoryStream()) {
                using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions { LeaveOpen = true })) {
                    TiffHandle owner = writer.WriteHeader();
                    var options = new DjVuToTiffOptions { Compression = TiffCompression.LZW };
                    owner = TiffPageWriter.WritePage(writer, owner, first, options, 0, 2);
                    TiffPageWriter.WritePage(writer, owner, second, options, 1, 2);
                    writer.Flush();
                }

                stream.Position = 0;
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions { LeaveOpen = true, Codecs = TiffDjVuCodecs.CreateRegistry() })) {
                    reader.ReadHeader();
                    int count = 0;
                    while (true) {
                        TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                        if (page == null) {
                            break;
                        }
                        using (page) {
                            count++;
                        }
                    }
                    Assert.Equal(2, count);
                }
            }
        }

        private static MemoryStream WriteTiledTiff(
            DjVuBitmap bitmap,
            TiffCompression compression,
            uint tileWidth,
            uint tileLength) {

            var stream = new MemoryStream();
            var options = new DjVuToTiffOptions {
                Compression = compression,
                Layout = TiffOutputLayout.Tiles,
                TileWidth = tileWidth,
                TileLength = tileLength,
                Predictor = true
            };
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions {
                LeaveOpen = true,
                Codecs = options.Codecs
            })) {
                TiffHandle owner = writer.WriteHeader();
                TiffPageWriter.WritePage(writer, owner, bitmap, options, 0, 1);
                writer.Flush();
            }
            stream.Position = 0;
            return stream;
        }

        private static MemoryStream WriteTiff(
            DjVuBitmap bitmap,
            TiffCompression compression,
            uint rowsPerStrip,
            bool bigEndian = false,
            TiffGroup4Options t4Options = 0,
            bool planar = false) {

            var stream = new MemoryStream();
            var options = new DjVuToTiffOptions {
                Compression = compression,
                RowsPerStrip = rowsPerStrip,
                Predictor = true,
                T4Options = t4Options,
                PlanarConfiguration = planar ? TiffPlanarConfig.SEPARATE : TiffPlanarConfig.CONTIG
            };
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions {
                LeaveOpen = true,
                ByteOrder = bigEndian ? TiffByteOrder.BigEndian : TiffByteOrder.LittleEndian,
                Codecs = options.Codecs
            })) {
                TiffHandle owner = writer.WriteHeader();
                TiffPageWriter.WritePage(
                    writer,
                    owner,
                    bitmap,
                    options,
                    0,
                    1);
                writer.Flush();
            }
            stream.Position = 0;
            return stream;
        }

        private static DjVuBitmap CreateBilevel(int width, int height) {
            int stride = DjVuBitmap.GetStride(width, DjVuPixelFormat.BilevelMsb);
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    if ((x / 3 + y / 2) % 3 == 0) {
                        data[y * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }
            return new DjVuBitmap(width, height, stride, DjVuPixelFormat.BilevelMsb, data, 300);
        }

        private static DjVuBitmap CreateGray(int width, int height) {
            var data = new byte[width * height];
            for (int i = 0; i < data.Length; i++) {
                data[i] = (byte)(i * 37);
            }
            return new DjVuBitmap(width, height, width, DjVuPixelFormat.Grey8, data, 300);
        }

        private static DjVuBitmap CreateRgb(int width, int height) {
            var data = new byte[width * height * 3];
            for (int i = 0; i < data.Length; i++) {
                data[i] = (byte)(i * 19);
            }
            return new DjVuBitmap(width, height, width * 3, DjVuPixelFormat.Rgb24, data, 300);
        }
    }
}

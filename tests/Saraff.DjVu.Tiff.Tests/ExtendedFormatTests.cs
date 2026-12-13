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

    public sealed class ExtendedFormatTests {

        [Fact]
        public void Reads16BitGray() {
            var data = new byte[] {
                0x00, 0x00, 0x00, 0x80,
                0xFF, 0xFF, 0x34, 0x12
            };
            using (MemoryStream tiff = WriteRaw(
                data,
                2,
                2,
                new[] { 16 },
                1,
                TiffPhotoMetric.BlackIsZero,
                TiffSampleFormat.UINT)) {
                DjVuBitmap bitmap = ReadBitmap(tiff);
                Assert.Equal(DjVuPixelFormat.Grey8, bitmap.PixelFormat);
                Assert.Equal(new byte[] { 0, 128, 255, 18 }, bitmap.Data);
            }
        }

        [Fact]
        public void ReadsBigEndian16BitGray() {
            var data = new byte[] {
                0x00, 0x00, 0x80, 0x00,
                0xFF, 0xFF, 0x12, 0x34
            };
            using (MemoryStream tiff = WriteRaw(
                data,
                2,
                2,
                new[] { 16 },
                1,
                TiffPhotoMetric.BlackIsZero,
                TiffSampleFormat.UINT,
                null,
                true)) {
                DjVuBitmap bitmap = ReadBitmap(tiff);
                Assert.Equal(new byte[] { 0, 128, 255, 18 }, bitmap.Data);
            }
        }

        [Fact]
        public void Reads16BitRgb() {
            var data = new byte[] {
                0x00, 0x00, 0x00, 0x80, 0xFF, 0xFF,
                0x34, 0x12, 0x78, 0x56, 0xBC, 0x9A
            };
            using (MemoryStream tiff = WriteRaw(
                data,
                2,
                1,
                new[] { 16, 16, 16 },
                3,
                TiffPhotoMetric.RGB,
                TiffSampleFormat.UINT)) {
                DjVuBitmap bitmap = ReadBitmap(tiff);
                Assert.Equal(DjVuPixelFormat.Rgb24, bitmap.PixelFormat);
                Assert.Equal(new byte[] { 0, 128, 255, 18, 86, 154 }, bitmap.Data);
            }
        }

        [Fact]
        public void ReadsPalette4Bit() {
            var colorMap = BuildColorMap(4);
            var data = new byte[] { 0x01, 0x23 };
            using (MemoryStream tiff = WriteRaw(
                data,
                4,
                1,
                new[] { 4 },
                1,
                TiffPhotoMetric.Palette,
                TiffSampleFormat.UINT,
                colorMap)) {
                DjVuBitmap bitmap = ReadBitmap(tiff);
                Assert.Equal(DjVuPixelFormat.Rgb24, bitmap.PixelFormat);
                Assert.Equal(12, bitmap.Data.Length);
                Assert.Equal((byte)(colorMap[0] >> 8), bitmap.Data[0]);
                Assert.Equal((byte)(colorMap[16 + 1] >> 8), bitmap.Data[4]);
                Assert.Equal((byte)(colorMap[32 + 2] >> 8), bitmap.Data[8]);
                Assert.Equal((byte)(colorMap[3] >> 8), bitmap.Data[9]);
            }
        }

        [Fact]
        public void ReadsPalette8Bit() {
            var colorMap = BuildColorMap(8);
            var data = new byte[] { 0, 1, 2, 3 };
            using (MemoryStream tiff = WriteRaw(
                data,
                4,
                1,
                new[] { 8 },
                1,
                TiffPhotoMetric.Palette,
                TiffSampleFormat.UINT,
                colorMap)) {
                DjVuBitmap bitmap = ReadBitmap(tiff);
                Assert.Equal(DjVuPixelFormat.Rgb24, bitmap.PixelFormat);
                Assert.Equal((byte)(colorMap[2] >> 8), bitmap.Data[6]);
                Assert.Equal((byte)(colorMap[256 + 2] >> 8), bitmap.Data[7]);
                Assert.Equal((byte)(colorMap[512 + 2] >> 8), bitmap.Data[8]);
            }
        }

        [Fact]
        public void ReadsCmyk() {
            var data = new byte[] {
                0, 0, 0, 0,
                255, 0, 0, 0
            };
            using (MemoryStream tiff = WriteRaw(
                data,
                2,
                1,
                new[] { 8, 8, 8, 8 },
                4,
                TiffPhotoMetric.SEPARATED,
                TiffSampleFormat.UINT)) {
                DjVuBitmap bitmap = ReadBitmap(tiff);
                Assert.Equal(new byte[] { 255, 255, 255, 0, 255, 255 }, bitmap.Data);
            }
        }

        [Fact]
        public void ReadsYCbCr() {
            var data = new byte[] {
                128, 128, 128,
                255, 128, 128
            };
            using (MemoryStream tiff = WriteRaw(
                data,
                2,
                1,
                new[] { 8, 8, 8 },
                3,
                TiffPhotoMetric.YCbCr,
                TiffSampleFormat.UINT)) {
                DjVuBitmap bitmap = ReadBitmap(tiff);
                Assert.Equal(new byte[] { 128, 128, 128, 255, 255, 255 }, bitmap.Data);
            }
        }

        [Fact]
        public void ReadsRgbaAndDropsAlpha() {
            var data = new byte[] {
                10, 20, 30, 40,
                50, 60, 70, 80
            };
            using (MemoryStream tiff = WriteRaw(
                data,
                2,
                1,
                new[] { 8, 8, 8, 8 },
                4,
                TiffPhotoMetric.RGB,
                TiffSampleFormat.UINT)) {
                DjVuBitmap bitmap = ReadBitmap(tiff);
                Assert.Equal(new byte[] { 10, 20, 30, 50, 60, 70 }, bitmap.Data);
            }
        }

        private static DjVuBitmap ReadBitmap(MemoryStream stream) {
            stream.Position = 0;
            using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                LeaveOpen = true,
                Codecs = TiffDjVuCodecs.CreateRegistry()
            })) {
                reader.ReadHeader();
                TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                Assert.NotNull(page);
                using (page) {
                    return TiffRasterBuilder.Build(page, reader, new TiffToDjVuOptions());
                }
            }
        }

        private static int[] BuildColorMap(int bits) {
            int colors = 1 << bits;
            var map = new int[colors * 3];
            for (int i = 0; i < colors; i++) {
                map[i] = i * 0x1111;
                map[colors + i] = 0x2000 + i;
                map[colors * 2 + i] = 0x3000 + i;
            }
            return map;
        }

        private static MemoryStream WriteRaw(
            byte[] data,
            int width,
            int height,
            int[] bits,
            int samples,
            TiffPhotoMetric photometric,
            TiffSampleFormat sampleFormat,
            int[]? colorMap = null,
            bool bigEndian = false) {

            var stream = new MemoryStream();
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions {
                LeaveOpen = true,
                ByteOrder = bigEndian ? TiffByteOrder.BigEndian : TiffByteOrder.LittleEndian
            })) {
                TiffHandle header = writer.WriteHeader();
                TiffHandle payload = writer.WriteData(data);
                var tags = new Collection<ITag> {
                    Tag<uint>.Create(TiffTags.ImageWidth, (uint)width),
                    Tag<uint>.Create(TiffTags.ImageLength, (uint)height),
                    Tag<ushort>.Create(TiffTags.Compression, (ushort)TiffCompression.NONE),
                    Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, photometric),
                    Tag<TiffHandle>.Create(TiffTags.StripOffsets, payload),
                    Tag<ushort>.Create(TiffTags.SamplesPerPixel, (ushort)samples),
                    Tag<uint>.Create(TiffTags.RowsPerStrip, (uint)height),
                    Tag<uint>.Create(TiffTags.StripByteCounts, (uint)data.Length),
                    Tag<TiffSampleFormat>.Create(TiffTags.SampleFormat, sampleFormat)
                };
                if (bits.Length == 1) {
                    tags.Add(Tag<ushort>.Create(TiffTags.BitsPerSample, (ushort)bits[0]));
                } else {
                    var values = new ushort[bits.Length];
                    for (int i = 0; i < bits.Length; i++) {
                        values[i] = (ushort)bits[i];
                    }
                    tags.Add(Tag<ushort>.Create(TiffTags.BitsPerSample, values));
                }
                if (colorMap != null) {
                    var values = new ushort[colorMap.Length];
                    for (int i = 0; i < colorMap.Length; i++) {
                        values[i] = (ushort)colorMap[i];
                    }
                    tags.Add(Tag<ushort>.Create(TiffTags.ColorMap, values));
                }
                writer.WriteImageFileDirectory(header, tags);
                writer.Flush();
            }
            stream.Position = 0;
            return stream;
        }
    }
}

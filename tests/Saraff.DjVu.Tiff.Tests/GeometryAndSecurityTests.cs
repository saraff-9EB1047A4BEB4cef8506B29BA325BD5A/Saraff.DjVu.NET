// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.ObjectModel;
using System.IO;
using Saraff.DjVu;
using Saraff.DjVu.Native;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class GeometryAndSecurityTests {

        [Theory]
        [InlineData(1, new[] { 1, 2, 3, 4, 5, 6 })]
        [InlineData(2, new[] { 3, 2, 1, 6, 5, 4 })]
        [InlineData(3, new[] { 6, 5, 4, 3, 2, 1 })]
        [InlineData(4, new[] { 4, 5, 6, 1, 2, 3 })]
        [InlineData(5, new[] { 1, 4, 2, 5, 3, 6 })]
        [InlineData(6, new[] { 4, 1, 5, 2, 6, 3 })]
        [InlineData(7, new[] { 6, 3, 5, 2, 4, 1 })]
        [InlineData(8, new[] { 3, 6, 2, 5, 1, 4 })]
        public void AppliesTiffOrientation(int orientation, int[] expected) {
            var source = new DjVuBitmap(3, 2, 3, DjVuPixelFormat.Grey8, new byte[] { 1, 2, 3, 4, 5, 6 }, 300);
            DjVuBitmap result = OrientationTransform.Apply(source, (TiffOrientation)orientation, true);
            Assert.Equal(Array.ConvertAll(expected, value => (byte)value), result.Data);
            Assert.Equal(orientation >= 5 ? 2 : 3, result.Width);
            Assert.Equal(orientation >= 5 ? 3 : 2, result.Height);
        }

        [Fact]
        public void InvertsBlackIsZeroBilevel() {
            byte[] sourceBits = { 0x80, 0x00, 0x00, 0x00 };
            using (MemoryStream tiff = WriteRawBilevel(
                sourceBits,
                TiffPhotoMetric.BlackIsZero,
                new TiffRational(300, 1),
                new TiffRational(300, 1),
                TiffResolutionUnit.INCH)) {
                DjVuBitmap bitmap = ReadBitmap(tiff, new TiffToDjVuOptions());
                Assert.Equal(new byte[] { 0x7F, 0x80, 0xFF, 0x80 }, bitmap.Data);
            }
        }

        [Fact]
        public void HonorsNeverInvertBilevel() {
            byte[] sourceBits = { 0x80, 0x00, 0x00, 0x00 };
            using (MemoryStream tiff = WriteRawBilevel(
                sourceBits,
                TiffPhotoMetric.BlackIsZero,
                new TiffRational(300, 1),
                new TiffRational(300, 1),
                TiffResolutionUnit.INCH)) {
                DjVuBitmap bitmap = ReadBitmap(tiff, new TiffToDjVuOptions {
                    InvertBilevel = BilevelInversionMode.Never
                });
                Assert.Equal(sourceBits, bitmap.Data);
            }
        }

        [Fact]
        public void InvertsWhiteIsZeroGrayRegardlessOfBilevelMode() {
            byte[] source = { 0, 127, 255, 10, 200, 30 };
            using (MemoryStream tiff = WriteRaw(
                source,
                3,
                2,
                8,
                1,
                TiffPhotoMetric.WhiteIsZero)) {
                DjVuBitmap bitmap = ReadBitmap(tiff, new TiffToDjVuOptions {
                    InvertBilevel = BilevelInversionMode.Never
                });
                Assert.Equal(new byte[] { 255, 128, 0, 245, 55, 225 }, bitmap.Data);
            }
        }

        [Fact]
        public void DoesNotInvertBlackIsZeroGrayRegardlessOfBilevelMode() {
            byte[] source = { 0, 127, 255, 10, 200, 30 };
            using (MemoryStream tiff = WriteRaw(
                source,
                3,
                2,
                8,
                1,
                TiffPhotoMetric.BlackIsZero)) {
                DjVuBitmap bitmap = ReadBitmap(tiff, new TiffToDjVuOptions {
                    InvertBilevel = BilevelInversionMode.Force
                });
                Assert.Equal(source, bitmap.Data);
            }
        }

        [Fact]
        public void RejectsTilesWhenAllowTilesIsDisabled() {
            using (MemoryStream tiff = WriteRawTiled(
                new byte[16],
                4,
                4,
                8,
                1,
                TiffPhotoMetric.BlackIsZero,
                4,
                4)) {
                Assert.Throws<NotSupportedException>(
                    () => ReadBitmap(tiff, new TiffToDjVuOptions { AllowTiles = false }));
            }
        }

        [Fact]
        public void RejectsPathologicalTileDimension() {
            using (MemoryStream tiff = WriteRawTiled(
                new byte[16],
                4,
                4,
                8,
                1,
                TiffPhotoMetric.BlackIsZero,
                1_048_577,
                4)) {
                Assert.Throws<DjVuLimitExceededException>(
                    () => ReadBitmap(tiff, new TiffToDjVuOptions()));
            }
        }

        [Fact]
        public void RejectsSubsampledYCbCr() {
            using (MemoryStream tiff = WriteRaw(
                new byte[24],
                4,
                2,
                8,
                3,
                TiffPhotoMetric.YCbCr,
                tags => tags.Add(Tag<ushort>.Create(TiffTags.YCbCrSubSampling, new ushort[] { 2, 2 })))) {
                Assert.Throws<NotSupportedException>(
                    () => ReadBitmap(tiff, new TiffToDjVuOptions()));
            }
        }

        [Fact]
        public void RejectsNonCmykInkSet() {
            using (MemoryStream tiff = WriteRaw(
                new byte[32],
                4,
                2,
                8,
                4,
                TiffPhotoMetric.SEPARATED,
                tags => tags.Add(Tag<TiffInkSet>.Create(TiffTags.InkSet, TiffInkSet.MULTIINK)))) {
                Assert.Throws<NotSupportedException>(
                    () => ReadBitmap(tiff, new TiffToDjVuOptions()));
            }
        }

        [Fact]
        public void ConvertsCentimeterResolutionToDpi() {
            byte[] sourceBits = { 0x80, 0x00, 0x00, 0x00 };
            using (MemoryStream tiff = WriteRawBilevel(
                sourceBits,
                TiffPhotoMetric.WhiteIsZero,
                new TiffRational(100, 1),
                new TiffRational(100, 1),
                TiffResolutionUnit.CENTIMETER)) {
                DjVuBitmap bitmap = ReadBitmap(tiff, new TiffToDjVuOptions { DpiSelection = TiffDpiSelection.Max });
                Assert.Equal(254, bitmap.Dpi);
            }
        }

        [Theory]
        [InlineData("../page.djvu")]
        [InlineData("..\\page.djvu")]
        [InlineData("/page.djvu")]
        [InlineData("C:\\page.djvu")]
        [InlineData("CON")]
        public void RejectsUnsafeRelativeNames(string name) {
            Assert.Throws<ArgumentException>(() => IndirectPathPolicy.ValidateRelativeName(name));
        }

        [Fact]
        public void ResolvesSafeNameInsideBaseDirectory() {
            string baseDirectory = Path.Combine(Path.GetTempPath(), "saraff-djvu-bridge");
            string path = IndirectPathPolicy.ResolveWithin(baseDirectory, "page.djvu");
            Assert.StartsWith(Path.GetFullPath(baseDirectory), path, StringComparison.OrdinalIgnoreCase);
        }

        [SkippableFact]
        public void RejectsPathTraversalInIndirectInclude() {
            BridgeTestEnvironment.RequireShim();
            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-djvu-bridge-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try {
                string index = Path.Combine(directory, "document.djvu");
                string page = Path.Combine(directory, "page0001.djvu");
                File.WriteAllBytes(index, CreateDjvuIndex());
                File.WriteAllBytes(page, CreateDjvuPageWithInclude("../evil.djvu"));

                Assert.Throws<ArgumentException>(() => IndirectPathPolicy.ValidateIndirectDocument(
                    index,
                    new DjVuToTiffOptions()));
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [Fact]
        public void RejectsIndirectDocumentOutsideConfiguredRoot() {
            string path = BridgeTestEnvironment.Asset(Path.Combine("indirect", "document.djvu"));
            string root = Path.Combine(
                Path.GetTempPath(),
                "saraff-djvu-bridge-root-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try {
                var converter = new DjVuToTiffConverter();
                using (var output = new MemoryStream()) {
                    Assert.Throws<ArgumentException>(() => converter.ConvertFile(
                        path,
                        output,
                        new DjVuToTiffOptions { IndirectRoot = root }));
                }
            } finally {
                Directory.Delete(root, true);
            }
        }

        private static byte[] CreateDjvuIndex() {
            byte[] directory = new NativeDjVuEncoderBackend().EncodeDirm(new[] { 1 }, false, "page");
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVm);
                    writer.WriteChunk(DjVuChunkIds.Dirm, directory);
                    writer.Complete();
                }
                return stream.ToArray();
            }
        }

        private static byte[] CreateDjvuPageWithInclude(string name) {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(
                        DjVuChunkIds.Incl,
                        System.Text.Encoding.ASCII.GetBytes(name + "\0"));
                    writer.Complete();
                }
                return stream.ToArray();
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

        private static DjVuBitmap ReadBitmap(MemoryStream stream, TiffToDjVuOptions options) {
            stream.Position = 0;
            using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions { LeaveOpen = true })) {
                reader.ReadHeader();
                TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, options);
                Assert.NotNull(page);
                using (page) {
                    return TiffRasterBuilder.Build(page, reader, options);
                }
            }
        }

        private static MemoryStream WriteRaw(
            byte[] payload,
            uint width,
            uint height,
            ushort bitsPerSample,
            ushort samplesPerPixel,
            TiffPhotoMetric photometric,
            Action<Collection<ITag>>? configure = null) {

            var stream = new MemoryStream();
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions { LeaveOpen = true })) {
                TiffHandle header = writer.WriteHeader();
                TiffHandle data = writer.WriteData(payload);
                var tags = new Collection<ITag> {
                    Tag<uint>.Create(TiffTags.ImageWidth, width),
                    Tag<uint>.Create(TiffTags.ImageLength, height),
                    Tag<ushort>.Create(TiffTags.BitsPerSample, bitsPerSample),
                    Tag<TiffCompression>.Create(TiffTags.Compression, TiffCompression.NONE),
                    Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, photometric),
                    Tag<TiffHandle>.Create(TiffTags.StripOffsets, data),
                    Tag<ushort>.Create(TiffTags.SamplesPerPixel, samplesPerPixel),
                    Tag<uint>.Create(TiffTags.RowsPerStrip, height),
                    Tag<uint>.Create(TiffTags.StripByteCounts, (uint)payload.Length)
                };
                configure?.Invoke(tags);
                writer.WriteImageFileDirectory(header, tags);
                writer.Flush();
            }
            stream.Position = 0;
            return stream;
        }

        private static MemoryStream WriteRawTiled(
            byte[] payload,
            uint width,
            uint height,
            ushort bitsPerSample,
            ushort samplesPerPixel,
            TiffPhotoMetric photometric,
            uint tileWidth,
            uint tileLength) {

            var stream = new MemoryStream();
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions { LeaveOpen = true })) {
                TiffHandle header = writer.WriteHeader();
                TiffHandle data = writer.WriteData(payload);
                writer.WriteImageFileDirectory(header, new Collection<ITag> {
                    Tag<uint>.Create(TiffTags.ImageWidth, width),
                    Tag<uint>.Create(TiffTags.ImageLength, height),
                    Tag<ushort>.Create(TiffTags.BitsPerSample, bitsPerSample),
                    Tag<TiffCompression>.Create(TiffTags.Compression, TiffCompression.NONE),
                    Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, photometric),
                    Tag<ushort>.Create(TiffTags.SamplesPerPixel, samplesPerPixel),
                    Tag<uint>.Create(TiffTags.TileWidth, tileWidth),
                    Tag<uint>.Create(TiffTags.TileLength, tileLength),
                    Tag<TiffHandle>.Create(TiffTags.TileOffsets, data),
                    Tag<uint>.Create(TiffTags.TileByteCounts, (uint)payload.Length)
                });
                writer.Flush();
            }
            stream.Position = 0;
            return stream;
        }

        private static MemoryStream WriteRawBilevel(
            byte[] bits,
            TiffPhotoMetric photometric,
            TiffRational xResolution,
            TiffRational yResolution,
            TiffResolutionUnit resolutionUnit) {

            var stream = new MemoryStream();
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions { LeaveOpen = true })) {
                TiffHandle header = writer.WriteHeader();
                TiffHandle data = writer.WriteData(bits);
                writer.WriteImageFileDirectory(header, new Collection<ITag> {
                    Tag<uint>.Create(TiffTags.ImageWidth, 9),
                    Tag<uint>.Create(TiffTags.ImageLength, 2),
                    Tag<ushort>.Create(TiffTags.BitsPerSample, 1),
                    Tag<TiffCompression>.Create(TiffTags.Compression, TiffCompression.NONE),
                    Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, photometric),
                    Tag<TiffHandle>.Create(TiffTags.StripOffsets, data),
                    Tag<ushort>.Create(TiffTags.SamplesPerPixel, 1),
                    Tag<uint>.Create(TiffTags.RowsPerStrip, 2),
                    Tag<uint>.Create(TiffTags.StripByteCounts, (uint)bits.Length),
                    Tag<TiffRational>.Create(TiffTags.XResolution, xResolution),
                    Tag<TiffRational>.Create(TiffTags.YResolution, yResolution),
                    Tag<TiffResolutionUnit>.Create(TiffTags.ResolutionUnit, resolutionUnit)
                });
                writer.Flush();
            }
            stream.Position = 0;
            return stream;
        }
    }
}

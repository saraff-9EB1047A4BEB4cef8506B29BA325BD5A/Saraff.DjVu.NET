// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class FuzzSmokeTests {

        private const int MutationIterations = 128;

        [Fact]
        public void TruncatedTiffNeverEscapesControlledExceptions() {
            byte[] baseline = CreateBilevelTiff(32, 16);
            int[] lengths = {
                0,
                1,
                2,
                3,
                4,
                8,
                16,
                32,
                baseline.Length / 2,
                baseline.Length - 4,
                baseline.Length - 1
            };

            var stopwatch = Stopwatch.StartNew();
            foreach (int length in lengths) {
                if (length < 0 || length > baseline.Length) {
                    continue;
                }
                var data = new byte[length];
                Buffer.BlockCopy(baseline, 0, data, 0, length);
                this.InspectTiff(data, CreateFuzzOptions());
            }
            stopwatch.Stop();

            AssertWithinBudget(stopwatch.Elapsed);
        }

        [Fact]
        public void MutatedTiffNeverEscapesControlledExceptions() {
            byte[] baseline = CreateBilevelTiff(32, 16);
            var random = new Random(20261213);

            var stopwatch = Stopwatch.StartNew();
            for (int iteration = 0; iteration < MutationIterations; iteration++) {
                var data = (byte[])baseline.Clone();
                int mutations = 1 + random.Next(4);
                for (int mutation = 0; mutation < mutations; mutation++) {
                    int offset = random.Next(data.Length);
                    data[offset] = (byte)random.Next(256);
                }
                this.InspectTiff(data, CreateFuzzOptions());
            }
            stopwatch.Stop();

            AssertWithinBudget(stopwatch.Elapsed);
        }

        [Fact]
        public void OversizedTiffDimensionsAndCountsAreRejected() {
            this.InspectTiff(
                WriteRawTiff(100_000, 1, 1, 1, 1, TiffPhotoMetric.WhiteIsZero, TiffCompression.NONE, new byte[] { 0x80 }),
                CreateFuzzOptions());

            this.InspectTiff(
                WriteRawTiff(60_000, 60_000, 60_000, 1, 1, TiffPhotoMetric.WhiteIsZero, TiffCompression.NONE, new byte[] { 0x80 }),
                CreateFuzzOptions());

            this.InspectTiff(
                WriteRawTiff(uint.MaxValue, 1, 1, 1, 1, TiffPhotoMetric.WhiteIsZero, TiffCompression.NONE, new byte[] { 0x80 }),
                CreateFuzzOptions());

            this.InspectTiff(
                WriteRawTiff(8, 16, 1, 1, 1, TiffPhotoMetric.WhiteIsZero, TiffCompression.NONE, new byte[] { 0x80 }),
                CreateFuzzOptions());
        }

        [Fact]
        public void UnsupportedTiffCompressionIsRejected() {
            byte[] data = WriteRawTiff(
                8,
                8,
                8,
                1,
                1,
                TiffPhotoMetric.WhiteIsZero,
                TiffCompression.JPEG,
                new byte[] { 0x80 });

            NotSupportedException exception = Assert.Throws<NotSupportedException>(
                () => this.InspectTiffStrict(data, CreateFuzzOptions()));
            Assert.Contains("codec", exception.Message);
        }

        [Fact]
        public void TruncatedDjVuNeverEscapesControlledExceptions() {
            byte[] baseline = File.ReadAllBytes(BridgeTestEnvironment.Asset("pattern.djvu"));
            int[] lengths = { 0, 1, 2, 3, 4, 8, 16, baseline.Length / 2, baseline.Length - 4, baseline.Length - 1 };

            var stopwatch = Stopwatch.StartNew();
            foreach (int length in lengths) {
                if (length < 0 || length > baseline.Length) {
                    continue;
                }
                var data = new byte[length];
                Buffer.BlockCopy(baseline, 0, data, 0, length);
                this.InspectDjVu(data);
            }
            stopwatch.Stop();

            AssertWithinBudget(stopwatch.Elapsed);
        }

        [Fact]
        public void MutatedDjVuPageDataNeverEscapesControlledExceptions() {
            byte[] baseline = File.ReadAllBytes(BridgeTestEnvironment.Asset("pattern.djvu"));
            var random = new Random(20261214);

            var stopwatch = Stopwatch.StartNew();
            for (int iteration = 0; iteration < MutationIterations; iteration++) {
                var data = (byte[])baseline.Clone();
                int mutations = 1 + random.Next(3);
                for (int mutation = 0; mutation < mutations; mutation++) {
                    int offset = random.Next(data.Length);
                    data[offset] = (byte)random.Next(256);
                }
                this.InspectDjVu(data);
            }
            stopwatch.Stop();

            AssertWithinBudget(stopwatch.Elapsed);
        }

        [Fact]
        public void MalformedDjVuPagePayloadIsRejectedByBridgeReader() {
            byte[] page = WriteDjVuPage(new byte[10], new byte[] { 0x00, 0x01, 0x02, 0x03 });
            Assert.Throws<DjVuFormatException>(() => this.InspectDjVuStrict(page));

            byte[] truncatedInfo = WriteDjVuPage(new byte[] { 0x00, 0x08 }, new byte[] { 0x00 });
            Assert.Throws<DjVuFormatException>(() => this.InspectDjVuStrict(truncatedInfo));

            byte[] valid = WriteDjVuPage(CreateInfo(8, 8), new byte[] { 0x00, 0x01, 0x02, 0x03 });
            using (var stream = new MemoryStream(valid, false))
            using (DjVuDocument document = DjVuDocument.Open(stream, CreateDjVuReaderOptions())) {
                Assert.Equal(1, document.PageCount);
                DjVuPage opened = document.OpenPage(0);
                Assert.Equal(8, opened.Info.Width);
                Assert.Equal(8, opened.Info.Height);
            }
        }

        [Fact]
        public void MalformedSidecarJsonIsRejected() {
            string[] payloads = {
                string.Empty,
                " ",
                "{",
                "null",
                "[]",
                "{\"schema\":\"other\",\"version\":1}",
                "{\"schema\":\"saraff.djvutiff\",\"version\":999}",
                "not json at all"
            };

            foreach (string payload in payloads) {
                Assert.Throws<DjVuTiffSidecarException>(
                    () => DjVuTiffSidecarSerializer.Deserialize(payload));
            }
        }

        [Fact]
        public void MalformedSidecarFileIsRejectedBeforeEncoding() {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-djvu-fuzz-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try {
                string sidecarPath = Path.Combine(directory, "broken.json");
                File.WriteAllText(sidecarPath, "{ broken");

                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    ReadSidecar = true,
                    SidecarPath = sidecarPath
                });
                using (var stream = new MemoryStream()) {
                    Assert.Throws<DjVuTiffSidecarException>(() => converter.ConvertPage(stream, 0));
                }
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        private static void AssertWithinBudget(TimeSpan elapsed) {
            Assert.True(
                elapsed < TimeSpan.FromSeconds(60),
                $"The fuzz smoke test took {elapsed}, which suggests a hang or runaway allocation.");
        }

        private static TiffToDjVuOptions CreateFuzzOptions() {
            return new TiffToDjVuOptions {
                MaxPages = 64,
                MaxTagsPerPage = 1_024,
                MaxStripsPerPage = 10_000,
                MaxTilesPerPage = 10_000,
                MaxPixels = 4_000_000,
                MaxPageBytes = 8L * 1024 * 1024
            };
        }

        private static DjVuReaderOptions CreateDjVuReaderOptions() {
            return new DjVuReaderOptions {
                MaxChunkBytes = 1024 * 1024,
                MaxDocumentBytes = 1024 * 1024,
                MaxDecodedBytes = 1024 * 1024,
                MaxDepth = 16,
                MaxPages = 64,
                NativeTimeout = TimeSpan.FromSeconds(5)
            };
        }

        private static bool IsAllowed(Exception exception) {
            return exception is TiffFormatException
                || exception is DjVuFormatException
                || exception is NotSupportedException
                || exception is DjVuLimitExceededException
                || exception is ArgumentException
                || exception is InvalidDataException
                || exception is EndOfStreamException
                || exception is IOException;
        }

        private void InspectTiff(byte[] data, TiffToDjVuOptions options) {
            Exception? exception = Record.Exception(() => this.InspectTiffStrict(data, options));
            if (exception != null) {
                Assert.True(
                    IsAllowed(exception),
                    $"Unexpected {exception.GetType().Name}: {exception.Message}");
            }
        }

        private void InspectTiffStrict(byte[] data, TiffToDjVuOptions options) {
            using (var stream = new MemoryStream(data, false))
            using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                LeaveOpen = true,
                MaxValueBytes = 1024 * 1024,
                MaxDecodedBytes = 4 * 1024 * 1024,
                MaxPages = 64,
                Codecs = TiffDjVuCodecs.CreateRegistry()
            })) {
                reader.ReadHeader();
                while (true) {
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, options);
                    if (page == null) {
                        return;
                    }
                    using (page) {
                        TiffRasterBuilder.Build(page, reader, options);
                    }
                }
            }
        }

        private void InspectDjVu(byte[] data) {
            Exception? exception = Record.Exception(() => this.InspectDjVuStrict(data));
            if (exception != null) {
                Assert.True(
                    IsAllowed(exception),
                    $"Unexpected {exception.GetType().Name}: {exception.Message}");
            }
        }

        private void InspectDjVuStrict(byte[] data) {
            using (var stream = new MemoryStream(data, false))
            using (DjVuDocument document = DjVuDocument.Open(stream, CreateDjVuReaderOptions())) {
                int pageCount = document.PageCount;
                if (pageCount <= 0) {
                    return;
                }

                DjVuPage page = document.OpenPage(0);
                _ = page.Info.Width;
                _ = page.Info.Height;
                _ = page.Type;
            }
        }

        private static byte[] CreateBilevelTiff(int width, int height) {
            int stride = DjVuBitmap.GetStride(width, DjVuPixelFormat.BilevelMsb);
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    if ((x / 3 + y / 2) % 2 == 0) {
                        data[y * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }

            return WriteRawTiff(
                (uint)width,
                (uint)height,
                (uint)height,
                1,
                1,
                TiffPhotoMetric.WhiteIsZero,
                TiffCompression.NONE,
                data);
        }

        private static byte[] WriteRawTiff(
            uint width,
            uint height,
            uint rowsPerStrip,
            ushort bitsPerSample,
            ushort samplesPerPixel,
            TiffPhotoMetric photometric,
            TiffCompression compression,
            byte[] payload) {

            var stream = new MemoryStream();
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions { LeaveOpen = true })) {
                TiffHandle header = writer.WriteHeader();
                TiffHandle data = writer.WriteData(payload);
                var tags = new Collection<ITag> {
                    Tag<uint>.Create(TiffTags.ImageWidth, width),
                    Tag<uint>.Create(TiffTags.ImageLength, height),
                    Tag<ushort>.Create(TiffTags.BitsPerSample, bitsPerSample),
                    Tag<TiffCompression>.Create(TiffTags.Compression, compression),
                    Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, photometric),
                    Tag<TiffHandle>.Create(TiffTags.StripOffsets, data),
                    Tag<ushort>.Create(TiffTags.SamplesPerPixel, samplesPerPixel),
                    Tag<uint>.Create(TiffTags.RowsPerStrip, rowsPerStrip),
                    Tag<uint>.Create(TiffTags.StripByteCounts, (uint)payload.Length)
                };
                writer.WriteImageFileDirectory(header, tags);
                writer.Flush();
            }

            return stream.ToArray();
        }

        private static byte[] WriteDjVuPage(byte[] info, byte[] payload) {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Info, info);
                    writer.WriteChunk(DjVuChunkIds.Sjbz, payload);
                    writer.Complete();
                }
                return stream.ToArray();
            }
        }

        private static byte[] CreateInfo(ushort width, ushort height) {
            return DjVuPageInfo.Create(width, height, dpi: 300).ToByteArray();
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
    }
}

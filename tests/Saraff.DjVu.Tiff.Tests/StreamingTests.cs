// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Text;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class StreamingTests {

        [SkippableFact]
        public void WritesMultipageTiffToDjVuStream() {
            BridgeTestEnvironment.RequireShim();

            string root = CreateTempRoot();
            try {
                using (MemoryStream tiff = WriteMultipageTiff()) {
                    var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                        TempDirectory = root,
                        EncoderOptions = CreateNativeEncoderOptions()
                    });
                    using (var output = new MemoryStream()) {
                        converter.ConvertDocument(tiff, output, new DjVuEncodeOptions {
                            Dpi = 300,
                            Lossless = true
                        });

                        Assert.True(output.CanSeek);
                        output.Position = 0;
                        using (DjVuDocument document = DjVuDocument.Open(output)) {
                            Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                            Assert.Equal(2, document.PageCount);
                            Assert.Equal(11, document.OpenPage(0).Info.Width);
                            Assert.Equal(DjVuPageType.Bitonal, document.OpenPage(0).Type);
                            Assert.Equal(13, document.OpenPage(1).Info.Width);
                            Assert.Equal(DjVuPageType.Photo, document.OpenPage(1).Type);

                            DjVuBitmap first = document.RenderPage(0, new DjVuRenderOptions {
                                Mode = DjVuRenderMode.MaskOnly,
                                PixelFormat = DjVuPixelFormat.BilevelMsb,
                                Dpi = 300
                            });
                            Assert.Equal(11, first.Width);
                            Assert.Equal(5, first.Height);
                        }
                    }
                }

                Assert.Empty(Directory.GetFileSystemEntries(root));
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [SkippableFact]
        public void CleansTempFilesWhenMaxTotalBytesIsExceeded() {
            BridgeTestEnvironment.RequireShim();

            string root = CreateTempRoot();
            try {
                using (MemoryStream tiff = WriteMultipageTiff()) {
                    var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                        TempDirectory = root,
                        MaxTotalBytes = 1,
                        EncoderOptions = CreateNativeEncoderOptions()
                    });
                    using (var output = new MemoryStream()) {
                        Assert.Throws<DjVuLimitExceededException>(() => converter.ConvertDocument(
                            tiff,
                            output,
                            new DjVuEncodeOptions { Dpi = 300, Lossless = true }));
                    }
                }

                Assert.Empty(Directory.GetFileSystemEntries(root));
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [SkippableFact]
        public void CleansTempFilesOnCancellation() {
            BridgeTestEnvironment.RequireShim();

            string root = CreateTempRoot();
            try {
                using (MemoryStream tiff = WriteMultipageTiff()) {
                    var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                        TempDirectory = root,
                        EncoderOptions = CreateNativeEncoderOptions()
                    });
                    using (var cancellation = new System.Threading.CancellationTokenSource())
                    using (var output = new MemoryStream()) {
                        cancellation.Cancel();
                        Assert.Throws<OperationCanceledException>(() => converter.ConvertDocument(
                            tiff,
                            output,
                            new DjVuEncodeOptions {
                                Dpi = 300,
                                Lossless = true,
                                CancellationToken = cancellation.Token
                            }));
                    }
                }

                Assert.Empty(Directory.GetFileSystemEntries(root));
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [SkippableFact]
        public void BundleWriterStreamsEncodedPageFiles() {
            BridgeTestEnvironment.RequireShim();

            string root = CreateTempRoot();
            try {
                string[] files = {
                    CopyAsset("pattern.djvu", root, "page0001.djvu"),
                    CopyAsset("photo.djvu", root, "page0002.djvu")
                };

                var encoder = new DjVuEncoder(CreateNativeEncoderOptions());
                using (var output = new MemoryStream()) {
                    encoder.EncodeDocumentToStream(files, output);

                    Assert.True(output.CanSeek);
                    output.Position = 0;
                    using (DjVuDocument document = DjVuDocument.Open(output)) {
                        Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                        Assert.Equal(2, document.PageCount);
                        Assert.Equal(24, document.OpenPage(0).Info.Width);
                        Assert.Equal(DjVuPageType.Bitonal, document.OpenPage(0).Type);
                        Assert.Equal(DjVuPageType.Photo, document.OpenPage(1).Type);
                    }
                }
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [SkippableFact]
        public void BundleWriterTruncatesAndWritesFromStart() {
            BridgeTestEnvironment.RequireShim();

            string root = CreateTempRoot();
            try {
                string[] files = {
                    CopyAsset("pattern.djvu", root, "page0001.djvu"),
                    CopyAsset("photo.djvu", root, "page0002.djvu")
                };

                var encoder = new DjVuEncoder(CreateNativeEncoderOptions());
                using (var output = new MemoryStream()) {
                    output.WriteByte(0x42);
                    output.WriteByte(0x43);
                    output.Position = 1;

                    encoder.EncodeDocumentToStream(files, output);

                    Assert.NotEqual(0x42, output.GetBuffer()[0]);
                    Assert.Equal(output.Length, output.Position);
                    output.Position = 0;
                    using (DjVuDocument document = DjVuDocument.Open(
                        output,
                        new DjVuReaderOptions { LeaveOpen = true })) {
                        Assert.Equal(2, document.PageCount);
                    }
                }
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [SkippableFact]
        public void AppliesSparseSidecarOnlyToDeclaredPage() {
            BridgeTestEnvironment.RequireShim();

            string root = CreateTempRoot();
            try {
                string sidecarPath = Path.Combine(root, "book.tif.metadata.json");
                var sidecar = new DjVuTiffSidecar();
                sidecar.Pages.Add(new DjVuTiffPageMetadata { Index = 1 });
                sidecar.Pages[0].Metadata["title"] = "Second";
                DjVuTiffSidecarSerializer.WriteFile(sidecarPath, sidecar);

                using (MemoryStream tiff = WriteMultipageTiff()) {
                    var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                        ReadSidecar = true,
                        SidecarPath = sidecarPath,
                        EncoderOptions = CreateNativeEncoderOptions()
                    });
                    using (var output = new MemoryStream()) {
                        converter.ConvertDocument(tiff, output, new DjVuEncodeOptions {
                            Dpi = 300,
                            Lossless = true
                        });
                        output.Position = 0;
                        using (DjVuDocument document = DjVuDocument.Open(output)) {
                            Assert.False(document.GetPageMetadata(0).TryGetValue("title", out _));
                            Assert.Equal("Second", document.GetPageMetadata(1)["title"]);
                        }
                    }
                }
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [Fact]
        public void TiffToDjVuPreservesExistingOutputOnFailure() {
            string root = CreateTempRoot();
            try {
                string outputPath = Path.Combine(root, "book.djvu");
                byte[] sentinel = { 1, 2, 3, 4 };
                File.WriteAllBytes(outputPath, sentinel);

                var converter = new TiffToDjVuConverter();
                using (var invalid = new MemoryStream(new byte[] { 5, 6, 7 })) {
                    Assert.ThrowsAny<Exception>(() => converter.ConvertDocumentToFile(invalid, outputPath));
                }

                Assert.Equal(sentinel, File.ReadAllBytes(outputPath));
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [Fact]
        public void DjVuToTiffPreservesExistingOutputOnFailure() {
            string root = CreateTempRoot();
            try {
                string outputPath = Path.Combine(root, "book.tif");
                byte[] sentinel = { 9, 8, 7, 6 };
                File.WriteAllBytes(outputPath, sentinel);

                var converter = new DjVuToTiffConverter();
                Assert.ThrowsAny<Exception>(() => converter.ConvertFile(
                    Path.Combine(root, "missing.djvu"),
                    outputPath));

                Assert.Equal(sentinel, File.ReadAllBytes(outputPath));
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [Fact]
        public void BundleWriterRejectsPageWithIncl() {
            string root = CreateTempRoot();
            try {
                string file = Path.Combine(root, "incl.djvu");
                using (var stream = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None))
                using (DjVuWriter writer = DjVuWriter.Create(stream, new DjVuWriterOptions { LeaveOpen = false })) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Info, new byte[10]);
                    writer.WriteChunk(DjVuChunkIds.Incl, Encoding.ASCII.GetBytes("external.djvu"));
                    writer.Complete();
                }

                using (var output = new MemoryStream()) {
                    var encoder = new DjVuEncoder();
                    Assert.Throws<ArgumentException>(() => encoder.EncodeDocumentToStream(new[] { file }, output));
                }
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [SkippableFact]
        public void ConvertFileStreamsEncodedDocumentToDisk() {
            BridgeTestEnvironment.RequireShim();

            string root = CreateTempRoot();
            try {
                string tiffPath = Path.Combine(root, "book.tif");
                string djvuPath = Path.Combine(root, "book.djvu");
                using (MemoryStream tiff = WriteMultipageTiff())
                using (var file = new FileStream(tiffPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    tiff.CopyTo(file);
                }

                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    TempDirectory = root,
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                converter.ConvertFile(tiffPath, djvuPath, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });

                Assert.True(File.Exists(djvuPath));
                using (DjVuDocument document = DjVuDocument.Open(djvuPath)) {
                    Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                    Assert.Equal(2, document.PageCount);
                    Assert.Equal(11, document.OpenPage(0).Info.Width);
                }
                Assert.Empty(Directory.GetFiles(root, "*.tmp"));
            } finally {
                DeleteDirectoryWithRetry(root);
            }
        }

        [SkippableFact]
        public void MaxTotalBytesIsEnforcedForByteArrayDocument() {
            BridgeTestEnvironment.RequireShim();

            using (MemoryStream tiff = WriteMultipageTiff()) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    MaxTotalBytes = 1,
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                Assert.Throws<DjVuLimitExceededException>(
                    () => converter.ConvertDocument(tiff, new DjVuEncodeOptions { Dpi = 300, Lossless = true }));
            }
        }

        [SkippableFact]
        public void MaxTotalBytesIsEnforcedForByteArrayPage() {
            BridgeTestEnvironment.RequireShim();

            using (MemoryStream tiff = WriteMultipageTiff()) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    MaxTotalBytes = 1,
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                Assert.Throws<DjVuLimitExceededException>(
                    () => converter.ConvertPage(tiff, 0, new DjVuEncodeOptions { Dpi = 300, Lossless = true }));
            }
        }

        [SkippableFact]
        public void ExplicitRotationConflictThrows() {
            BridgeTestEnvironment.RequireShim();

            using (MemoryStream tiff = WriteOrientedTiff(TiffOrientation.BOTRIGHT)) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    OrientationHandling = DjVuOrientationHandling.Preserve,
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                ArgumentException exception = Assert.Throws<ArgumentException>(() => converter.ConvertPage(
                    tiff,
                    0,
                    new DjVuEncodeOptions {
                        Dpi = 300,
                        Lossless = true,
                        Rotation = DjVuRotation.Rotate90
                    }));
                Assert.Contains("rotation", exception.Message);
            }
        }

        private static string CreateTempRoot() {
            string root = Path.Combine(
                Path.GetTempPath(),
                "saraff-djvu-stream-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        private static string CopyAsset(string name, string directory, string targetName) {
            string target = Path.Combine(directory, targetName);
            File.Copy(BridgeTestEnvironment.Asset(name), target);
            return target;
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

        private static MemoryStream WriteOrientedTiff(TiffOrientation orientation) {
            var stream = new MemoryStream();
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions { LeaveOpen = true })) {
                TiffHandle owner = writer.WriteHeader();
                var options = new DjVuToTiffOptions { Compression = TiffCompression.LZW };
                TiffPageWriter.WritePage(
                    writer,
                    owner,
                    CreateBilevel(11, 5),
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

        private static DjVuBitmap CreateBilevel(int width, int height) {
            int stride = DjVuBitmap.GetStride(width, DjVuPixelFormat.BilevelMsb);
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    if ((x / 3 + y / 2) % 2 == 0) {
                        data[y * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }
            return new DjVuBitmap(width, height, stride, DjVuPixelFormat.BilevelMsb, data, 300);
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

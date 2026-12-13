// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class SidecarTests {

        [Fact]
        public void SerializesSchemaVersionAndRoundTrips() {
            var sidecar = new DjVuTiffSidecar {
                Source = new DjVuTiffSourceInfo {
                    Format = "djvu",
                    FileName = "book.djvu",
                    DocumentType = "Bundled",
                    Application = "Saraff.DjVu.Tiff"
                },
                Outline = "(bookmarks (\"Page 1\" \"#1\"))",
                Shared = new DjVuTiffSharedReferences {
                    Chunks = new List<string> { "ANTz", "INCL" },
                    Includes = new List<string> { "shared_anno.iff" }
                }
            };
            sidecar.DocumentMetadata["title"] = "Book";
            sidecar.DocumentMetadata["author"] = "Jane Doe";
            sidecar.Pages.Add(new DjVuTiffPageMetadata {
                Index = 0,
                Label = "1",
                Text = "(page 0 0 24 16 (line 0 0 24 16 (word 1 1 10 10 \"Hello\")))",
                Annotations = "(background #FFFFFF)"
            });
            sidecar.Pages[0].Metadata["title"] = "Page One";

            string json = DjVuTiffSidecarSerializer.Serialize(sidecar, true);

            using (JsonDocument document = JsonDocument.Parse(json)) {
                Assert.Equal(
                    DjVuTiffSidecar.SchemaId,
                    document.RootElement.GetProperty("schema").GetString());
                Assert.Equal(DjVuTiffSidecar.CurrentVersion, document.RootElement.GetProperty("version").GetInt32());
                Assert.True(document.RootElement.TryGetProperty("documentMetadata", out _));
                Assert.True(document.RootElement.TryGetProperty("pages", out _));
            }

            DjVuTiffSidecar roundTrip = DjVuTiffSidecarSerializer.Deserialize(json);
            Assert.Equal("Book", roundTrip.DocumentMetadata["title"]);
            Assert.Equal("Jane Doe", roundTrip.DocumentMetadata["author"]);
            Assert.Equal("(bookmarks (\"Page 1\" \"#1\"))", roundTrip.Outline);
            Assert.Equal("djvu", roundTrip.Source!.Format);
            Assert.Equal("shared_anno.iff", Assert.Single(roundTrip.Shared!.Includes!));
            DjVuTiffPageMetadata page = Assert.Single(roundTrip.Pages);
            Assert.Equal(0, page.Index);
            Assert.Equal("1", page.Label);
            Assert.Equal("Page One", page.Metadata["title"]);
            Assert.Contains("Hello", page.Text);
            Assert.Contains("#FFFFFF", page.Annotations);
        }

        [Fact]
        public void RejectsUnknownSchemaVersion() {
            string json = DjVuTiffSidecarSerializer.Serialize(new DjVuTiffSidecar());
            json = json.Replace("\"version\":1", "\"version\":99");

            DjVuTiffSidecarException exception = Assert.Throws<DjVuTiffSidecarException>(
                () => DjVuTiffSidecarSerializer.Deserialize(json));
            Assert.Contains("version", exception.Message);
        }

        [SkippableFact]
        public void DjVuToTiffWritesTagsAndSidecar() {
            BridgeTestEnvironment.Require();
            BridgeTestEnvironment.RequireShim();

            string directory = CreateTempDirectory();
            try {
                string djvuPath = CreateDjVuFixture(directory);
                string tiffPath = Path.Combine(directory, "book.tif");
                string sidecarPath = tiffPath + ".metadata.json";

                var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = TiffCompression.LZW,
                    WriteSidecar = true,
                    SidecarIndented = true
                });
                converter.ConvertFile(djvuPath, tiffPath);

                Assert.True(File.Exists(tiffPath));
                Assert.True(File.Exists(sidecarPath));

                using (var stream = new FileStream(tiffPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                    LeaveOpen = true,
                    Codecs = TiffDjVuCodecs.CreateRegistry()
                })) {
                    reader.ReadHeader();
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    Assert.NotNull(page);
                    using (page) {
                        Assert.Equal("Book Title", page.DocumentName);
                        Assert.Equal("A subject", page.ImageDescription);
                        Assert.Equal("Jane Doe", page.Artist);
                        Assert.Equal("Test Producer", page.Software);
                        Assert.Equal("2024:01:02 03:04:05", page.DateTime);
                    }
                }

                DjVuTiffSidecar sidecar = DjVuTiffSidecarSerializer.ReadFile(sidecarPath);
                Assert.Equal("djvu", sidecar.Source!.Format);
                Assert.Equal("Book Title", sidecar.DocumentMetadata["title"]);
                Assert.Equal("Jane Doe", sidecar.DocumentMetadata["author"]);
                Assert.Contains("Page 1", sidecar.Outline);
                DjVuTiffPageMetadata pageMetadata = Assert.Single(sidecar.Pages);
                Assert.Contains("Hello", pageMetadata.Text);
                Assert.Contains("example.com", pageMetadata.Annotations);
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [SkippableFact]
        public void TiffToDjVuRestoresSidecarData() {
            BridgeTestEnvironment.Require();
            BridgeTestEnvironment.RequireShim();

            string directory = CreateTempDirectory();
            try {
                string djvuPath = CreateDjVuFixture(directory);
                string tiffPath = Path.Combine(directory, "book.tif");
                new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = TiffCompression.LZW,
                    WriteSidecar = true
                }).ConvertFile(djvuPath, tiffPath);

                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    ReadSidecar = true,
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                byte[] data = converter.ConvertFile(tiffPath, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });

                using (var stream = new MemoryStream(data))
                using (DjVuDocument document = DjVuDocument.Open(stream)) {
                    Assert.Equal(1, document.PageCount);
                    IReadOnlyDictionary<string, string> metadata = document.GetPageMetadata(0);
                    Assert.Equal("Book Title", metadata["title"]);
                    Assert.Equal("Jane Doe", metadata["author"]);
                    Assert.Equal("A subject", metadata["subject"]);
                    Assert.Equal("Test Producer", metadata["producer"]);
                    Assert.Equal("2024-01-02T03:04:05", metadata["creationdate"]);

                    string? text = document.GetPageText(0);
                    Assert.NotNull(text);
                    Assert.Contains("Hello", text);
                    string? annotations = document.GetPageAnnotations(0);
                    Assert.NotNull(annotations);
                    Assert.Contains("example.com", annotations);
                    string? outline = document.GetOutline();
                    Assert.NotNull(outline);
                    Assert.Contains("Page 1", outline);
                }
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [SkippableFact]
        public void TiffToDjVuReadsTiffTagsWithoutSidecar() {
            BridgeTestEnvironment.RequireShim();

            using (MemoryStream tiff = WriteTaggedTiff(new DjVuTiffTags {
                DocumentName = "Tagged Title",
                ImageDescription = "Tagged Subject",
                Artist = "Tagged Artist",
                Software = "Tagged Software",
                DateTime = "2020-05-06T07:08:09"
            })) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                byte[] data = converter.ConvertPage(tiff, 0, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });

                using (var stream = new MemoryStream(data))
                using (DjVuDocument document = DjVuDocument.Open(stream)) {
                    IReadOnlyDictionary<string, string> metadata = document.GetPageMetadata(0);
                    Assert.Equal("Tagged Title", metadata["title"]);
                    Assert.Equal("Tagged Subject", metadata["subject"]);
                    Assert.Equal("Tagged Artist", metadata["author"]);
                    Assert.Equal("Tagged Software", metadata["producer"]);
                    Assert.Equal("2020:05:06 07:08:09", metadata["creationdate"]);
                }
            }
        }

        [SkippableFact]
        public void MissingSidecarThrowsOrIsIgnored() {
            BridgeTestEnvironment.RequireShim();

            using (MemoryStream tiff = WriteTaggedTiff(null)) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    ReadSidecar = true,
                    SidecarPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"),
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                Assert.Throws<DjVuTiffSidecarException>(
                    () => converter.ConvertPage(tiff, 0, new DjVuEncodeOptions { Dpi = 300, Lossless = true }));
            }

            using (MemoryStream tiff = WriteTaggedTiff(null)) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    ReadSidecar = true,
                    IgnoreInvalidSidecar = true,
                    SidecarPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"),
                    EncoderOptions = CreateNativeEncoderOptions()
                });
                byte[] data = converter.ConvertPage(tiff, 0, new DjVuEncodeOptions { Dpi = 300, Lossless = true });
                Assert.NotEmpty(data);
            }
        }

        [SkippableFact]
        public void CorruptSidecarThrowsOrIsIgnored() {
            BridgeTestEnvironment.RequireShim();

            string directory = CreateTempDirectory();
            try {
                string corrupt = Path.Combine(directory, "corrupt.json");
                File.WriteAllText(corrupt, "{ not valid json");

                using (MemoryStream tiff = WriteTaggedTiff(null)) {
                    var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                        ReadSidecar = true,
                        SidecarPath = corrupt,
                        EncoderOptions = CreateNativeEncoderOptions()
                    });
                    DjVuTiffSidecarException exception = Assert.Throws<DjVuTiffSidecarException>(
                        () => converter.ConvertPage(tiff, 0, new DjVuEncodeOptions { Dpi = 300, Lossless = true }));
                    Assert.Contains("JSON", exception.Message);
                }

                using (MemoryStream tiff = WriteTaggedTiff(null)) {
                    var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                        ReadSidecar = true,
                        IgnoreInvalidSidecar = true,
                        SidecarPath = corrupt,
                        EncoderOptions = CreateNativeEncoderOptions()
                    });
                    byte[] data = converter.ConvertPage(tiff, 0, new DjVuEncodeOptions { Dpi = 300, Lossless = true });
                    Assert.NotEmpty(data);
                }
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [Fact]
        public void TiffToDjVuStreamSidecarRequiresPath() {
            using (var tiff = new MemoryStream()) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    ReadSidecar = true
                });
                DjVuTiffSidecarException exception = Assert.Throws<DjVuTiffSidecarException>(
                    () => converter.ConvertPage(tiff, 0));
                Assert.Contains("SidecarPath", exception.Message);
            }
        }

        [SkippableFact]
        public void DjVuToTiffStreamSidecarRequiresPath() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("pattern.djvu")))
            using (var output = new MemoryStream()) {
                var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                    WriteSidecar = true
                });
                DjVuTiffSidecarException exception = Assert.Throws<DjVuTiffSidecarException>(
                    () => converter.ConvertPage(document, 0, output));
                Assert.Contains("SidecarPath", exception.Message);
            }
        }

        [SkippableFact]
        public void DjVuToTiffStreamWritesConfiguredSidecarPath() {
            BridgeTestEnvironment.Require();
            BridgeTestEnvironment.RequireShim();

            string directory = CreateTempDirectory();
            try {
                string djvuPath = CreateDjVuFixture(directory);
                string sidecarPath = Path.Combine(directory, "explicit.json");
                using (DjVuDocument document = DjVuDocument.Open(djvuPath))
                using (var output = new MemoryStream()) {
                    var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                        WriteSidecar = true,
                        SidecarPath = sidecarPath
                    });
                    converter.ConvertPage(document, 0, output);
                }

                Assert.True(File.Exists(sidecarPath));
                DjVuTiffSidecar sidecar = DjVuTiffSidecarSerializer.ReadFile(sidecarPath);
                Assert.Single(sidecar.Pages);
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [Fact]
        public void DeserializeRejectsOversizedSidecar() {
            string json = new string(' ', (16 * 1024 * 1024) + 1);

            DjVuTiffSidecarException exception = Assert.Throws<DjVuTiffSidecarException>(
                () => DjVuTiffSidecarSerializer.Deserialize(json));
            Assert.Contains("maximum size", exception.Message);
        }

        [Fact]
        public void ReadFileRejectsOversizedSidecar() {
            string directory = CreateTempDirectory();
            try {
                string path = Path.Combine(directory, "oversized.json");
                using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    stream.SetLength((16L * 1024 * 1024) + 1);
                }

                DjVuTiffSidecarException exception = Assert.Throws<DjVuTiffSidecarException>(
                    () => DjVuTiffSidecarSerializer.ReadFile(path));
                Assert.Contains("maximum size", exception.Message);
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [Fact]
        public void WriteFileReplacesExistingSidecarAtomically() {
            string directory = CreateTempDirectory();
            try {
                string path = Path.Combine(directory, "book.json");
                var first = new DjVuTiffSidecar();
                first.DocumentMetadata["title"] = "First";
                DjVuTiffSidecarSerializer.WriteFile(path, first);

                var second = new DjVuTiffSidecar();
                second.DocumentMetadata["title"] = "Second";
                DjVuTiffSidecarSerializer.WriteFile(path, second);

                DjVuTiffSidecar loaded = DjVuTiffSidecarSerializer.ReadFile(path);
                Assert.Equal("Second", loaded.DocumentMetadata["title"]);
                string entry = Assert.Single(Directory.GetFiles(directory));
                Assert.Equal(path, entry);
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        private static string CreateDjVuFixture(string directory) {
            byte[] page = File.ReadAllBytes(BridgeTestEnvironment.Asset("pattern.djvu"));
            var encoder = new DjVuEncoder(CreateNativeEncoderOptions());
            var text = new DjVuPageText(0, 0, 24, 16, new[] {
                new DjVuTextLine(0, 0, 24, 16, new[] {
                    new DjVuTextWord("Hello", 1, 1, 10, 10)
                })
            });
            page = encoder.SetPageText(page, text);
            page = encoder.SetPageAnnotations(
                page,
                "(background #FFFFFF)\n(maparea \"https://example.com\" () (rect 1 1 10 10))");
            page = encoder.SetMetadata(page, new Dictionary<string, string> {
                { "title", "Book Title" },
                { "author", "Jane Doe" },
                { "subject", "A subject" },
                { "producer", "Test Producer" },
                { "creationdate", "2024-01-02T03:04:05" }
            });
            page = encoder.SetOutline(page, "(bookmarks (\"Page 1\" \"#1\"))");

            string path = Path.Combine(directory, "book.djvu");
            File.WriteAllBytes(path, page);
            return path;
        }

        private static MemoryStream WriteTaggedTiff(DjVuTiffTags? tags) {
            var stream = new MemoryStream();
            var options = new DjVuToTiffOptions { Compression = TiffCompression.LZW };
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions {
                LeaveOpen = true,
                Codecs = options.Codecs
            })) {
                TiffHandle owner = writer.WriteHeader();
                TiffPageWriter.WritePage(
                    writer,
                    owner,
                    CreateBilevel(24, 16),
                    options,
                    0,
                    1,
                    TiffOrientation.TOPLEFT,
                    tags);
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
                    if ((x / 3 + y / 2) % 2 == 0) {
                        data[y * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }
            return new DjVuBitmap(width, height, stride, DjVuPixelFormat.BilevelMsb, data, 300);
        }

        private static DjVuEncoderOptions CreateNativeEncoderOptions() {
            return new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            };
        }

        private static string CreateTempDirectory() {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-djvu-sidecar-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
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

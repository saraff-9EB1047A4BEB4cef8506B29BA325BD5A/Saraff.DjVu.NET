// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Threading;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class IndirectEncodingTests {

        [SkippableFact]
        public void EncodesIndirectDocument() {
            CliTestEnvironment.RequireCjb2();
            CliTestEnvironment.RequireC44();
            CliTestEnvironment.RequireDjvm();
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-indirect-" + Guid.NewGuid().ToString("N"));
            try {
                DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
                byte[] bitonal = encoder.EncodePage(
                    TestPattern.CreateBitmap(),
                    new DjVuEncodeOptions { Lossless = true });
                byte[] photo = encoder.EncodePhotoPage(
                    TestPhoto.CreateRgb(),
                    new DjVuEncodeOptions { Quality = 90 });

                DjVuIndirectDocumentResult result = encoder.EncodeIndirectDocument(
                    directory,
                    "document.djvu",
                    new[] { bitonal, photo },
                    new DjVuEncodeOptions { Timeout = TimeSpan.FromMinutes(2) });

                Assert.True(File.Exists(result.DocumentPath));
                Assert.Equal(2, result.AssociatedFiles.Count);
                foreach (string file in result.AssociatedFiles) {
                    Assert.True(File.Exists(file));
                }

                using (DjVuDocument document = DjVuDocument.Open(result.DocumentPath)) {
                    Assert.True(document.IsIndirect);
                    Assert.Equal(DjVuDocumentType.Indirect, document.DocumentType);
                    Assert.Equal(2, document.PageCount);
                    Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));
                    Assert.Equal(DjVuPageType.Photo, document.GetPageType(1));

                    DjVuBitmap first = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.BilevelMsb
                    });
                    Assert.Equal(TestPattern.BuildBits(), first.Data);

                    DjVuBitmap second = document.RenderPage(1, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.Rgb24
                    });
                    TestPhoto.AssertDominant(second, 4, 4, 0);
                }
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        [Fact]
        public void RejectsDocumentNameWithPath() {
            var encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            Assert.Throws<ArgumentException>(() => encoder.EncodeIndirectDocument(
                Path.GetTempPath(),
                Path.Combine("sub", "document.djvu"),
                new[] { File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu")) }));
        }

        [Theory]
        [InlineData("..")]
        [InlineData("sub\\document.djvu")]
        [InlineData("document.djvu:stream")]
        [InlineData("document.djvu.")]
        [InlineData("NUL.djvu")]
        public void RejectsNonPortableDocumentNames(string name) {
            var encoder = new DjVuEncoder();
            Assert.Throws<ArgumentException>(() => encoder.EncodeIndirectDocument(Path.GetTempPath(), name, Array.Empty<byte[]>()));
        }

        [Fact]
        public void RejectsUnresolvedInputIncludesBeforePublishing() {
            byte[] page;
            using (var stream = new MemoryStream())
            using (var writer = DjVuWriter.Create(stream)) {
                writer.WriteHeader(DjVuChunkIds.FormDjVu);
                writer.WriteChunk(DjVuChunkIds.Incl, System.Text.Encoding.UTF8.GetBytes("other.iff"));
                writer.Complete();
                page = stream.ToArray();
            }
            string directory = NewDirectoryPath();
            var encoder = new DjVuEncoder();
            Assert.Throws<DjVuFormatException>(() => encoder.EncodeIndirectDocument(directory, "document.djvu", new[] { page }));
            Assert.False(Directory.Exists(directory));
        }

        [Fact]
        public void PreCanceledEncodingDoesNotCreateOutput() {
            string directory = NewDirectoryPath();
            var encoder = new DjVuEncoder();
            Assert.Throws<OperationCanceledException>(() => encoder.EncodeIndirectDocument(directory, "document.djvu",
                new[] { File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu")) },
                new DjVuEncodeOptions { CancellationToken = new CancellationToken(true) }));
            Assert.False(Directory.Exists(directory));
        }

        [SkippableTheory]
        [InlineData(DjVuBackendPreference.Native)]
        [InlineData(DjVuBackendPreference.Cli)]
        public void PublishesFreshGenerationsAndPreservesPreviousComponents(DjVuBackendPreference backend) {
            DjVuEncoder encoder = CreateIndirectEncoder(backend);
            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            string directory = NewDirectoryPath();
            try {
                var first = encoder.EncodeIndirectDocument(directory, "document.djvu", new[] { page, page });
                string oldComponent = first.AssociatedFiles[0];
                byte[] original = File.ReadAllBytes(oldComponent);
                var second = encoder.EncodeIndirectDocument(directory, "document.djvu", new[] { page, page });
                Assert.Equal(first.DocumentPath, second.DocumentPath);
                Assert.Equal(2, second.AssociatedFiles.Count);
                Assert.DoesNotContain(oldComponent, second.AssociatedFiles);
                Assert.Equal(original, File.ReadAllBytes(oldComponent));
                Assert.Equal(5, Directory.GetFiles(directory).Length);
                Assert.Empty(Directory.GetDirectories(directory));
            } finally {
                if (Directory.Exists(directory)) {
                    Directory.Delete(directory, true);
                }
            }
        }

        [SkippableTheory]
        [InlineData(DjVuBackendPreference.Native)]
        [InlineData(DjVuBackendPreference.Cli)]
        public void RemovesNewComponentsIfIndexCannotBePublished(DjVuBackendPreference backend) {
            DjVuEncoder encoder = CreateIndirectEncoder(backend);
            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            string directory = NewDirectoryPath();
            string index = Path.Combine(directory, "document.djvu");
            Directory.CreateDirectory(index);
            string existing = Path.Combine(index, "unrelated");
            File.WriteAllText(existing, "keep");
            try {
                Assert.ThrowsAny<IOException>(() => encoder.EncodeIndirectDocument(directory, "document.djvu", new[] { page, page }));
                Assert.Empty(Directory.GetFiles(directory));
                Assert.Equal(new[] { index }, Directory.GetDirectories(directory));
                Assert.Equal("keep", File.ReadAllText(existing));
            } finally {
                Directory.Delete(directory, true);
            }
        }

        private static DjVuEncoder CreateIndirectEncoder(DjVuBackendPreference backend) {
            if (backend == DjVuBackendPreference.Native) {
                NativeTestEnvironment.RequireShim();
            } else {
                CliTestEnvironment.RequireDjvm();
                CliTestEnvironment.RequireDjvuUsed();
            }
            DjVuEncoderOptions options = CliTestEnvironment.CreateEncoderOptions(backend);
            options.AllowCliFallback = false;
            return new DjVuEncoder(options);
        }

        private static string NewDirectoryPath() => Path.Combine(Path.GetTempPath(), "saraff-indirect-" + Guid.NewGuid().ToString("N"));
    }
}

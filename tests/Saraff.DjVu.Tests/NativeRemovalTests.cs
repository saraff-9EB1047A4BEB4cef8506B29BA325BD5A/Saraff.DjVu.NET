// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.Collections.Generic;
using System.IO;
using System.Linq;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class NativeRemovalTests {

        [SkippableFact]
        public void RemovesOutlineNatively() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] bundled = File.ReadAllBytes(NativeTestEnvironment.Asset("bundled.djvu"));
            DjVuEncoder encoder = NativeEncoder();
            byte[] withOutline = encoder.SetBookmarks(bundled, new[] {
                new DjVuBookmark("Page", "#1")
            });

            byte[] withoutOutline = encoder.RemoveOutline(withOutline);

            using (var stream = new MemoryStream(withoutOutline))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Null(document.GetOutline());
                Assert.Equal(2, document.PageCount);
                DjVuBitmap bitmap = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(TestPattern.BuildBits(), bitmap.Data);
            }
        }

        [SkippableFact]
        public void RemovesMetadataNativelyAndKeepsAnnotations() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("annotation.djvu"));
            DjVuEncoder encoder = NativeEncoder();
            byte[] withMetadata = encoder.SetMetadata(
                page,
                new Dictionary<string, string> { { "title", "Temporary" } });

            byte[] withoutMetadata = encoder.RemoveMetadata(withMetadata);

            using (var stream = new MemoryStream(withoutMetadata))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Empty(document.GetPageMetadata(0));
                Assert.Single(document.GetLinks(0));
                Assert.Equal("#FFFFFF", document.GetBackgroundColor(0));
            }
        }

        [SkippableFact]
        public void RemovesAnnotationsNatively() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("annotation.djvu"));
            DjVuEncoder encoder = NativeEncoder();
            byte[] withoutAnnotations = encoder.RemovePageAnnotations(page);

            using (var stream = new MemoryStream(withoutAnnotations))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Empty(document.GetLinks(0));
                Assert.Null(document.GetBackgroundColor(0));
                DjVuBitmap bitmap = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(TestPattern.BuildBits(), bitmap.Data);
            }
        }

        [SkippableFact]
        public void RemovesThumbnailsNatively() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();
            CliTestEnvironment.RequireDjvuUsed();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            var cliEncoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Cli,
                Cli = new Saraff.DjVu.Cli.DjVuCliOptions {
                    ToolDirectory = CliTestEnvironment.ToolDirectory
                }
            });
            byte[] withThumbnail = cliEncoder.SetThumbnails(page, 64);
            IReadOnlyList<(string Name, DjVuDirmFileType Type)> before = ReadDirectory(withThumbnail);

            DjVuEncoder nativeEncoder = NativeEncoder();
            byte[] withoutThumbnail = nativeEncoder.RemoveThumbnails(withThumbnail);
            IReadOnlyList<(string Name, DjVuDirmFileType Type)> after = ReadDirectory(withoutThumbnail);
            Assert.DoesNotContain(after, file => file.Type == DjVuDirmFileType.Thumbnails);
            Assert.Equal(before.Where(file => file.Type != DjVuDirmFileType.Thumbnails), after);

            using (var stream = new MemoryStream(withoutThumbnail))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                int forms = 0;
                foreach (DjVuChunkNode form in document.FindForms(DjVuChunkIds.FormThum)) {
                    forms++;
                }
                Assert.Equal(0, forms);
                Assert.True(document.RenderPage(0).Width > 0);
            }
        }

        private static IReadOnlyList<(string Name, DjVuDirmFileType Type)> ReadDirectory(byte[] data) {
            using (var stream = new MemoryStream(data))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                DjVuChunkNode directory = parsed.Chunks.First(chunk => chunk.Id == DjVuChunkIds.Dirm);
                return new Saraff.DjVu.Native.NativeDjVuEncoderBackend()
                    .DecodeDirmFiles(parsed.ReadChunkData(directory))
                    .Select(file => (file.Name, file.Type))
                    .ToArray();
            }
        }

        private static DjVuEncoder NativeEncoder() {
            return new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });
        }
    }
}

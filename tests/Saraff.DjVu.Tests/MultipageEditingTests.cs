// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.Collections.Generic;
using System.IO;
using System.Linq;
using Saraff.DjVu;
using Saraff.DjVu.Native;

namespace Saraff.DjVu.Tests {

    public sealed class MultipageEditingTests {

        [SkippableFact]
        public void WritesTextToSpecificBundledPage() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] bundled = File.ReadAllBytes(NativeTestEnvironment.Asset("bundled.djvu"));
            var encoder = NativeEncoder();

            var text = new DjVuPageText(0, 0, 16, 16, new[] {
                new DjVuTextLine(0, 0, 16, 16, new[] {
                    new DjVuTextWord("Photo page", 1, 1, 12, 6)
                })
            });

            byte[] result = encoder.SetPageText(bundled, 1, text);

            IReadOnlyList<DjVuDirmFileInfo> before = ReadDirectory(bundled);
            IReadOnlyList<DjVuDirmFileInfo> after = ReadDirectory(result);
            Assert.Equal(before.Select(file => (file.Name, file.Type)),
                after.Select(file => (file.Name, file.Type)));

            using (var stream = new MemoryStream(result))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(2, document.PageCount);
                Assert.Null(document.GetPageTextInfo(0));

                DjVuPageText? read = document.GetPageTextInfo(1);
                Assert.NotNull(read);
                Assert.Equal("Photo page", read!.Text);

                DjVuBitmap rendered = document.RenderPage(1, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.Rgb24
                });
                TestPhoto.AssertDominant(rendered, 4, 4, 0);
            }
        }

        [SkippableFact]
        public void WritesAnnotationsAndMetadataToSpecificBundledPage() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] bundled = File.ReadAllBytes(NativeTestEnvironment.Asset("bundled.djvu"));
            var encoder = NativeEncoder();

            var links = new[] {
                new DjVuLink("https://example.com", "Example",
                    new[] { DjVuLinkArea.Rect(1, 1, 8, 8) })
            };
            byte[] withLinks = encoder.SetLinks(bundled, 1, links, "#DDEEFF");

            using (var stream = new MemoryStream(withLinks))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.IsType<DjVuPageAnnotations>(document.GetPageAnnotationsInfo(1));
                Assert.Single(document.GetLinks(1));
                Assert.Equal("#DDEEFF", document.GetBackgroundColor(1));
                Assert.Empty(document.GetLinks(0));
            }

            byte[] withMetadata = encoder.SetMetadata(
                withLinks,
                1,
                new Dictionary<string, string> { { "title", "Page two" } });

            using (var stream = new MemoryStream(withMetadata))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal("Page two", document.GetPageMetadata(1)["title"]);
                Assert.Empty(document.GetPageMetadata(0));
                Assert.Single(document.GetLinks(1));
            }
        }

        private static IReadOnlyList<DjVuDirmFileInfo> ReadDirectory(byte[] document) {
            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                DjVuChunkNode directory = parsed.Chunks.First(chunk => chunk.Id == DjVuChunkIds.Dirm);
                return new NativeDjVuEncoderBackend().DecodeDirmFiles(parsed.ReadChunkData(directory));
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

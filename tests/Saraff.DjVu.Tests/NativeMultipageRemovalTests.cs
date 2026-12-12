// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.Collections.Generic;
using System.IO;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class NativeMultipageRemovalTests {

        [SkippableFact]
        public void RemovesPageMetadataAndAnnotationsInMultipageDocument() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] bundled = File.ReadAllBytes(NativeTestEnvironment.Asset("bundled.djvu"));
            DjVuEncoder encoder = NativeEncoder();

            byte[] withData = encoder.SetLinks(
                bundled,
                1,
                new[] {
                    new DjVuLink("https://example.com", "Example",
                        new[] { DjVuLinkArea.Rect(1, 1, 8, 8) })
                },
                "#DDEEFF");
            withData = encoder.SetMetadata(
                withData,
                1,
                new Dictionary<string, string> { { "title", "Page two" } });

            byte[] withoutMetadata = encoder.RemoveMetadata(withData, 1);
            using (var stream = new MemoryStream(withoutMetadata))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Empty(document.GetPageMetadata(1));
                Assert.Single(document.GetLinks(1));
            }

            byte[] withoutAnnotations = encoder.RemovePageAnnotations(withoutMetadata, 1);
            using (var stream = new MemoryStream(withoutAnnotations))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Empty(document.GetLinks(1));
                Assert.Null(document.GetBackgroundColor(1));
                Assert.Equal(2, document.PageCount);

                DjVuBitmap first = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(TestPattern.BuildBits(), first.Data);
            }
        }

        [SkippableFact]
        public void RemovesLocalMetadataAndAnnotationsWithoutRemovingInheritedMetadata() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("metadata.djvu"));
            DjVuEncoder encoder = NativeEncoder();
            byte[] withLinks = encoder.SetLinks(
                page,
                0,
                new[] {
                    new DjVuLink("https://example.com", "Example",
                        new[] { DjVuLinkArea.Rect(1, 1, 8, 8) })
                },
                "#DDEEFF");

            byte[] withLocalMetadata = encoder.SetMetadata(withLinks, new Dictionary<string, string> { { "subject", "Local" } });
            byte[] withoutMetadata = encoder.RemoveMetadata(withLocalMetadata);
            using (var stream = new MemoryStream(withoutMetadata))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal("My Title", document.GetPageMetadata(0)["title"]);
                Assert.False(document.GetPageMetadata(0).ContainsKey("subject"));
                Assert.Single(document.GetLinks(0));
            }

            byte[] withoutAnnotations = encoder.RemovePageAnnotations(withoutMetadata);
            using (var stream = new MemoryStream(withoutAnnotations))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Empty(document.GetLinks(0));
                Assert.Null(document.GetBackgroundColor(0));
                Assert.Equal("My Title", document.GetPageMetadata(0)["title"]);
                DjVuBitmap bitmap = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(TestPattern.BuildBits(), bitmap.Data);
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

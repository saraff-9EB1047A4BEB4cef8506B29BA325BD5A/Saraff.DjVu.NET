// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class IndirectDocumentTests {

        [SkippableFact]
        public void OpensIndirectDocumentFromPath() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("indirect/document.djvu"))) {

                Assert.True(document.IsIndirect);
                Assert.Equal(DjVuDocumentType.Indirect, document.DocumentType);
                Assert.Equal(2, document.PageCount);

                DjVuPageInfo first = document.ReadPageInfo(0);
                Assert.Equal(TestPattern.Width, first.Width);
                Assert.Equal(TestPattern.Height, first.Height);
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));

                DjVuBitmap firstBitmap = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(TestPattern.BuildBits(), firstBitmap.Data);

                DjVuPageInfo second = document.ReadPageInfo(1);
                Assert.Equal(TestPhoto.Width, second.Width);
                Assert.Equal(TestPhoto.Height, second.Height);
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(1));

                DjVuBitmap secondBitmap = document.RenderPage(1, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.Rgb24
                });
                TestPhoto.AssertDominant(secondBitmap, 4, 4, 0);
                TestPhoto.AssertDominant(secondBitmap, 12, 4, 1);
            }
        }

        [SkippableFact]
        public void OpensIndirectDocumentInsideConfiguredRoot() {
            NativeTestEnvironment.Require();

            string path = NativeTestEnvironment.Asset("indirect/document.djvu");
            using (DjVuDocument document = DjVuDocument.Open(path, new DjVuReaderOptions {
                IndirectRoot = Path.GetDirectoryName(path)
            })) {
                Assert.True(document.IsIndirect);
                Assert.Equal(2, document.PageCount);
            }
        }

        [Fact]
        public void RejectsIndirectDocumentOutsideConfiguredRoot() {
            string path = NativeTestEnvironment.Asset("indirect/document.djvu");
            string root = Path.Combine(Path.GetTempPath(), "saraff-djvu-root-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try {
                Assert.Throws<ArgumentException>(() => DjVuDocument.Open(path, new DjVuReaderOptions {
                    IndirectRoot = root
                }));
            } finally {
                Directory.Delete(root, true);
            }
        }

        [Fact]
        public void StreamIndirectDocumentIsRejected() {
            string path = NativeTestEnvironment.Asset("indirect/document.djvu");
            using (var stream = File.OpenRead(path)) {
                Assert.Throws<NotSupportedException>(() => DjVuDocument.Open(stream));
            }
        }
    }
}

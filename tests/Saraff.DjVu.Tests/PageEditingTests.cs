// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class PageEditingTests {

        [SkippableFact]
        public void ExtractsSinglePage() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] bundled = ReadBundled();
            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());

            byte[] page = encoder.ExtractPage(bundled, 0);

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(1, document.PageCount);
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));

                DjVuBitmap bitmap = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(TestPattern.BuildBits(), bitmap.Data);
            }
        }

        [SkippableFact]
        public void ReordersPages() {
            CliTestEnvironment.RequireDjvuUsed();
            CliTestEnvironment.RequireDjvm();
            NativeTestEnvironment.Require();

            byte[] bundled = ReadBundled();
            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());

            byte[] reordered = encoder.ReorderPages(bundled, new[] { 1, 0 });

            using (var stream = new MemoryStream(reordered))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(2, document.PageCount);
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(0));
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(1));
            }
        }

        [SkippableFact]
        public void RemovesPage() {
            CliTestEnvironment.RequireDjvuUsed();
            CliTestEnvironment.RequireDjvm();
            NativeTestEnvironment.Require();

            byte[] bundled = ReadBundled();
            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());

            byte[] remaining = encoder.RemovePages(bundled, new[] { 0 });

            using (var stream = new MemoryStream(remaining))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(1, document.PageCount);
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(0));
            }
        }

        [SkippableFact]
        public void InsertsPage() {
            CliTestEnvironment.RequireDjvuUsed();
            CliTestEnvironment.RequireDjvm();
            NativeTestEnvironment.Require();

            byte[] bundled = ReadBundled();
            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            byte[] pattern = encoder.ExtractPage(bundled, 0);

            byte[] inserted = encoder.InsertPage(bundled, 0, pattern);

            using (var stream = new MemoryStream(inserted))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(3, document.PageCount);
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(1));
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(2));
            }
        }

        [SkippableFact]
        public void ExtractsIndirectPageFromPath() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());
            byte[] page = encoder.ExtractPage(
                NativeTestEnvironment.Asset("indirect/document.djvu"),
                1);

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(1, document.PageCount);
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(0));
            }
        }

        [Fact]
        public void RejectsInvalidPageIndices() {
            byte[] bundled = ReadBundled();
            DjVuEncoder encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions());

            Assert.Throws<ArgumentOutOfRangeException>(() => encoder.ExtractPage(bundled, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => encoder.ReorderPages(bundled, new[] { 0, 5 }));
            Assert.Throws<ArgumentException>(() => encoder.RemovePages(bundled, new[] { 0, 1 }));
        }

        private static byte[] ReadBundled() {
            return File.ReadAllBytes(NativeTestEnvironment.Asset("bundled.djvu"));
        }
    }
}

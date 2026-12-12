// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu;
using Saraff.DjVu.Native;

namespace Saraff.DjVu.Tests {

    public sealed class DjVuDocumentTests {

        [Fact]
        public void OpensSinglePageDocument() {
            byte[] bytes = TestDjVu.SinglePage();

            using (var stream = new MemoryStream(bytes))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuDocumentType.SinglePage, document.DocumentType);
                Assert.Equal(1, document.PageCount);
                Assert.Equal(2, document.Chunks.Count);

                DjVuChunkNode? info = Assert.Single(document.FindChunks(DjVuChunkIds.Info));
                Assert.Equal(10, document.ReadChunkData(info).Length);

                int descendants = 0;
                foreach (DjVuChunkNode node in document.Descendants()) {
                    descendants++;
                }
                Assert.Equal(2, descendants);
            }
        }

        [Fact]
        public void CountsBundledPages() {
            byte[] bytes = TestDjVu.Bundled(3);

            using (var stream = new MemoryStream(bytes))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                Assert.Equal(3, document.PageCount);
                Assert.Equal(5, document.Chunks.Count);
                Assert.Equal(3, Count(document.FindForms(DjVuChunkIds.FormDjVu)));
            }
        }

        [SkippableFact]
        public void UsesDirectoryOrderForBundledPages() {
            NativeTestEnvironment.RequireShim();

            byte[] pattern = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            byte[] photo = File.ReadAllBytes(NativeTestEnvironment.Asset("photo.djvu"));
            var backend = new NativeDjVuEncoderBackend();
            byte[] directory = backend.EncodeDirm(
                new[] { DataSize(pattern), DataSize(photo) },
                true,
                "page");
            byte[] bundle = DjVuContainerEditor.CreateBundled(new[] { pattern, photo }, directory, null);

            int directoryDataOffset = -1;
            using (var stream = new MemoryStream(bundle))
            using (DjVuReader reader = DjVuReader.Create(stream)) {
                reader.ReadHeader();
                DjVuChunk? chunk;
                while ((chunk = reader.ReadChunk()) != null) {
                    if (!chunk.IsForm && chunk.Id == DjVuChunkIds.Dirm) {
                        directoryDataOffset = checked((int)chunk.DataOffset);
                        break;
                    }
                    if (chunk.IsForm) {
                        reader.SkipForm();
                    }
                }
            }
            Assert.True(directoryDataOffset >= 0);

            byte[] reordered = (byte[])bundle.Clone();
            for (int i = 0; i < 4; i++) {
                int first = directoryDataOffset + 3 + i;
                int second = directoryDataOffset + 7 + i;
                byte value = reordered[first];
                reordered[first] = reordered[second];
                reordered[second] = value;
            }

            using (var stream = new MemoryStream(reordered))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(2, document.PageCount);
                Assert.Equal(16, document.ReadPageInfo(0).Width);
                Assert.Equal(24, document.ReadPageInfo(1).Width);
                Assert.Equal(DjVuPageType.Photo, document.OpenPage(0).Type);
                Assert.Equal(DjVuPageType.Bitonal, document.OpenPage(1).Type);
            }
        }

        private static int DataSize(byte[] page) {
            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                return page.Length - (document.Header.HasMagic ? 4 : 0);
            }
        }

        [Fact]
        public void MaxPagesLimitIsEnforced() {
            byte[] bytes = TestDjVu.Bundled(2);

            using (var stream = new MemoryStream(bytes)) {
                Assert.Throws<DjVuLimitExceededException>(
                    () => DjVuDocument.Open(stream, new DjVuReaderOptions { MaxPages = 1 }));
            }
        }

        [Fact]
        public void LeaveOpenFalseDisposesStream() {
            byte[] bytes = TestDjVu.SinglePage();
            var stream = new MemoryStream(bytes);

            using (DjVuDocument document = DjVuDocument.Open(
                stream,
                new DjVuReaderOptions { LeaveOpen = false })) {
                Assert.Equal(1, document.PageCount);
            }

            Assert.False(stream.CanRead);
        }

        [Fact]
        public void ReadChunkDataRejectsFormChunks() {
            byte[] bytes = TestDjVu.Bundled(1);

            using (var stream = new MemoryStream(bytes))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuChunkNode page = Assert.Single(document.FindForms(DjVuChunkIds.FormDjVu));
                Assert.Throws<System.InvalidOperationException>(() => document.ReadChunkData(page));
            }
        }

        private static int Count(System.Collections.Generic.IEnumerable<DjVuChunkNode> nodes) {
            int count = 0;
            foreach (DjVuChunkNode node in nodes) {
                count++;
            }
            return count;
        }
    }
}

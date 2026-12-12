// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class IffContainerTests {

        [Fact]
        public void ReaderRoundTripsSinglePage() {
            byte[] bytes = TestDjVu.SinglePage();

            using (var stream = new MemoryStream(bytes))
            using (DjVuReader reader = DjVuReader.Create(stream)) {
                DjVuHeader header = reader.ReadHeader();
                Assert.Equal(DjVuChunkIds.FormDjVu, header.FormType);
                Assert.True(header.HasMagic);
                Assert.Equal(DjVuDocumentType.SinglePage, header.DocumentType);

                DjVuChunk? info = reader.ReadChunk();
                Assert.NotNull(info);
                Assert.Equal(DjVuChunkIds.Info, info!.Id);
                Assert.Equal(1, info.Depth);
                Assert.Equal(10, reader.ReadChunkData().Length);

                DjVuChunk? sjbz = reader.ReadChunk();
                Assert.NotNull(sjbz);
                Assert.Equal(DjVuChunkIds.Sjbz, sjbz!.Id);
                Assert.Equal(new byte[] { 1, 2, 3 }, reader.ReadChunkData());

                Assert.Null(reader.ReadChunk());
            }
        }

        [Fact]
        public void WriterAlignsOddChunks() {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Anta, new byte[] { 1, 2, 3 });
                    writer.WriteChunk(DjVuChunkIds.Info, new byte[] { 9 });
                    writer.Complete();
                }

                byte[] bytes = stream.ToArray();
                using (var readerStream = new MemoryStream(bytes))
                using (DjVuReader reader = DjVuReader.Create(readerStream)) {
                    reader.ReadHeader();
                    DjVuChunk? anta = reader.ReadChunk();
                    Assert.NotNull(anta);
                    Assert.Equal(3, anta!.DataLength);
                    Assert.Equal(0, anta.NextOffset % 2);
                    Assert.Equal(new byte[] { 1, 2, 3 }, reader.ReadChunkData());

                    DjVuChunk? info = reader.ReadChunk();
                    Assert.NotNull(info);
                    Assert.Equal(DjVuChunkIds.Info, info!.Id);
                    Assert.Equal(new byte[] { 9 }, reader.ReadChunkData());
                }
            }
        }

        [Fact]
        public void ReaderTraversesNestedFormsDepthFirst() {
            byte[] bytes = TestDjVu.Bundled(1);

            using (var stream = new MemoryStream(bytes))
            using (DjVuReader reader = DjVuReader.Create(stream)) {
                reader.ReadHeader();

                DjVuChunk? dirm = reader.ReadChunk();
                Assert.NotNull(dirm);
                Assert.Equal(DjVuChunkIds.Dirm, dirm!.Id);
                Assert.Equal(1, dirm.Depth);
                reader.ReadChunkData();

                DjVuChunk? navm = reader.ReadChunk();
                Assert.NotNull(navm);
                Assert.Equal(DjVuChunkIds.Navm, navm!.Id);
                reader.ReadChunkData();

                DjVuChunk? page = reader.ReadChunk();
                Assert.NotNull(page);
                Assert.True(page!.IsForm);
                Assert.Equal(DjVuChunkIds.FormDjVu, page.FormType);
                Assert.Equal(1, page.Depth);

                DjVuChunk? info = reader.ReadChunk();
                Assert.NotNull(info);
                Assert.Equal(DjVuChunkIds.Info, info!.Id);
                Assert.Equal(2, info.Depth);
                reader.ReadChunkData();

                DjVuChunk? sjbz = reader.ReadChunk();
                Assert.NotNull(sjbz);
                Assert.Equal(DjVuChunkIds.Sjbz, sjbz!.Id);
                Assert.Equal(2, sjbz.Depth);
                reader.ReadChunkData();

                Assert.Null(reader.ReadChunk());
            }
        }

        [Fact]
        public void SkipFormJumpsToSibling() {
            byte[] bytes = TestDjVu.Bundled(1);

            using (var stream = new MemoryStream(bytes))
            using (DjVuReader reader = DjVuReader.Create(stream)) {
                reader.ReadHeader();
                reader.ReadChunk();
                reader.ReadChunkData();
                reader.ReadChunk();
                reader.ReadChunkData();

                DjVuChunk? page = reader.ReadChunk();
                Assert.NotNull(page);
                Assert.True(page!.IsForm);

                reader.SkipForm();
                Assert.Null(reader.ReadChunk());
            }
        }

        [Fact]
        public void RequiredMagicIsEnforced() {
            byte[] bytes = TestDjVu.SinglePageWithoutMagic();

            using (var stream = new MemoryStream(bytes)) {
                using (DjVuReader reader = DjVuReader.Create(stream)) {
                    Assert.Throws<DjVuFormatException>(() => reader.ReadHeader());
                }
            }

            using (var stream = new MemoryStream(bytes))
            using (DjVuReader reader = DjVuReader.Create(
                stream,
                new DjVuReaderOptions { RequireMagic = false })) {
                DjVuHeader header = reader.ReadHeader();
                Assert.False(header.HasMagic);
                Assert.Equal(DjVuChunkIds.FormDjVu, header.FormType);
            }
        }

        [Fact]
        public void TruncatedFormIsRejected() {
            byte[] bytes = TestDjVu.SinglePage();
            byte[] truncated = new byte[bytes.Length - 1];
            Buffer.BlockCopy(bytes, 0, truncated, 0, truncated.Length);

            using (var stream = new MemoryStream(truncated))
            using (DjVuReader reader = DjVuReader.Create(stream)) {
                Assert.Throws<DjVuFormatException>(() => reader.ReadHeader());
            }
        }

        [Fact]
        public void TruncatedChunkIsRejected() {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Info, new byte[10]);
                    writer.Complete();
                }

                byte[] bytes = stream.ToArray();
                bytes[8] = 0;
                bytes[9] = 0;
                bytes[10] = 0;
                bytes[11] = 40;

                using (var truncated = new MemoryStream(bytes))
                using (DjVuReader reader = DjVuReader.Create(truncated)) {
                    Assert.Throws<DjVuFormatException>(() => reader.ReadHeader());
                }
            }
        }

        [Fact]
        public void ChunkLimitIsEnforcedOnRead() {
            byte[] bytes = TestDjVu.SinglePage();

            using (var stream = new MemoryStream(bytes))
            using (DjVuReader reader = DjVuReader.Create(
                stream,
                new DjVuReaderOptions { MaxChunkBytes = 2 })) {
                reader.ReadHeader();
                reader.ReadChunk();
                Assert.Throws<DjVuLimitExceededException>(() => reader.ReadChunkData());
            }
        }

        [Fact]
        public void DepthLimitIsEnforced() {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVm);
                    writer.BeginForm(DjVuChunkIds.FormDjVu);
                    writer.BeginForm(DjVuChunkIds.FormDjVi);
                    writer.WriteChunk(DjVuChunkIds.Info, new byte[10]);
                    writer.EndForm();
                    writer.EndForm();
                    writer.Complete();
                }

                using (var readerStream = new MemoryStream(stream.ToArray()))
                using (DjVuReader reader = DjVuReader.Create(
                    readerStream,
                    new DjVuReaderOptions { MaxDepth = 1 })) {
                    reader.ReadHeader();
                    reader.ReadChunk();
                    Assert.Throws<DjVuLimitExceededException>(() => reader.ReadChunk());
                }
            }
        }

        [Fact]
        public void WriterRejectsChunksAfterCompletion() {
            using (var stream = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                writer.WriteHeader(DjVuChunkIds.FormDjVu);
                writer.WriteChunk(DjVuChunkIds.Info, new byte[10]);
                writer.Complete();

                Assert.Throws<InvalidOperationException>(
                    () => writer.WriteChunk(DjVuChunkIds.Sjbz, new byte[1]));
                Assert.Throws<InvalidOperationException>(
                    () => writer.BeginForm(DjVuChunkIds.FormDjVi));
            }
        }

        [Fact]
        public void InvalidRootChunkIsRejected() {
            byte[] bytes = new byte[] {
                (byte)'A', (byte)'T', (byte)'&', (byte)'T',
                (byte)'J', (byte)'U', (byte)'N', (byte)'K',
                0, 0, 0, 4,
                (byte)'D', (byte)'J', (byte)'V', (byte)'U'
            };

            using (var stream = new MemoryStream(bytes))
            using (DjVuReader reader = DjVuReader.Create(stream)) {
                Assert.Throws<DjVuFormatException>(() => reader.ReadHeader());
            }
        }

        [Fact]
        public void InvalidChunkIdentifierIsRejected() {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Info, new byte[10]);
                    writer.Complete();
                }

                byte[] bytes = stream.ToArray();
                bytes[16] = 0x01;

                using (var readerStream = new MemoryStream(bytes))
                using (DjVuReader reader = DjVuReader.Create(readerStream)) {
                    reader.ReadHeader();
                    Assert.Throws<DjVuFormatException>(() => reader.ReadChunk());
                }
            }
        }
    }
}

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class CodecRegistryTests {

        private sealed class DummyCodec : IDjVuChunkCodec {

            public DummyCodec(string chunkId) {
                this.ChunkId = chunkId;
            }

            public string ChunkId { get; }

            public bool CanDecode => true;

            public bool CanEncode => true;

            public DjVuCodecResult Decode(byte[] data, DjVuCodecContext context) {
                return DjVuCodecResult.FromData(data);
            }

            public IReadOnlyList<byte[]> Encode(DjVuCodecResult value, DjVuCodecContext context) {
                return new[] { value.Data ?? Array.Empty<byte>() };
            }
        }

        [Fact]
        public void EmptyRegistryContainsNoCodecs() {
            DjVuCodecRegistry registry = DjVuCodecRegistry.CreateEmpty();
            Assert.Empty(registry.ChunkIds);
        }

        [Fact]
        public void RegisterAndReplaceByChunkId() {
            DjVuCodecRegistry registry = DjVuCodecRegistry.CreateEmpty();
            var first = new DummyCodec(DjVuChunkIds.Bg44);
            var second = new DummyCodec(DjVuChunkIds.Bg44);

            registry.RegisterOrReplace(first);
            Assert.True(registry.TryGet(DjVuChunkIds.Bg44, out IDjVuChunkCodec? found));
            Assert.Same(first, found);

            registry.RegisterOrReplace(second);
            Assert.True(registry.TryGet(DjVuChunkIds.Bg44, out found));
            Assert.Same(second, found);
        }

        [Fact]
        public void RejectsIdentifiersThatAreNotFourCharacters() {
            DjVuCodecRegistry registry = DjVuCodecRegistry.CreateEmpty();
            Assert.Throws<ArgumentException>(() => registry.RegisterOrReplace(new DummyCodec("BAD")));
        }

        [Fact]
        public void ContextExposesDefaults() {
            var context = new DjVuCodecContext(100, 200);
            Assert.Equal(100, context.Width);
            Assert.Equal(200, context.Height);
            Assert.Empty(context.Tags);
        }
    }
}

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.IO;
using BenchmarkDotNet.Attributes;
using Saraff.DjVu;

namespace Saraff.DjVu.Benchmarks {

    [MemoryDiagnoser]
    public class IffBenchmarks {

        private byte[] _singlePage = System.Array.Empty<byte>();
        private byte[] _payload = System.Array.Empty<byte>();

        [GlobalSetup]
        public void Setup() {
            this._payload = new byte[64 * 1024];
            for (int i = 0; i < this._payload.Length; i++) {
                this._payload[i] = (byte)i;
            }

            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Info, new byte[10]);
                    writer.WriteChunk(DjVuChunkIds.Sjbz, this._payload);
                    writer.Complete();
                }
                this._singlePage = stream.ToArray();
            }
        }

        [Benchmark]
        public byte[] WriteSinglePage() {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Info, new byte[10]);
                    writer.WriteChunk(DjVuChunkIds.Sjbz, this._payload);
                    writer.Complete();
                }
                return stream.ToArray();
            }
        }

        [Benchmark]
        public long ReadSinglePage() {
            long total = 0;
            using (var stream = new MemoryStream(this._singlePage))
            using (DjVuReader reader = DjVuReader.Create(stream)) {
                reader.ReadHeader();
                DjVuChunk? chunk;
                while ((chunk = reader.ReadChunk()) != null) {
                    if (!chunk.IsForm) {
                        total += reader.ReadChunkData().Length;
                    }
                }
            }
            return total;
        }
    }
}

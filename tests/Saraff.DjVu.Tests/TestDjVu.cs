// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.IO;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    internal static class TestDjVu {

        public static byte[] InfoBytes(
            int width,
            int height,
            int dpi = 300,
            int gamma10 = 22,
            byte flags = 1) {

            var data = new byte[10];
            data[0] = (byte)(width >> 8);
            data[1] = (byte)width;
            data[2] = (byte)(height >> 8);
            data[3] = (byte)height;
            data[4] = 26;
            data[5] = 0;
            data[6] = (byte)dpi;
            data[7] = (byte)(dpi >> 8);
            data[8] = (byte)gamma10;
            data[9] = flags;
            return data;
        }

        public static byte[] SinglePage() {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Info, InfoBytes(100, 200));
                    writer.WriteChunk(DjVuChunkIds.Sjbz, new byte[] { 1, 2, 3 });
                    writer.Complete();
                }
                return stream.ToArray();
            }
        }

        public static byte[] Bundled(int pages) {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVm);
                    writer.WriteChunk(DjVuChunkIds.Dirm, new byte[] { 1, 0, 0, 0 });
                    writer.WriteChunk(DjVuChunkIds.Navm, new byte[] { 9, 9, 9 });

                    for (int i = 0; i < pages; i++) {
                        writer.BeginForm(DjVuChunkIds.FormDjVu);
                        writer.WriteChunk(DjVuChunkIds.Info, InfoBytes(100 + i, 200 + i));
                        writer.WriteChunk(DjVuChunkIds.Sjbz, new byte[] { (byte)i });
                        writer.EndForm();
                    }

                    writer.Complete();
                }
                return stream.ToArray();
            }
        }

        public static byte[] SinglePageWithoutMagic() {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(
                    stream,
                    new DjVuWriterOptions { WriteMagic = false })) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Info, new byte[10]);
                    writer.Complete();
                }
                return stream.ToArray();
            }
        }
    }
}

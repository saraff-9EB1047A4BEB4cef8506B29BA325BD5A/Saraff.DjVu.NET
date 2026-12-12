// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.IO;
using Saraff.DjVu;
using Saraff.DjVu.Cli;

namespace Saraff.DjVu.Tests {

    public sealed class ThumbnailTests {

        [SkippableFact]
        public void RendersGeneratedThumbnail() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("pattern.djvu"))) {
                DjVuBitmap? thumbnail = document.RenderThumbnail(0, new DjVuRenderOptions {
                    ThumbnailSize = 64
                });
                Assert.NotNull(thumbnail);
                Assert.True(thumbnail!.Width > 0 && thumbnail.Height > 0);
                Assert.True(thumbnail.Width <= 64 && thumbnail.Height <= 64);
                Assert.True(thumbnail.Data.Length > 0);
            }
        }

        [SkippableFact]
        public void WritesAndRemovesThumbnail() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                Cli = new DjVuCliOptions {
                    ToolDirectory = CliTestEnvironment.ToolDirectory
                }
            });

            byte[] withThumbnail = encoder.SetThumbnails(page, 64);

            using (var stream = new MemoryStream(withThumbnail))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                int forms = 0;
                foreach (DjVuChunkNode form in document.FindForms(DjVuChunkIds.FormThum)) {
                    forms++;
                }
                Assert.True(forms >= 1);

                DjVuBitmap? thumbnail = document.RenderThumbnail(0, new DjVuRenderOptions {
                    ThumbnailSize = 64
                });
                Assert.NotNull(thumbnail);
                Assert.True(thumbnail!.Width <= 64);
                Assert.True(thumbnail.Height <= 64);
            }

            byte[] withoutThumbnail = encoder.RemoveThumbnails(withThumbnail);
            using (var stream = new MemoryStream(withoutThumbnail))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                int forms = 0;
                foreach (DjVuChunkNode form in document.FindForms(DjVuChunkIds.FormThum)) {
                    forms++;
                }
                Assert.Equal(0, forms);
            }
        }
    }
}

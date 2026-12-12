// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.IO;
using Saraff.DjVu;
using Saraff.DjVu.Cli;

namespace Saraff.DjVu.Tests {

    public sealed class TextWritingTests {

        [SkippableFact]
        public void WritesAndRemovesHiddenText() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            DjVuEncoder encoder = CreateEncoder();

            string text = "(page 0 0 24 16 (line 0 0 24 16 (word 1 1 12 10 \"Hello\")))";
            byte[] withText = encoder.SetPageText(page, text);

            using (var stream = new MemoryStream(withText))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                string? read = document.GetPageText(0);
                Assert.NotNull(read);
                Assert.Contains("Hello", read);
            }

            byte[] withoutText = encoder.RemovePageText(withText);
            using (var stream = new MemoryStream(withoutText))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Null(document.GetPageText(0));
            }
        }

        [SkippableFact]
        public void WritesAndRemovesAnnotations() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            DjVuEncoder encoder = CreateEncoder();

            string annotations = "(background #FFFFFF)\n(maparea \"https://example.com\" () (rect 1 1 10 10))";
            byte[] withAnnotations = encoder.SetPageAnnotations(page, annotations);

            using (var stream = new MemoryStream(withAnnotations))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                string? read = document.GetPageAnnotations(0);
                Assert.NotNull(read);
                Assert.Contains("example.com", read);
            }

            byte[] withoutAnnotations = encoder.RemovePageAnnotations(withAnnotations);
            using (var stream = new MemoryStream(withoutAnnotations))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Null(document.GetPageAnnotations(0));
            }
        }

        private static DjVuEncoder CreateEncoder() {
            return new DjVuEncoder(new DjVuEncoderOptions {
                Cli = new DjVuCliOptions {
                    ToolDirectory = CliTestEnvironment.ToolDirectory
                }
            });
        }
    }
}

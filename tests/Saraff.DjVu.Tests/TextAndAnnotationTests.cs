// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.IO;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class TextAndAnnotationTests {

        [SkippableFact]
        public void ReadsHiddenText() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("text.djvu"))) {
                string? text = document.GetPageText(0);
                Assert.NotNull(text);
                Assert.Contains("Hello", text);
            }

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("pattern.djvu"))) {
                Assert.Null(document.GetPageText(0));
            }
        }

        [SkippableFact]
        public void ReadsPageAnnotations() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("annotation.djvu"))) {
                string? annotations = document.GetPageAnnotations(0);
                Assert.NotNull(annotations);
                Assert.Contains("maparea", annotations);
                Assert.Contains("example.com", annotations);
            }

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("pattern.djvu"))) {
                Assert.Null(document.GetPageAnnotations(0));
            }
        }

        [SkippableFact]
        public void ReadsTextFromStreamDocument() {
            NativeTestEnvironment.Require();

            using (var stream = File.OpenRead(NativeTestEnvironment.Asset("text.djvu")))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                string? text = document.GetPageText(0);
                Assert.NotNull(text);
                Assert.Contains("Hello", text);
            }
        }
    }
}

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.Collections.Generic;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class MetadataAndOutlineTests {

        [SkippableFact]
        public void ReadsPageMetadata() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("metadata.djvu"))) {
                IReadOnlyDictionary<string, string> metadata = document.GetPageMetadata(0);
                Assert.Equal("My Title", metadata["title"]);
                Assert.Equal("Jane Doe", metadata["author"]);
            }

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("pattern.djvu"))) {
                Assert.Empty(document.GetPageMetadata(0));
            }
        }

        [SkippableFact]
        public void ReadsDocumentMetadata() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("metadata.djvu"))) {
                IReadOnlyDictionary<string, string> metadata = document.GetDocumentMetadata();
                Assert.Equal("My Title", metadata["title"]);
            }
        }

        [SkippableFact]
        public void ReadsOutline() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("outline.djvu"))) {
                string? outline = document.GetOutline();
                Assert.NotNull(outline);
                Assert.Contains("Page 1", outline);
                Assert.Contains("Photo", outline);
            }

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("pattern.djvu"))) {
                Assert.Null(document.GetOutline());
            }
        }
    }
}

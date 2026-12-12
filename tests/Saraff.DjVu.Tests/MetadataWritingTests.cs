// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.Collections.Generic;
using System.IO;
using Saraff.DjVu;
using Saraff.DjVu.Cli;

namespace Saraff.DjVu.Tests {

    public sealed class MetadataWritingTests {

        [SkippableFact]
        public void WritesAndRemovesMetadata() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            DjVuEncoder encoder = CreateEncoder();

            var metadata = new Dictionary<string, string> {
                { "title", "My Title" },
                { "author", "Jane Doe" }
            };

            byte[] withMetadata = encoder.SetMetadata(page, metadata);

            using (var stream = new MemoryStream(withMetadata))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                IReadOnlyDictionary<string, string> read = document.GetPageMetadata(0);
                Assert.Equal("My Title", read["title"]);
                Assert.Equal("Jane Doe", read["author"]);
            }

            byte[] withoutMetadata = encoder.RemoveMetadata(withMetadata);
            using (var stream = new MemoryStream(withoutMetadata))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Empty(document.GetPageMetadata(0));
            }
        }

        [SkippableFact]
        public void WritesMetadataWithShimAndPreservesAnnotations() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("annotation.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            var metadata = new Dictionary<string, string> {
                { "title", "Native Title" },
                { "author", "Native Author" }
            };

            byte[] withMetadata = encoder.SetMetadata(page, metadata);

            using (var stream = new MemoryStream(withMetadata))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                IReadOnlyDictionary<string, string> read = document.GetPageMetadata(0);
                Assert.Equal("Native Title", read["title"]);
                Assert.Equal("Native Author", read["author"]);

                DjVuPageAnnotations annotations = document.GetPageAnnotationsInfo(0);
                Assert.Equal("#FFFFFF", annotations.BackgroundColor);
                Assert.Single(annotations.Links);
                Assert.Equal("https://example.com", annotations.Links[0].Url);
            }
        }

        [SkippableFact]
        public void WritesMetadataWithShimWithoutExistingAnnotations() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] withMetadata = encoder.SetMetadata(
                page,
                new Dictionary<string, string> { { "title", "Fresh" } });

            using (var stream = new MemoryStream(withMetadata))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal("Fresh", document.GetPageMetadata(0)["title"]);
            }
        }

        [SkippableFact]
        public void WritesAndRemovesOutline() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            DjVuEncoder encoder = CreateEncoder();

            byte[] withOutline = encoder.SetOutline(
                page,
                "(bookmarks (\"Page 1\" \"#1\"))");

            using (var stream = new MemoryStream(withOutline))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                string? outline = document.GetOutline();
                Assert.NotNull(outline);
                Assert.Contains("Page 1", outline);
            }

            byte[] withoutOutline = encoder.RemoveOutline(withOutline);
            using (var stream = new MemoryStream(withoutOutline))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Null(document.GetOutline());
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

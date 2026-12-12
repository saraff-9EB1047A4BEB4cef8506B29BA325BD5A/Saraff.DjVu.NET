// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Threading;
using Saraff.DjVu;
using Saraff.DjVu.Cli;

namespace Saraff.DjVu.Tests {

    public sealed class LinkTests {

        [SkippableFact]
        public void ReadsLinksAndBackground() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("annotation.djvu"))) {
                DjVuPageAnnotations annotations = document.GetPageAnnotationsInfo(0);
                Assert.Equal("#FFFFFF", annotations.BackgroundColor);
                Assert.Single(annotations.Links);

                DjVuLink link = annotations.Links[0];
                Assert.Equal("https://example.com", link.Url);
                Assert.Equal(string.Empty, link.Comment);
                Assert.Single(link.Areas);
                Assert.Equal(DjVuLinkAreaType.Rect, link.Areas[0].Type);
                Assert.Equal(new[] { 1, 1, 10, 10 }, link.Areas[0].Points);
            }
        }

        [SkippableFact]
        public void WritesLinksAndBackground() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                Cli = new DjVuCliOptions {
                    ToolDirectory = CliTestEnvironment.ToolDirectory
                }
            });

            var links = new[] {
                new DjVuLink(
                    "https://example.com",
                    "Example",
                    new[] { DjVuLinkArea.Rect(1, 2, 10, 6) },
                    "_blank"),
                new DjVuLink(
                    "#1",
                    "First page",
                    new[] { DjVuLinkArea.Poly(0, 0, 12, 0, 12, 8, 0, 8) })
            };

            byte[] withLinks = encoder.SetLinks(page, links, "#EEEEEE");

            using (var stream = new MemoryStream(withLinks))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuPageAnnotations annotations = document.GetPageAnnotationsInfo(0);
                Assert.Equal("#EEEEEE", annotations.BackgroundColor);
                Assert.Equal(2, annotations.Links.Count);

                DjVuLink first = annotations.Links[0];
                Assert.Equal("https://example.com", first.Url);
                Assert.Equal("_blank", first.Target);
                Assert.Equal("Example", first.Comment);
                Assert.Equal(DjVuLinkAreaType.Rect, first.Areas[0].Type);

                DjVuLink second = annotations.Links[1];
                Assert.Equal("#1", second.Url);
                Assert.Null(second.Target);
                Assert.Equal(DjVuLinkAreaType.Poly, second.Areas[0].Type);
                Assert.Equal(8, second.Areas[0].Points.Count);

                Assert.Equal(2, document.GetLinks(0).Count);
                Assert.Equal("#EEEEEE", document.GetBackgroundColor(0));
            }
        }

        [SkippableFact]
        public void WritesLinksWithShim() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("annotation.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            var links = new[] {
                new DjVuLink(
                    "https://example.com",
                    "Example",
                    new[] { DjVuLinkArea.Rect(1, 2, 10, 6) },
                    "_blank")
            };

            byte[] withLinks = encoder.SetLinks(page, links, "#DDEEFF");

            using (var stream = new MemoryStream(withLinks))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuPageAnnotations annotations = document.GetPageAnnotationsInfo(0);
                Assert.Equal("#DDEEFF", annotations.BackgroundColor);
                Assert.Single(annotations.Links);
                Assert.Equal("https://example.com", annotations.Links[0].Url);
                Assert.Equal("_blank", annotations.Links[0].Target);
            }
        }


        [SkippableFact]
        public void WritesLinksWithShimOnSharedAnnotations() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("metadata.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] withLinks = encoder.SetLinks(
                page,
                0,
                new[] {
                    new DjVuLink("https://example.com", "Example",
                        new[] { DjVuLinkArea.Rect(1, 2, 10, 6) })
                },
                "#DDEEFF");

            using (var stream = new MemoryStream(withLinks))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuPageAnnotations annotations = document.GetPageAnnotationsInfo(0);
                Assert.Equal("#DDEEFF", annotations.BackgroundColor);
                Assert.Single(annotations.Links);
                Assert.Equal("https://example.com", annotations.Links[0].Url);
                Assert.Equal("My Title", document.GetPageMetadata(0)["title"]);
            }
        }

        [SkippableTheory]
        [InlineData(DjVuBackendPreference.Native)]
        [InlineData(DjVuBackendPreference.Cli)]
        public void SetLinksPreservesLocalMetadataAndOtherAnnotations(DjVuBackendPreference backend) {
            NativeTestEnvironment.Require();
            if (backend == DjVuBackendPreference.Cli) {
                CliTestEnvironment.RequireDjvuUsed();
            } else {
                NativeTestEnvironment.RequireShim();
            }
            var encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions(backend));
            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            page = encoder.SetPageAnnotations(page,
                "(metadata (title \"Keep me\")) (background #ABCDEF) (zoom width) "
                + "(xmp \"value with \\\"quotes\\\" and (parens)\") (custom (nested value)) "
                + "(maparea \"https://old.example\" \"old\" (rect 1 1 8 8))");
            byte[] result = encoder.SetLinks(page, new[] {
                new DjVuLink("https://new.example", "New", new[] { DjVuLinkArea.Rect(1, 1, 8, 8) })
            });
            using (var stream = new MemoryStream(result))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal("Keep me", document.GetPageMetadata(0)["title"]);
                Assert.Equal("#ABCDEF", document.GetBackgroundColor(0));
                Assert.Equal("https://new.example", Assert.Single(document.GetLinks(0)).Url);
                string? annotations = document.GetPageAnnotations(0);
                Assert.Contains("(zoom width)", annotations);
                Assert.Contains("(xmp ", annotations);
                Assert.Contains("(custom (nested value))", annotations);
            }
        }

        [SkippableTheory]
        [InlineData(DjVuBackendPreference.Native)]
        [InlineData(DjVuBackendPreference.Cli)]
        public void PageEditsDoNotRewriteFirstPageOrSharedAnnotations(DjVuBackendPreference backend) {
            NativeTestEnvironment.Require();
            CliTestEnvironment.RequireDjvuUsed();
            if (backend == DjVuBackendPreference.Native) {
                NativeTestEnvironment.RequireShim();
            }
            var encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions(backend));
            byte[] bundle = CreateBundleWithSharedAnnotations();
            using (var source = new MemoryStream(bundle))
            using (DjVuDocument before = DjVuDocument.Open(source)) {
                Assert.Equal(2, before.PageCount);
                Assert.Equal("Inherited", before.GetPageMetadata(0)["author"]);
                Assert.Equal("Inherited", before.GetPageMetadata(1)["author"]);
                Assert.Throws<ArgumentOutOfRangeException>(() => encoder.SetPageAnnotations(bundle, before.PageCount, ""));
                Assert.Throws<ArgumentOutOfRangeException>(() => encoder.SetPageAnnotationsInfo(bundle, before.PageCount, new DjVuPageAnnotations(null)));
                Assert.Throws<ArgumentOutOfRangeException>(() => encoder.SetLinks(bundle, before.PageCount, Array.Empty<DjVuLink>()));
                Assert.Throws<ArgumentOutOfRangeException>(() => encoder.RemovePageAnnotations(bundle, before.PageCount));
                Assert.Throws<ArgumentOutOfRangeException>(() => encoder.SetMetadata(bundle, before.PageCount, before.GetPageMetadata(0)));
                Assert.Throws<ArgumentOutOfRangeException>(() => encoder.RemoveMetadata(bundle, before.PageCount));

                byte[] result = encoder.SetPageAnnotations(bundle, 1, "(zoom width) (metadata (title \"Page two\"))");
                result = encoder.SetLinks(result, 1, new[] {
                    new DjVuLink("https://new.example", "New", new[] { DjVuLinkArea.Rect(1, 1, 8, 8) })
                });
                using (var edited = new MemoryStream(result))
                using (DjVuDocument after = DjVuDocument.Open(edited)) {
                    Assert.Equal(before.GetPageAnnotations(0), after.GetPageAnnotations(0));
                    Assert.Equal("Page two", after.GetPageMetadata(1)["title"]);
                    Assert.Equal("Inherited", after.GetPageMetadata(1)["author"]);
                    Assert.Equal("https://new.example", Assert.Single(after.GetLinks(1)).Url);
                    Assert.Equal(SharedAnnotationData(before), SharedAnnotationData(after));
                }

                result = encoder.SetMetadata(result, 1, new System.Collections.Generic.Dictionary<string, string> { { "title", "Changed" } });
                result = encoder.RemoveMetadata(result, 1);
                using (var edited = new MemoryStream(result))
                using (DjVuDocument after = DjVuDocument.Open(edited)) {
                    Assert.Equal("Inherited", after.GetPageMetadata(1)["author"]);
                    Assert.False(after.GetPageMetadata(1).ContainsKey("title"));
                    Assert.Single(after.GetLinks(1));
                }

                result = encoder.RemovePageAnnotations(result, 1);
                using (var edited = new MemoryStream(result))
                using (DjVuDocument after = DjVuDocument.Open(edited)) {
                    Assert.Equal(before.GetPageAnnotations(0), after.GetPageAnnotations(0));
                    Assert.Equal("Inherited", after.GetPageMetadata(1)["author"]);
                    Assert.Empty(after.GetLinks(1));
                    Assert.Equal(SharedAnnotationData(before), SharedAnnotationData(after));
                }
            }
        }

        private static byte[] CreateBundleWithSharedAnnotations() {
            string directory = Path.Combine(Path.GetTempPath(), "saraff-djvu-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try {
                string path = Path.Combine(directory, "bundle.djvu");
                File.Copy(NativeTestEnvironment.Asset("bundled.djvu"), path);
                File.WriteAllText(Path.Combine(directory, "shared.txt"), "(metadata (author \"Inherited\"))");
                string tool = new DjVuCliOptions { ToolDirectory = CliTestEnvironment.ToolDirectory }.ResolveDjvuUsed()!;
                ProcessResult result = ProcessRunner.Run(tool,
                    new[] { "bundle.djvu", "-e", "create-shared-ant; set-ant shared.txt", "-s" },
                    TimeSpan.FromSeconds(30), CancellationToken.None, directory);
                Assert.True(result.ExitCode == 0, result.StandardError);
                return File.ReadAllBytes(path);
            } finally {
                Directory.Delete(directory, true);
            }
        }

        private static byte[] SharedAnnotationData(DjVuDocument document) {
            DjVuChunkNode shared = Assert.Single(document.FindForms(DjVuChunkIds.FormDjVi));
            return document.ReadChunkData(Assert.Single(shared.Children));
        }

        [Fact]
        public void LinkAreaValidatesCoordinates() {
            Assert.Throws<System.ArgumentException>(
                () => new DjVuLinkArea(DjVuLinkAreaType.Rect, new[] { 1, 2, 3 }));
            Assert.Throws<System.ArgumentException>(
                () => new DjVuLinkArea(DjVuLinkAreaType.Poly, new[] { 1, 2, 3 }));
            Assert.Throws<System.ArgumentException>(
                () => new DjVuLink("url", "comment", new DjVuLinkArea[0]));
        }
    }
}


// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.Collections.Generic;
using System.IO;
using System.Linq;
using Saraff.DjVu;
using Saraff.DjVu.Cli;
using Saraff.DjVu.Native;

namespace Saraff.DjVu.Tests {

    public sealed class BookmarkTests {

        [SkippableFact]
        public void ReadsBookmarksFromOutline() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("outline.djvu"))) {
                IReadOnlyList<DjVuBookmark> bookmarks = document.GetBookmarks();
                Assert.Equal(2, bookmarks.Count);
                Assert.Equal("Page 1", bookmarks[0].Title);
                Assert.Equal("#1", bookmarks[0].Target);
                Assert.Equal(1, bookmarks[0].PageNumber);
                Assert.Equal("Photo", bookmarks[1].Title);
                Assert.Equal("#2", bookmarks[1].Target);
            }
        }

        [SkippableFact]
        public void WritesNestedBookmarks() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                Cli = new DjVuCliOptions {
                    ToolDirectory = CliTestEnvironment.ToolDirectory
                }
            });

            var bookmarks = new[] {
                new DjVuBookmark("Chapter 1", "#1", new[] {
                    new DjVuBookmark("Section 1.1", "#1")
                }),
                new DjVuBookmark("Website", "https://example.com")
            };

            byte[] withBookmarks = encoder.SetBookmarks(page, bookmarks);

            using (var stream = new MemoryStream(withBookmarks))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                IReadOnlyList<DjVuBookmark> read = document.GetBookmarks();
                Assert.Equal(2, read.Count);
                Assert.Equal("Chapter 1", read[0].Title);
                Assert.Single(read[0].Children);
                Assert.Equal("Section 1.1", read[0].Children[0].Title);
                Assert.Equal("Website", read[1].Title);
                Assert.Null(read[1].PageNumber);
            }
        }

        [SkippableFact]
        public void WritesNestedBookmarksWithShimOnBundledDocument() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] bundled = File.ReadAllBytes(NativeTestEnvironment.Asset("bundled.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            var bookmarks = new[] {
                new DjVuBookmark("Chapter", "#1", new[] {
                    new DjVuBookmark("Section", "#2")
                })
            };

            byte[] withBookmarks = encoder.SetBookmarks(bundled, bookmarks);
            Assert.Equal(ReadDirectory(bundled), ReadDirectory(withBookmarks));

            byte[] withoutBookmarks = encoder.RemoveOutline(withBookmarks);
            Assert.Equal(ReadDirectory(bundled), ReadDirectory(withoutBookmarks));

            using (var stream = new MemoryStream(withoutBookmarks))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Empty(document.GetBookmarks());
                for (int i = 0; i < document.PageCount; i++) {
                    Assert.True(document.RenderPage(i).Width > 0);
                }
            }

            using (var stream = new MemoryStream(withBookmarks))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                Assert.Equal(2, document.PageCount);

                IReadOnlyList<DjVuBookmark> read = document.GetBookmarks();
                Assert.Single(read);
                Assert.Equal("Chapter", read[0].Title);
                Assert.Single(read[0].Children);
                Assert.Equal("Section", read[0].Children[0].Title);
                for (int i = 0; i < document.PageCount; i++) {
                    Assert.True(document.RenderPage(i).Width > 0);
                }
            }
        }

        private static IReadOnlyList<(string Name, DjVuDirmFileType Type)> ReadDirectory(byte[] data) {
            using (var stream = new MemoryStream(data))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                DjVuChunkNode directory = parsed.Chunks.First(chunk => chunk.Id == DjVuChunkIds.Dirm);
                return new NativeDjVuEncoderBackend().DecodeDirmFiles(parsed.ReadChunkData(directory))
                    .Select(file => (file.Name, file.Type))
                    .ToArray();
            }
        }

        [SkippableFact]
        public void WritesNestedBookmarksWithShimOnSinglePage() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] page = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            byte[] withBookmarks = encoder.SetBookmarks(page, new[] {
                new DjVuBookmark("Only", "#1")
            });

            using (var stream = new MemoryStream(withBookmarks))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                Assert.Equal(1, document.PageCount);
                Assert.Equal("Only", document.GetBookmarks()[0].Title);

                DjVuPageInfo info = document.ReadPageInfo(0);
                Assert.Equal(TestPattern.Width, info.Width);
                Assert.Equal(TestPattern.Height, info.Height);

                DjVuBitmap bitmap = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(TestPattern.BuildBits(), bitmap.Data);
            }
        }

        [Fact]
        public void BookmarkModelExposesPageNumberAndChildren() {
            var child = new DjVuBookmark("Section", "#7");
            var bookmark = new DjVuBookmark("Chapter", "#3", new[] { child });

            Assert.Equal(3, bookmark.PageNumber);
            Assert.Equal(7, child.PageNumber);
            Assert.Single(bookmark.Children);
            Assert.Same(child, bookmark.Children[0]);
            Assert.Null(new DjVuBookmark("External", "https://example.com").PageNumber);
        }
    }
}

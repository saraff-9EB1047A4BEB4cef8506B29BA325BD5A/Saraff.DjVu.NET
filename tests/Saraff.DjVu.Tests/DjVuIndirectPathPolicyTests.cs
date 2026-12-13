// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Text;
using System.Threading;
using Saraff.DjVu.Native;

namespace Saraff.DjVu.Tests {

    public sealed class DjVuIndirectPathPolicyTests {

        private const string PageName = "page0001.djvu";

        [SkippableFact]
        public void AcceptsIndirectDocumentInsideConfiguredRoot() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateIndex(1));
                File.WriteAllBytes(Path.Combine(directory, PageName), CreatePage());

                string result = DjVuIndirectPathPolicy.ValidateIndirectDocument(
                    index,
                    new DjVuReaderOptions { IndirectRoot = directory });

                Assert.Equal(Path.GetFullPath(index), result);
            } finally {
                DeleteDirectory(directory);
            }
        }

        [SkippableFact]
        public void AcceptsIndirectDocumentWithDefaultRoot() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateIndex(1));
                File.WriteAllBytes(Path.Combine(directory, PageName), CreatePage());

                string result = DjVuIndirectPathPolicy.ValidateIndirectDocument(index);

                Assert.Equal(Path.GetFullPath(index), result);
            } finally {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public void RejectsIndexOutsideConfiguredRoot() {
            string root = NewDirectory();
            string other = NewDirectory();
            try {
                string index = Path.Combine(other, "document.djvu");
                File.WriteAllBytes(index, CreateIndex());

                Assert.Throws<ArgumentException>(() => DjVuIndirectPathPolicy.ValidateIndirectDocument(
                    index,
                    new DjVuReaderOptions { IndirectRoot = root }));
            } finally {
                DeleteDirectory(root);
                DeleteDirectory(other);
            }
        }

        [SkippableTheory]
        [InlineData("../page.djvu")]
        [InlineData("..\\page.djvu")]
        [InlineData("/page.djvu")]
        [InlineData("\\page.djvu")]
        [InlineData("C:\\page.djvu")]
        public void RejectsIncludeOutsideConfiguredRoot(string includeName) {
            string directory = NewDirectory();
            try {
                File.WriteAllBytes(Path.Combine(directory, "document.djvu"), CreateIndex(1));
                File.WriteAllBytes(Path.Combine(directory, PageName), CreatePage(includeName));

                Assert.Throws<ArgumentException>(() => DjVuIndirectPathPolicy.ValidateIndirectDocument(
                    Path.Combine(directory, "document.djvu"),
                    new DjVuReaderOptions { IndirectRoot = directory }));
            } finally {
                DeleteDirectory(directory);
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData(".")]
        [InlineData("..")]
        [InlineData("sub\\page.djvu")]
        [InlineData("sub/page.djvu")]
        [InlineData("/page.djvu")]
        [InlineData("C:\\page.djvu")]
        [InlineData("page.djvu:stream")]
        [InlineData("NUL.djvu")]
        [InlineData("CON")]
        [InlineData("page.")]
        [InlineData("page ")]
        [InlineData("page\u0001.djvu")]
        public void RejectsUnsafeRelativeNames(string name) {
            Assert.Throws<ArgumentException>(() => DjVuIndirectPathPolicy.ValidateRelativeName(name));
        }

        [SkippableFact]
        public void RejectsUnsafeIncludeWhenOpeningDocument() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateIndex(1));
                File.WriteAllBytes(Path.Combine(directory, PageName), CreatePage("../evil.djvu"));

                Assert.Throws<ArgumentException>(() => DjVuDocument.Open(index));
            } finally {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public void RejectsTooManyIndirectFiles() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateDeclaredIndex(2));
                File.WriteAllBytes(Path.Combine(directory, PageName), CreatePage());

                Assert.Throws<DjVuLimitExceededException>(() => DjVuIndirectPathPolicy.ValidateIndirectDocument(
                    index,
                    new DjVuReaderOptions { MaxIndirectFiles = 1 }));
            } finally {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public void RejectsTooManyIndirectBytes() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateIndex());
                File.WriteAllBytes(Path.Combine(directory, PageName), CreatePage());

                Assert.Throws<DjVuLimitExceededException>(() => DjVuIndirectPathPolicy.ValidateIndirectDocument(
                    index,
                    new DjVuReaderOptions { MaxIndirectBytes = 1 }));
            } finally {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public void RejectsDeclaredDirmCountOverLimit() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateDeclaredIndex(10_001));

                Assert.Throws<DjVuLimitExceededException>(() => DjVuIndirectPathPolicy.ValidateIndirectDocument(
                    index,
                    new DjVuReaderOptions { MaxIndirectFiles = 10_000 }));
            } finally {
                DeleteDirectory(directory);
            }
        }

        [SkippableFact]
        public void RejectsMissingInclude() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateIndex(1));
                File.WriteAllBytes(Path.Combine(directory, PageName), CreatePage("missing.djvu"));

                Assert.Throws<DjVuFormatException>(() => DjVuIndirectPathPolicy.ValidateIndirectDocument(index));
            } finally {
                DeleteDirectory(directory);
            }
        }

        [SkippableFact]
        public void RejectsCyclicIncludes() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateIndex(1));
                File.WriteAllBytes(Path.Combine(directory, PageName), CreatePage("page0002.djvu"));
                File.WriteAllBytes(Path.Combine(directory, "page0002.djvu"), CreatePage(PageName));

                Assert.Throws<DjVuFormatException>(() => DjVuIndirectPathPolicy.ValidateIndirectDocument(index));
            } finally {
                DeleteDirectory(directory);
            }
        }

        [SkippableFact]
        public void RejectsSelfInclude() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateIndex(1));
                File.WriteAllBytes(Path.Combine(directory, PageName), CreatePage(PageName));

                Assert.Throws<DjVuFormatException>(() => DjVuIndirectPathPolicy.ValidateIndirectDocument(index));
            } finally {
                DeleteDirectory(directory);
            }
        }

        [SkippableFact]
        public void RejectsReachableComponentWithMalformedChunk() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                File.WriteAllBytes(index, CreateIndex(1));
                File.WriteAllBytes(Path.Combine(directory, PageName), CreateMalformedPage());

                DjVuFormatException exception = Assert.Throws<DjVuFormatException>(
                    () => DjVuIndirectPathPolicy.ValidateIndirectDocument(index));
                Assert.Contains(PageName, exception.Message);
            } finally {
                DeleteDirectory(directory);
            }
        }

        [SkippableFact]
        public void RejectsReparsePointComponent() {
            string directory = NewDirectory();
            try {
                string index = Path.Combine(directory, "document.djvu");
                string page = Path.Combine(directory, "page0002.djvu");
                string link = Path.Combine(directory, PageName);
                File.WriteAllBytes(index, CreateIndex(1));
                File.WriteAllBytes(page, CreatePage());
                Skip.IfNot(TryCreateFileSymbolicLink(link, page), "Symbolic links are not supported on this platform.");

                Assert.Throws<IOException>(() => DjVuIndirectPathPolicy.ValidateIndirectDocument(index));
            } finally {
                DeleteDirectory(directory);
            }
        }

        private static byte[] CreateIndex(int componentCount = 0) {
            byte[] directory;
            if (componentCount == 0) {
                directory = new byte[] { 1, 0, 0 };
            } else {
                NativeTestEnvironment.RequireShim();
                var sizes = new int[componentCount];
                for (int i = 0; i < sizes.Length; i++) {
                    sizes[i] = 1;
                }
                directory = new NativeDjVuEncoderBackend().EncodeDirm(sizes, false, "page");
            }
            return CreateIndexDocument(directory);
        }

        private static byte[] CreateDeclaredIndex(int componentCount) {
            return CreateIndexDocument(new[] {
                (byte)1,
                (byte)(componentCount >> 8),
                (byte)componentCount
            });
        }

        private static byte[] CreateIndexDocument(byte[] directory) {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVm);
                    writer.WriteChunk(DjVuChunkIds.Dirm, directory);
                    writer.Complete();
                }
                return stream.ToArray();
            }
        }

        private static byte[] CreatePage(string? includeName = null) {
            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    if (includeName != null) {
                        writer.WriteChunk(
                            DjVuChunkIds.Incl,
                            Encoding.ASCII.GetBytes(includeName + "\0"));
                    }
                    writer.Complete();
                }
                return stream.ToArray();
            }
        }

        private static byte[] CreateMalformedPage() {
            var page = new byte[24];
            Encoding.ASCII.GetBytes(DjVuChunkIds.Magic).CopyTo(page, 0);
            Encoding.ASCII.GetBytes(DjVuChunkIds.Form).CopyTo(page, 4);
            page[11] = 12;
            Encoding.ASCII.GetBytes(DjVuChunkIds.FormDjVu).CopyTo(page, 12);
            Encoding.ASCII.GetBytes(DjVuChunkIds.Incl).CopyTo(page, 16);
            page[23] = 100;
            return page;
        }

        private static bool TryCreateFileSymbolicLink(string path, string target) {
#if NET6_0_OR_GREATER
            try {
                File.CreateSymbolicLink(path, target);
                return true;
            } catch (IOException) {
            } catch (UnauthorizedAccessException) {
            } catch (PlatformNotSupportedException) {
            } catch (NotSupportedException) {
            } catch (ArgumentException) {
            }
#endif
            return false;
        }

        private static string NewDirectory() {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-indirect-policy-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void DeleteDirectory(string directory) {
            for (int attempt = 0; attempt < 20; attempt++) {
                try {
                    if (Directory.Exists(directory)) {
                        Directory.Delete(directory, true);
                    }
                    return;
                } catch (IOException) when (attempt < 19) {
                    Thread.Sleep(50);
                } catch (UnauthorizedAccessException) when (attempt < 19) {
                    Thread.Sleep(50);
                }
            }
        }
    }
}

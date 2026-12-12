// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class ExternalSharedAnnotationTests {

        [SkippableFact]
        public void WritesExternalSharedAnnotations() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            string directory = CopyAsset();
                string document = Path.Combine(directory, "document.djvu");
                var encoder = NativeEncoder();
                string annotations =
                    "(background #DDEEFF)\n"
                    + "(maparea \"https://example.com\" \"Example\" (rect 1 2 10 6))\n"
                    + "(metadata (author \"Jane Doe\") (title \"My Title\"))";

                DjVuIndirectDocumentResult result = encoder.SetExternalSharedAnnotations(
                    document,
                    annotations);

                using (DjVuDocument parsed = DjVuDocument.Open(result.DocumentPath)) {
                    Assert.Equal(1, parsed.PageCount);
                    Assert.Single(parsed.GetLinks(0));
                    Assert.Equal("#DDEEFF", parsed.GetBackgroundColor(0));
                    Assert.Equal("My Title", parsed.GetPageMetadata(0)["title"]);
                }

        }

        [SkippableFact]
        public void WritesExternalSharedMetadata() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            string directory = CopyAsset();
            string document = Path.Combine(directory, "document.djvu");
            var encoder = NativeEncoder();
            encoder.SetExternalSharedAnnotations(
                document,
                "(background #DDEEFF)\n(maparea \"https://example.com\" \"Example\" (rect 1 2 10 6))");

            DjVuIndirectDocumentResult result = encoder.SetExternalSharedMetadata(
                document,
                new Dictionary<string, string> { { "title", "Updated" } });

            using (DjVuDocument parsed = DjVuDocument.Open(result.DocumentPath)) {
                Assert.Equal("Updated", parsed.GetPageMetadata(0)["title"]);
                Assert.Single(parsed.GetLinks(0));
                Assert.Equal("#DDEEFF", parsed.GetBackgroundColor(0));
            }

        }


        [SkippableFact]
        public void RemovesExternalSharedMetadataAndAnnotations() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            string directory = CopyAsset();
            string document = Path.Combine(directory, "document.djvu");
            var encoder = NativeEncoder();
            encoder.SetExternalSharedAnnotations(
                document,
                "(background #DDEEFF)\n(maparea \"https://example.com\" \"Example\" (rect 1 2 10 6))\n(metadata (title \"Temp\"))");

            DjVuIndirectDocumentResult afterMetadata = encoder.RemoveExternalSharedMetadata(document);
            using (DjVuDocument parsed = DjVuDocument.Open(afterMetadata.DocumentPath)) {
                Assert.Empty(parsed.GetPageMetadata(0));
                Assert.Single(parsed.GetLinks(0));
                Assert.Equal("#DDEEFF", parsed.GetBackgroundColor(0));
            }

            DjVuIndirectDocumentResult afterAnnotations = encoder.RemoveExternalSharedAnnotations(document);
            using (DjVuDocument parsed = DjVuDocument.Open(afterAnnotations.DocumentPath)) {
                Assert.Empty(parsed.GetLinks(0));
                Assert.Null(parsed.GetBackgroundColor(0));
            }
        }

        [SkippableFact]
        public void PreCanceledEditLeavesIndexAndSharedUnchanged() {
            NativeTestEnvironment.RequireShim();
            string directory = CopyAsset();
            try {
                string index = Path.Combine(directory, "document.djvu");
                string shared = Path.Combine(directory, "shared_anno.iff");
                byte[] originalIndex = File.ReadAllBytes(index);
                byte[] originalShared = File.ReadAllBytes(shared);

                Assert.Throws<OperationCanceledException>(() => NativeEncoder().RemoveExternalSharedAnnotations(index,
                    new DjVuEncodeOptions { CancellationToken = new CancellationToken(true) }));

                Assert.Equal(originalIndex, File.ReadAllBytes(index));
                Assert.Equal(originalShared, File.ReadAllBytes(shared));
                Assert.Empty(Directory.GetDirectories(directory));
            } finally {
                Directory.Delete(directory, true);
            }
        }

        [SkippableFact]
        public void RejectsComponentNameThatAliasesTheIndex() {
            NativeTestEnvironment.RequireShim();
            string directory = CopyAsset();
            try {
                string index = Path.Combine(directory, "document.djvu");
                string shared = Path.Combine(directory, "shared_anno.iff");
                byte[] originalIndex = File.ReadAllBytes(index);
                File.Delete(shared);
                File.Move(index, shared);

                Assert.Throws<DjVuFormatException>(() => NativeEncoder().RemoveExternalSharedAnnotations(shared));

                Assert.Equal(originalIndex, File.ReadAllBytes(shared));
                Assert.Empty(Directory.GetDirectories(directory));
            } finally {
                Directory.Delete(directory, true);
            }
        }

        [SkippableFact]
        public void RejectsBundledDirectoryFlagBeforeEditingSharedFile() {
            NativeTestEnvironment.RequireShim();
            string directory = CopyAsset();
            try {
                string index = Path.Combine(directory, "document.djvu");
                string shared = Path.Combine(directory, "shared_anno.iff");
                byte[] flaggedIndex = File.ReadAllBytes(index);
                const int fixtureDirectoryHeader = 24;
                Assert.Equal(1, flaggedIndex[fixtureDirectoryHeader]);
                flaggedIndex[fixtureDirectoryHeader] |= 0x80;
                File.WriteAllBytes(index, flaggedIndex);
                byte[] originalShared = File.ReadAllBytes(shared);

                Assert.Throws<NotSupportedException>(() => NativeEncoder().RemoveExternalSharedAnnotations(index));

                Assert.Equal(flaggedIndex, File.ReadAllBytes(index));
                Assert.Equal(originalShared, File.ReadAllBytes(shared));
                Assert.Empty(Directory.GetDirectories(directory));
            } finally {
                Directory.Delete(directory, true);
            }
        }

        [SkippableFact]
        public void RestoresSharedFileIfIndexReplacementFails() {
            Skip.IfNot(Path.DirectorySeparatorChar == '\\', "Windows denies replacement while the index is open without delete sharing.");
            NativeTestEnvironment.RequireShim();
            string directory = CopyAsset();
            try {
                string index = Path.Combine(directory, "document.djvu");
                string shared = Path.Combine(directory, "shared_anno.iff");
                byte[] originalIndex = File.ReadAllBytes(index);
                byte[] originalShared = File.ReadAllBytes(shared);

                using (var lockedIndex = new FileStream(index, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                    Exception? error = Record.Exception(() => NativeEncoder().RemoveExternalSharedAnnotations(index));
                    Assert.True(error is IOException || error is UnauthorizedAccessException, error?.ToString());
                }

                Assert.Equal(originalIndex, File.ReadAllBytes(index));
                Assert.Equal(originalShared, File.ReadAllBytes(shared));
                Assert.Empty(Directory.GetDirectories(directory));
            } finally {
                Directory.Delete(directory, true);
            }
        }

        private static string CopyAsset() {
            string source = Path.GetDirectoryName(
                NativeTestEnvironment.Asset("external-shared/document.djvu"))!;
            string destination = Path.Combine(
                Path.GetTempPath(),
                "saraff-external-shared-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source)) {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
            }
            return destination;
        }

        private static DjVuEncoder NativeEncoder() {
            return new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });
        }
    }
}






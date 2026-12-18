// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class ProgressAndSubsetTests {

        [SkippableFact]
        public void ConvertsSubsetInRequestedOrderAndReportsProgress() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("bundled.djvu"))) {
                if (document.PageCount < 2) {
                    return;
                }
                int[] selected = { document.PageCount - 1, 0 };
                var progress = new CollectingProgress();
                using (var output = new MemoryStream()) {
                    var options = new DjVuToTiffOptions {
                        Compression = TiffCompression.LZW,
                        WritePageNumber = true
                    };
                    var converter = new DjVuToTiffConverter(options);
                    converter.ConvertPages(document, selected, output, progress: progress);
                    output.Position = 0;
                    Assert.Equal(2, CountPages(output));
                    output.Position = 0;
                    List<IReadOnlyList<int>> pageNumbers = ReadPageNumbers(output);
                    Assert.Equal(new[] { 1, 2 }, pageNumbers[0]);
                    Assert.Equal(new[] { 2, 2 }, pageNumbers[1]);

                    using (var firstExpectedStream = new MemoryStream())
                    using (var secondExpectedStream = new MemoryStream()) {
                        converter.ConvertPage(document, selected[0], firstExpectedStream, options);
                        converter.ConvertPage(document, selected[1], secondExpectedStream, options);
                        firstExpectedStream.Position = 0;
                        secondExpectedStream.Position = 0;
                        DjVuBitmap expectedFirst = TiffPageDecoder.DecodePage(firstExpectedStream);
                        DjVuBitmap expectedSecond = TiffPageDecoder.DecodePage(secondExpectedStream);
                        output.Position = 0;
                        DjVuBitmap first = TiffPageDecoder.DecodePage(output, 0);
                        output.Position = 0;
                        DjVuBitmap second = TiffPageDecoder.DecodePage(output, 1);
                        Assert.Equal(expectedFirst.Width, first.Width);
                        Assert.Equal(expectedFirst.Height, first.Height);
                        Assert.Equal(expectedFirst.Data, first.Data);
                        Assert.Equal(expectedSecond.Width, second.Width);
                        Assert.Equal(expectedSecond.Height, second.Height);
                        Assert.Equal(expectedSecond.Data, second.Data);
                    }
                }

                Assert.Equal(6, progress.Values.Count);
                Assert.Equal(selected[0], progress.Values[0].SourcePageIndex);
                Assert.Equal(0, progress.Values[0].OutputPageIndex);
                Assert.Equal(2, progress.Values[0].OutputPageCount);
                Assert.Equal(DjVuToTiffStage.Rendering, progress.Values[0].Stage);
                Assert.Equal(DjVuToTiffStage.Writing, progress.Values[1].Stage);
                Assert.Equal(DjVuToTiffStage.Completed, progress.Values[2].Stage);
                Assert.Equal(selected[1], progress.Values[3].SourcePageIndex);
                Assert.Equal(1, progress.Values[3].OutputPageIndex);
                Assert.Equal(DjVuToTiffStage.Completed, progress.Values[5].Stage);
            }
        }

        [SkippableFact]
        public void CancelsConversionDuringProgress() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("bundled.djvu")))
            using (var output = new MemoryStream()) {
                using (var cancellation = new CancellationTokenSource()) {
                    var progress = new CollectingProgress(value => {
                        if (value.Stage == DjVuToTiffStage.Completed) {
                            cancellation.Cancel();
                        }
                    });
                    var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                        Compression = TiffCompression.LZW
                    });
                    Assert.Throws<OperationCanceledException>(() => converter.ConvertDocument(
                        document,
                        output,
                        options: null,
                        cancellationToken: cancellation.Token,
                        progress: progress));
                }
            }
        }

        [SkippableFact]
        public void CancelsPageConversionWithPreCancelledToken() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("pattern.djvu")))
            using (var output = new MemoryStream()) {
                using (var cancellation = new CancellationTokenSource()) {
                    cancellation.Cancel();
                    var converter = new DjVuToTiffConverter();
                    Assert.Throws<OperationCanceledException>(() => converter.ConvertPage(
                        document,
                        0,
                        output,
                        options: null,
                        cancellationToken: cancellation.Token));
                }
            }
        }

        [SkippableFact]
        public void RejectsInvalidSubsetIndices() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("bundled.djvu")))
            using (var output = new MemoryStream()) {
                var converter = new DjVuToTiffConverter();
                Assert.Throws<ArgumentNullException>(() => converter.ConvertPages(document, null!, output));
                Assert.Throws<ArgumentException>(() => converter.ConvertPages(document, Array.Empty<int>(), output));
                Assert.Throws<ArgumentOutOfRangeException>(() => converter.ConvertPages(document, new[] { -1 }, output));
                Assert.Throws<ArgumentOutOfRangeException>(() => converter.ConvertPages(document, new[] { document.PageCount }, output));
                Assert.Throws<ArgumentException>(() => converter.ConvertPages(document, new[] { 0, 0 }, output));
            }
        }

        [SkippableFact]
        public void CleansTemporaryFileWhenFileConversionIsCancelled() {
            BridgeTestEnvironment.Require();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-tiff-cancel-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try {
                string source = BridgeTestEnvironment.Asset("bundled.djvu");
                string destination = Path.Combine(directory, "output.tif");
                using (var cancellation = new CancellationTokenSource()) {
                    var progress = new CollectingProgress(value => {
                        if (value.Stage == DjVuToTiffStage.Completed) {
                            cancellation.Cancel();
                        }
                    });
                    var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                        Compression = TiffCompression.LZW,
                        WriteSidecar = true
                    });
                    Assert.Throws<OperationCanceledException>(() => converter.ConvertFile(
                        source,
                        destination,
                        null,
                        cancellation.Token,
                        progress));
                }

                Assert.False(File.Exists(destination));
                Assert.False(File.Exists(destination + ".metadata.json"));
                Assert.Empty(Directory.GetFiles(directory));
            } finally {
                if (Directory.Exists(directory)) {
                    Directory.Delete(directory, true);
                }
            }
        }

        [SkippableFact]
        public void SnapshotsSubsetBeforeReportingProgress() {
            BridgeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("bundled.djvu"))) {
                if (document.PageCount < 2) {
                    return;
                }
                var selected = new List<int> { document.PageCount - 1, 0 };
                var progress = new CollectingProgress(value => {
                    if (value.Stage == DjVuToTiffStage.Completed && value.OutputPageIndex == 0) {
                        selected[1] = selected[0];
                    }
                });
                using (var output = new MemoryStream()) {
                    var converter = new DjVuToTiffConverter(new DjVuToTiffOptions {
                        Compression = TiffCompression.LZW
                    });
                    converter.ConvertPages(document, selected, output, progress: progress);
                    output.Position = 0;
                    Assert.Equal(2, CountPages(output));
                }

                List<DjVuToTiffProgress> completed = progress.Values.FindAll(
                    value => value.Stage == DjVuToTiffStage.Completed);
                Assert.Equal(2, completed.Count);
                Assert.Equal(selected[0], completed[0].SourcePageIndex);
                Assert.Equal(0, completed[1].SourcePageIndex);
                Assert.Equal(1, completed[1].OutputPageIndex);
            }
        }

        [SkippableFact]
        public void RemapsOutlineForFilePageSubset() {
            BridgeTestEnvironment.Require();
            BridgeTestEnvironment.RequireShim();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-tiff-outline-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try {
                byte[] bundled = File.ReadAllBytes(BridgeTestEnvironment.Asset("bundled.djvu"));
                using (var stream = new MemoryStream(bundled))
                using (DjVuDocument document = DjVuDocument.Open(stream)) {
                    if (document.PageCount < 2) {
                        return;
                    }
                }

                var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                    BackendPreference = DjVuBackendPreference.Native,
                    AllowCliFallback = false
                });
                byte[] outlined = encoder.SetBookmarks(bundled, new[] {
                    new DjVuBookmark("First", "#1", new[] {
                        new DjVuBookmark("Second nested", "#2")
                    }),
                    new DjVuBookmark("Second", "#2")
                });
                string source = Path.Combine(directory, "source.djvu");
                File.WriteAllBytes(source, outlined);

                var options = new DjVuToTiffOptions {
                    Compression = TiffCompression.LZW,
                    WriteSidecar = true
                };
                var converter = new DjVuToTiffConverter(options);

                string single = Path.Combine(directory, "single.tif");
                converter.ConvertFilePages(source, single, new[] { 1 }, options);
                IReadOnlyList<DjVuBookmark> singleBookmarks = DjVuBookmarks.Parse(
                    DjVuTiffSidecarSerializer.ReadFile(single + ".metadata.json").Outline);
                Assert.Equal(2, singleBookmarks.Count);
                Assert.Equal("Second nested", singleBookmarks[0].Title);
                Assert.Equal("#1", singleBookmarks[0].Target);
                Assert.Equal("Second", singleBookmarks[1].Title);
                Assert.Equal("#1", singleBookmarks[1].Target);

                string reordered = Path.Combine(directory, "reordered.tif");
                converter.ConvertFilePages(source, reordered, new[] { 1, 0 }, options);
                IReadOnlyList<DjVuBookmark> reorderedBookmarks = DjVuBookmarks.Parse(
                    DjVuTiffSidecarSerializer.ReadFile(reordered + ".metadata.json").Outline);
                Assert.Equal(2, reorderedBookmarks.Count);
                Assert.Equal("First", reorderedBookmarks[0].Title);
                Assert.Equal("#2", reorderedBookmarks[0].Target);
                Assert.Single(reorderedBookmarks[0].Children);
                Assert.Equal("Second nested", reorderedBookmarks[0].Children[0].Title);
                Assert.Equal("#1", reorderedBookmarks[0].Children[0].Target);
                Assert.Equal("Second", reorderedBookmarks[1].Title);
                Assert.Equal("#1", reorderedBookmarks[1].Target);
            } finally {
                if (Directory.Exists(directory)) {
                    Directory.Delete(directory, true);
                }
            }
        }

        [SkippableFact]
        public void ConvertsSubsetWithSidecarAlignedToOutputPages() {
            BridgeTestEnvironment.Require();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-tiff-subset-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try {
                string destination = Path.Combine(directory, "output.tif");
                using (DjVuDocument document = DjVuDocument.Open(BridgeTestEnvironment.Asset("bundled.djvu"))) {
                    if (document.PageCount < 2) {
                        return;
                    }
                    int[] selected = { 1, 0 };
                    var options = new DjVuToTiffOptions {
                        Compression = TiffCompression.LZW,
                        WriteSidecar = true,
                        WritePageNumber = true
                    };
                    var converter = new DjVuToTiffConverter(options);
                    converter.ConvertFilePages(
                        BridgeTestEnvironment.Asset("bundled.djvu"),
                        destination,
                        selected,
                        options);

                    string sidecarPath = destination + ".metadata.json";
                    Assert.True(File.Exists(destination));
                    Assert.True(File.Exists(sidecarPath));
                    DjVuTiffSidecar sidecar = DjVuTiffSidecarSerializer.ReadFile(sidecarPath);
                    Assert.Equal(selected.Length, sidecar.Pages.Count);
                    for (int i = 0; i < selected.Length; i++) {
                        Assert.Equal(i, sidecar.Pages[i].Index);
                        AssertMetadataEqual(document.GetPageMetadata(selected[i]), sidecar.Pages[i].Metadata);
                        Assert.Equal(document.GetPageText(selected[i]), sidecar.Pages[i].Text);
                        Assert.Equal(document.GetPageAnnotations(selected[i]), sidecar.Pages[i].Annotations);
                    }
                    using (var stream = new MemoryStream(File.ReadAllBytes(destination))) {
                        List<IReadOnlyList<int>> pageNumbers = ReadPageNumbers(stream);
                        Assert.Equal(2, pageNumbers.Count);
                        Assert.Equal(new[] { 1, 2 }, pageNumbers[0]);
                        Assert.Equal(new[] { 2, 2 }, pageNumbers[1]);
                    }
                }
            } finally {
                if (Directory.Exists(directory)) {
                    Directory.Delete(directory, true);
                }
            }
        }

        [SkippableFact]
        public void RollsBackTiffWhenSidecarCommitFails() {
            BridgeTestEnvironment.Require();

            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-tiff-atomic-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try {
                string source = BridgeTestEnvironment.Asset("bundled.djvu");
                string destination = Path.Combine(directory, "output.tif");
                byte[] original = { 1, 2, 3, 4, 5 };
                File.WriteAllBytes(destination, original);
                string sidecarDirectory = Path.Combine(directory, "sidecar-dir");
                Directory.CreateDirectory(sidecarDirectory);
                var options = new DjVuToTiffOptions {
                    Compression = TiffCompression.LZW,
                    WriteSidecar = true,
                    SidecarPath = sidecarDirectory
                };
                var converter = new DjVuToTiffConverter(options);

                Assert.Throws<DjVuTiffSidecarException>(() => converter.ConvertFile(
                    source,
                    destination,
                    options));

                Assert.Equal(original, File.ReadAllBytes(destination));
                Assert.Equal(new[] { destination }, Directory.GetFiles(directory));
                Assert.Empty(Directory.GetFiles(sidecarDirectory));
            } finally {
                if (Directory.Exists(directory)) {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static int CountPages(Stream stream) {
            using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                LeaveOpen = true,
                Codecs = TiffDjVuCodecs.CreateRegistry()
            })) {
                reader.ReadHeader();
                int count = 0;
                while (true) {
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    if (page == null) {
                        return count;
                    }
                    using (page) {
                        count++;
                    }
                }
            }
        }

        private static List<IReadOnlyList<int>> ReadPageNumbers(Stream stream) {
            var result = new List<IReadOnlyList<int>>();
            using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                LeaveOpen = true,
                Codecs = TiffDjVuCodecs.CreateRegistry()
            })) {
                reader.ReadHeader();
                while (true) {
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, new TiffToDjVuOptions());
                    if (page == null) {
                        return result;
                    }
                    using (page) {
                        result.Add(page.PageNumber.ToArray());
                    }
                }
            }
        }

        private static void AssertMetadataEqual(
            IReadOnlyDictionary<string, string> expected,
            IReadOnlyDictionary<string, string> actual) {

            Assert.Equal(expected.Count, actual.Count);
            foreach (KeyValuePair<string, string> pair in expected) {
                Assert.True(actual.TryGetValue(pair.Key, out string? value));
                Assert.Equal(pair.Value, value);
            }
        }

        private sealed class CollectingProgress : IProgress<DjVuToTiffProgress> {

            private readonly Action<DjVuToTiffProgress>? _callback;

            public CollectingProgress(Action<DjVuToTiffProgress>? callback = null) {
                this._callback = callback;
            }

            public List<DjVuToTiffProgress> Values { get; } = new List<DjVuToTiffProgress>();

            public void Report(DjVuToTiffProgress value) {
                this.Values.Add(value);
                this._callback?.Invoke(value);
            }
        }
    }
}

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class NativeBundlingTests {

        [SkippableFact]
        public void BundlesMultiplePagesNatively() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            DjVuEncoder encoder = NativeEncoder();
            byte[] bitonal = encoder.EncodePage(
                TestPattern.CreateBitmap(),
                new DjVuEncodeOptions { Lossless = true });
            byte[] photo = encoder.EncodePhotoPage(
                TestPhoto.CreateRgb(),
                new DjVuEncodeOptions { Quality = 90 });

            byte[] bundled = encoder.EncodeDocument(new[] { bitonal, photo });

            using (var stream = new MemoryStream(bundled))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(DjVuDocumentType.Bundled, document.DocumentType);
                Assert.Equal(2, document.PageCount);
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));
                Assert.Equal(DjVuPageType.Photo, document.GetPageType(1));

                DjVuBitmap first = document.RenderPage(0, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.BilevelMsb
                });
                Assert.Equal(TestPattern.BuildBits(), first.Data);

                DjVuBitmap second = document.RenderPage(1, new DjVuRenderOptions {
                    PixelFormat = DjVuPixelFormat.Rgb24
                });
                TestPhoto.AssertDominant(second, 4, 4, 0);
            }
        }

        [SkippableFact]
        public void WritesIndirectDocumentNatively() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            DjVuEncoder encoder = NativeEncoder();
            byte[] bitonal = encoder.EncodePage(
                TestPattern.CreateBitmap(),
                new DjVuEncodeOptions { Lossless = true });
            byte[] photo = encoder.EncodePhotoPage(
                TestPhoto.CreateRgb(),
                new DjVuEncodeOptions { Quality = 90 });

            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-native-indirect-" + Guid.NewGuid().ToString("N"));
            try {
                DjVuIndirectDocumentResult result = encoder.EncodeIndirectDocument(
                    directory,
                    "document.djvu",
                    new[] { bitonal, photo });

                Assert.True(File.Exists(result.DocumentPath));
                Assert.Equal(2, result.AssociatedFiles.Count);
                foreach (string file in result.AssociatedFiles) {
                    Assert.True(File.Exists(file));
                }

                using (DjVuDocument document = DjVuDocument.Open(result.DocumentPath)) {
                    Assert.True(document.IsIndirect);
                    Assert.Equal(2, document.PageCount);
                    Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));
                    Assert.Equal(DjVuPageType.Photo, document.GetPageType(1));

                    DjVuBitmap first = document.RenderPage(0, new DjVuRenderOptions {
                        PixelFormat = DjVuPixelFormat.BilevelMsb
                    });
                    Assert.Equal(TestPattern.BuildBits(), first.Data);
                }
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        [SkippableFact]
        public void EncodeDocumentToStreamTruncatesOutputAndWritesFromStart() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            DjVuEncoder encoder = NativeEncoder();
            byte[] page = encoder.EncodePage(
                TestPattern.CreateBitmap(),
                new DjVuEncodeOptions { Lossless = true });

            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-native-stream-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try {
                string pageFile = Path.Combine(directory, "page0001.djvu");
                File.WriteAllBytes(pageFile, page);

                using (var output = new MemoryStream()) {
                    var stale = new byte[4096];
                    for (int i = 0; i < stale.Length; i++) {
                        stale[i] = 0xAB;
                    }
                    output.Write(stale, 0, stale.Length);
                    output.Position = 128;

                    encoder.EncodeDocumentToStream(new[] { pageFile }, output);

                    byte[] expected = File.ReadAllBytes(pageFile);
                    Assert.Equal(expected.Length, (int)output.Length);
                    Assert.Equal(output.Length, output.Position);
                    Assert.Equal(expected, output.ToArray());
                }
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        private static DjVuEncoder NativeEncoder() {
            return new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });
        }
    }
}

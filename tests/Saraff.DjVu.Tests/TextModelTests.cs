// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.IO;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class TextModelTests {

        [SkippableFact]
        public void ReadsStructuredText() {
            NativeTestEnvironment.Require();

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("text.djvu"))) {
                DjVuPageText? page = document.GetPageTextInfo(0);
                Assert.NotNull(page);
                Assert.Single(page!.Lines);
                Assert.Single(page.Lines[0].Words);

                DjVuTextWord word = page.Lines[0].Words[0];
                Assert.Equal("Hello", word.Text);
                Assert.Equal(1, word.X);
                Assert.Equal(1, word.Y);
                Assert.Equal(11, word.Width);
                Assert.Equal(9, word.Height);
                Assert.Equal("Hello", page.Text);
                Assert.Equal("Hello", document.GetPagePlainText(0));
            }

            using (DjVuDocument document = DjVuDocument.Open(
                NativeTestEnvironment.Asset("pattern.djvu"))) {
                Assert.Null(document.GetPageTextInfo(0));
                Assert.Null(document.GetPagePlainText(0));
            }
        }

        [SkippableFact]
        public void WritesStructuredText() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] pageBytes = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            var encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions(DjVuBackendPreference.Cli));

            var text = new DjVuPageText(2, 3, 21, 12, new[] {
                new DjVuTextLine(3, 4, 18, 9, new[] {
                    new DjVuTextWord("Hello", 3, 5, 8, 7),
                    new DjVuTextWord("World", 12, 5, 9, 7)
                })
            });

            byte[] withText = encoder.SetPageText(pageBytes, text);

            using (var stream = new MemoryStream(withText))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuPageText? read = document.GetPageTextInfo(0);
                Assert.NotNull(read);
                Assert.Equal("Hello World", read!.Text);
                Assert.Equal((2, 3, 21, 12), (read.X, read.Y, read.Width, read.Height));

                Assert.Equal(2, read.Lines[0].Words.Count);
                Assert.Equal("World", read.Lines[0].Words[1].Text);
                Assert.Equal(12, read.Lines[0].Words[1].X);
            }
        }

        [SkippableFact]
        public void WritesStructuredTextWithShim() {
            NativeTestEnvironment.RequireShim();
            NativeTestEnvironment.Require();

            byte[] pageBytes = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            var encoder = new DjVuEncoder(new DjVuEncoderOptions {
                BackendPreference = DjVuBackendPreference.Native,
                AllowCliFallback = false
            });

            var text = new DjVuPageText(2, 3, 21, 12, new[] {
                new DjVuTextLine(3, 4, 18, 9, new[] {
                    new DjVuTextWord("Native", 3, 5, 8, 7),
                    new DjVuTextWord("Text", 12, 5, 9, 7)
                })
            });

            byte[] withText = encoder.SetPageText(pageBytes, text);

            using (var stream = new MemoryStream(withText))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuPageText? read = document.GetPageTextInfo(0);
                Assert.NotNull(read);
                Assert.Equal("Native Text", read!.Text);
                Assert.Equal((2, 3, 21, 12), (read.X, read.Y, read.Width, read.Height));
                Assert.Equal(2, read.Lines[0].Words.Count);
            }
        }

        [SkippableFact]
        public void ReadsNestedTextWrittenByDjvuUsed() {
            CliTestEnvironment.RequireDjvuUsed();
            NativeTestEnvironment.Require();

            byte[] pageBytes = File.ReadAllBytes(NativeTestEnvironment.Asset("pattern.djvu"));
            var encoder = new DjVuEncoder(CliTestEnvironment.CreateEncoderOptions(DjVuBackendPreference.Cli));
            byte[] withText = encoder.SetPageText(pageBytes,
                "(page 2 3 23 15 (column 3 4 22 14 (region 3 4 22 14 (para 3 4 22 14 " +
                "(line 3 9 22 14 (word 3 9 12 14 (char 3 9 7 14 \"\\303\\251\") (char 7 9 12 14 \"!\"))) " +
                "(line 3 4 22 8 \"no word boxes\")))))");

            using (var stream = new MemoryStream(withText))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal("\u00e9!\nno word boxes", document.GetPagePlainText(0));
            }
        }

        [Fact]
        public void ProjectsNestedAndSkippedZonesInReadingOrder() {
            DjVuPageText? page = DjVuPageText.Parse(
                "(page 2 3 102 83 " +
                "(column 6 8 88 80 (region 7 10 85 79 (para 8 11 80 78 " +
                "(line 10 60 70 76 (word 11 61 24 74 (char 11 61 15 74 \"H\") (char 15 61 24 74 \"i\")) " +
                "(word 30 61 60 74 \"there\")) " +
                "(word 10 40 30 55 \"no\") (word 35 41 65 54 \"line\") " +
                "(line 10 20 60 36 (char 12 22 17 34 \"O\") (char 17 21 24 35 \"K\"))))) " +
                "(char 90 10 94 18 \"!\"))");

            Assert.NotNull(page);
            Assert.Equal((2, 3, 100, 80), (page!.X, page.Y, page.Width, page.Height));
            Assert.Equal("Hi there\nno line\nOK\n!", page.Text);
            Assert.Equal(4, page.Lines.Count);
            DjVuTextLine line = page.Lines[0];
            Assert.Equal((10, 60, 60, 16), (line.X, line.Y, line.Width, line.Height));
            DjVuTextWord word = line.Words[0];
            Assert.Equal((11, 61, 13, 13), (word.X, word.Y, word.Width, word.Height));
            DjVuTextLine inferredLine = page.Lines[1];
            Assert.Equal((10, 40, 55, 15), (inferredLine.X, inferredLine.Y, inferredLine.Width, inferredLine.Height));
            DjVuTextWord inferredWord = Assert.Single(page.Lines[2].Words);
            Assert.Equal((12, 21, 12, 14), (inferredWord.X, inferredWord.Y, inferredWord.Width, inferredWord.Height));
        }

        [Theory]
        [InlineData("(page 2 3 30 40 \"two words\")", 2, 3, 28, 37)]
        [InlineData("(page 2 3 30 40 (column 4 5 25 35 \"two words\"))", 4, 5, 21, 30)]
        [InlineData("(page 2 3 30 40 (region 4 5 25 35 \"two words\"))", 4, 5, 21, 30)]
        [InlineData("(page 2 3 30 40 (para 4 5 25 35 \"two words\"))", 4, 5, 21, 30)]
        [InlineData("(page 2 3 30 40 (line 4 5 25 35 \"two words\"))", 4, 5, 21, 30)]
        public void PreservesLeafTextAndBounds(string expression, int x, int y, int width, int height) {
            DjVuPageText? page = DjVuPageText.Parse(expression);

            Assert.NotNull(page);
            Assert.Equal("two words", page!.Text);
            DjVuTextLine line = Assert.Single(page.Lines);
            DjVuTextWord word = Assert.Single(line.Words);
            Assert.Equal((x, y, width, height), (line.X, line.Y, line.Width, line.Height));
            Assert.Equal((x, y, width, height), (word.X, word.Y, word.Width, word.Height));
        }

        [Fact]
        public void DecodesOctalUtf8AndPreservesEscapedTextOnRoundTrip() {
            DjVuPageText? page = DjVuPageText.Parse(
                "(page 2 3 30 40 \"caf\\303\\251 \\360\\237\\230\\200 \\042quote\\042 \\\\161\\n\\v\\035\")");

            Assert.NotNull(page);
            Assert.Equal("caf\u00e9 \U0001f600 \"quote\" \\161\n\v\u001d", page!.Text);
            string serialized = page.Serialize();
            Assert.StartsWith("(page 2 3 30 40 ", serialized);
            Assert.Equal(page.Text, DjVuPageText.Parse(serialized)!.Text);
        }

        [Theory]
        [InlineData("(page 0 0 20 20 (line 1 1 19 19 (para 2 2 18 18 \"wrong order\")))")]
        [InlineData("(page 0 0 20 20 (word 2 2 18 18 \"text\" (char 2 2 8 8 \"a\")))")]
        [InlineData("(page 0 0 20 20 (char 1 1 2 2))")]
        public void RejectsMalformedZones(string expression) {
            Assert.Throws<DjVuFormatException>(() => DjVuPageText.Parse(expression));
        }

        [Fact]
        public void TextModelJoinsWordsAndLines() {
            var text = new DjVuPageText(0, 0, 10, 10, new[] {
                new DjVuTextLine(0, 0, 10, 4, new[] {
                    new DjVuTextWord("one", 0, 0, 3, 3),
                    new DjVuTextWord("two", 4, 0, 3, 3)
                }),
                new DjVuTextLine(0, 5, 10, 4, new[] {
                    new DjVuTextWord("three", 0, 5, 5, 3)
                })
            });

            Assert.Equal("one two\nthree", text.Text);
        }
    }
}

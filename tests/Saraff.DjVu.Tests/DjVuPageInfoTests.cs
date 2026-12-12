// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using Saraff.DjVu;

namespace Saraff.DjVu.Tests {

    public sealed class DjVuPageInfoTests {

        [Fact]
        public void CreateAndParseRoundTrip() {
            DjVuPageInfo created = DjVuPageInfo.Create(1234, 567, 600, 2.2, 26, DjVuRotation.Rotate270);
            DjVuPageInfo parsed = DjVuPageInfo.Parse(created.ToByteArray());

            Assert.Equal(1234, parsed.Width);
            Assert.Equal(567, parsed.Height);
            Assert.Equal(600, parsed.Dpi);
            Assert.Equal(2.2, parsed.Gamma, 3);
            Assert.Equal(26, parsed.Version);
            Assert.Equal(DjVuRotation.Rotate270, parsed.Rotation);
        }

        [Fact]
        public void CreateRejectsDimensionsOutsideUInt16() {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => DjVuPageInfo.Create(70000, 10));
        }

        [Fact]
        public void ParsesCanonicalInfoChunk() {
            DjVuPageInfo info = DjVuPageInfo.Parse(TestDjVu.InfoBytes(2202, 967, 300, 22, 1));

            Assert.Equal(2202, info.Width);
            Assert.Equal(967, info.Height);
            Assert.Equal(26, info.Version);
            Assert.Equal(300, info.Dpi);
            Assert.Equal(2.2, info.Gamma, 3);
            Assert.Equal(DjVuRotation.None, info.Rotation);
        }

        [Theory]
        [InlineData(1, DjVuRotation.None)]
        [InlineData(6, DjVuRotation.Rotate90)]
        [InlineData(2, DjVuRotation.Rotate180)]
        [InlineData(5, DjVuRotation.Rotate270)]
        [InlineData(4, DjVuRotation.None)]
        [InlineData(7, DjVuRotation.None)]
        public void MapsRotationFlags(byte flags, DjVuRotation expected) {
            DjVuPageInfo info = DjVuPageInfo.Parse(TestDjVu.InfoBytes(10, 20, 300, 22, flags));
            Assert.Equal(expected, info.Rotation);
        }

        [Fact]
        public void ShortInfoUsesDefaults() {
            byte[] data = { 0, 10, 0, 20, 26 };
            DjVuPageInfo info = DjVuPageInfo.Parse(data);

            Assert.Equal(10, info.Width);
            Assert.Equal(20, info.Height);
            Assert.Equal(26, info.Version);
            Assert.Equal(300, info.Dpi);
            Assert.Equal(2.2, info.Gamma, 3);
            Assert.Equal(DjVuRotation.None, info.Rotation);
        }

        [Fact]
        public void InvalidDpiFallsBackToDefault() {
            byte[] data = TestDjVu.InfoBytes(10, 20, 10);
            DjVuPageInfo info = DjVuPageInfo.Parse(data);
            Assert.Equal(300, info.Dpi);
        }

        [Fact]
        public void RejectsTruncatedInfo() {
            Assert.Throws<DjVuFormatException>(() => DjVuPageInfo.Parse(new byte[] { 0, 10, 0 }));
        }

        [Fact]
        public void RejectsZeroSizedPage() {
            Assert.Throws<DjVuFormatException>(() => DjVuPageInfo.Parse(new byte[] { 0, 0, 0, 0 }));
        }

        [Fact]
        public void DocumentExposesPageInfo() {
            byte[] bytes = TestDjVu.Bundled(3);

            using (var stream = new System.IO.MemoryStream(bytes))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                Assert.Equal(3, document.PageCount);

                DjVuPageInfo first = document.ReadPageInfo(0);
                DjVuPageInfo second = document.ReadPageInfo(1);

                Assert.Equal(100, first.Width);
                Assert.Equal(200, first.Height);
                Assert.Equal(101, second.Width);
                Assert.Equal(201, second.Height);
                Assert.Equal(2, document.GetPageChunks(1).Count);
                Assert.Equal(DjVuPageType.Bitonal, document.GetPageType(0));
                Assert.Throws<ArgumentOutOfRangeException>(() => document.GetPageChunks(3));
            }
        }

        [Fact]
        public void SinglePageDocumentExposesPageInfo() {
            byte[] bytes = TestDjVu.SinglePage();

            using (var stream = new System.IO.MemoryStream(bytes))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                DjVuPageInfo info = document.ReadPageInfo(0);
                Assert.Equal(100, info.Width);
                Assert.Equal(200, info.Height);
            }
        }
    }
}

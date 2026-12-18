// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class SubIfdTests {

        [Fact]
        public void ReadsSubIfdAtOffset() {
            using (var stream = new MemoryStream(CreateSubIfdTiff(), false))
            using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                LeaveOpen = true,
                Codecs = TiffDjVuCodecs.CreateRegistry()
            })) {
                reader.ReadHeader();
                var options = new TiffToDjVuOptions { IncludeReducedImages = true };
                TiffPageInfo? parent = TiffDirectoryReader.ReadNext(reader, options);
                Assert.NotNull(parent);
                using (parent) {
                    Assert.Equal(8, parent.Width);
                    Assert.Equal(2, parent.Height);
                    Assert.Single(parent.SubIfdOffsets);
                    TiffPageInfo? child = TiffDirectoryReader.ReadAt(reader, parent.SubIfdOffsets[0], options);
                    Assert.NotNull(child);
                    using (child) {
                        Assert.Equal(4, child.Width);
                        Assert.Equal(1, child.Height);
                        Assert.Equal((uint)TiffNewSubFileType.REDUCEDIMAGE, child.NewSubfileType!.Value);
                        DjVuBitmap bitmap = TiffRasterBuilder.Build(child, reader, options);
                        Assert.Equal(4, bitmap.Width);
                        Assert.Equal(1, bitmap.Height);
                    }
                }
            }
        }

        [Fact]
        public void DecodePageIncludesSubIfdWhenReducedImagesRequested() {
            using (var stream = new MemoryStream(CreateSubIfdTiff(), false)) {
                var options = new TiffToDjVuOptions { IncludeReducedImages = true };
                DjVuBitmap parent = TiffPageDecoder.DecodePage(stream, 0, options);
                Assert.Equal(8, parent.Width);
                Assert.Equal(2, parent.Height);

                stream.Position = 0;
                DjVuBitmap child = TiffPageDecoder.DecodePage(stream, 1, options);
                Assert.Equal(4, child.Width);
                Assert.Equal(1, child.Height);

                stream.Position = 0;
                Assert.Throws<ArgumentOutOfRangeException>(() => TiffPageDecoder.DecodePage(
                    stream,
                    2,
                    options));

                stream.Position = 0;
                Assert.Throws<ArgumentOutOfRangeException>(() => TiffPageDecoder.DecodePage(
                    stream,
                    1,
                    new TiffToDjVuOptions()));
            }
            using (var stream = new MemoryStream(CreateSubIfdTiff(), false)) {
                Assert.Throws<DjVuLimitExceededException>(() => TiffPageDecoder.DecodePage(
                    stream,
                    1,
                    new TiffToDjVuOptions {
                        IncludeReducedImages = true,
                        MaxPages = 1
                    }));
            }
        }

        [SkippableFact]
        public void IncludesSubIfdOnlyWhenRequested() {
            BridgeTestEnvironment.RequireShim();

            using (var stream = new MemoryStream(CreateSubIfdTiff(), false)) {
                var defaultConverter = new TiffToDjVuConverter();
                byte[] defaultDocument = defaultConverter.ConvertDocument(stream, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });

                using (var defaultStream = new MemoryStream(defaultDocument))
                using (DjVuDocument document = DjVuDocument.Open(defaultStream)) {
                    Assert.Equal(1, document.PageCount);
                }
            }

            using (var stream = new MemoryStream(CreateSubIfdTiff(), false)) {
                var includedConverter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    IncludeReducedImages = true
                });
                byte[] includedDocument = includedConverter.ConvertDocument(stream, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });

                using (var includedStream = new MemoryStream(includedDocument))
                using (DjVuDocument document = DjVuDocument.Open(includedStream)) {
                    Assert.Equal(2, document.PageCount);
                    Assert.Equal(8, document.OpenPage(0).Info.Width);
                    Assert.Equal(2, document.OpenPage(0).Info.Height);
                    Assert.Equal(4, document.OpenPage(1).Info.Width);
                    Assert.Equal(1, document.OpenPage(1).Info.Height);
                }
            }
        }

        [SkippableFact]
        public void DoesNotLoopOnSubIfdCycle() {
            BridgeTestEnvironment.RequireShim();

            using (var stream = new MemoryStream(CreateSubIfdTiff(selfReferencing: true), false)) {
                var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                    IncludeReducedImages = true,
                    MaxSubIfdDepth = 4
                });
                byte[] data = converter.ConvertDocument(stream, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });
                using (var output = new MemoryStream(data))
                using (DjVuDocument document = DjVuDocument.Open(output)) {
                    Assert.Equal(2, document.PageCount);
                }
            }
        }

        private static byte[] CreateSubIfdTiff(bool selfReferencing = false) {
            const int width = 8;
            const int height = 2;
            const int childWidth = 4;
            const int childHeight = 1;
            byte[] parentBits = { 0xAA, 0x55 };
            byte[] childBits = { 0xAA };

            int parentTagCount = 12;
            int childTagCount = selfReferencing ? 11 : 10;
            int parentIfd = 8;
            int parentIfdSize = 2 + parentTagCount * 12 + 4;
            int parentData = parentIfd + parentIfdSize;
            int childIfd = parentData + parentBits.Length;
            int childIfdSize = 2 + childTagCount * 12 + 4;
            int childData = childIfd + childIfdSize;
            int total = childData + childBits.Length;
            var data = new byte[total];

            data[0] = (byte)'I';
            data[1] = (byte)'I';
            WriteUInt16(data, 2, 42);
            WriteUInt32(data, 4, (uint)parentIfd);

            var parentTags = new List<TagValue> {
                new TagValue(254, 4, 2),
                new TagValue(256, 4, width),
                new TagValue(257, 4, height),
                new TagValue(258, 3, 1),
                new TagValue(259, 3, 1),
                new TagValue(262, 3, 0),
                new TagValue(273, 4, parentData),
                new TagValue(274, 3, 1),
                new TagValue(277, 3, 1),
                new TagValue(278, 4, height),
                new TagValue(279, 4, parentBits.Length)
            };
            parentTags.Add(new TagValue(330, 4, childIfd));
            WriteIfd(data, parentIfd, parentTags);

            var childTags = new List<TagValue> {
                new TagValue(254, 4, 1),
                new TagValue(256, 4, childWidth),
                new TagValue(257, 4, childHeight),
                new TagValue(258, 3, 1),
                new TagValue(259, 3, 1),
                new TagValue(262, 3, 0),
                new TagValue(273, 4, childData),
                new TagValue(277, 3, 1),
                new TagValue(278, 4, childHeight),
                new TagValue(279, 4, childBits.Length)
            };
            if (selfReferencing) {
                childTags.Add(new TagValue(330, 4, childIfd));
            }
            WriteIfd(data, childIfd, childTags);

            Buffer.BlockCopy(parentBits, 0, data, parentData, parentBits.Length);
            Buffer.BlockCopy(childBits, 0, data, childData, childBits.Length);
            return data;
        }

        private static void WriteIfd(byte[] data, int offset, IReadOnlyList<TagValue> tags) {
            WriteUInt16(data, offset, (ushort)tags.Count);
            int position = offset + 2;
            foreach (TagValue tag in tags) {
                WriteUInt16(data, position, tag.Tag);
                WriteUInt16(data, position + 2, tag.Type);
                WriteUInt32(data, position + 4, 1);
                if (tag.Type == 3) {
                    WriteUInt16(data, position + 8, (ushort)tag.Value);
                    WriteUInt16(data, position + 10, 0);
                } else {
                    WriteUInt32(data, position + 8, (uint)tag.Value);
                }
                position += 12;
            }
            WriteUInt32(data, position, 0);
        }

        private static void WriteUInt16(byte[] data, int offset, ushort value) {
            data[offset] = (byte)value;
            data[offset + 1] = (byte)(value >> 8);
        }

        private static void WriteUInt32(byte[] data, int offset, uint value) {
            data[offset] = (byte)value;
            data[offset + 1] = (byte)(value >> 8);
            data[offset + 2] = (byte)(value >> 16);
            data[offset + 3] = (byte)(value >> 24);
        }

        private readonly struct TagValue {

            internal TagValue(ushort tag, ushort type, int value) {
                this.Tag = tag;
                this.Type = type;
                this.Value = value;
            }

            internal ushort Tag { get; }

            internal ushort Type { get; }

            internal int Value { get; }
        }
    }
}

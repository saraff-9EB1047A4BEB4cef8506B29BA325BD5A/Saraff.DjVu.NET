// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    internal static class TiffDirectoryReader {

        internal static TiffPageInfo? ReadNext(
            TiffReader reader,
            TiffToDjVuOptions options) {

            int tagCount = reader.ReadImageFileDirectory();
            if (tagCount == 0) {
                return null;
            }
            long ifdOffset = reader.BaseStream.Position - 2;
            TiffPageInfo page = ReadCurrent(reader, options, tagCount);
            page.IfdOffset = ifdOffset;
            return page;
        }

        internal static TiffPageInfo? ReadAt(
            TiffReader reader,
            long offset,
            TiffToDjVuOptions options) {

            int tagCount = reader.ReadImageFileDirectoryAt(offset);
            if (tagCount == 0) {
                return null;
            }
            long ifdOffset = reader.BaseStream.Position - 2;
            TiffPageInfo page = ReadCurrent(reader, options, tagCount);
            page.IfdOffset = ifdOffset;
            return page;
        }

        internal static bool IsReducedOrMask(TiffPageInfo page) {
            if (page.NewSubfileType.HasValue
                && (page.NewSubfileType.Value
                    & (uint)(TiffNewSubFileType.REDUCEDIMAGE | TiffNewSubFileType.MASK)) != 0) {
                return true;
            }
            return page.SubfileType.HasValue
                && page.SubfileType.Value == (ushort)TiffSubFileType.REDUCEDIMAGE;
        }

        internal static IEnumerable<TiffPageInfo> ReadPages(
            TiffReader reader,
            TiffToDjVuOptions options,
            CancellationToken cancellationToken) {

            var state = new PageWalkState(options);
            var topLevelSubIfdOffsets = new List<long[]>();
            while (true) {
                cancellationToken.ThrowIfCancellationRequested();
                TiffPageInfo? page = ReadNext(reader, options);
                if (page == null) {
                    break;
                }
                long[] childOffsets;
                try {
                    childOffsets = options.IncludeReducedImages
                        ? page.SubIfdOffsets.ToArray()
                        : Array.Empty<long>();
                    if (options.IncludeReducedImages) {
                        state.Seen.Add(page.IfdOffset);
                    }
                    state.AddPage();
                } catch {
                    page.Dispose();
                    throw;
                }
                if (options.IncludeReducedImages) {
                    topLevelSubIfdOffsets.Add(childOffsets);
                }
                yield return page;
            }

            if (!options.IncludeReducedImages) {
                yield break;
            }
            foreach (long[] offsets in topLevelSubIfdOffsets) {
                foreach (long offset in offsets) {
                    foreach (TiffPageInfo page in ReadSubIfd(
                        reader,
                        options,
                        cancellationToken,
                        offset,
                        1,
                        state)) {
                        yield return page;
                    }
                }
            }
        }

        private static IEnumerable<TiffPageInfo> ReadSubIfd(
            TiffReader reader,
            TiffToDjVuOptions options,
            CancellationToken cancellationToken,
            long offset,
            int depth,
            PageWalkState state) {

            if (offset <= 0 || !state.Seen.Add(offset)) {
                yield break;
            }
            if (options.MaxSubIfdDepth > 0 && depth > options.MaxSubIfdDepth) {
                throw new DjVuLimitExceededException(
                    $"The TIFF SubIFD depth exceeds the configured limit of {options.MaxSubIfdDepth}.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            TiffPageInfo? page = ReadAt(reader, offset, options);
            if (page == null) {
                yield break;
            }
            long[] childOffsets;
            try {
                state.Seen.Add(page.IfdOffset);
                childOffsets = page.SubIfdOffsets.ToArray();
                state.AddPage();
            } catch {
                page.Dispose();
                throw;
            }
            yield return page;
            foreach (long child in childOffsets) {
                foreach (TiffPageInfo subPage in ReadSubIfd(
                    reader,
                    options,
                    cancellationToken,
                    child,
                    depth + 1,
                    state)) {
                    yield return subPage;
                }
            }
        }

        private sealed class PageWalkState {

            internal PageWalkState(TiffToDjVuOptions options) {
                this.Options = options;
            }

            internal TiffToDjVuOptions Options { get; }

            internal HashSet<long> Seen { get; } = new HashSet<long>();

            internal int PageCount { get; private set; }

            internal void AddPage() {
                if (this.Options.MaxPages > 0 && this.PageCount >= this.Options.MaxPages) {
                    throw new DjVuLimitExceededException(
                        $"The TIFF file contains more than the configured limit of {this.Options.MaxPages} directories.");
                }
                this.PageCount++;
            }
        }

        private static TiffPageInfo ReadCurrent(
            TiffReader reader,
            TiffToDjVuOptions options,
            int tagCount) {

            if (options.MaxTagsPerPage > 0 && tagCount > options.MaxTagsPerPage) {
                throw new TiffFormatException(
                    $"The TIFF directory contains {tagCount} tags, more than the configured limit of {options.MaxTagsPerPage}.");
            }

            var page = new TiffPageInfo();
            try {
                ITag? tag;
                while ((tag = reader.ReadTag()) != null) {
                    switch (tag.TagId) {
                    case TiffTags.ImageWidth:
                        page.Width = checked((int)ReadInt64(reader));
                        break;
                    case TiffTags.ImageLength:
                        page.Height = checked((int)ReadInt64(reader));
                        break;
                    case TiffTags.BitsPerSample:
                        foreach (object value in ReadAll(reader)) {
                            page.BitsPerSample.Add(checked((int)ToInt64(value)));
                        }
                        break;
                    case TiffTags.Compression:
                        page.Compression = (TiffCompression)ReadInt32(reader);
                        break;
                    case TiffTags.PhotometricInterpretation:
                        page.PhotometricInterpretation = (TiffPhotoMetric)ReadInt32(reader);
                        break;
                    case TiffTags.SampleFormat:
                        page.SampleFormat = (TiffSampleFormat)ReadInt32(reader);
                        break;
                    case TiffTags.ColorMap:
                        foreach (object value in ReadAll(reader)) {
                            page.ColorMap.Add(checked((int)ToInt64(value)));
                        }
                        break;
                    case TiffTags.YCbCrSubSampling:
                        foreach (object value in ReadAll(reader)) {
                            page.YCbCrSubSampling.Add(checked((int)ToInt64(value)));
                        }
                        break;
                    case TiffTags.ReferenceBlackWhite:
                        foreach (object value in ReadAll(reader)) {
                            page.ReferenceBlackWhite.Add(ToRational(value));
                        }
                        break;
                    case TiffTags.InkSet:
                        page.InkSet = (TiffInkSet)ReadInt32(reader);
                        break;
                    case TiffTags.FillOrder:
                        page.FillOrder = (TiffFillOrder)ReadInt32(reader);
                        break;
                    case TiffTags.Orientation:
                        page.Orientation = (TiffOrientation)ReadInt32(reader);
                        break;
                    case TiffTags.SamplesPerPixel:
                        page.SamplesPerPixel = ReadInt32(reader);
                        break;
                    case TiffTags.RowsPerStrip:
                        page.RowsPerStrip = ReadInt64(reader);
                        break;
                    case TiffTags.PlanarConfiguration:
                        page.PlanarConfiguration = (TiffPlanarConfig)ReadInt32(reader);
                        break;
                    case TiffTags.Predictor:
                        page.Predictor = ReadInt32(reader);
                        break;
                    case TiffTags.T4Options:
                        page.T4Options = (TiffGroup4Options)ReadInt32(reader);
                        break;
                    case TiffTags.T6Options:
                        page.T6Options = (TiffGroup6Options)ReadInt32(reader);
                        break;
                    case TiffTags.StripOffsets:
                        while (true) {
                            TiffHandle? handle = reader.ReadHandle();
                            if (handle == null) {
                                break;
                            }
                            page.StripOffsets.Add(handle);
                        }
                        break;
                    case TiffTags.StripByteCounts:
                        foreach (object value in ReadAll(reader)) {
                            page.StripByteCounts.Add(ToInt64(value));
                        }
                        break;
                    case TiffTags.TileWidth:
                        page.TileWidth = ReadInt32(reader);
                        page.HasTiles = true;
                        break;
                    case TiffTags.TileLength:
                        page.TileLength = ReadInt32(reader);
                        page.HasTiles = true;
                        break;
                    case TiffTags.TileOffsets:
                        page.HasTiles = true;
                        while (true) {
                            TiffHandle? handle = reader.ReadHandle();
                            if (handle == null) {
                                break;
                            }
                            page.TileOffsets.Add(handle);
                        }
                        break;
                    case TiffTags.TileByteCounts:
                        page.HasTiles = true;
                        foreach (object value in ReadAll(reader)) {
                            page.TileByteCounts.Add(ToInt64(value));
                        }
                        break;
                    case TiffTags.XResolution:
                        page.XResolution = ReadRational(reader);
                        break;
                    case TiffTags.YResolution:
                        page.YResolution = ReadRational(reader);
                        break;
                    case TiffTags.ResolutionUnit:
                        page.ResolutionUnit = (TiffResolutionUnit)ReadInt32(reader);
                        break;
                    case TiffTags.NewSubfileType:
                        page.NewSubfileType = checked((uint)ReadInt64(reader));
                        break;
                    case TiffTags.SubIfd:
                        foreach (object value in ReadAll(reader)) {
                            page.SubIfdOffsets.Add(ToInt64(value));
                        }
                        break;
                    case TiffTags.SubfileType:
                        page.SubfileType = checked((ushort)ReadInt64(reader));
                        break;
                    case TiffTags.PageNumber:
                        foreach (object value in ReadAll(reader)) {
                            page.PageNumber.Add(checked((int)ToInt64(value)));
                        }
                        break;
                    case TiffTags.DocumentName:
                        page.DocumentName = ReadString(reader);
                        break;
                    case TiffTags.ImageDescription:
                        page.ImageDescription = ReadString(reader);
                        break;
                    case TiffTags.Artist:
                        page.Artist = ReadString(reader);
                        break;
                    case TiffTags.Software:
                        page.Software = ReadString(reader);
                        break;
                    case TiffTags.DateTime:
                        page.DateTime = ReadString(reader);
                        break;
                    default:
                        Drain(reader);
                        break;
                    }
                }
            } catch (OverflowException exception) {
                throw new TiffFormatException(
                    "A TIFF tag value is outside the supported range.",
                    exception);
            }
            return page;
        }

        internal static long ToInt64(object value) {
            if (value is TiffRational rational) {
                return checked((long)Math.Round(rational.ToDouble()));
            }
            return Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }

        internal static int ToInt32(object value) {
            return checked((int)ToInt64(value));
        }

        private static TiffRational ToRational(object value) {
            if (value is TiffRational rational) {
                return rational;
            }
            return new TiffRational(ToInt64(value), 1);
        }

        private static long ReadInt64(TiffReader reader) {
            object? value = ReadFirst(reader);
            if (value == null) {
                throw new TiffFormatException("A required TIFF tag has no value.");
            }
            return ToInt64(value);
        }

        private static int ReadInt32(TiffReader reader) {
            return checked((int)ReadInt64(reader));
        }

        private static TiffRational ReadRational(TiffReader reader) {
            object? value = ReadFirst(reader);
            if (value is TiffRational rational) {
                return rational;
            }
            if (value == null) {
                throw new TiffFormatException("A rational TIFF tag has no value.");
            }
            return new TiffRational(ToInt64(value), 1);
        }

        private static string? ReadString(TiffReader reader) {
            object? value = ReadFirst(reader);
            if (value is string text) {
                return text;
            }
            if (value == null) {
                return null;
            }
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static object? ReadFirst(TiffReader reader) {
            object? first = null;
            object? value;
            while ((value = reader.ReadValue()) != null) {
                if (first == null) {
                    first = value;
                }
            }
            return first;
        }

        private static IEnumerable<object> ReadAll(TiffReader reader) {
            object? value;
            while ((value = reader.ReadValue()) != null) {
                yield return value;
            }
        }

        private static void Drain(TiffReader reader) {
            while (reader.ReadValue() != null) {
            }
        }
    }
}

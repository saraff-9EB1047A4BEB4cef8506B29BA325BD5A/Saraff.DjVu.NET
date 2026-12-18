// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    internal static class TiffPageWriter {

        internal static TiffHandle WritePage(
            TiffWriter writer,
            TiffHandle owner,
            DjVuBitmap bitmap,
            DjVuToTiffOptions options,
            int pageIndex,
            int pageCount,
            TiffOrientation orientation = TiffOrientation.TOPLEFT,
            DjVuTiffTags? tagValues = null,
            CancellationToken cancellationToken = default) {

            DjVuPixelFormat format = bitmap.PixelFormat;
            bool bilevel = format == DjVuPixelFormat.BilevelMsb || format == DjVuPixelFormat.BilevelLsb;
            bool gray = format == DjVuPixelFormat.Grey8;
            bool rgb = format == DjVuPixelFormat.Rgb24 || format == DjVuPixelFormat.Bgr24;
            if (!bilevel && !gray && !rgb) {
                throw new NotSupportedException($"Unsupported bitmap pixel format {format}.");
            }

            TiffCompression compression = options.Compression;
            if (!IsSupportedCompression(compression, bilevel)) {
                throw new NotSupportedException(
                    $"Compression '{(ushort)compression}' is not supported for this raster format.");
            }
            if (!writer.Codecs.Contains(compression)) {
                throw new NotSupportedException(
                    $"No TIFF codec is registered for compression '{(ushort)compression}'. "
                    + "Register Saraff.Tiff.Compression.Ccitt codecs through TiffDjVuCodecs.CreateRegistry().");
            }

            bool tiled = options.Layout == TiffOutputLayout.Tiles;
            if (tiled && options.PlanarConfiguration == TiffPlanarConfig.SEPARATE) {
                throw new NotSupportedException(
                    "Planar (SEPARATE) TIFF tile output is not supported.");
            }
            bool planar = !tiled && options.PlanarConfiguration == TiffPlanarConfig.SEPARATE && rgb;
            int tileWidth = 0;
            int tileLength = 0;
            int tileStride = 0;
            int tilesAcross = 0;
            int tilesDown = 0;
            int tileCount = 0;
            if (tiled) {
                if (bilevel && (compression == TiffCompression.CCITTRLE
                    || compression == TiffCompression.CCITTRLEW
                    || compression == TiffCompression.CCITTFAX3
                    || compression == TiffCompression.CCITTFAX4)) {
                    throw new NotSupportedException("CCITT-compressed tiled output is not supported.");
                }
                if (options.TileWidth == 0 || options.TileWidth > int.MaxValue
                    || options.TileLength == 0 || options.TileLength > int.MaxValue) {
                    throw new ArgumentOutOfRangeException(nameof(options), "TileWidth and TileLength must be positive and fit in a signed 32-bit integer.");
                }
                tileWidth = (int)options.TileWidth;
                tileLength = (int)options.TileLength;
                try {
                    tilesAcross = checked((int)(((long)bitmap.Width + tileWidth - 1) / tileWidth));
                    tilesDown = checked((int)(((long)bitmap.Height + tileLength - 1) / tileLength));
                    tileCount = checked(tilesAcross * tilesDown);
                } catch (OverflowException) {
                    throw new DjVuLimitExceededException("The TIFF tile grid is too large.");
                }
                if (options.MaxTilesPerPage > 0 && tileCount > options.MaxTilesPerPage) {
                    throw new DjVuLimitExceededException(
                        $"The TIFF page requires {tileCount} tiles, more than the configured limit of {options.MaxTilesPerPage}.");
                }
                try {
                    tileStride = GetRowStride(tileWidth, format);
                } catch (OverflowException) {
                    throw new TiffFormatException("The TIFF tile row stride is too large.");
                }
                if (tileStride <= 0) {
                    throw new TiffFormatException("The TIFF tile row stride is invalid.");
                }
                long tileBytes = 0;
                try {
                    tileBytes = checked((long)tileCount * tileLength * tileStride);
                } catch (OverflowException) {
                    throw new DjVuLimitExceededException("The TIFF page tile data is too large.");
                }
                if (options.MaxPageBytes > 0 && tileBytes > options.MaxPageBytes) {
                    throw new DjVuLimitExceededException(
                        $"The TIFF page requires {tileBytes} bytes of tiles, more than the configured limit of {options.MaxPageBytes}.");
                }
                if ((long)tileStride * tileLength > int.MaxValue) {
                    throw new DjVuLimitExceededException(
                        $"A single {tileWidth}x{tileLength} TIFF tile is too large to allocate.");
                }
            }

            int rowStride = GetRowStride(bitmap.Width, format);
            if (!tiled && options.MaxPageBytes > 0) {
                long pageBytes = (long)rowStride * bitmap.Height;
                if (pageBytes > options.MaxPageBytes) {
                    throw new DjVuLimitExceededException(
                        $"The TIFF page requires {pageBytes} bytes, more than the configured limit of {options.MaxPageBytes}.");
                }
            }

            int rowsPerStrip = tiled ? 0 : ResolveRowsPerStrip(options, rowStride, bitmap.Height);
            int stripsPerPlane = tiled
                ? 0
                : checked((int)(((long)bitmap.Height + rowsPerStrip - 1) / rowsPerStrip));
            int stripCount = tiled
                ? 0
                : checked(stripsPerPlane * (planar ? 3 : 1));
            var offsets = new List<TiffHandle>(tiled ? tileCount : stripCount);
            var byteCounts = new List<uint>(tiled ? tileCount : stripCount);
            try {
                if (tiled) {
                    for (int tile = 0; tile < tileCount; tile++) {
                        cancellationToken.ThrowIfCancellationRequested();
                        int tileX = (tile % tilesAcross) * tileWidth;
                        int tileY = (tile / tilesAcross) * tileLength;
                        byte[] data = CreateTile(bitmap, format, tileX, tileY, tileWidth, tileLength, tileStride);
                        TiffCodecContext context = CreateContext(
                            writer,
                            bitmap,
                            format,
                            compression,
                            tileLength,
                            options.Predictor,
                            tileLength,
                            tile,
                            options.T4Options,
                            options.T6Options,
                            tileWidth,
                            tileLength);
                        long start = writer.BaseStream.Position;
                        TiffHandle handle = compression == TiffCompression.NONE
                            ? writer.WriteData(data)
                            : writer.WriteData(data, compression, context);
                        long end = writer.BaseStream.Position;
                        offsets.Add(handle);
                        byteCounts.Add(checked((uint)(end - start)));
                    }
                } else if (planar) {
                    byte[][] planes = {
                        CreatePlane(bitmap, format, 0),
                        CreatePlane(bitmap, format, 1),
                        CreatePlane(bitmap, format, 2)
                    };
                    for (int plane = 0; plane < 3; plane++) {
                        for (int strip = 0; strip < stripsPerPlane; strip++) {
                            cancellationToken.ThrowIfCancellationRequested();
                            int sourceRow = strip * rowsPerStrip;
                            int rows = Math.Min(rowsPerStrip, bitmap.Height - sourceRow);
                            byte[] data = CreatePlaneStrip(planes[plane], bitmap.Width, sourceRow, rows);
                            TiffCodecContext context = CreateContext(
                                writer,
                                bitmap,
                                format,
                                compression,
                                rowsPerStrip,
                                options.Predictor,
                                rows,
                                plane * stripsPerPlane + strip,
                                options.T4Options,
                                options.T6Options,
                                samplesPerPixel: 1,
                                planarConfiguration: TiffPlanarConfig.SEPARATE);
                            long start = writer.BaseStream.Position;
                            TiffHandle handle = compression == TiffCompression.NONE
                                ? writer.WriteData(data)
                                : writer.WriteData(data, compression, context);
                            long end = writer.BaseStream.Position;
                            offsets.Add(handle);
                            byteCounts.Add(checked((uint)(end - start)));
                        }
                    }
                } else {
                    int sourceRow = 0;
                    for (int strip = 0; strip < stripCount; strip++) {
                        cancellationToken.ThrowIfCancellationRequested();
                        int rows = Math.Min(rowsPerStrip, bitmap.Height - sourceRow);
                        byte[] data = CreateStrip(bitmap, format, sourceRow, rows, rowStride);
                        TiffCodecContext context = CreateContext(
                            writer,
                            bitmap,
                            format,
                            compression,
                            rowsPerStrip,
                            options.Predictor,
                            rows,
                            strip,
                            options.T4Options,
                            options.T6Options);
                        long start = writer.BaseStream.Position;
                        TiffHandle handle = compression == TiffCompression.NONE
                            ? writer.WriteData(data)
                            : writer.WriteData(data, compression, context);
                        long end = writer.BaseStream.Position;
                        offsets.Add(handle);
                        byteCounts.Add(checked((uint)(end - start)));
                        sourceRow += rows;
                    }
                }

                int dpi = ResolveDpi(bitmap, options);
                var tags = new Collection<ITag> {
                    Tag<uint>.Create(TiffTags.ImageWidth, (uint)bitmap.Width),
                    Tag<uint>.Create(TiffTags.ImageLength, (uint)bitmap.Height),
                    Tag<TiffCompression>.Create(TiffTags.Compression, compression),
                    Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, GetPhotometric(format)),
                    Tag<TiffOrientation>.Create(TiffTags.Orientation, orientation),
                    Tag<ushort>.Create(TiffTags.SamplesPerPixel, rgb ? (ushort)3 : (ushort)1),
                    Tag<TiffRational>.Create(TiffTags.XResolution, new TiffRational(dpi, 1)),
                    Tag<TiffRational>.Create(TiffTags.YResolution, new TiffRational(dpi, 1)),
                    Tag<TiffResolutionUnit>.Create(TiffTags.ResolutionUnit, TiffResolutionUnit.INCH),
                    Tag<TiffFillOrder>.Create(TiffTags.FillOrder, TiffFillOrder.MSB2LSB),
                    Tag<TiffPlanarConfig>.Create(TiffTags.PlanarConfiguration, planar ? TiffPlanarConfig.SEPARATE : TiffPlanarConfig.CONTIG),
                    Tag<string>.Create(
                        TiffTags.Software,
                        string.IsNullOrWhiteSpace(tagValues?.Software)
                            ? "Saraff.DjVu.Tiff"
                            : tagValues!.Software!)
                };
                if (tagValues != null) {
                    if (!string.IsNullOrWhiteSpace(tagValues.DocumentName)) {
                        tags.Add(Tag<string>.Create(TiffTags.DocumentName, tagValues.DocumentName!));
                    }
                    if (!string.IsNullOrWhiteSpace(tagValues.ImageDescription)) {
                        tags.Add(Tag<string>.Create(TiffTags.ImageDescription, tagValues.ImageDescription!));
                    }
                    if (!string.IsNullOrWhiteSpace(tagValues.Artist)) {
                        tags.Add(Tag<string>.Create(TiffTags.Artist, tagValues.Artist!));
                    }
                    string? dateTime = DjVuTiffTags.FormatDateTime(tagValues.DateTime);
                    if (dateTime != null) {
                        tags.Add(Tag<string>.Create(TiffTags.DateTime, dateTime));
                    }
                }
                if (tiled) {
                    tags.Add(Tag<uint>.Create(TiffTags.TileWidth, (uint)tileWidth));
                    tags.Add(Tag<uint>.Create(TiffTags.TileLength, (uint)tileLength));
                    tags.Add(Tag<TiffHandle>.Create(TiffTags.TileOffsets, offsets.ToArray()));
                    tags.Add(Tag<uint>.Create(TiffTags.TileByteCounts, byteCounts.ToArray()));
                } else {
                    tags.Add(Tag<TiffHandle>.Create(TiffTags.StripOffsets, offsets.ToArray()));
                    tags.Add(Tag<uint>.Create(TiffTags.RowsPerStrip, (uint)rowsPerStrip));
                    tags.Add(Tag<uint>.Create(TiffTags.StripByteCounts, byteCounts.ToArray()));
                }
                if (rgb) {
                    tags.Add(Tag<ushort>.Create(TiffTags.BitsPerSample, 8, 8, 8));
                } else {
                    tags.Add(Tag<ushort>.Create(TiffTags.BitsPerSample, bilevel ? (ushort)1 : (ushort)8));
                }
                if (options.Predictor && !bilevel && (compression == TiffCompression.LZW
                    || compression == TiffCompression.ADOBE_DEFLATE
                    || compression == TiffCompression.DEFLATE)) {
                    tags.Add(Tag<TiffPredictor>.Create(TiffTags.Predictor, TiffPredictor.HORIZONTAL));
                }
                if (compression == TiffCompression.CCITTFAX3) {
                    tags.Add(Tag<TiffGroup4Options>.Create(TiffTags.T4Options, options.T4Options));
                } else if (compression == TiffCompression.CCITTFAX4) {
                    tags.Add(Tag<TiffGroup6Options>.Create(TiffTags.T6Options, options.T6Options));
                }
                if (pageCount > 1) {
                    tags.Add(Tag<TiffNewSubFileType>.Create(TiffTags.NewSubfileType, TiffNewSubFileType.PAGE));
                    if (options.WritePageNumber) {
                        if (pageCount > ushort.MaxValue) {
                            throw new DjVuLimitExceededException("The page count is too large for the TIFF PageNumber tag.");
                        }
                        tags.Add(Tag<ushort>.Create(
                            TiffTags.PageNumber,
                            checked((ushort)(pageIndex + 1)),
                            checked((ushort)pageCount)));
                    }
                }

                return writer.WriteImageFileDirectory(owner, tags);
            } finally {
                foreach (TiffHandle handle in offsets) {
                    handle.Dispose();
                }
            }
        }

        private static bool IsSupportedCompression(TiffCompression compression, bool bilevel) {
            switch (compression) {
                case TiffCompression.NONE:
                case TiffCompression.PACKBITS:
                case TiffCompression.LZW:
                case TiffCompression.ADOBE_DEFLATE:
                case TiffCompression.DEFLATE:
                    return true;
                case TiffCompression.CCITTRLE:
                case TiffCompression.CCITTRLEW:
                case TiffCompression.CCITTFAX3:
                case TiffCompression.CCITTFAX4:
                    return bilevel;
                default:
                    return false;
            }
        }

        private static int GetRowStride(int width, DjVuPixelFormat format) {
            switch (format) {
                case DjVuPixelFormat.BilevelMsb:
                case DjVuPixelFormat.BilevelLsb:
                    return (width + 7) / 8;
                case DjVuPixelFormat.Grey8:
                    return width;
                default:
                    return checked(width * 3);
            }
        }

        private static TiffPhotoMetric GetPhotometric(DjVuPixelFormat format) {
            switch (format) {
                case DjVuPixelFormat.BilevelMsb:
                case DjVuPixelFormat.BilevelLsb:
                    return TiffPhotoMetric.WhiteIsZero;
                case DjVuPixelFormat.Grey8:
                    return TiffPhotoMetric.BlackIsZero;
                default:
                    return TiffPhotoMetric.RGB;
            }
        }

        private static int ResolveRowsPerStrip(DjVuToTiffOptions options, int rowStride, int height) {
            if (options.RowsPerStrip > 0) {
                if (options.RowsPerStrip > int.MaxValue) {
                    throw new ArgumentOutOfRangeException(nameof(options), "RowsPerStrip is too large.");
                }
                int explicitRows = (int)options.RowsPerStrip;
                if (options.MaxStripBytes > 0 && (long)explicitRows * rowStride > options.MaxStripBytes) {
                    throw new ArgumentOutOfRangeException(
                        nameof(options),
                        "RowsPerStrip produces a strip larger than MaxStripBytes.");
                }
                return Math.Min(explicitRows, height);
            }

            if (options.MaxStripBytes <= 0) {
                return height;
            }
            long rows = options.MaxStripBytes / rowStride;
            if (rows < 1) {
                rows = 1;
            }
            if (rows > height) {
                rows = height;
            }
            return (int)rows;
        }

        private static TiffCodecContext CreateContext(
            TiffWriter writer,
            DjVuBitmap bitmap,
            DjVuPixelFormat format,
            TiffCompression compression,
            int rowsPerStrip,
            bool predictor,
            int rowsInStrip,
            int stripIndex,
            TiffGroup4Options t4Options,
            TiffGroup6Options t6Options,
            int? tileWidth = null,
            int? tileLength = null,
            int? samplesPerPixel = null,
            TiffPlanarConfig? planarConfiguration = null) {

            bool bilevel = format == DjVuPixelFormat.BilevelMsb || format == DjVuPixelFormat.BilevelLsb;
            bool rgb = format == DjVuPixelFormat.Rgb24 || format == DjVuPixelFormat.Bgr24;
            var tags = new Dictionary<TiffTags, object> {
                [TiffTags.ImageWidth] = bitmap.Width,
                [TiffTags.ImageLength] = bitmap.Height,
                [TiffTags.BitsPerSample] = bilevel ? new[] { 1 } : rgb ? new[] { 8, 8, 8 } : new[] { 8 },
                [TiffTags.SamplesPerPixel] = samplesPerPixel ?? (rgb ? 3 : 1),
                [TiffTags.PlanarConfiguration] = planarConfiguration ?? TiffPlanarConfig.CONTIG,
                [TiffTags.RowsPerStrip] = rowsPerStrip,
                [TiffTags.FillOrder] = TiffFillOrder.MSB2LSB
            };
            if (predictor && !bilevel && (compression == TiffCompression.LZW
                || compression == TiffCompression.ADOBE_DEFLATE
                || compression == TiffCompression.DEFLATE)) {
                tags[TiffTags.Predictor] = TiffPredictor.HORIZONTAL;
            }
            if (tileWidth.HasValue && tileLength.HasValue) {
                tags[TiffTags.TileWidth] = tileWidth.Value;
                tags[TiffTags.TileLength] = tileLength.Value;
            }
            if (compression == TiffCompression.CCITTFAX3) {
                tags[TiffTags.T4Options] = t4Options;
            } else if (compression == TiffCompression.CCITTFAX4) {
                tags[TiffTags.T6Options] = t6Options;
            }
            return new TiffCodecContext(
                writer.ByteOrder,
                tags,
                0,
                new TiffCodecBlockInfo(rowsInStrip, stripIndex));
        }

        private static byte[] CreatePlane(DjVuBitmap bitmap, DjVuPixelFormat format, int plane) {
            var data = new byte[checked(bitmap.Width * bitmap.Height)];
            for (int y = 0; y < bitmap.Height; y++) {
                int sourceRow = y * bitmap.Stride;
                int destinationRow = y * bitmap.Width;
                for (int x = 0; x < bitmap.Width; x++) {
                    int source = sourceRow + x * 3;
                    int channel = format == DjVuPixelFormat.Bgr24 ? 2 - plane : plane;
                    data[destinationRow + x] = bitmap.Data[source + channel];
                }
            }
            return data;
        }

        private static byte[] CreatePlaneStrip(byte[] plane, int width, int sourceRow, int rows) {
            var data = new byte[checked(width * rows)];
            Buffer.BlockCopy(plane, sourceRow * width, data, 0, data.Length);
            return data;
        }

        private static byte[] CreateTile(
            DjVuBitmap bitmap,
            DjVuPixelFormat format,
            int tileX,
            int tileY,
            int tileWidth,
            int tileHeight,
            int tileStride) {

            var data = new byte[checked(tileStride * tileHeight)];
            bool bilevel = format == DjVuPixelFormat.BilevelMsb || format == DjVuPixelFormat.BilevelLsb;
            bool rgb = format == DjVuPixelFormat.Rgb24 || format == DjVuPixelFormat.Bgr24;
            if (!bilevel) {
                byte fill = rgb ? (byte)255 : (byte)255;
                for (int i = 0; i < data.Length; i++) {
                    data[i] = fill;
                }
            }

            int rows = Math.Min(tileHeight, bitmap.Height - tileY);
            int columns = Math.Min(tileWidth, bitmap.Width - tileX);
            for (int row = 0; row < rows; row++) {
                int sourceRow = (tileY + row) * bitmap.Stride;
                int destinationRow = row * tileStride;
                if (bilevel) {
                    bool lsb = format == DjVuPixelFormat.BilevelLsb;
                    for (int x = 0; x < columns; x++) {
                        int sourceBit = lsb ? 1 << ((tileX + x) & 7) : 0x80 >> ((tileX + x) & 7);
                        if ((bitmap.Data[sourceRow + ((tileX + x) >> 3)] & sourceBit) != 0) {
                            data[destinationRow + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                        }
                    }
                } else if (format == DjVuPixelFormat.Grey8) {
                    Buffer.BlockCopy(bitmap.Data, sourceRow + tileX, data, destinationRow, columns);
                } else if (format == DjVuPixelFormat.Bgr24) {
                    for (int x = 0; x < columns; x++) {
                        int source = sourceRow + (tileX + x) * 3;
                        int destination = destinationRow + x * 3;
                        data[destination] = bitmap.Data[source + 2];
                        data[destination + 1] = bitmap.Data[source + 1];
                        data[destination + 2] = bitmap.Data[source];
                    }
                } else {
                    Buffer.BlockCopy(bitmap.Data, sourceRow + tileX * 3, data, destinationRow, columns * 3);
                }
            }
            return data;
        }

        private static byte[] CreateStrip(
            DjVuBitmap bitmap,
            DjVuPixelFormat format,
            int sourceRow,
            int rows,
            int rowStride) {

            var data = new byte[checked(rowStride * rows)];
            for (int row = 0; row < rows; row++) {
                int sourceOffset = (sourceRow + row) * bitmap.Stride;
                int destinationOffset = row * rowStride;
                if (format == DjVuPixelFormat.BilevelMsb) {
                    Buffer.BlockCopy(bitmap.Data, sourceOffset, data, destinationOffset, rowStride);
                    int usedBits = bitmap.Width & 7;
                    if (usedBits != 0 && rowStride > 0) {
                        data[destinationOffset + rowStride - 1] &= (byte)(0xFF << (8 - usedBits));
                    }
                } else if (format == DjVuPixelFormat.BilevelLsb) {
                    for (int x = 0; x < bitmap.Width; x++) {
                        if ((bitmap.Data[sourceOffset + (x >> 3)] & (1 << (x & 7))) != 0) {
                            data[destinationOffset + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                        }
                    }
                } else if (format == DjVuPixelFormat.Bgr24) {
                    for (int x = 0; x < bitmap.Width; x++) {
                        int source = sourceOffset + x * 3;
                        int destination = destinationOffset + x * 3;
                        data[destination] = bitmap.Data[source + 2];
                        data[destination + 1] = bitmap.Data[source + 1];
                        data[destination + 2] = bitmap.Data[source];
                    }
                } else {
                    Buffer.BlockCopy(bitmap.Data, sourceOffset, data, destinationOffset, rowStride);
                }
            }
            return data;
        }

        private static int ResolveDpi(DjVuBitmap bitmap, DjVuToTiffOptions options) {
            int dpi = bitmap.Dpi > 0 ? bitmap.Dpi : options.Dpi > 0 ? options.Dpi : 300;
            if (dpi < 25) {
                dpi = 25;
            } else if (dpi > 6000) {
                dpi = 6000;
            }
            return dpi;
        }
    }
}

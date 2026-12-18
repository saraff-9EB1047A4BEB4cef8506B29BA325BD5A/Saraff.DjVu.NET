// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Threading;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    internal static class TiffRasterBuilder {

        private const int MaxTileDimension = 1_048_576;

        internal static DjVuBitmap Build(
            TiffPageInfo page,
            TiffReader reader,
            TiffToDjVuOptions options) {

            return Build(page, reader, options, CancellationToken.None, out _);
        }

        internal static DjVuBitmap Build(
            TiffPageInfo page,
            TiffReader reader,
            TiffToDjVuOptions options,
            CancellationToken cancellationToken) {

            return Build(page, reader, options, cancellationToken, out _);
        }

        internal static DjVuBitmap Build(
            TiffPageInfo page,
            TiffReader reader,
            TiffToDjVuOptions options,
            out DjVuRotation rotation) {

            return Build(page, reader, options, CancellationToken.None, out rotation);
        }

        internal static DjVuBitmap Build(
            TiffPageInfo page,
            TiffReader reader,
            TiffToDjVuOptions options,
            CancellationToken cancellationToken,
            out DjVuRotation rotation) {

            cancellationToken.ThrowIfCancellationRequested();
            rotation = DjVuRotation.None;
            if (page.Width <= 0 || page.Height <= 0) {
                throw new TiffFormatException($"Invalid TIFF image size {page.Width}x{page.Height}.");
            }
            if (page.Width > ushort.MaxValue || page.Height > ushort.MaxValue) {
                throw new NotSupportedException(
                    $"DjVu pages cannot exceed {ushort.MaxValue}x{ushort.MaxValue}; the TIFF image is {page.Width}x{page.Height}.");
            }
            bool tiled = page.HasTiles;
            if (tiled && !options.AllowTiles) {
                throw new NotSupportedException(
                    "The TIFF page uses tiles, but tile decoding is disabled by AllowTiles.");
            }
            if (!tiled) {
                if (page.StripOffsets.Count == 0) {
                    throw new TiffFormatException("The TIFF directory does not contain StripOffsets.");
                }
                if (page.StripOffsets.Count != page.StripByteCounts.Count) {
                    throw new TiffFormatException(
                        "StripOffsets and StripByteCounts contain a different number of values.");
                }
            }
            bool planar = page.PlanarConfiguration == TiffPlanarConfig.SEPARATE;
            if (planar && !options.AllowSeparatePlanes) {
                throw new NotSupportedException(
                    "PlanarConfiguration = SEPARATE requires AllowSeparatePlanes = true.");
            }

            int samples = page.SamplesPerPixel
                ?? (page.BitsPerSample.Count == 3 ? 3 : 1);
            if (samples != 1 && samples != 3 && samples != 4) {
                throw new NotSupportedException($"SamplesPerPixel = {samples} is not supported.");
            }

            TiffSampleFormat sampleFormat = page.SampleFormat ?? TiffSampleFormat.UINT;
            if (sampleFormat != TiffSampleFormat.UINT) {
                throw new NotSupportedException(
                    $"SampleFormat={sampleFormat} is not supported yet; only unsigned integer samples are implemented.");
            }

            int[] bits = ResolveBitsPerSample(page.BitsPerSample, samples);
            TiffPhotoMetric photometric = page.PhotometricInterpretation
                ?? throw new TiffFormatException("The TIFF directory does not contain PhotometricInterpretation.");
            bool palette = photometric == TiffPhotoMetric.Palette;
            bool bilevel = !palette && samples == 1 && bits[0] == 1;
            bool gray8 = !palette && samples == 1 && bits[0] == 8;
            bool gray16 = !palette && samples == 1 && bits[0] == 16;
            bool rgb8 = !palette && photometric == TiffPhotoMetric.RGB && samples == 3 && bits.Length == 3
                && bits[0] == 8 && bits[1] == 8 && bits[2] == 8;
            bool rgb16 = !palette && photometric == TiffPhotoMetric.RGB && samples == 3 && bits.Length == 3
                && bits[0] == 16 && bits[1] == 16 && bits[2] == 16;
            bool cmyk = photometric == TiffPhotoMetric.SEPARATED && samples == 4
                && AllSamplesAre8Bits(bits, samples);
            bool ycbcr = photometric == TiffPhotoMetric.YCbCr && (samples == 3 || samples == 4)
                && AllSamplesAre8Bits(bits, samples);
            bool rgba = photometric == TiffPhotoMetric.RGB && samples == 4
                && AllSamplesAre8Bits(bits, samples);
            if (!bilevel && !gray8 && !gray16 && !rgb8 && !rgb16 && !palette && !cmyk && !ycbcr && !rgba) {
                throw new NotSupportedException(
                    $"Unsupported TIFF sample layout: SamplesPerPixel={samples}, BitsPerSample=[{string.Join(",", bits)}].");
            }

            if (bilevel || gray8 || gray16) {
                if (photometric != TiffPhotoMetric.WhiteIsZero && photometric != TiffPhotoMetric.BlackIsZero) {
                    throw new NotSupportedException(
                        $"PhotometricInterpretation={photometric} is not supported for monochrome data.");
                }
                page.IsInverted = bilevel
                    ? photometric == TiffPhotoMetric.BlackIsZero
                    : photometric == TiffPhotoMetric.WhiteIsZero;
            } else if (rgb8 || rgb16) {
                if (photometric != TiffPhotoMetric.RGB) {
                    throw new NotSupportedException(
                        $"PhotometricInterpretation={photometric} is not supported for RGB data.");
                }
            } else if (rgba) {
                if (photometric != TiffPhotoMetric.RGB) {
                    throw new NotSupportedException(
                        $"PhotometricInterpretation={photometric} is not supported for RGBA data.");
                }
            } else if (cmyk) {
                if (photometric != TiffPhotoMetric.SEPARATED) {
                    throw new NotSupportedException(
                        $"PhotometricInterpretation={photometric} is not supported for CMYK data.");
                }
                if (page.InkSet.HasValue && page.InkSet.Value != TiffInkSet.CMYK) {
                    throw new NotSupportedException(
                        $"InkSet={page.InkSet.Value} is not supported; only CMYK ink sets can be converted.");
                }
            } else if (ycbcr) {
                if (photometric != TiffPhotoMetric.YCbCr) {
                    throw new NotSupportedException(
                        $"PhotometricInterpretation={photometric} is not supported for YCbCr data.");
                }
                if (page.YCbCrSubSampling.Count > 0
                    && (page.YCbCrSubSampling.Count != 2
                        || page.YCbCrSubSampling[0] != 1
                        || page.YCbCrSubSampling[1] != 1)) {
                    throw new NotSupportedException(
                        $"YCbCrSubSampling=[{string.Join(",", page.YCbCrSubSampling)}] is not supported; "
                        + "only 1x1 sampling can be converted.");
                }
                if (page.ReferenceBlackWhite.Count > 0 && !IsDefaultReferenceBlackWhite(page.ReferenceBlackWhite)) {
                    throw new NotSupportedException(
                        "A non-default ReferenceBlackWhite tag is not supported for YCbCr data.");
                }
            } else if (palette) {
                if (samples != 1 || (bits[0] != 1 && bits[0] != 2 && bits[0] != 4 && bits[0] != 8)) {
                    throw new NotSupportedException(
                        $"Palette TIFF requires one sample with 1, 2, 4, or 8 bits; got SamplesPerPixel={samples}, BitsPerSample=[{string.Join(",", bits)}].");
                }
                int colors = 1 << bits[0];
                if (page.ColorMap.Count != colors * 3) {
                    throw new TiffFormatException(
                        $"ColorMap contains {page.ColorMap.Count} values, expected {colors * 3}.");
                }
            } else {
                throw new NotSupportedException("Unsupported TIFF photometric interpretation.");
            }

            long pixelCount = (long)page.Width * page.Height;
            if (options.MaxPixels > 0 && pixelCount > options.MaxPixels) {
                throw new DjVuLimitExceededException(
                    $"The TIFF page has {pixelCount} pixels, more than the configured limit of {options.MaxPixels}.");
            }

            int rowsPerStrip = tiled ? 0 : ResolveRowsPerStrip(page);
            int stripsPerPlane = tiled
                ? 0
                : checked((int)(((long)page.Height + rowsPerStrip - 1) / rowsPerStrip));
            int expectedStrips = tiled
                ? 0
                : checked(stripsPerPlane * (planar ? samples : 1));
            if (!tiled) {
                if (page.StripOffsets.Count != expectedStrips) {
                    throw new TiffFormatException(
                        $"The TIFF directory contains {page.StripOffsets.Count} strips, expected {expectedStrips}.");
                }
                if (options.MaxStripsPerPage > 0 && expectedStrips > options.MaxStripsPerPage) {
                    throw new DjVuLimitExceededException(
                        $"The TIFF page contains {expectedStrips} strips, more than the configured limit of {options.MaxStripsPerPage}.");
                }
            }

            if (planar && !(rgb8 || rgb16)) {
                throw new NotSupportedException(
                    "PlanarConfiguration = SEPARATE is supported only for three-channel RGB TIFF data.");
            }
            int rowStride;
            try {
                rowStride = cmyk || rgba
                    ? checked(page.Width * 4)
                    : ycbcr ? checked(page.Width * samples)
                    : GetRowStride(page.Width, bilevel, gray8, gray16, rgb8, rgb16, palette, bits[0]);
            } catch (OverflowException exception) {
                throw new TiffFormatException("The TIFF scanline stride is too large.", exception);
            }
            long pageBytes = (long)rowStride * page.Height;
            if (options.MaxPageBytes > 0 && pageBytes > options.MaxPageBytes) {
                throw new DjVuLimitExceededException(
                    $"The TIFF page requires {pageBytes} bytes, more than the configured limit of {options.MaxPageBytes}.");
            }

            int dpi = ResolveDpi(page, options, bilevel);
            TiffCompression compression = page.Compression ?? TiffCompression.NONE;
            if (!reader.Codecs.Contains(compression)) {
                throw new NotSupportedException(
                    $"No TIFF codec is registered for compression '{(ushort)compression}'. "
                    + "Register Saraff.Tiff.Compression.Ccitt codecs through TiffDjVuCodecs.CreateRegistry().");
            }

            DjVuPixelFormat format = bilevel
                ? DjVuPixelFormat.BilevelMsb
                : gray8 || gray16 ? DjVuPixelFormat.Grey8 : DjVuPixelFormat.Rgb24;
            int outputStride = DjVuBitmap.GetStride(page.Width, format);
            long outputBytes = (long)outputStride * page.Height;
            if (outputBytes > int.MaxValue) {
                throw new DjVuLimitExceededException(
                    $"The TIFF page requires {outputBytes} bytes, too large to decode into memory.");
            }
            var output = new byte[(int)outputBytes];
            bool invert = bilevel ? ShouldInvert(page.IsInverted, options) : page.IsInverted;

            int tileWidth = 0;
            int tileLength = 0;
            int tileStride = 0;
            int tilesAcross = 0;
            int tilesDown = 0;
            if (tiled) {
                if (page.TileWidth <= 0 || page.TileLength <= 0) {
                    throw new TiffFormatException("The TIFF directory has invalid TileWidth or TileLength.");
                }
                if (page.TileWidth > MaxTileDimension || page.TileLength > MaxTileDimension) {
                    throw new DjVuLimitExceededException(
                        $"The TIFF tile size {page.TileWidth}x{page.TileLength} exceeds the supported maximum of {MaxTileDimension}.");
                }
                if (compression == TiffCompression.CCITTRLE
                    || compression == TiffCompression.CCITTRLEW
                    || compression == TiffCompression.CCITTFAX3
                    || compression == TiffCompression.CCITTFAX4) {
                    throw new NotSupportedException("CCITT-compressed tiled TIFF files are not supported yet.");
                }
                if (page.TileOffsets.Count == 0 || page.TileOffsets.Count != page.TileByteCounts.Count) {
                    throw new TiffFormatException(
                        "TileOffsets and TileByteCounts must contain the same non-zero number of values.");
                }
                tileWidth = page.TileWidth;
                tileLength = page.TileLength;
                try {
                    tilesAcross = checked((int)(((long)page.Width + tileWidth - 1) / tileWidth));
                    tilesDown = checked((int)(((long)page.Height + tileLength - 1) / tileLength));
                    int expectedTiles = checked(tilesAcross * tilesDown);
                    if (page.TileOffsets.Count != expectedTiles) {
                        throw new TiffFormatException(
                            $"The TIFF directory contains {page.TileOffsets.Count} tiles, expected {expectedTiles}.");
                    }
                    if (options.MaxTilesPerPage > 0 && expectedTiles > options.MaxTilesPerPage) {
                        throw new DjVuLimitExceededException(
                            $"The TIFF page contains {expectedTiles} tiles, more than the configured limit of {options.MaxTilesPerPage}.");
                    }
                    tileStride = GetRowStride(tileWidth, bilevel, gray8, gray16, rgb8, rgb16, palette, bits[0]);
                    long tileBytes = checked((long)expectedTiles * tileLength * tileStride);
                    if (options.MaxPageBytes > 0 && tileBytes > options.MaxPageBytes) {
                        throw new DjVuLimitExceededException(
                            $"The TIFF page requires {tileBytes} bytes of tiles, more than the configured limit of {options.MaxPageBytes}.");
                    }
                } catch (OverflowException exception) {
                    throw new TiffFormatException("The TIFF tile geometry is too large.", exception);
                }
            }

            if (tiled) {
                for (int tile = 0; tile < page.TileOffsets.Count; tile++) {
                    cancellationToken.ThrowIfCancellationRequested();
                    int tileX = (tile % tilesAcross) * tileWidth;
                    int tileY = (tile / tilesAcross) * tileLength;
                    long expectedBytes = (long)tileLength * tileStride;
                    if (expectedBytes > int.MaxValue) {
                        throw new TiffFormatException("A decoded TIFF tile is too large.");
                    }
                    int expectedTileBytes = (int)expectedBytes;
                    long byteCount = page.TileByteCounts[tile];
                    if (byteCount < 0 || byteCount > int.MaxValue) {
                        throw new TiffFormatException("A TIFF tile is too large.");
                    }

                    TiffCodecContext context = CreateContext(
                        page,
                        reader,
                        bits,
                        samples,
                        tileLength,
                        tileLength,
                        tile,
                        tileWidth,
                        tileLength);
                    byte[] data = reader.ReadData(
                        page.TileOffsets[tile],
                        byteCount,
                        compression,
                        context);
                    if (data.Length != expectedTileBytes) {
                        throw new TiffFormatException(
                            $"A TIFF tile decoded to {data.Length} bytes, expected {expectedTileBytes}.");
                    }

                    if (bilevel) {
                        CopyTileBilevel(
                            data,
                            tileStride,
                            page.FillOrder ?? TiffFillOrder.MSB2LSB,
                            invert,
                            tileWidth,
                            tileLength,
                            page.Width,
                            page.Height,
                            tileX,
                            tileY,
                            output,
                            outputStride);
                    } else if (gray8 || gray16) {
                        CopyTileGray(
                            data,
                            tileStride,
                            gray16 ? 2 : 1,
                            invert,
                            tileWidth,
                            tileLength,
                            page.Width,
                            page.Height,
                            tileX,
                            tileY,
                            output,
                            outputStride,
                            reader.ByteOrder);
                    } else if (rgb8) {
                        CopyTileRgb8(
                            data,
                            tileStride,
                            tileWidth,
                            tileLength,
                            page.Width,
                            page.Height,
                            tileX,
                            tileY,
                            output,
                            outputStride);
                    } else if (rgb16) {
                        CopyTileRgb16(
                            data,
                            tileStride,
                            tileWidth,
                            tileLength,
                            page.Width,
                            page.Height,
                            tileX,
                            tileY,
                            output,
                            outputStride,
                            reader.ByteOrder);
                    } else {
                        CopyTilePalette(
                            data,
                            tileStride,
                            bits[0],
                            page.FillOrder ?? TiffFillOrder.MSB2LSB,
                            page.ColorMap,
                            tileWidth,
                            tileLength,
                            page.Width,
                            page.Height,
                            tileX,
                            tileY,
                            output,
                            outputStride);
                    }
                }
            } else if (planar) {
                int planeStride;
                try {
                    planeStride = GetPlaneRowStride(
                        page.Width,
                        bilevel,
                        gray8,
                        gray16,
                        rgb8,
                        rgb16,
                        palette,
                        bits[0]);
                } catch (OverflowException exception) {
                    throw new TiffFormatException("The TIFF plane stride is too large.", exception);
                }
                long planeBytes = (long)planeStride * page.Height;
                if (planeBytes > int.MaxValue) {
                    throw new DjVuLimitExceededException(
                        $"The TIFF page requires {planeBytes} bytes per plane, too large to decode into memory.");
                }
                var planes = new byte[samples][];
                for (int plane = 0; plane < samples; plane++) {
                    planes[plane] = new byte[(int)planeBytes];
                    for (int strip = 0; strip < stripsPerPlane; strip++) {
                        cancellationToken.ThrowIfCancellationRequested();
                        int stripIndex = plane * stripsPerPlane + strip;
                        int sourceRow = strip * rowsPerStrip;
                        int stripRows = Math.Min(rowsPerStrip, page.Height - sourceRow);
                        long expectedBytes = (long)stripRows * planeStride;
                        long byteCount = page.StripByteCounts[stripIndex];
                        if (byteCount < 0 || byteCount > int.MaxValue) {
                            throw new TiffFormatException("A TIFF strip is too large.");
                        }
                        int sampleBits = bits.Length > plane ? bits[plane] : bits[0];
                        TiffCodecContext context = CreateContext(
                            page,
                            reader,
                            new[] { sampleBits },
                            1,
                            rowsPerStrip,
                            stripRows,
                            stripIndex);
                        byte[] data = reader.ReadData(
                            page.StripOffsets[stripIndex],
                            byteCount,
                            compression,
                            context);
                        if (data.Length != expectedBytes) {
                            throw new TiffFormatException(
                                $"A TIFF strip decoded to {data.Length} bytes, expected {expectedBytes}.");
                        }
                        Buffer.BlockCopy(
                            data,
                            0,
                            planes[plane],
                            sourceRow * planeStride,
                            data.Length);
                    }
                }

                if (samples == 1) {
                    byte[] plane = planes[0];
                    if (bilevel) {
                        CopyBilevelStrip(
                            plane,
                            planeStride,
                            page.FillOrder ?? TiffFillOrder.MSB2LSB,
                            invert,
                            page.Width,
                            page.Height,
                            output,
                            outputStride,
                            0);
                    } else if (gray8) {
                        CopyGrayStrip(plane, planeStride, invert, page.Height, output, outputStride, 0);
                    } else if (gray16) {
                        CopyGray16Strip(
                            plane,
                            planeStride,
                            invert,
                            page.Height,
                            output,
                            outputStride,
                            0,
                            reader.ByteOrder);
                    } else {
                        CopyPaletteStrip(
                            plane,
                            planeStride,
                            bits[0],
                            page.FillOrder ?? TiffFillOrder.MSB2LSB,
                            page.ColorMap,
                            page.Height,
                            output,
                            outputStride,
                            0);
                    }
                } else {
                    InterleaveRgbPlanes(
                        planes,
                        planeStride,
                        bits[0] == 16,
                        page.Width,
                        page.Height,
                        output,
                        outputStride,
                        reader.ByteOrder);
                }
            } else {
                int outputRow = 0;
                for (int strip = 0; strip < expectedStrips; strip++) {
                    cancellationToken.ThrowIfCancellationRequested();
                    int stripRows = Math.Min(rowsPerStrip, page.Height - outputRow);
                long expectedBytes = (long)stripRows * rowStride;
                long byteCount = page.StripByteCounts[strip];
                if (byteCount < 0 || byteCount > int.MaxValue) {
                    throw new TiffFormatException("A TIFF strip is too large.");
                }

                TiffCodecContext context = CreateContext(
                    page,
                    reader,
                    bits,
                    samples,
                    rowsPerStrip,
                    stripRows,
                    strip);
                byte[] data = reader.ReadData(
                    page.StripOffsets[strip],
                    byteCount,
                    compression,
                    context);
                if (data.Length != expectedBytes) {
                    throw new TiffFormatException(
                        $"A TIFF strip decoded to {data.Length} bytes, expected {expectedBytes}.");
                }

                if (bilevel) {
                    CopyBilevelStrip(
                        data,
                        rowStride,
                        fillOrder: page.FillOrder ?? TiffFillOrder.MSB2LSB,
                        invert,
                        page.Width,
                        stripRows,
                        output,
                        outputStride,
                        outputRow);
                } else if (gray8) {
                    CopyGrayStrip(data, rowStride, invert, stripRows, output, outputStride, outputRow);
                } else if (gray16) {
                    CopyGray16Strip(
                        data,
                        rowStride,
                        invert,
                        stripRows,
                        output,
                        outputStride,
                        outputRow,
                        reader.ByteOrder);
                } else if (rgb8) {
                    CopyRgbStrip(data, rowStride, stripRows, output, outputStride, outputRow);
                } else if (rgb16) {
                    CopyRgb16Strip(
                        data,
                        rowStride,
                        stripRows,
                        output,
                        outputStride,
                        outputRow,
                        reader.ByteOrder);
                } else if (rgba) {
                    CopyRgbaStrip(data, rowStride, stripRows, output, outputStride, outputRow);
                } else if (cmyk) {
                    CopyCmykStrip(data, rowStride, stripRows, output, outputStride, outputRow);
                } else if (ycbcr) {
                    CopyYCbCrStrip(data, rowStride, samples, stripRows, output, outputStride, outputRow);
                } else {
                    CopyPaletteStrip(
                        data,
                        rowStride,
                        bits[0],
                        page.FillOrder ?? TiffFillOrder.MSB2LSB,
                        page.ColorMap,
                        stripRows,
                        output,
                        outputStride,
                        outputRow);
                }

                    outputRow += stripRows;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            var bitmap = new DjVuBitmap(page.Width, page.Height, outputStride, format, output, dpi);
            TiffOrientation orientation = page.Orientation ?? TiffOrientation.TOPLEFT;
            if (options.OrientationHandling == DjVuOrientationHandling.Normalize) {
                if (orientation != TiffOrientation.TOPLEFT) {
                    bitmap = OrientationTransform.Apply(bitmap, orientation, options.AllowMirror);
                }
            } else {
                rotation = ToDjVuRotation(orientation);
            }
            return bitmap;
        }

        private static DjVuRotation ToDjVuRotation(TiffOrientation orientation) {
            switch (orientation) {
                case TiffOrientation.TOPLEFT:
                    return DjVuRotation.None;
                case TiffOrientation.BOTRIGHT:
                    return DjVuRotation.Rotate180;
                case TiffOrientation.RIGHTTOP:
                    return DjVuRotation.Rotate270;
                case TiffOrientation.LEFTBOT:
                    return DjVuRotation.Rotate90;
                default:
                    throw new NotSupportedException(
                        $"TIFF orientation {(ushort)orientation} cannot be represented by DjVu INFO rotation.");
            }
        }

        private static int[] ResolveBitsPerSample(IReadOnlyList<int> values, int samples) {
            if (values.Count == 0) {
                if (samples == 1) {
                    return new[] { 1 };
                }
                if (samples == 3) {
                    return new[] { 8, 8, 8 };
                }
                if (samples == 4) {
                    return new[] { 8, 8, 8, 8 };
                }
                throw new TiffFormatException("BitsPerSample is missing.");
            }
            if (values.Count == 1 && samples > 1) {
                var result = new int[samples];
                for (int i = 0; i < samples; i++) {
                    result[i] = values[0];
                }
                return result;
            }
            var copy = new int[values.Count];
            for (int i = 0; i < values.Count; i++) {
                copy[i] = values[i];
            }
            return copy;
        }

        private static bool AllSamplesAre8Bits(int[] bits, int samples) {
            if (bits.Length < samples) {
                return false;
            }
            for (int i = 0; i < bits.Length; i++) {
                if (bits[i] != 8) {
                    return false;
                }
            }
            return true;
        }

        private static bool IsDefaultReferenceBlackWhite(IReadOnlyList<TiffRational> values) {
            double[] expected = { 0.0, 255.0, 128.0, 255.0, 128.0, 255.0 };
            if (values.Count != expected.Length) {
                return false;
            }
            for (int i = 0; i < expected.Length; i++) {
                if (Math.Abs(values[i].ToDouble() - expected[i]) > 0.5) {
                    return false;
                }
            }
            return true;
        }

        private static int ResolveRowsPerStrip(TiffPageInfo page) {
            long value = page.RowsPerStrip ?? page.Height;
            if (value <= 0) {
                value = page.Height;
            }
            if (value > page.Height) {
                value = page.Height;
            }
            if (value > int.MaxValue) {
                throw new TiffFormatException("RowsPerStrip is too large.");
            }
            return (int)value;
        }

        private static int GetPlaneRowStride(
            int width,
            bool bilevel,
            bool gray8,
            bool gray16,
            bool rgb8,
            bool rgb16,
            bool palette,
            int bits) {

            if (bilevel) {
                return (width + 7) / 8;
            }
            if (gray8 || rgb8) {
                return width;
            }
            if (gray16 || rgb16) {
                return checked(width * 2);
            }
            if (palette) {
                return checked((width * bits + 7) / 8);
            }
            throw new NotSupportedException("Unsupported TIFF sample layout.");
        }

        private static void InterleaveRgbPlanes(
            byte[][] planes,
            int planeStride,
            bool sixteenBit,
            int width,
            int height,
            byte[] destination,
            int destinationStride,
            TiffByteOrder byteOrder) {

            for (int y = 0; y < height; y++) {
                int sourceRow = y * planeStride;
                int destinationRow = y * destinationStride;
                for (int x = 0; x < width; x++) {
                    int destinationPixel = destinationRow + x * 3;
                    if (sixteenBit) {
                        int source = sourceRow + x * 2;
                        destination[destinationPixel] = (byte)(ReadUInt16(planes[0], source, byteOrder) >> 8);
                        destination[destinationPixel + 1] = (byte)(ReadUInt16(planes[1], source, byteOrder) >> 8);
                        destination[destinationPixel + 2] = (byte)(ReadUInt16(planes[2], source, byteOrder) >> 8);
                    } else {
                        int source = sourceRow + x;
                        destination[destinationPixel] = planes[0][source];
                        destination[destinationPixel + 1] = planes[1][source];
                        destination[destinationPixel + 2] = planes[2][source];
                    }
                }
            }
        }

        private static int GetRowStride(
            int width,
            bool bilevel,
            bool gray8,
            bool gray16,
            bool rgb8,
            bool rgb16,
            bool palette,
            int bits) {

            if (bilevel) {
                return (width + 7) / 8;
            }
            if (gray8) {
                return width;
            }
            if (gray16) {
                return checked(width * 2);
            }
            if (rgb8) {
                return checked(width * 3);
            }
            if (rgb16) {
                return checked(width * 6);
            }
            if (palette) {
                return checked((width * bits + 7) / 8);
            }
            throw new NotSupportedException("Unsupported TIFF sample layout.");
        }

        private static TiffCodecContext CreateContext(
            TiffPageInfo page,
            TiffReader reader,
            int[] bits,
            int samples,
            int rowsPerStrip,
            int rowsInStrip,
            int stripIndex,
            int? tileWidth = null,
            int? tileLength = null) {

            var tags = new Dictionary<TiffTags, object> {
                [TiffTags.Predictor] = page.PhotometricInterpretation == TiffPhotoMetric.Palette
                    ? 1
                    : page.Predictor ?? 1,
                [TiffTags.ImageWidth] = page.Width,
                [TiffTags.ImageLength] = page.Height,
                [TiffTags.BitsPerSample] = bits,
                [TiffTags.SamplesPerPixel] = samples,
                [TiffTags.PlanarConfiguration] = page.PlanarConfiguration ?? TiffPlanarConfig.CONTIG,
                [TiffTags.RowsPerStrip] = rowsPerStrip,
                [TiffTags.FillOrder] = page.FillOrder ?? TiffFillOrder.MSB2LSB
            };
            if (tileWidth.HasValue && tileLength.HasValue) {
                tags[TiffTags.TileWidth] = tileWidth.Value;
                tags[TiffTags.TileLength] = tileLength.Value;
            }
            TiffCompression compression = page.Compression ?? TiffCompression.NONE;
            if (compression == TiffCompression.CCITTFAX3) {
                tags[TiffTags.T4Options] = page.T4Options ?? (TiffGroup4Options)0;
            } else if (compression == TiffCompression.CCITTFAX4) {
                tags[TiffTags.T6Options] = page.T6Options ?? 0;
            }
            return new TiffCodecContext(
                reader.ByteOrder,
                tags,
                reader.MaxDecodedBytes,
                new TiffCodecBlockInfo(rowsInStrip, stripIndex));
        }

        private static bool ShouldInvert(bool sourceIsInverted, TiffToDjVuOptions options) {
            if (options.InvertBilevel == BilevelInversionMode.Force) {
                return true;
            }
            if (options.InvertBilevel == BilevelInversionMode.Never) {
                return false;
            }
            return sourceIsInverted;
        }

        private static void CopyBilevelStrip(
            byte[] source,
            int sourceStride,
            TiffFillOrder fillOrder,
            bool invert,
            int width,
            int rows,
            byte[] destination,
            int destinationStride,
            int destinationRow) {

            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationRow + row) * destinationStride;
                for (int x = 0; x < width; x++) {
                    int sourceBit = fillOrder == TiffFillOrder.LSB2MSB
                        ? 1 << (x & 7)
                        : 0x80 >> (x & 7);
                    bool set = (source[sourceOffset + (x >> 3)] & sourceBit) != 0;
                    if (invert) {
                        set = !set;
                    }
                    if (set) {
                        destination[destinationOffset + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }
        }

        private static void CopyTileBilevel(
            byte[] source,
            int sourceStride,
            TiffFillOrder fillOrder,
            bool invert,
            int tileWidth,
            int tileLength,
            int imageWidth,
            int imageHeight,
            int destinationX,
            int destinationY,
            byte[] destination,
            int destinationStride) {

            int rows = Math.Min(tileLength, imageHeight - destinationY);
            int columns = Math.Min(tileWidth, imageWidth - destinationX);
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationY + row) * destinationStride;
                for (int x = 0; x < columns; x++) {
                    int sourceBit = fillOrder == TiffFillOrder.LSB2MSB
                        ? 1 << (x & 7)
                        : 0x80 >> (x & 7);
                    bool set = (source[sourceOffset + (x >> 3)] & sourceBit) != 0;
                    if (invert) {
                        set = !set;
                    }
                    if (set) {
                        destination[destinationOffset + ((destinationX + x) >> 3)]
                            |= (byte)(0x80 >> ((destinationX + x) & 7));
                    }
                }
            }
        }

        private static void CopyTileGray(
            byte[] source,
            int sourceStride,
            int sampleBytes,
            bool invert,
            int tileWidth,
            int tileLength,
            int imageWidth,
            int imageHeight,
            int destinationX,
            int destinationY,
            byte[] destination,
            int destinationStride,
            TiffByteOrder byteOrder) {

            int rows = Math.Min(tileLength, imageHeight - destinationY);
            int columns = Math.Min(tileWidth, imageWidth - destinationX);
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationY + row) * destinationStride;
                for (int x = 0; x < columns; x++) {
                    int value;
                    if (sampleBytes == 2) {
                        value = ReadUInt16(source, sourceOffset + x * 2, byteOrder) >> 8;
                    } else {
                        value = source[sourceOffset + x];
                    }
                    destination[destinationOffset + destinationX + x] =
                        invert ? (byte)(255 - value) : (byte)value;
                }
            }
        }

        private static void CopyTileRgb8(
            byte[] source,
            int sourceStride,
            int tileWidth,
            int tileLength,
            int imageWidth,
            int imageHeight,
            int destinationX,
            int destinationY,
            byte[] destination,
            int destinationStride) {

            int rows = Math.Min(tileLength, imageHeight - destinationY);
            int columns = Math.Min(tileWidth, imageWidth - destinationX);
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationY + row) * destinationStride + destinationX * 3;
                Buffer.BlockCopy(source, sourceOffset, destination, destinationOffset, columns * 3);
            }
        }

        private static void CopyTileRgb16(
            byte[] source,
            int sourceStride,
            int tileWidth,
            int tileLength,
            int imageWidth,
            int imageHeight,
            int destinationX,
            int destinationY,
            byte[] destination,
            int destinationStride,
            TiffByteOrder byteOrder) {

            int rows = Math.Min(tileLength, imageHeight - destinationY);
            int columns = Math.Min(tileWidth, imageWidth - destinationX);
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationY + row) * destinationStride + destinationX * 3;
                for (int x = 0; x < columns; x++) {
                    int sourcePixel = sourceOffset + x * 6;
                    int destinationPixel = destinationOffset + x * 3;
                    destination[destinationPixel] = (byte)(ReadUInt16(source, sourcePixel, byteOrder) >> 8);
                    destination[destinationPixel + 1] = (byte)(ReadUInt16(source, sourcePixel + 2, byteOrder) >> 8);
                    destination[destinationPixel + 2] = (byte)(ReadUInt16(source, sourcePixel + 4, byteOrder) >> 8);
                }
            }
        }

        private static void CopyTilePalette(
            byte[] source,
            int sourceStride,
            int bits,
            TiffFillOrder fillOrder,
            IReadOnlyList<int> colorMap,
            int tileWidth,
            int tileLength,
            int imageWidth,
            int imageHeight,
            int destinationX,
            int destinationY,
            byte[] destination,
            int destinationStride) {

            int paletteSize = 1 << bits;
            int rows = Math.Min(tileLength, imageHeight - destinationY);
            int columns = Math.Min(tileWidth, imageWidth - destinationX);
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationY + row) * destinationStride + destinationX * 3;
                for (int x = 0; x < columns; x++) {
                    int index;
                    if (bits == 8) {
                        index = source[sourceOffset + x];
                    } else {
                        int bitOffset = x * bits;
                        int sourceByte = sourceOffset + (bitOffset >> 3);
                        int bitInByte = bitOffset & 7;
                        int shift = fillOrder == TiffFillOrder.LSB2MSB
                            ? bitInByte
                            : 8 - bits - bitInByte;
                        index = (source[sourceByte] >> shift) & ((1 << bits) - 1);
                    }
                    if (index >= paletteSize) {
                        throw new TiffFormatException($"Palette index {index} is outside the color map.");
                    }
                    int destinationPixel = destinationOffset + x * 3;
                    destination[destinationPixel] = (byte)(colorMap[index] >> 8);
                    destination[destinationPixel + 1] = (byte)(colorMap[paletteSize + index] >> 8);
                    destination[destinationPixel + 2] = (byte)(colorMap[paletteSize * 2 + index] >> 8);
                }
            }
        }

        private static void CopyRgbaStrip(
            byte[] source,
            int sourceStride,
            int rows,
            byte[] destination,
            int destinationStride,
            int destinationRow) {

            int width = sourceStride / 4;
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationRow + row) * destinationStride;
                for (int x = 0; x < width; x++) {
                    int sourcePixel = sourceOffset + x * 4;
                    int destinationPixel = destinationOffset + x * 3;
                    destination[destinationPixel] = source[sourcePixel];
                    destination[destinationPixel + 1] = source[sourcePixel + 1];
                    destination[destinationPixel + 2] = source[sourcePixel + 2];
                }
            }
        }

        private static void CopyCmykStrip(
            byte[] source,
            int sourceStride,
            int rows,
            byte[] destination,
            int destinationStride,
            int destinationRow) {

            int width = sourceStride / 4;
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationRow + row) * destinationStride;
                for (int x = 0; x < width; x++) {
                    int sourcePixel = sourceOffset + x * 4;
                    int c = source[sourcePixel];
                    int m = source[sourcePixel + 1];
                    int y = source[sourcePixel + 2];
                    int k = source[sourcePixel + 3];
                    int destinationPixel = destinationOffset + x * 3;
                    destination[destinationPixel] = (byte)((255 - c) * (255 - k) / 255);
                    destination[destinationPixel + 1] = (byte)((255 - m) * (255 - k) / 255);
                    destination[destinationPixel + 2] = (byte)((255 - y) * (255 - k) / 255);
                }
            }
        }

        private static void CopyYCbCrStrip(
            byte[] source,
            int sourceStride,
            int samples,
            int rows,
            byte[] destination,
            int destinationStride,
            int destinationRow) {

            int width = sourceStride / samples;
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationRow + row) * destinationStride;
                for (int x = 0; x < width; x++) {
                    int sourcePixel = sourceOffset + x * samples;
                    int y = source[sourcePixel];
                    int cb = source[sourcePixel + 1] - 128;
                    int cr = source[sourcePixel + 2] - 128;
                    int r = y + 1402 * cr / 1000;
                    int g = y - 344 * cb / 1000 - 714 * cr / 1000;
                    int b = y + 1772 * cb / 1000;
                    int destinationPixel = destinationOffset + x * 3;
                    destination[destinationPixel] = ClampToByte(r);
                    destination[destinationPixel + 1] = ClampToByte(g);
                    destination[destinationPixel + 2] = ClampToByte(b);
                }
            }
        }

        private static byte ClampToByte(int value) {
            if (value < 0) {
                return 0;
            }
            if (value > 255) {
                return 255;
            }
            return (byte)value;
        }

        private static void CopyGrayStrip(
            byte[] source,
            int sourceStride,
            bool invert,
            int rows,
            byte[] destination,
            int destinationStride,
            int destinationRow) {

            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationRow + row) * destinationStride;
                for (int x = 0; x < sourceStride; x++) {
                    byte value = source[sourceOffset + x];
                    destination[destinationOffset + x] = invert ? (byte)(255 - value) : value;
                }
            }
        }

        private static void CopyGray16Strip(
            byte[] source,
            int sourceStride,
            bool invert,
            int rows,
            byte[] destination,
            int destinationStride,
            int destinationRow,
            TiffByteOrder byteOrder) {

            int width = sourceStride / 2;
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationRow + row) * destinationStride;
                for (int x = 0; x < width; x++) {
                    int value = ReadUInt16(source, sourceOffset + x * 2, byteOrder) >> 8;
                    destination[destinationOffset + x] = invert ? (byte)(255 - value) : (byte)value;
                }
            }
        }

        private static void CopyRgb16Strip(
            byte[] source,
            int sourceStride,
            int rows,
            byte[] destination,
            int destinationStride,
            int destinationRow,
            TiffByteOrder byteOrder) {

            int width = sourceStride / 6;
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationRow + row) * destinationStride;
                for (int x = 0; x < width; x++) {
                    int sourcePixel = sourceOffset + x * 6;
                    int destinationPixel = destinationOffset + x * 3;
                    destination[destinationPixel] = (byte)(ReadUInt16(source, sourcePixel, byteOrder) >> 8);
                    destination[destinationPixel + 1] = (byte)(ReadUInt16(source, sourcePixel + 2, byteOrder) >> 8);
                    destination[destinationPixel + 2] = (byte)(ReadUInt16(source, sourcePixel + 4, byteOrder) >> 8);
                }
            }
        }

        private static void CopyPaletteStrip(
            byte[] source,
            int sourceStride,
            int bits,
            TiffFillOrder fillOrder,
            IReadOnlyList<int> colorMap,
            int rows,
            byte[] destination,
            int destinationStride,
            int destinationRow) {

            int paletteSize = 1 << bits;
            for (int row = 0; row < rows; row++) {
                int sourceOffset = row * sourceStride;
                int destinationOffset = (destinationRow + row) * destinationStride;
                for (int x = 0; x < sourceStride * 8 / bits && x < destinationStride / 3; x++) {
                    int index;
                    if (bits == 8) {
                        index = source[sourceOffset + x];
                    } else {
                        int bitOffset = x * bits;
                        int sourceByte = sourceOffset + (bitOffset >> 3);
                        int bitInByte = bitOffset & 7;
                        int shift = fillOrder == TiffFillOrder.LSB2MSB
                            ? bitInByte
                            : 8 - bits - bitInByte;
                        int mask = (1 << bits) - 1;
                        index = (source[sourceByte] >> shift) & mask;
                    }
                    if (index >= paletteSize) {
                        throw new TiffFormatException($"Palette index {index} is outside the color map.");
                    }
                    int destinationPixel = destinationOffset + x * 3;
                    destination[destinationPixel] = (byte)(colorMap[index] >> 8);
                    destination[destinationPixel + 1] = (byte)(colorMap[paletteSize + index] >> 8);
                    destination[destinationPixel + 2] = (byte)(colorMap[paletteSize * 2 + index] >> 8);
                }
            }
        }

        private static int ReadUInt16(byte[] source, int offset, TiffByteOrder byteOrder) {
            return byteOrder == TiffByteOrder.BigEndian
                ? (source[offset] << 8) | source[offset + 1]
                : source[offset] | (source[offset + 1] << 8);
        }

        private static void CopyRgbStrip(
            byte[] source,
            int sourceStride,
            int rows,
            byte[] destination,
            int destinationStride,
            int destinationRow) {

            for (int row = 0; row < rows; row++) {
                Buffer.BlockCopy(
                    source,
                    row * sourceStride,
                    destination,
                    (destinationRow + row) * destinationStride,
                    sourceStride);
            }
        }

        private static int ResolveDpi(TiffPageInfo page, TiffToDjVuOptions options, bool bilevel) {
            int maximum = bilevel ? 1200 : 6000;
            if (options.DpiOverride > 0) {
                if (options.DpiOverride < 25 || options.DpiOverride > maximum) {
                    throw new ArgumentOutOfRangeException(
                        nameof(options),
                        $"DPI must be in the range 25 to {maximum} for this TIFF page.");
                }
                return options.DpiOverride;
            }

            double? x = GetResolution(page.XResolution, page.ResolutionUnit);
            double? y = GetResolution(page.YResolution, page.ResolutionUnit);
            double value;
            switch (options.DpiSelection) {
                case TiffDpiSelection.X:
                    value = x ?? y ?? options.DpiFallback;
                    break;
                case TiffDpiSelection.Y:
                    value = y ?? x ?? options.DpiFallback;
                    break;
                case TiffDpiSelection.Min:
                    value = x.HasValue && y.HasValue ? Math.Min(x.Value, y.Value) : x ?? y ?? options.DpiFallback;
                    break;
                case TiffDpiSelection.Average:
                    value = x.HasValue && y.HasValue ? (x.Value + y.Value) / 2.0 : x ?? y ?? options.DpiFallback;
                    break;
                default:
                    value = x.HasValue && y.HasValue ? Math.Max(x.Value, y.Value) : x ?? y ?? options.DpiFallback;
                    break;
            }

            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) {
                value = options.DpiFallback;
            }
            int dpi = (int)Math.Round(value);
            if (dpi < 25) {
                dpi = 25;
            } else if (dpi > maximum) {
                dpi = maximum;
            }
            return dpi;
        }

        private static double? GetResolution(TiffRational? resolution, TiffResolutionUnit? unit) {
            if (!resolution.HasValue) {
                return null;
            }
            double value = resolution.Value.ToDouble();
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) {
                return null;
            }
            if (unit == TiffResolutionUnit.CENTIMETER) {
                value *= 2.54;
            }
            return value;
        }
    }
}

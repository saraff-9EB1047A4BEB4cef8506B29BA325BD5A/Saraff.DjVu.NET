// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    internal sealed class TiffPageInfo : IDisposable {

        internal int Width { get; set; }

        internal int Height { get; set; }

        internal List<int> BitsPerSample { get; } = new List<int>();

        internal int? SamplesPerPixel { get; set; }

        internal TiffCompression? Compression { get; set; }

        internal TiffPhotoMetric? PhotometricInterpretation { get; set; }

        internal TiffSampleFormat? SampleFormat { get; set; }

        internal List<int> ColorMap { get; } = new List<int>();

        internal List<int> YCbCrSubSampling { get; } = new List<int>();

        internal List<TiffRational> ReferenceBlackWhite { get; } = new List<TiffRational>();

        internal TiffInkSet? InkSet { get; set; }

        internal bool IsInverted { get; set; }

        internal TiffFillOrder? FillOrder { get; set; }

        internal TiffPlanarConfig? PlanarConfiguration { get; set; }

        internal int? Predictor { get; set; }

        internal long? RowsPerStrip { get; set; }

        internal TiffGroup4Options? T4Options { get; set; }

        internal TiffGroup6Options? T6Options { get; set; }

        internal List<TiffHandle> StripOffsets { get; } = new List<TiffHandle>();

        internal List<long> StripByteCounts { get; } = new List<long>();

        internal bool HasTiles { get; set; }

        internal int TileWidth { get; set; }

        internal int TileLength { get; set; }

        internal List<TiffHandle> TileOffsets { get; } = new List<TiffHandle>();

        internal List<long> TileByteCounts { get; } = new List<long>();

        internal TiffOrientation? Orientation { get; set; }

        internal TiffRational? XResolution { get; set; }

        internal TiffRational? YResolution { get; set; }

        internal TiffResolutionUnit? ResolutionUnit { get; set; }

        internal uint? NewSubfileType { get; set; }

        internal long IfdOffset { get; set; }

        internal List<long> SubIfdOffsets { get; } = new List<long>();

        internal ushort? SubfileType { get; set; }

        internal List<int> PageNumber { get; } = new List<int>();

        internal string? DocumentName { get; set; }

        internal string? ImageDescription { get; set; }

        internal string? Artist { get; set; }

        internal string? Software { get; set; }

        internal string? DateTime { get; set; }

        public void Dispose() {
            foreach (TiffHandle handle in this.StripOffsets) {
                handle.Dispose();
            }
            foreach (TiffHandle handle in this.TileOffsets) {
                handle.Dispose();
            }
            this.StripOffsets.Clear();
            this.TileOffsets.Clear();
        }
    }
}

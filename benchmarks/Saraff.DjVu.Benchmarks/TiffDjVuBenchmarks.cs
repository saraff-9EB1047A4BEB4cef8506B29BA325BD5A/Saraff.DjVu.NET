// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.ObjectModel;
using System.IO;
using BenchmarkDotNet.Attributes;
using Saraff.DjVu.Native;
using Saraff.DjVu.Tiff;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Benchmarks {

    [MemoryDiagnoser]
    public class TiffDjVuBenchmarks {

        private DjVuToTiffConverter _toTiff = null!;
        private TiffToDjVuConverter _toDjVu = null!;
        private DjVuDocument _patternDocument = null!;
        private DjVuDocument _photoDocument = null!;
        private MemoryStream _patternStream = null!;
        private MemoryStream _photoStream = null!;
        private byte[] _bilevelTiff = Array.Empty<byte>();
        private byte[] _rgbTiff = Array.Empty<byte>();

        [GlobalSetup]
        public void Setup() {
            string nativeDirectory = Path.Combine(AppContext.BaseDirectory, "native");
            if (Directory.Exists(nativeDirectory)) {
                try {
                    NativeLibraryLoader.ConfigureDirectory(nativeDirectory);
                } catch (IOException) {
                } catch (ArgumentException) {
                } catch (NotSupportedException) {
                }
            }

            this._toTiff = new DjVuToTiffConverter(new DjVuToTiffOptions {
                Compression = TiffCompression.ADOBE_DEFLATE,
                Predictor = true
            });
            this._toDjVu = new TiffToDjVuConverter(new TiffToDjVuOptions {
                EncoderOptions = new DjVuEncoderOptions {
                    BackendPreference = DjVuBackendPreference.Auto,
                    AllowCliFallback = true
                }
            });

            this._patternStream = new MemoryStream(File.ReadAllBytes(Asset("pattern.djvu")), false);
            this._patternDocument = DjVuDocument.Open(this._patternStream);
            this._photoStream = new MemoryStream(File.ReadAllBytes(Asset("photo.djvu")), false);
            this._photoDocument = DjVuDocument.Open(this._photoStream);

            this._bilevelTiff = CreateTiff(CreateBilevel(256, 256));
            this._rgbTiff = CreateTiff(CreateRgb(128, 128));
        }

        [GlobalCleanup]
        public void Cleanup() {
            this._patternDocument.Dispose();
            this._patternStream.Dispose();
            this._photoDocument.Dispose();
            this._photoStream.Dispose();
        }

        [Benchmark]
        public long DjvuBilevelPageToTiff() {
            using (var output = new MemoryStream()) {
                this._toTiff.ConvertPage(this._patternDocument, 0, output);
                return output.Length;
            }
        }

        [Benchmark]
        public long DjvuPhotoPageToTiff() {
            using (var output = new MemoryStream()) {
                this._toTiff.ConvertPage(this._photoDocument, 0, output);
                return output.Length;
            }
        }

        [Benchmark]
        public int TiffBilevelToDjVu() {
            using (var input = new MemoryStream(this._bilevelTiff, false)) {
                return this._toDjVu.ConvertPage(input, 0, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                }).Length;
            }
        }

        [Benchmark]
        public int TiffRgbToDjVu() {
            using (var input = new MemoryStream(this._rgbTiff, false)) {
                return this._toDjVu.ConvertPage(input, 0, new DjVuEncodeOptions {
                    Dpi = 300,
                    Quality = 80
                }).Length;
            }
        }

        private static string Asset(string name) {
            return Path.Combine(AppContext.BaseDirectory, "Assets", name);
        }

        private static byte[] CreateTiff(DjVuBitmap bitmap) {
            var stream = new MemoryStream();
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions { LeaveOpen = true })) {
                TiffHandle header = writer.WriteHeader();
                TiffHandle payload = writer.WriteData(bitmap.Data);
                bool bilevel = bitmap.PixelFormat == DjVuPixelFormat.BilevelMsb;
                var tags = new Collection<ITag> {
                    Tag<uint>.Create(TiffTags.ImageWidth, (uint)bitmap.Width),
                    Tag<uint>.Create(TiffTags.ImageLength, (uint)bitmap.Height),
                    Tag<TiffCompression>.Create(TiffTags.Compression, TiffCompression.NONE),
                    Tag<TiffHandle>.Create(TiffTags.StripOffsets, payload),
                    Tag<ushort>.Create(TiffTags.SamplesPerPixel, (ushort)(bilevel ? 1 : 3)),
                    Tag<uint>.Create(TiffTags.RowsPerStrip, (uint)bitmap.Height),
                    Tag<uint>.Create(TiffTags.StripByteCounts, (uint)bitmap.Data.Length),
                    Tag<TiffRational>.Create(TiffTags.XResolution, new TiffRational(300, 1)),
                    Tag<TiffRational>.Create(TiffTags.YResolution, new TiffRational(300, 1)),
                    Tag<TiffResolutionUnit>.Create(TiffTags.ResolutionUnit, TiffResolutionUnit.INCH)
                };
                if (bilevel) {
                    tags.Add(Tag<ushort>.Create(TiffTags.BitsPerSample, 1));
                    tags.Add(Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, TiffPhotoMetric.WhiteIsZero));
                } else {
                    tags.Add(Tag<ushort>.Create(TiffTags.BitsPerSample, new ushort[] { 8, 8, 8 }));
                    tags.Add(Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, TiffPhotoMetric.RGB));
                }
                writer.WriteImageFileDirectory(header, tags);
                writer.Flush();
            }

            return stream.ToArray();
        }

        private static DjVuBitmap CreateBilevel(int width, int height) {
            int stride = DjVuBitmap.GetStride(width, DjVuPixelFormat.BilevelMsb);
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    if ((x / 4 + y / 3) % 2 == 0) {
                        data[y * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }
            return new DjVuBitmap(width, height, stride, DjVuPixelFormat.BilevelMsb, data, 300);
        }

        private static DjVuBitmap CreateRgb(int width, int height) {
            var data = new byte[width * height * 3];
            for (int i = 0; i < data.Length; i++) {
                data[i] = (byte)(i * 23);
            }
            return new DjVuBitmap(width, height, width * 3, DjVuPixelFormat.Rgb24, data, 300);
        }
    }
}

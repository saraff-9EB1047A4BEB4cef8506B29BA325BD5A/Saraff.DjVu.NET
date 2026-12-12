// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Saraff.DjVu.Cli {

    /// <summary>
    /// <para>Specifies a portable anymap format.</para>
    /// <para>Определяет формат portable anymap.</para>
    /// </summary>
    public enum PnmFormat {
        /// <summary>
        /// <para>The portable bitmap (PBM) format.</para>
        /// <para>Формат portable bitmap (PBM).</para>
        /// </summary>
        Pbm = 4,
        /// <summary>
        /// <para>The portable graymap (PGM) format.</para>
        /// <para>Формат portable graymap (PGM).</para>
        /// </summary>
        Pgm = 5,
        /// <summary>
        /// <para>The portable pixmap (PPM) format.</para>
        /// <para>Формат portable pixmap (PPM).</para>
        /// </summary>
        Ppm = 6
    }

    /// <summary>
    /// <para>Represents an image in a portable anymap format.</para>
    /// <para>Представляет изображение в формате portable anymap.</para>
    /// </summary>
    public sealed class PnmImage {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="PnmImage"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="PnmImage"/>.</para>
        /// </summary>
        /// <param name="format">
        /// <para>The PNM format.</para>
        /// <para>Формат PNM.</para>
        /// </param>
        /// <param name="width">
        /// <para>The image width in pixels.</para>
        /// <para>Ширина изображения в пикселях.</para>
        /// </param>
        /// <param name="height">
        /// <para>The image height in pixels.</para>
        /// <para>Высота изображения в пикселях.</para>
        /// </param>
        /// <param name="maxValue">
        /// <para>The maximum sample value.</para>
        /// <para>Максимальное значение отсчета.</para>
        /// </param>
        /// <param name="data">
        /// <para>The image data buffer.</para>
        /// <para>Буфер данных изображения.</para>
        /// </param>
        public PnmImage(PnmFormat format, int width, int height, int maxValue, byte[] data) {
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }
            if (width <= 0) {
                throw new ArgumentOutOfRangeException(nameof(width));
            }
            if (height <= 0) {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            int stride = GetStride(format, width);
            long required = (long)stride * height;
            if (data.Length < required) {
                throw new ArgumentException(
                    $"The buffer is too small: {data.Length} bytes, {required} bytes required.",
                    nameof(data));
            }

            this.Format = format;
            this.Width = width;
            this.Height = height;
            this.MaxValue = maxValue;
            this.Data = data;
        }

        /// <summary>
        /// <para>Gets the PNM format.</para>
        /// <para>Возвращает формат PNM.</para>
        /// </summary>
        public PnmFormat Format { get; }

        /// <summary>
        /// <para>Gets the image width in pixels.</para>
        /// <para>Возвращает ширину изображения в пикселях.</para>
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// <para>Gets the image height in pixels.</para>
        /// <para>Возвращает высоту изображения в пикселях.</para>
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// <para>Gets the maximum sample value.</para>
        /// <para>Возвращает максимальное значение отсчета.</para>
        /// </summary>
        public int MaxValue { get; }

        /// <summary>
        /// <para>Gets the image data buffer.</para>
        /// <para>Возвращает буфер данных изображения.</para>
        /// </summary>
        public byte[] Data { get; }

        /// <summary>
        /// <para>Gets the distance in bytes between the starts of consecutive rows.</para>
        /// <para>Возвращает расстояние в байтах между началами соседних строк.</para>
        /// </summary>
        public int Stride => GetStride(this.Format, this.Width);

        /// <summary>
        /// <para>Converts the image to a DjVu bitmap.</para>
        /// <para>Преобразует изображение в растровое изображение DjVu.</para>
        /// </summary>
        /// <param name="dpi">
        /// <para>The bitmap resolution in dots per inch, or zero when unknown.</para>
        /// <para>Разрешение растрового изображения в точках на дюйм или ноль, если оно неизвестно.</para>
        /// </param>
        /// <returns>
        /// <para>The converted bitmap.</para>
        /// <para>Преобразованное растровое изображение.</para>
        /// </returns>
        public DjVuBitmap ToBitmap(int dpi = 0) {
            switch (this.Format) {
                case PnmFormat.Pbm:
                    return new DjVuBitmap(
                        this.Width,
                        this.Height,
                        this.Stride,
                        DjVuPixelFormat.BilevelMsb,
                        this.Data,
                        dpi);
                case PnmFormat.Pgm:
                    return new DjVuBitmap(
                        this.Width,
                        this.Height,
                        this.Stride,
                        DjVuPixelFormat.Grey8,
                        this.Data,
                        dpi);
                case PnmFormat.Ppm:
                    return new DjVuBitmap(
                        this.Width,
                        this.Height,
                        this.Stride,
                        DjVuPixelFormat.Rgb24,
                        this.Data,
                        dpi);
                default:
                    throw new NotSupportedException($"Unsupported PNM format {this.Format}.");
            }
        }

        /// <summary>
        /// <para>Gets the minimum stride required for a row of the specified width and PNM format.</para>
        /// <para>Возвращает минимальное расстояние между строками для строки указанной ширины и формата PNM.</para>
        /// </summary>
        /// <param name="format">
        /// <para>The PNM format.</para>
        /// <para>Формат PNM.</para>
        /// </param>
        /// <param name="width">
        /// <para>The row width in pixels.</para>
        /// <para>Ширина строки в пикселях.</para>
        /// </param>
        /// <returns>
        /// <para>The minimum stride in bytes.</para>
        /// <para>Минимальное расстояние между строками в байтах.</para>
        /// </returns>
        public static int GetStride(PnmFormat format, int width) {
            if (width <= 0) {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            switch (format) {
                case PnmFormat.Pbm:
                    return (width + 7) / 8;
                case PnmFormat.Pgm:
                    return width;
                case PnmFormat.Ppm:
                    return checked(width * 3);
                default:
                    throw new ArgumentOutOfRangeException(nameof(format));
            }
        }
    }

    /// <summary>
    /// <para>Reads and writes binary portable anymap images.</para>
    /// <para>Читает и записывает двоичные изображения portable anymap.</para>
    /// </summary>
    public static class PnmCodec {

        /// <summary>
        /// <para>Reads a PNM image from a stream.</para>
        /// <para>Читает изображение PNM из потока.</para>
        /// </summary>
        /// <param name="stream">
        /// <para>The readable source stream.</para>
        /// <para>Исходный поток, доступный для чтения.</para>
        /// </param>
        /// <param name="maxPixels">
        /// <para>The maximum number of pixels to read.</para>
        /// <para>Максимальное число читаемых пикселей.</para>
        /// </param>
        /// <returns>
        /// <para>The read image.</para>
        /// <para>Прочитанное изображение.</para>
        /// </returns>
        public static PnmImage Read(Stream stream, int maxPixels = 100_000_000) {
            if (stream == null) {
                throw new ArgumentNullException(nameof(stream));
            }
            if (!stream.CanRead) {
                throw new ArgumentException("The stream must be readable.", nameof(stream));
            }
            if (maxPixels <= 0) {
                throw new ArgumentOutOfRangeException(nameof(maxPixels));
            }

            var tokenizer = new Tokenizer(stream);
            string magic = tokenizer.ReadToken();
            PnmFormat format;
            switch (magic) {
                case "P4":
                    format = PnmFormat.Pbm;
                    break;
                case "P5":
                    format = PnmFormat.Pgm;
                    break;
                case "P6":
                    format = PnmFormat.Ppm;
                    break;
                default:
                    throw new DjVuFormatException($"Unsupported PNM magic '{magic}'.");
            }

            int width = ParsePositiveInt(tokenizer.ReadToken(), "width");
            int height = ParsePositiveInt(tokenizer.ReadToken(), "height");
            long pixels = (long)width * height;
            if (pixels > maxPixels) {
                throw new DjVuLimitExceededException(
                    $"The PNM image contains {pixels} pixels, more than the configured limit of {maxPixels}.");
            }

            int maxValue = 1;
            if (format != PnmFormat.Pbm) {
                maxValue = ParsePositiveInt(tokenizer.ReadToken(), "max value");
                if (maxValue > 255) {
                    throw new NotSupportedException("Only 8-bit PNM samples are supported.");
                }
            }

            tokenizer.ConsumeBinarySeparator();

            int stride = PnmImage.GetStride(format, width);
            long length = (long)stride * height;
            if (length > int.MaxValue) {
                throw new DjVuLimitExceededException("The PNM image is too large to be loaded into a byte array.");
            }

            byte[] data = new byte[(int)length];
            StreamHelper.ReadExactly(stream, data, 0, data.Length);
            return new PnmImage(format, width, height, maxValue, data);
        }

        /// <summary>
        /// <para>Writes a DjVu bitmap to a stream in a compatible PNM format.</para>
        /// <para>Записывает растровое изображение DjVu в поток в совместимом формате PNM.</para>
        /// </summary>
        /// <param name="stream">
        /// <para>The writable target stream.</para>
        /// <para>Целевой поток, доступный для записи.</para>
        /// </param>
        /// <param name="bitmap">
        /// <para>The bitmap to write.</para>
        /// <para>Записываемое растровое изображение.</para>
        /// </param>
        public static void Write(Stream stream, DjVuBitmap bitmap) {
            if (stream == null) {
                throw new ArgumentNullException(nameof(stream));
            }
            if (bitmap == null) {
                throw new ArgumentNullException(nameof(bitmap));
            }
            if (!stream.CanWrite) {
                throw new ArgumentException("The stream must be writable.", nameof(stream));
            }

            switch (bitmap.PixelFormat) {
                case DjVuPixelFormat.BilevelMsb:
                case DjVuPixelFormat.BilevelLsb:
                    WritePbm(stream, bitmap);
                    break;
                case DjVuPixelFormat.Grey8:
                    WritePgm(stream, bitmap);
                    break;
                case DjVuPixelFormat.Rgb24:
                case DjVuPixelFormat.Bgr24:
                    WritePpm(stream, bitmap);
                    break;
                default:
                    throw new NotSupportedException($"Unsupported pixel format {bitmap.PixelFormat}.");
            }
        }

        private static void WritePbm(Stream stream, DjVuBitmap bitmap) {
            WriteAscii(stream, $"P4\n{bitmap.Width} {bitmap.Height}\n");
            int packedStride = (bitmap.Width + 7) / 8;
            bool swapBits = bitmap.PixelFormat == DjVuPixelFormat.BilevelLsb;

            for (int y = 0; y < bitmap.Height; y++) {
                int row = y * bitmap.Stride;
                if (!swapBits) {
                    stream.Write(bitmap.Data, row, packedStride);
                } else {
                    for (int x = 0; x < packedStride; x++) {
                        stream.WriteByte(ReverseBits(bitmap.Data[row + x]));
                    }
                }
            }
        }

        private static void WritePgm(Stream stream, DjVuBitmap bitmap) {
            WriteAscii(stream, $"P5\n{bitmap.Width} {bitmap.Height}\n255\n");
            for (int y = 0; y < bitmap.Height; y++) {
                stream.Write(bitmap.Data, y * bitmap.Stride, bitmap.Width);
            }
        }

        private static void WritePpm(Stream stream, DjVuBitmap bitmap) {
            WriteAscii(stream, $"P6\n{bitmap.Width} {bitmap.Height}\n255\n");
            bool swap = bitmap.PixelFormat == DjVuPixelFormat.Bgr24;
            byte[] row = new byte[bitmap.Width * 3];

            for (int y = 0; y < bitmap.Height; y++) {
                int offset = y * bitmap.Stride;
                if (!swap) {
                    stream.Write(bitmap.Data, offset, row.Length);
                } else {
                    for (int x = 0; x < bitmap.Width; x++) {
                        row[x * 3] = bitmap.Data[offset + x * 3 + 2];
                        row[x * 3 + 1] = bitmap.Data[offset + x * 3 + 1];
                        row[x * 3 + 2] = bitmap.Data[offset + x * 3];
                    }
                    stream.Write(row, 0, row.Length);
                }
            }
        }

        private static void WriteAscii(Stream stream, string value) {
            byte[] bytes = Encoding.ASCII.GetBytes(value);
            stream.Write(bytes, 0, bytes.Length);
        }

        private static byte ReverseBits(byte value) {
            value = (byte)(((value & 0xF0) >> 4) | ((value & 0x0F) << 4));
            value = (byte)(((value & 0xCC) >> 2) | ((value & 0x33) << 2));
            return (byte)(((value & 0xAA) >> 1) | ((value & 0x55) << 1));
        }

        private static int ParsePositiveInt(string value, string name) {
            int result;
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result) || result <= 0) {
                throw new DjVuFormatException($"Invalid PNM {name} value '{value}'.");
            }
            return result;
        }

        private sealed class Tokenizer {

            private readonly Stream _stream;
            private int _peek = -1;

            public Tokenizer(Stream stream) {
                this._stream = stream;
            }

            public string ReadToken() {
                this.SkipWhitespaceAndComments();
                var builder = new StringBuilder(16);
                while (true) {
                    int value = this.ReadByte();
                    if (value < 0) {
                        break;
                    }
                    if (value <= 0x20) {
                        this._peek = value;
                        break;
                    }
                    if (builder.Length >= 32) {
                        throw new DjVuFormatException("A PNM header token is too long.");
                    }
                    builder.Append((char)value);
                }

                if (builder.Length == 0) {
                    throw new DjVuFormatException("Unexpected end of the PNM header.");
                }
                return builder.ToString();
            }

            public void ConsumeBinarySeparator() {
                int value = this.ReadByte();
                while (value == '#') {
                    SkipLine();
                    value = this.ReadByte();
                }
                if (value < 0 || value > 0x20) {
                    throw new DjVuFormatException("A whitespace separator is missing after the PNM header.");
                }
                if (value == '\r') {
                    int next = this.ReadByte();
                    if (next >= 0 && next != '\n') {
                        this._peek = next;
                    }
                }
            }

            private void SkipWhitespaceAndComments() {
                while (true) {
                    int value = this.ReadByte();
                    if (value < 0) {
                        return;
                    }
                    if (value == '#') {
                        SkipLine();
                        continue;
                    }
                    if (value <= 0x20) {
                        continue;
                    }
                    this._peek = value;
                    return;
                }
            }

            private void SkipLine() {
                while (true) {
                    int value = this.ReadByte();
                    if (value < 0 || value == '\n') {
                        return;
                    }
                }
            }

            private int ReadByte() {
                if (this._peek >= 0) {
                    int value = this._peek;
                    this._peek = -1;
                    return value;
                }
                return this._stream.ReadByte();
            }
        }
    }
}

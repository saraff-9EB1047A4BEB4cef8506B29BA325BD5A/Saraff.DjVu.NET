// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Represents a bitmap image used by DjVu encoding and rendering.</para>
    /// <para>Представляет растровое изображение, используемое при кодировании и отображении DjVu.</para>
    /// </summary>
    public sealed class DjVuBitmap {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuBitmap"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuBitmap"/>.</para>
        /// </summary>
        /// <param name="width">
        /// <para>The bitmap width in pixels.</para>
        /// <para>Ширина растрового изображения в пикселях.</para>
        /// </param>
        /// <param name="height">
        /// <para>The bitmap height in pixels.</para>
        /// <para>Высота растрового изображения в пикселях.</para>
        /// </param>
        /// <param name="stride">
        /// <para>The distance in bytes between the starts of consecutive rows.</para>
        /// <para>Расстояние в байтах между началами соседних строк.</para>
        /// </param>
        /// <param name="pixelFormat">
        /// <para>The pixel format of the image data.</para>
        /// <para>Формат пикселей данных изображения.</para>
        /// </param>
        /// <param name="data">
        /// <para>The image data buffer.</para>
        /// <para>Буфер данных изображения.</para>
        /// </param>
        /// <param name="dpi">
        /// <para>The image resolution in dots per inch, or zero when unknown.</para>
        /// <para>Разрешение изображения в точках на дюйм или ноль, если оно неизвестно.</para>
        /// </param>
        public DjVuBitmap(
            int width,
            int height,
            int stride,
            DjVuPixelFormat pixelFormat,
            byte[] data,
            int dpi = 0) {

            if (width <= 0) {
                throw new ArgumentOutOfRangeException(nameof(width));
            }
            if (height <= 0) {
                throw new ArgumentOutOfRangeException(nameof(height));
            }
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }
            if (dpi < 0) {
                throw new ArgumentOutOfRangeException(nameof(dpi));
            }

            int minimumStride = GetStride(width, pixelFormat);
            if (stride < minimumStride) {
                throw new ArgumentOutOfRangeException(
                    nameof(stride),
                    $"Stride {stride} is smaller than the minimum {minimumStride}.");
            }

            long required = (long)stride * height;
            if (required > int.MaxValue || data.Length < required) {
                throw new ArgumentException(
                    $"The buffer is too small: {data.Length} bytes, {required} bytes required.",
                    nameof(data));
            }

            this.Width = width;
            this.Height = height;
            this.Stride = stride;
            this.PixelFormat = pixelFormat;
            this.Data = data;
            this.Dpi = dpi;
        }

        /// <summary>
        /// <para>Gets the bitmap width in pixels.</para>
        /// <para>Возвращает ширину растрового изображения в пикселях.</para>
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// <para>Gets the bitmap height in pixels.</para>
        /// <para>Возвращает высоту растрового изображения в пикселях.</para>
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// <para>Gets the distance in bytes between the starts of consecutive rows.</para>
        /// <para>Возвращает расстояние в байтах между началами соседних строк.</para>
        /// </summary>
        public int Stride { get; }

        /// <summary>
        /// <para>Gets the pixel format of the image data.</para>
        /// <para>Возвращает формат пикселей данных изображения.</para>
        /// </summary>
        public DjVuPixelFormat PixelFormat { get; }

        /// <summary>
        /// <para>Gets the image data buffer.</para>
        /// <para>Возвращает буфер данных изображения.</para>
        /// </summary>
        public byte[] Data { get; }

        /// <summary>
        /// <para>Gets the image resolution in dots per inch, or zero when unknown.</para>
        /// <para>Возвращает разрешение изображения в точках на дюйм или ноль, если оно неизвестно.</para>
        /// </summary>
        public int Dpi { get; }

        /// <summary>
        /// <para>Gets the minimum stride required for a row of the specified width and pixel format.</para>
        /// <para>Возвращает минимальное расстояние между строками для строки указанной ширины и формата пикселей.</para>
        /// </summary>
        /// <param name="width">
        /// <para>The row width in pixels.</para>
        /// <para>Ширина строки в пикселях.</para>
        /// </param>
        /// <param name="pixelFormat">
        /// <para>The pixel format.</para>
        /// <para>Формат пикселей.</para>
        /// </param>
        /// <returns>
        /// <para>The minimum stride in bytes.</para>
        /// <para>Минимальное расстояние между строками в байтах.</para>
        /// </returns>
        public static int GetStride(int width, DjVuPixelFormat pixelFormat) {
            if (width <= 0) {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            switch (pixelFormat) {
                case DjVuPixelFormat.BilevelMsb:
                case DjVuPixelFormat.BilevelLsb:
                    return (width + 7) / 8;
                case DjVuPixelFormat.Grey8:
                    return width;
                case DjVuPixelFormat.Rgb24:
                case DjVuPixelFormat.Bgr24:
                    return checked(width * 3);
                default:
                    throw new ArgumentOutOfRangeException(nameof(pixelFormat));
            }
        }

        /// <summary>
        /// <para>Gets the number of bits per pixel for the specified pixel format.</para>
        /// <para>Возвращает число битов на пиксель для указанного формата пикселей.</para>
        /// </summary>
        /// <param name="pixelFormat">
        /// <para>The pixel format.</para>
        /// <para>Формат пикселей.</para>
        /// </param>
        /// <returns>
        /// <para>The number of bits per pixel.</para>
        /// <para>Число битов на пиксель.</para>
        /// </returns>
        public static int GetBitsPerPixel(DjVuPixelFormat pixelFormat) {
            switch (pixelFormat) {
                case DjVuPixelFormat.BilevelMsb:
                case DjVuPixelFormat.BilevelLsb:
                    return 1;
                case DjVuPixelFormat.Grey8:
                    return 8;
                case DjVuPixelFormat.Rgb24:
                case DjVuPixelFormat.Bgr24:
                    return 24;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pixelFormat));
            }
        }

        /// <summary>
        /// <para>Creates a deep copy of the bitmap, including a copy of the image data.</para>
        /// <para>Создает полную копию растрового изображения, включая копию данных изображения.</para>
        /// </summary>
        /// <returns>
        /// <para>The copied bitmap.</para>
        /// <para>Скопированное растровое изображение.</para>
        /// </returns>
        public DjVuBitmap Clone() {
            var copy = new byte[this.Data.Length];
            Buffer.BlockCopy(this.Data, 0, copy, 0, this.Data.Length);
            return new DjVuBitmap(
                this.Width,
                this.Height,
                this.Stride,
                this.PixelFormat,
                copy,
                this.Dpi);
        }
    }
}

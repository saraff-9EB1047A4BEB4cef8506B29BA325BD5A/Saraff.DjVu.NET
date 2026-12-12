// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Describes the geometry and encoding parameters of a DjVu page.</para>
    /// <para>Описывает геометрию и параметры кодирования страницы DjVu.</para>
    /// </summary>
    public sealed class DjVuPageInfo {

        private DjVuPageInfo(
            int width,
            int height,
            int version,
            int dpi,
            double gamma,
            DjVuRotation rotation) {

            this.Width = width;
            this.Height = height;
            this.Version = version;
            this.Dpi = dpi;
            this.Gamma = gamma;
            this.Rotation = rotation;
        }

        /// <summary>
        /// <para>Gets the page width in pixels.</para>
        /// <para>Возвращает ширину страницы в пикселях.</para>
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// <para>Gets the page height in pixels.</para>
        /// <para>Возвращает высоту страницы в пикселях.</para>
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// <para>Gets the DjVu page format version.</para>
        /// <para>Возвращает версию формата страницы DjVu.</para>
        /// </summary>
        public int Version { get; }

        /// <summary>
        /// <para>Gets the page resolution in dots per inch.</para>
        /// <para>Возвращает разрешение страницы в точках на дюйм.</para>
        /// </summary>
        public int Dpi { get; }

        /// <summary>
        /// <para>Gets the page gamma value.</para>
        /// <para>Возвращает значение гаммы страницы.</para>
        /// </summary>
        public double Gamma { get; }

        /// <summary>
        /// <para>Gets the page rotation.</para>
        /// <para>Возвращает поворот страницы.</para>
        /// </summary>
        public DjVuRotation Rotation { get; }

        /// <summary>
        /// <para>Creates a page description with the specified parameters.</para>
        /// <para>Создает описание страницы с указанными параметрами.</para>
        /// </summary>
        /// <param name="width">
        /// <para>The page width in pixels.</para>
        /// <para>Ширина страницы в пикселях.</para>
        /// </param>
        /// <param name="height">
        /// <para>The page height in pixels.</para>
        /// <para>Высота страницы в пикселях.</para>
        /// </param>
        /// <param name="dpi">
        /// <para>The page resolution in dots per inch.</para>
        /// <para>Разрешение страницы в точках на дюйм.</para>
        /// </param>
        /// <param name="gamma">
        /// <para>The page gamma value.</para>
        /// <para>Значение гаммы страницы.</para>
        /// </param>
        /// <param name="version">
        /// <para>The DjVu page format version.</para>
        /// <para>Версия формата страницы DjVu.</para>
        /// </param>
        /// <param name="rotation">
        /// <para>The page rotation.</para>
        /// <para>Поворот страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The created page description.</para>
        /// <para>Созданное описание страницы.</para>
        /// </returns>
        public static DjVuPageInfo Create(
            int width,
            int height,
            int dpi = 300,
            double gamma = 2.2,
            int version = 26,
            DjVuRotation rotation = DjVuRotation.None) {

            if (width <= 0 || width > ushort.MaxValue) {
                throw new ArgumentOutOfRangeException(nameof(width));
            }
            if (height <= 0 || height > ushort.MaxValue) {
                throw new ArgumentOutOfRangeException(nameof(height));
            }
            if (dpi < 25 || dpi > 6000) {
                throw new ArgumentOutOfRangeException(nameof(dpi));
            }
            if (gamma < 0.3 || gamma > 5.0) {
                throw new ArgumentOutOfRangeException(nameof(gamma));
            }
            if (version < 0 || version > ushort.MaxValue) {
                throw new ArgumentOutOfRangeException(nameof(version));
            }

            return new DjVuPageInfo(width, height, version, dpi, gamma, rotation);
        }

        /// <summary>
        /// <para>Serializes the page description to the DjVu INFO chunk format.</para>
        /// <para>Сериализует описание страницы в формат чанка INFO DjVu.</para>
        /// </summary>
        /// <returns>
        /// <para>The serialized INFO chunk payload.</para>
        /// <para>Сериализованные данные чанка INFO.</para>
        /// </returns>
        public byte[] ToByteArray() {
            var data = new byte[10];
            data[0] = (byte)(this.Width >> 8);
            data[1] = (byte)this.Width;
            data[2] = (byte)(this.Height >> 8);
            data[3] = (byte)this.Height;
            data[4] = (byte)(this.Version & 0xFF);
            data[5] = (byte)(this.Version >> 8);
            data[6] = (byte)this.Dpi;
            data[7] = (byte)(this.Dpi >> 8);
            data[8] = (byte)Math.Round(this.Gamma * 10.0);

            byte flags;
            switch (this.Rotation) {
                case DjVuRotation.Rotate90:
                    flags = 6;
                    break;
                case DjVuRotation.Rotate180:
                    flags = 2;
                    break;
                case DjVuRotation.Rotate270:
                    flags = 5;
                    break;
                default:
                    flags = 1;
                    break;
            }
            data[9] = flags;
            return data;
        }

        /// <summary>
        /// <para>Parses a page description from the DjVu INFO chunk payload.</para>
        /// <para>Разбирает описание страницы из данных чанка INFO DjVu.</para>
        /// </summary>
        /// <param name="data">
        /// <para>The INFO chunk payload.</para>
        /// <para>Данные чанка INFO.</para>
        /// </param>
        /// <returns>
        /// <para>The parsed page description.</para>
        /// <para>Разобранное описание страницы.</para>
        /// </returns>
        public static DjVuPageInfo Parse(byte[] data) {
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }
            if (data.Length < 4) {
                throw new DjVuFormatException("The INFO chunk is shorter than four bytes.");
            }

            int width = (data[0] << 8) | data[1];
            int height = (data[2] << 8) | data[3];
            if (width <= 0 || height <= 0) {
                throw new DjVuFormatException($"Invalid DjVu page size {width}x{height}.");
            }

            int version = data.Length >= 5 ? data[4] : 0;
            if (data.Length >= 6 && data[5] != 0xFF) {
                version = (data[5] << 8) | data[4];
            }

            int dpi = 300;
            if (data.Length >= 8 && data[7] != 0xFF) {
                dpi = data[6] | (data[7] << 8);
            }
            if (dpi < 25 || dpi > 6000) {
                dpi = 300;
            }

            double gamma = 2.2;
            if (data.Length >= 9) {
                gamma = data[8] * 0.1;
                if (gamma < 0.3) {
                    gamma = 0.3;
                } else if (gamma > 5.0) {
                    gamma = 5.0;
                }
            }

            DjVuRotation rotation = DjVuRotation.None;
            if (data.Length >= 10) {
                switch (data[9] & 0x07) {
                    case 6:
                        rotation = DjVuRotation.Rotate90;
                        break;
                    case 2:
                        rotation = DjVuRotation.Rotate180;
                        break;
                    case 5:
                        rotation = DjVuRotation.Rotate270;
                        break;
                }
            }

            return new DjVuPageInfo(width, height, version, dpi, gamma, rotation);
        }
    }
}

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Threading;
using Saraff.DjVu.Cli;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Provides options for configuring a DjVu encoder instance.</para>
    /// <para>Предоставляет параметры настройки экземпляра кодера DjVu.</para>
    /// </summary>
    public sealed class DjVuEncoderOptions {

        /// <summary>
        /// <para>Gets or sets the preferred encoding backend.</para>
        /// <para>Возвращает или задает предпочтительный механизм кодирования.</para>
        /// </summary>
        public DjVuBackendPreference BackendPreference { get; set; } = DjVuBackendPreference.Auto;

        /// <summary>
        /// <para>Gets or sets a value indicating whether the encoder may fall back to external tools.</para>
        /// <para>Возвращает или задает значение, указывающее, может ли кодер переходить на внешние средства.</para>
        /// </summary>
        public bool AllowCliFallback { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets the options for external command-line tools.</para>
        /// <para>Возвращает или задает параметры внешних средств командной строки.</para>
        /// </summary>
        public DjVuCliOptions Cli { get; set; } = new DjVuCliOptions();
    }

    /// <summary>
    /// <para>Provides options for encoding a single DjVu page or operation.</para>
    /// <para>Предоставляет параметры кодирования отдельной страницы или операции DjVu.</para>
    /// </summary>
    public sealed class DjVuEncodeOptions {

        /// <summary>
        /// <para>Gets or sets the output resolution in dots per inch. Zero uses the bitmap resolution or a type-specific default.</para>
        /// <para>Возвращает или задает разрешение вывода в точках на дюйм. Ноль использует разрешение растрового изображения или значение по умолчанию для типа.</para>
        /// </summary>
        public int Dpi { get; set; }

        /// <summary>
        /// <para>Gets or sets the initial counter-clockwise page rotation stored in the DjVu INFO chunk.</para>
        /// <para>Возвращает или задает начальный поворот страницы против часовой стрелки, записываемый в INFO-чанк DjVu.</para>
        /// </summary>
        public DjVuRotation Rotation { get; set; } = DjVuRotation.None;

        /// <summary>
        /// <para>Gets or sets a value indicating whether lossless encoding is requested.</para>
        /// <para>Возвращает или задает значение, указывающее, запрошено ли кодирование без потерь.</para>
        /// </summary>
        public bool Lossless { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets the loss level for lossy encoding.</para>
        /// <para>Возвращает или задает уровень потерь для кодирования с потерями.</para>
        /// </summary>
        public int LossLevel { get; set; }

        /// <summary>
        /// <para>Gets or sets a value indicating whether the encoder should clean the image before encoding.</para>
        /// <para>Возвращает или задает значение, указывающее, следует ли очищать изображение перед кодированием.</para>
        /// </summary>
        public bool Clean { get; set; }

        /// <summary>
        /// <para>Gets or sets the encoding quality from 0 to 100.</para>
        /// <para>Возвращает или задает качество кодирования от 0 до 100.</para>
        /// </summary>
        public int Quality { get; set; } = 75;

        /// <summary>
        /// <para>Gets or sets the number of colors in the palette for palette encoding.</para>
        /// <para>Возвращает или задает число цветов в палитре для палитрового кодирования.</para>
        /// </summary>
        public int PaletteColors { get; set; } = 8;

        /// <summary>
        /// <para>Gets or sets the maximum number of pixels to encode. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число кодируемых пикселей. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxPixels { get; set; } = 100_000_000;

        /// <summary>
        /// <para>Gets or sets the timeout for the encoding operation.</para>
        /// <para>Возвращает или задает время ожидания операции кодирования.</para>
        /// </summary>
        public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);

        /// <summary>
        /// <para>Gets or sets the token used to cancel the encoding operation.</para>
        /// <para>Возвращает или задает токен отмены операции кодирования.</para>
        /// </summary>
        public CancellationToken CancellationToken { get; set; }
    }
}

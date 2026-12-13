// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Specifies the pixel format of the TIFF raster produced from a DjVu page.</para>
    /// <para>Задает формат пикселей растрового изображения TIFF, создаваемого из страницы DjVu.</para>
    /// </summary>
    public enum DjVuTiffPixelFormat {
        /// <summary>
        /// <para>Selects the format automatically: bilevel for bitonal pages, RGB otherwise.</para>
        /// <para>Выбирает формат автоматически: bilevel для битональных страниц, иначе RGB.</para>
        /// </summary>
        Auto = 0,
        /// <summary>
        /// <para>One-bit black-and-white pixels.</para>
        /// <para>Однобитные черно-белые пиксели.</para>
        /// </summary>
        Bilevel = 1,
        /// <summary>
        /// <para>8-bit grayscale pixels.</para>
        /// <para>8-битные полутоновые пиксели.</para>
        /// </summary>
        Grey8 = 2,
        /// <summary>
        /// <para>24-bit RGB pixels.</para>
        /// <para>24-битные пиксели RGB.</para>
        /// </summary>
        Rgb24 = 3
    }

    /// <summary>
    /// <para>Specifies how a single DPI value is selected when the TIFF X and Y resolutions differ.</para>
    /// <para>Задает способ выбора одного значения DPI, когда разрешения TIFF по X и Y различаются.</para>
    /// </summary>
    public enum TiffDpiSelection {
        /// <summary>
        /// <para>Uses the horizontal (X) resolution, falling back to Y and then to the configured fallback.</para>
        /// <para>Использует горизонтальное разрешение (X), затем разрешение Y и затем заданное значение по умолчанию.</para>
        /// </summary>
        X = 0,
        /// <summary>
        /// <para>Uses the vertical (Y) resolution, falling back to X and then to the configured fallback.</para>
        /// <para>Использует вертикальное разрешение (Y), затем разрешение X и затем заданное значение по умолчанию.</para>
        /// </summary>
        Y = 1,
        /// <summary>
        /// <para>Uses the average of the X and Y resolutions.</para>
        /// <para>Использует среднее арифметическое разрешений X и Y.</para>
        /// </summary>
        Average = 2,
        /// <summary>
        /// <para>Uses the maximum of the X and Y resolutions.</para>
        /// <para>Использует максимальное из разрешений X и Y.</para>
        /// </summary>
        Max = 3,
        /// <summary>
        /// <para>Uses the minimum of the X and Y resolutions.</para>
        /// <para>Использует минимальное из разрешений X и Y.</para>
        /// </summary>
        Min = 4
    }

    /// <summary>
    /// <para>Specifies how bilevel TIFF samples are inverted before encoding.</para>
    /// <para>Задает способ инверсии битональных данных TIFF перед кодированием.</para>
    /// </summary>
    public enum BilevelInversionMode {
        /// <summary>
        /// <para>Inverts samples only when the TIFF photometric interpretation requires it.</para>
        /// <para>Инвертирует данные только тогда, когда этого требует фотометрическая интерпретация TIFF.</para>
        /// </summary>
        Auto = 0,
        /// <summary>
        /// <para>Always inverts bilevel samples.</para>
        /// <para>Всегда инвертирует битональные данные.</para>
        /// </summary>
        Force = 1,
        /// <summary>
        /// <para>Never inverts bilevel samples.</para>
        /// <para>Никогда не инвертирует битональные данные.</para>
        /// </summary>
        Never = 2
    }

    /// <summary>
    /// <para>Specifies the TIFF output layout used when writing a DjVu page.</para>
    /// <para>Задает структуру вывода TIFF при записи страницы DjVu.</para>
    /// </summary>
    public enum TiffOutputLayout {
        /// <summary>
        /// <para>Writes image data as strips.</para>
        /// <para>Записывает данные изображения в виде полос.</para>
        /// </summary>
        Strips = 0,
        /// <summary>
        /// <para>Writes image data as tiles.</para>
        /// <para>Записывает данные изображения в виде тайлов.</para>
        /// </summary>
        Tiles = 1
    }

    /// <summary>
    /// <para>Specifies how page orientation is carried between DjVu and TIFF.</para>
    /// <para>Задает способ переноса ориентации страницы между DjVu и TIFF.</para>
    /// </summary>
    public enum DjVuOrientationHandling {
        /// <summary>
        /// <para>Applies the rotation to the pixels and writes a top-left oriented page.</para>
        /// <para>Применяет поворот к пикселям и записывает страницу с ориентацией top-left.</para>
        /// </summary>
        Normalize = 0,
        /// <summary>
        /// <para>Preserves the rotation as metadata without rotating the pixels.</para>
        /// <para>Сохраняет поворот в метаданных, не поворачивая пиксели.</para>
        /// </summary>
        Preserve = 1
    }
}

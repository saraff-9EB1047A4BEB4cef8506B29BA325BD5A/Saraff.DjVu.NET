// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Specifies the kind of a DjVu document.</para>
    /// <para>Определяет вид документа DjVu.</para>
    /// </summary>
    public enum DjVuDocumentType {
        /// <summary>
        /// <para>The document type is unknown or not recognized.</para>
        /// <para>Тип документа неизвестен или не распознан.</para>
        /// </summary>
        Unknown = 0,
        /// <summary>
        /// <para>A single-page document backed by a FORM:DJVU chunk.</para>
        /// <para>Одностраничный документ, основанный на чанке FORM:DJVU.</para>
        /// </summary>
        SinglePage = 1,
        /// <summary>
        /// <para>A bundled multi-page document backed by a FORM:DJVM chunk.</para>
        /// <para>Многостраничный объединенный документ, основанный на чанке FORM:DJVM.</para>
        /// </summary>
        Bundled = 2,
        /// <summary>
        /// <para>A multi-page document whose pages are stored in external files.</para>
        /// <para>Многостраничный документ, страницы которого хранятся во внешних файлах.</para>
        /// </summary>
        Indirect = 3,
        /// <summary>
        /// <para>A thumbnail document backed by a FORM:THUM chunk.</para>
        /// <para>Документ эскиза, основанный на чанке FORM:THUM.</para>
        /// </summary>
        Thumbnail = 4
    }

    /// <summary>
    /// <para>Specifies the encoding type of a DjVu page.</para>
    /// <para>Определяет тип кодирования страницы DjVu.</para>
    /// </summary>
    public enum DjVuPageType {
        /// <summary>
        /// <para>The page type is unknown or not recognized.</para>
        /// <para>Тип страницы неизвестен или не распознан.</para>
        /// </summary>
        Unknown = 0,
        /// <summary>
        /// <para>A bilevel black-and-white page encoded with JB2.</para>
        /// <para>Двухуровневая черно-белая страница, закодированная с помощью JB2.</para>
        /// </summary>
        Bitonal = 1,
        /// <summary>
        /// <para>A photographic page encoded with IW44 or JPEG.</para>
        /// <para>Фотографическая страница, закодированная с помощью IW44 или JPEG.</para>
        /// </summary>
        Photo = 2,
        /// <summary>
        /// <para>A compound page that combines a mask, foreground, and background.</para>
        /// <para>Составная страница, объединяющая маску, передний и задний планы.</para>
        /// </summary>
        Compound = 3
    }

    /// <summary>
    /// <para>Specifies the rotation applied to a DjVu page.</para>
    /// <para>Определяет поворот страницы DjVu.</para>
    /// </summary>
    public enum DjVuRotation {
        /// <summary>
        /// <para>No rotation.</para>
        /// <para>Без поворота.</para>
        /// </summary>
        None = 0,
        /// <summary>
        /// <para>Rotation by 90 degrees counter-clockwise.</para>
        /// <para>Поворот на 90 градусов против часовой стрелки.</para>
        /// </summary>
        Rotate90 = 1,
        /// <summary>
        /// <para>Rotation by 180 degrees.</para>
        /// <para>Поворот на 180 градусов.</para>
        /// </summary>
        Rotate180 = 2,
        /// <summary>
        /// <para>Rotation by 270 degrees counter-clockwise (equivalent to 90 degrees clockwise).</para>
        /// <para>Поворот на 270 градусов против часовой стрелки (эквивалентно 90 градусам по часовой стрелке).</para>
        /// </summary>
        Rotate270 = 3
    }

    /// <summary>
    /// <para>Specifies the pixel format of a bitmap.</para>
    /// <para>Определяет формат пикселей растрового изображения.</para>
    /// </summary>
    public enum DjVuPixelFormat {
        /// <summary>
        /// <para>Bilevel data with the most significant bit first.</para>
        /// <para>Двухуровневые данные со старшим битом в начале.</para>
        /// </summary>
        BilevelMsb = 0,
        /// <summary>
        /// <para>Bilevel data with the least significant bit first.</para>
        /// <para>Двухуровневые данные с младшим битом в начале.</para>
        /// </summary>
        BilevelLsb = 1,
        /// <summary>
        /// <para>8-bit grayscale data.</para>
        /// <para>8-битные данные в градациях серого.</para>
        /// </summary>
        Grey8 = 2,
        /// <summary>
        /// <para>24-bit RGB data with red, green, and blue byte order.</para>
        /// <para>24-битные данные RGB с порядком байтов красный, зеленый, синий.</para>
        /// </summary>
        Rgb24 = 3,
        /// <summary>
        /// <para>24-bit BGR data with blue, green, and red byte order.</para>
        /// <para>24-битные данные BGR с порядком байтов синий, зеленый, красный.</para>
        /// </summary>
        Bgr24 = 4
    }

    /// <summary>
    /// <para>Specifies which layers of a DjVu page are rendered.</para>
    /// <para>Определяет, какие слои страницы DjVu отображаются.</para>
    /// </summary>
    public enum DjVuRenderMode {
        /// <summary>
        /// <para>Render the complete color page.</para>
        /// <para>Отображать полную цветную страницу.</para>
        /// </summary>
        Color = 0,
        /// <summary>
        /// <para>Render the page as black on white.</para>
        /// <para>Отображать страницу черным на белом фоне.</para>
        /// </summary>
        Black = 1,
        /// <summary>
        /// <para>Render only the color foreground and background layers.</para>
        /// <para>Отображать только цветные слои переднего и заднего планов.</para>
        /// </summary>
        ColorOnly = 2,
        /// <summary>
        /// <para>Render only the bilevel mask layer.</para>
        /// <para>Отображать только двухуровневый слой маски.</para>
        /// </summary>
        MaskOnly = 3,
        /// <summary>
        /// <para>Render only the background layer.</para>
        /// <para>Отображать только слой заднего плана.</para>
        /// </summary>
        Background = 4,
        /// <summary>
        /// <para>Render only the foreground layer.</para>
        /// <para>Отображать только слой переднего плана.</para>
        /// </summary>
        Foreground = 5
    }

    /// <summary>
    /// <para>Specifies which encoding backend is preferred.</para>
    /// <para>Определяет предпочтительный внутренний механизм кодирования.</para>
    /// </summary>
    public enum DjVuBackendPreference {
        /// <summary>
        /// <para>Use the native backend when available and fall back to external tools.</para>
        /// <para>Использовать встроенный механизм при его доступности с переходом на внешние средства.</para>
        /// </summary>
        Auto = 0,
        /// <summary>
        /// <para>Prefer the native DjVuLibre backend.</para>
        /// <para>Предпочитать встроенный механизм DjVuLibre.</para>
        /// </summary>
        Native = 1,
        /// <summary>
        /// <para>Prefer the external command-line tools.</para>
        /// <para>Предпочитать внешние средства командной строки.</para>
        /// </summary>
        Cli = 2
    }
}

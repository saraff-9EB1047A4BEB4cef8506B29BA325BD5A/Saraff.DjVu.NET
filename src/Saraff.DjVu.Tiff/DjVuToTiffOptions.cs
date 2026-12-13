// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Provides options for converting DjVu pages and documents to TIFF.</para>
    /// <para>Предоставляет параметры преобразования страниц и документов DjVu в TIFF.</para>
    /// </summary>
    public sealed class DjVuToTiffOptions {

        /// <summary>
        /// <para>Gets or sets the TIFF compression applied to the output.</para>
        /// <para>Возвращает или задает сжатие TIFF, применяемое к выходным данным.</para>
        /// </summary>
        public TiffCompression Compression { get; set; } = TiffCompression.ADOBE_DEFLATE;

        /// <summary>
        /// <para>Gets or sets the format of the rendered raster. <see cref="DjVuTiffPixelFormat.Auto"/> selects bilevel for bitonal pages and RGB otherwise.</para>
        /// <para>Возвращает или задает формат отображаемого растра. <see cref="DjVuTiffPixelFormat.Auto"/> выбирает bilevel для битональных страниц и RGB в остальных случаях.</para>
        /// </summary>
        public DjVuTiffPixelFormat PixelFormat { get; set; } = DjVuTiffPixelFormat.Auto;

        /// <summary>
        /// <para>Gets or sets the DjVu rendering mode used to rasterize each page.</para>
        /// <para>Возвращает или задает режим отображения DjVu, используемый для растрирования каждой страницы.</para>
        /// </summary>
        public DjVuRenderMode RenderMode { get; set; } = DjVuRenderMode.Color;

        /// <summary>
        /// <para>Gets or sets the output resolution in dots per inch. Zero uses the resolution stored in the DjVu page; values are clamped to the range 25 to 6000.</para>
        /// <para>Возвращает или задает разрешение вывода в точках на дюйм. Ноль использует разрешение, сохраненное в странице DjVu; значения ограничиваются диапазоном от 25 до 6000.</para>
        /// </summary>
        public int Dpi { get; set; }

        /// <summary>
        /// <para>Gets or sets the maximum number of pages in the source document. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число страниц исходного документа. Ноль отключает ограничение.</para>
        /// </summary>
        public int MaxPages { get; set; } = 1_000_000;

        /// <summary>
        /// <para>Gets or sets the allowed root directory for indirect document components. When <see langword="null"/>, the directory containing the index file is used.</para>
        /// <para>Возвращает или задает разрешенный корневой каталог для компонентов косвенного документа. Если значение равно <see langword="null"/>, используется каталог, содержащий индексный файл.</para>
        /// </summary>
        public string? IndirectRoot { get; set; }

        /// <summary>
        /// <para>Gets or sets the maximum number of files in an indirect document, including the index file. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число файлов косвенного документа, включая индексный файл. Ноль отключает ограничение.</para>
        /// </summary>
        public int MaxIndirectFiles { get; set; } = 10_000;

        /// <summary>
        /// <para>Gets or sets the maximum total size in bytes of an indirect document, including the index file. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальный суммарный размер косвенного документа в байтах, включая индексный файл. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxIndirectBytes { get; set; } = 1L << 30;

        /// <summary>
        /// <para>Gets or sets a value indicating whether reparse points are allowed in indirect document paths.</para>
        /// <para>Возвращает или задает значение, указывающее, разрешены ли точки повторной обработки в путях косвенного документа.</para>
        /// </summary>
        public bool AllowReparsePoints { get; set; }

        /// <summary>
        /// <para>Gets or sets how page orientation is carried between DjVu and TIFF.</para>
        /// <para>Возвращает или задает способ переноса ориентации страницы между DjVu и TIFF.</para>
        /// </summary>
        public DjVuOrientationHandling OrientationHandling { get; set; } = DjVuOrientationHandling.Normalize;

        /// <summary>
        /// <para>Gets or sets a value indicating whether a horizontal predictor is written for 8-bit LZW and Deflate data.</para>
        /// <para>Возвращает или задает значение, указывающее, записывается ли горизонтальный предиктор для 8-битных данных LZW и Deflate.</para>
        /// </summary>
        public bool Predictor { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets the Group 3 options written when <see cref="Compression"/> is <see cref="TiffCompression.CCITTFAX3"/>.</para>
        /// <para>Возвращает или задает параметры Group 3, записываемые, когда <see cref="Compression"/> равно <see cref="TiffCompression.CCITTFAX3"/>.</para>
        /// </summary>
        public TiffGroup4Options T4Options { get; set; }

        /// <summary>
        /// <para>Gets or sets the Group 4 options written when <see cref="Compression"/> is <see cref="TiffCompression.CCITTFAX4"/>.</para>
        /// <para>Возвращает или задает параметры Group 4, записываемые, когда <see cref="Compression"/> равно <see cref="TiffCompression.CCITTFAX4"/>.</para>
        /// </summary>
        public TiffGroup6Options T6Options { get; set; }

        /// <summary>
        /// <para>Gets or sets the number of rows per strip. Zero selects the value automatically from <see cref="MaxStripBytes"/>.</para>
        /// <para>Возвращает или задает число строк в полосе. Ноль выбирает значение автоматически по <see cref="MaxStripBytes"/>.</para>
        /// </summary>
        public uint RowsPerStrip { get; set; }

        /// <summary>
        /// <para>Gets or sets the TIFF planar configuration. Separate planes are supported only for RGB strip output.</para>
        /// <para>Возвращает или задает планарную конфигурацию TIFF. Раздельные плоскости поддерживаются только для полосового вывода RGB.</para>
        /// </summary>
        public TiffPlanarConfig PlanarConfiguration { get; set; } = TiffPlanarConfig.CONTIG;

        /// <summary>
        /// <para>Gets or sets whether image data is written as strips or tiles.</para>
        /// <para>Возвращает или задает способ записи данных изображения: полосами или тайлами.</para>
        /// </summary>
        public TiffOutputLayout Layout { get; set; } = TiffOutputLayout.Strips;

        /// <summary>
        /// <para>Gets or sets the tile width in pixels when <see cref="Layout"/> is <see cref="TiffOutputLayout.Tiles"/>.</para>
        /// <para>Возвращает или задает ширину тайла в пикселях, когда <see cref="Layout"/> равно <see cref="TiffOutputLayout.Tiles"/>.</para>
        /// </summary>
        public uint TileWidth { get; set; } = 256;

        /// <summary>
        /// <para>Gets or sets the tile height in pixels when <see cref="Layout"/> is <see cref="TiffOutputLayout.Tiles"/>.</para>
        /// <para>Возвращает или задает высоту тайла в пикселях, когда <see cref="Layout"/> равно <see cref="TiffOutputLayout.Tiles"/>.</para>
        /// </summary>
        public uint TileLength { get; set; } = 256;

        /// <summary>
        /// <para>Gets or sets the maximum number of tiles per page. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число тайлов на страницу. Ноль отключает ограничение.</para>
        /// </summary>
        public int MaxTilesPerPage { get; set; } = 1_000_000;

        /// <summary>
        /// <para>Gets or sets the maximum uncompressed size of one strip in bytes. Zero or a negative value writes a single strip per page.</para>
        /// <para>Возвращает или задает максимальный несжатый размер одной полосы в байтах. Ноль или отрицательное значение записывает одну полосу на страницу.</para>
        /// </summary>
        public long MaxStripBytes { get; set; } = 64L * 1024 * 1024;

        /// <summary>
        /// <para>Gets or sets the maximum number of rendered pixels. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число отображаемых пикселей. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxPixels { get; set; } = 100_000_000;

        /// <summary>
        /// <para>Gets or sets a value indicating whether the TIFF output uses big-endian byte order.</para>
        /// <para>Возвращает или задает значение, указывающее, использует ли выходной TIFF обратный порядок байтов.</para>
        /// </summary>
        public bool BigEndian { get; set; }

        /// <summary>
        /// <para>Gets or sets a value indicating whether a <c>PageNumber</c> tag is written for multipage output.</para>
        /// <para>Возвращает или задает значение, указывающее, записывается ли тег <c>PageNumber</c> для многостраничного вывода.</para>
        /// </summary>
        public bool WritePageNumber { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets the maximum uncompressed size of one page in bytes. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальный несжатый размер одной страницы в байтах. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxPageBytes { get; set; } = 256L * 1024 * 1024;

        /// <summary>
        /// <para>Gets or sets the base offset of the TIFF data within the output stream.</para>
        /// <para>Возвращает или задает базовое смещение данных TIFF в выходном потоке.</para>
        /// </summary>
        public long BaseOffset { get; set; }

        /// <summary>
        /// <para>Gets or sets a value indicating whether a JSON sidecar is written next to the TIFF output.</para>
        /// <para>Возвращает или задает значение, указывающее, записывается ли JSON sidecar рядом с выходным TIFF.</para>
        /// </summary>
        public bool WriteSidecar { get; set; }

        /// <summary>
        /// <para>Gets or sets the sidecar file path. It is required for stream output when <see cref="WriteSidecar"/> is enabled; file conversion derives the path automatically.</para>
        /// <para>Возвращает или задает путь к sidecar-файлу. Он обязателен для потокового вывода при включенном <see cref="WriteSidecar"/>; при преобразовании файлов путь выводится автоматически.</para>
        /// </summary>
        public string? SidecarPath { get; set; }

        /// <summary>
        /// <para>Gets or sets a value indicating whether the written sidecar JSON is indented.</para>
        /// <para>Возвращает или задает значение, указывающее, форматируется ли записываемый JSON sidecar с отступами.</para>
        /// </summary>
        public bool SidecarIndented { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets the TIFF codec registry used for reading and writing. The default registry includes the CCITT codecs.</para>
        /// <para>Возвращает или задает реестр кодеков TIFF, используемый для чтения и записи. Реестр по умолчанию включает кодеки CCITT.</para>
        /// </summary>
        public TiffCodecRegistry Codecs { get; set; } = TiffDjVuCodecs.CreateRegistry();
    }
}

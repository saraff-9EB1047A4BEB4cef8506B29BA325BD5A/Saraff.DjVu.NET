// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Provides options for converting TIFF images and documents to DjVu.</para>
    /// <para>Предоставляет параметры преобразования изображений и документов TIFF в DjVu.</para>
    /// </summary>
    public sealed class TiffToDjVuOptions {

        /// <summary>
        /// <para>Gets or sets the resolution used when the TIFF file has no usable resolution tag. The default is 300 DPI.</para>
        /// <para>Возвращает или задает разрешение, используемое, когда файл TIFF не содержит пригодного тега разрешения. Значение по умолчанию — 300 DPI.</para>
        /// </summary>
        public int DpiFallback { get; set; } = 300;

        /// <summary>
        /// <para>Gets or sets how a single DPI value is selected when the TIFF X and Y resolutions differ.</para>
        /// <para>Возвращает или задает способ выбора одного значения DPI, когда разрешения TIFF по X и Y различаются.</para>
        /// </summary>
        public TiffDpiSelection DpiSelection { get; set; } = TiffDpiSelection.Max;

        /// <summary>
        /// <para>Gets or sets an explicit output resolution. Zero uses the resolution from the TIFF file. An explicit value outside the codec range is rejected.</para>
        /// <para>Возвращает или задает явное разрешение вывода. Ноль использует разрешение из файла TIFF. Явное значение вне диапазона кодека отклоняется.</para>
        /// </summary>
        public int DpiOverride { get; set; }

        /// <summary>
        /// <para>Gets or sets how bilevel TIFF samples are inverted before encoding.</para>
        /// <para>Возвращает или задает способ инверсии битональных данных TIFF перед кодированием.</para>
        /// </summary>
        public BilevelInversionMode InvertBilevel { get; set; } = BilevelInversionMode.Auto;

        /// <summary>
        /// <para>Gets or sets how page orientation is carried between TIFF and DjVu.</para>
        /// <para>Возвращает или задает способ переноса ориентации страницы между TIFF и DjVu.</para>
        /// </summary>
        public DjVuOrientationHandling OrientationHandling { get; set; } = DjVuOrientationHandling.Normalize;

        /// <summary>
        /// <para>Gets or sets a value indicating whether <c>PlanarConfiguration = SEPARATE</c> TIFF data is accepted. Only RGB data is supported.</para>
        /// <para>Возвращает или задает значение, указывающее, принимаются ли данные TIFF с <c>PlanarConfiguration = SEPARATE</c>. Поддерживаются только данные RGB.</para>
        /// </summary>
        public bool AllowSeparatePlanes { get; set; }

        /// <summary>
        /// <para>Gets or sets a value indicating whether tile-based TIFF pages are accepted.</para>
        /// <para>Возвращает или задает значение, указывающее, принимаются ли страницы TIFF на основе тайлов.</para>
        /// </summary>
        public bool AllowTiles { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets a value indicating whether TIFF orientations that require mirroring are accepted.</para>
        /// <para>Возвращает или задает значение, указывающее, принимаются ли ориентации TIFF, требующие зеркалирования.</para>
        /// </summary>
        public bool AllowMirror { get; set; }

        /// <summary>
        /// <para>Gets or sets a value indicating whether reduced and mask images, including SubIFD directories, are converted.</para>
        /// <para>Возвращает или задает значение, указывающее, преобразуются ли уменьшенные изображения и маски, включая каталоги SubIFD.</para>
        /// </summary>
        public bool IncludeReducedImages { get; set; }

        /// <summary>
        /// <para>Gets or sets the maximum SubIFD nesting depth. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальную глубину вложенности SubIFD. Ноль отключает ограничение.</para>
        /// </summary>
        public int MaxSubIfdDepth { get; set; } = 8;

        /// <summary>
        /// <para>Gets or sets the maximum number of TIFF image directories to process. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число обрабатываемых каталогов изображений TIFF. Ноль отключает ограничение.</para>
        /// </summary>
        public int MaxPages { get; set; } = 1_000_000;

        /// <summary>
        /// <para>Gets or sets the maximum number of strips per page. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число полос на страницу. Ноль отключает ограничение.</para>
        /// </summary>
        public int MaxStripsPerPage { get; set; } = 1_000_000;

        /// <summary>
        /// <para>Gets or sets the maximum number of tiles per page. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число тайлов на страницу. Ноль отключает ограничение.</para>
        /// </summary>
        public int MaxTilesPerPage { get; set; } = 1_000_000;

        /// <summary>
        /// <para>Gets or sets the maximum number of tags in one TIFF directory. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число тегов в одном каталоге TIFF. Ноль отключает ограничение.</para>
        /// </summary>
        public int MaxTagsPerPage { get; set; } = 4096;

        /// <summary>
        /// <para>Gets or sets the maximum number of pixels in one page. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число пикселей на одной странице. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxPixels { get; set; } = 100_000_000;

        /// <summary>
        /// <para>Gets or sets the maximum uncompressed size of one page in bytes. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальный несжатый размер одной страницы в байтах. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxPageBytes { get; set; } = 256L * 1024 * 1024;

        /// <summary>
        /// <para>Gets or sets the base offset of the TIFF data within the input stream.</para>
        /// <para>Возвращает или задает базовое смещение данных TIFF во входном потоке.</para>
        /// </summary>
        public long BaseOffset { get; set; }

        /// <summary>
        /// <para>Gets or sets the directory used for temporary page files when streaming a bundled document. <see langword="null"/> uses the system temporary directory.</para>
        /// <para>Возвращает или задает каталог для временных файлов страниц при потоковой записи объединенного документа. <see langword="null"/> использует системный временный каталог.</para>
        /// </summary>
        public string? TempDirectory { get; set; }

        /// <summary>
        /// <para>Gets or sets the maximum total size of the encoded output in bytes. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальный суммарный размер закодированных выходных данных в байтах. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxTotalBytes { get; set; }

        /// <summary>
        /// <para>Gets or sets a value indicating whether a JSON sidecar is read and restored.</para>
        /// <para>Возвращает или задает значение, указывающее, читается и восстанавливается ли JSON sidecar.</para>
        /// </summary>
        public bool ReadSidecar { get; set; }

        /// <summary>
        /// <para>Gets or sets the sidecar file path. It is required for stream input when <see cref="ReadSidecar"/> is enabled; file conversion derives the path automatically.</para>
        /// <para>Возвращает или задает путь к sidecar-файлу. Он обязателен для потокового ввода при включенном <see cref="ReadSidecar"/>; при преобразовании файлов путь выводится автоматически.</para>
        /// </summary>
        public string? SidecarPath { get; set; }

        /// <summary>
        /// <para>Gets or sets a value indicating whether an invalid sidecar is ignored instead of raising an error.</para>
        /// <para>Возвращает или задает значение, указывающее, игнорируется ли недопустимый sidecar вместо создания ошибки.</para>
        /// </summary>
        public bool IgnoreInvalidSidecar { get; set; }

        /// <summary>
        /// <para>Gets or sets the TIFF codec registry used for reading. The default registry includes the CCITT codecs.</para>
        /// <para>Возвращает или задает реестр кодеков TIFF, используемый для чтения. Реестр по умолчанию включает кодеки CCITT.</para>
        /// </summary>
        public TiffCodecRegistry Codecs { get; set; } = TiffDjVuCodecs.CreateRegistry();

        /// <summary>
        /// <para>Gets or sets the options used to create the DjVu encoder.</para>
        /// <para>Возвращает или задает параметры, используемые для создания кодера DjVu.</para>
        /// </summary>
        public DjVuEncoderOptions EncoderOptions { get; set; } = new DjVuEncoderOptions();
    }
}

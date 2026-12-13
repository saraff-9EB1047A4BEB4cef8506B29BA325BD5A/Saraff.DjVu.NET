// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Threading;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Provides options for reading DjVu documents.</para>
    /// <para>Предоставляет параметры чтения документов DjVu.</para>
    /// </summary>
    public sealed class DjVuReaderOptions {
        /// <summary>
        /// <para>Gets or sets the codec registry used to decode chunks.</para>
        /// <para>Возвращает или задает реестр кодеков, используемый для декодирования чанков.</para>
        /// </summary>
        public DjVuCodecRegistry Codecs { get; set; } = DjVuCodecRegistry.Default;

        /// <summary>
        /// <para>Gets or sets a value indicating whether the source stream remains open after reading.</para>
        /// <para>Возвращает или задает значение, указывающее, остается ли исходный поток открытым после чтения.</para>
        /// </summary>
        public bool LeaveOpen { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets a value indicating whether the DjVu magic signature is required.</para>
        /// <para>Возвращает или задает значение, указывающее, требуется ли сигнатура DjVu.</para>
        /// </summary>
        public bool RequireMagic { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets the maximum size of a single chunk in bytes. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальный размер одного чанка в байтах. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxChunkBytes { get; set; } = 256L * 1024 * 1024;

        /// <summary>
        /// <para>Gets or sets the maximum document size in bytes. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальный размер документа в байтах. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxDocumentBytes { get; set; } = 2L * 1024 * 1024 * 1024;

        /// <summary>
        /// <para>Gets or sets the maximum number of decoded bytes. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число декодированных байтов. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxDecodedBytes { get; set; } = 256L * 1024 * 1024;

        /// <summary>
        /// <para>Gets or sets the maximum nesting depth of FORM chunks. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальную глубину вложенности чанков FORM. Ноль отключает ограничение.</para>
        /// </summary>
        public int MaxDepth { get; set; } = 64;

        /// <summary>
        /// <para>Gets or sets the maximum number of pages. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число страниц. Ноль отключает ограничение.</para>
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
        public bool AllowReparsePoints { get; set; } = false;

        /// <summary>
        /// <para>Gets or sets the timeout for native DjVuLibre operations.</para>
        /// <para>Возвращает или задает время ожидания операций встроенного механизма DjVuLibre.</para>
        /// </summary>
        public TimeSpan NativeTimeout { get; set; } = TimeSpan.FromSeconds(30);
    }

    /// <summary>
    /// <para>Provides options for writing DjVu documents.</para>
    /// <para>Предоставляет параметры записи документов DjVu.</para>
    /// </summary>
    public sealed class DjVuWriterOptions {

        /// <summary>
        /// <para>Gets or sets a value indicating whether the target stream remains open after writing.</para>
        /// <para>Возвращает или задает значение, указывающее, остается ли целевой поток открытым после записи.</para>
        /// </summary>
        public bool LeaveOpen { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets a value indicating whether the DjVu magic signature is written.</para>
        /// <para>Возвращает или задает значение, указывающее, записывается ли сигнатура DjVu.</para>
        /// </summary>
        public bool WriteMagic { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets the maximum size of a single chunk in bytes. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальный размер одного чанка в байтах. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxChunkBytes { get; set; } = 256L * 1024 * 1024;
    }

    /// <summary>
    /// <para>Provides options for rendering DjVu pages.</para>
    /// <para>Предоставляет параметры отображения страниц DjVu.</para>
    /// </summary>
    public sealed class DjVuRenderOptions {

        /// <summary>
        /// <para>Gets or sets the layers to render.</para>
        /// <para>Возвращает или задает отображаемые слои.</para>
        /// </summary>
        public DjVuRenderMode Mode { get; set; } = DjVuRenderMode.Color;

        /// <summary>
        /// <para>Gets or sets the pixel format of the rendered bitmap.</para>
        /// <para>Возвращает или задает формат пикселей отображаемого растрового изображения.</para>
        /// </summary>
        public DjVuPixelFormat PixelFormat { get; set; } = DjVuPixelFormat.Rgb24;

        /// <summary>
        /// <para>Gets or sets the rotation applied to the rendered bitmap.</para>
        /// <para>Возвращает или задает поворот отображаемого растрового изображения.</para>
        /// </summary>
        public DjVuRotation Rotation { get; set; } = DjVuRotation.None;

        /// <summary>
        /// <para>Gets or sets a value indicating whether the page's initial rotation is applied during rendering.</para>
        /// <para>Возвращает или задает значение, указывающее, применяется ли начальный поворот страницы при отображении.</para>
        /// </summary>
        public bool ApplyInitialRotation { get; set; } = true;

        /// <summary>
        /// <para>Gets or sets the scale factor applied to the rendered page.</para>
        /// <para>Возвращает или задает коэффициент масштабирования отображаемой страницы.</para>
        /// </summary>
        public double Scale { get; set; } = 1.0;

        /// <summary>
        /// <para>Gets or sets the output resolution in dots per inch. Zero uses the page resolution.</para>
        /// <para>Возвращает или задает разрешение вывода в точках на дюйм. Ноль использует разрешение страницы.</para>
        /// </summary>
        public int Dpi { get; set; }

        /// <summary>
        /// <para>Gets or sets the maximum size of a rendered thumbnail in pixels.</para>
        /// <para>Возвращает или задает максимальный размер отображаемого эскиза в пикселях.</para>
        /// </summary>
        public int ThumbnailSize { get; set; } = 128;

        /// <summary>
        /// <para>Gets or sets the maximum number of rendered pixels. Zero disables the limit.</para>
        /// <para>Возвращает или задает максимальное число отображаемых пикселей. Ноль отключает ограничение.</para>
        /// </summary>
        public long MaxPixels { get; set; } = 100_000_000;

        /// <summary>
        /// <para>Gets or sets the timeout for the rendering operation.</para>
        /// <para>Возвращает или задает время ожидания операции отображения.</para>
        /// </summary>
        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>
        /// <para>Gets or sets the token used to cancel the rendering operation.</para>
        /// <para>Возвращает или задает токен отмены операции отображения.</para>
        /// </summary>
        public CancellationToken CancellationToken { get; set; }
    }
}

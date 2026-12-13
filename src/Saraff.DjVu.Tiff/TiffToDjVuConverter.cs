// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Converts TIFF images and documents to DjVu.</para>
    /// <para>Преобразует изображения и документы TIFF в DjVu.</para>
    /// </summary>
    public sealed class TiffToDjVuConverter {

        private readonly TiffToDjVuOptions _options;

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="TiffToDjVuConverter"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="TiffToDjVuConverter"/>.</para>
        /// </summary>
        /// <param name="options">
        /// <para>The default conversion options, or <see langword="null"/> to use a new <see cref="TiffToDjVuOptions"/> instance.</para>
        /// <para>Параметры преобразования по умолчанию или <see langword="null"/> для использования нового экземпляра <see cref="TiffToDjVuOptions"/>.</para>
        /// </param>
        public TiffToDjVuConverter(TiffToDjVuOptions? options = null) {
            this._options = options ?? new TiffToDjVuOptions();
        }

        /// <summary>
        /// <para>Gets the default options used when a conversion call does not supply its own options.</para>
        /// <para>Возвращает параметры по умолчанию, используемые, когда вызов преобразования не передает собственные параметры.</para>
        /// </summary>
        public TiffToDjVuOptions Options => this._options;

        /// <summary>
        /// <para>Converts one TIFF image directory to a single-page DjVu byte array.</para>
        /// <para>Преобразует один каталог изображения TIFF в массив байтов одностраничного DjVu.</para>
        /// </summary>
        /// <param name="tiff">
        /// <para>The readable and seekable TIFF input stream, positioned at the start of the TIFF data.</para>
        /// <para>Входной поток TIFF, доступный для чтения и поиска, позиционированный на начало данных TIFF.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based index among the TIFF directories that are converted; reduced and mask images are skipped unless <see cref="TiffToDjVuOptions.IncludeReducedImages"/> is enabled.</para>
        /// <para>Отсчитываемый от нуля индекс среди преобразуемых каталогов TIFF; уменьшенные изображения и маски пропускаются, если не включен <see cref="TiffToDjVuOptions.IncludeReducedImages"/>.</para>
        /// </param>
        /// <param name="encodeOptions">
        /// <para>The DjVu encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования DjVu или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The encoded single-page DjVu document.</para>
        /// <para>Закодированный одностраничный документ DjVu.</para>
        /// </returns>
        public byte[] ConvertPage(
            Stream tiff,
            int pageIndex,
            DjVuEncodeOptions? encodeOptions = null) {

            return this.ConvertPageCore(tiff, pageIndex, encodeOptions, null);
        }

        /// <summary>
        /// <para>Converts the TIFF directories to a DjVu byte array. A single page produces a single-page document; multiple pages produce a bundled multipage document.</para>
        /// <para>Преобразует каталоги TIFF в массив байтов DjVu. Одна страница создает одностраничный документ; несколько страниц создают объединенный многостраничный документ.</para>
        /// </summary>
        /// <param name="tiff">
        /// <para>The readable and seekable TIFF input stream, positioned at the start of the TIFF data.</para>
        /// <para>Входной поток TIFF, доступный для чтения и поиска, позиционированный на начало данных TIFF.</para>
        /// </param>
        /// <param name="encodeOptions">
        /// <para>The DjVu encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования DjVu или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The encoded DjVu document.</para>
        /// <para>Закодированный документ DjVu.</para>
        /// </returns>
        public byte[] ConvertDocument(
            Stream tiff,
            DjVuEncodeOptions? encodeOptions = null) {

            return this.ConvertDocumentCore(tiff, encodeOptions, null);
        }

        /// <summary>
        /// <para>Converts a TIFF stream to a bundled DjVu document and writes it to an output stream without keeping all encoded pages in memory.</para>
        /// <para>Преобразует поток TIFF в объединенный документ DjVu и записывает его в выходной поток, не удерживая все закодированные страницы в памяти.</para>
        /// </summary>
        /// <param name="tiff">
        /// <para>The readable and seekable TIFF input stream, positioned at the start of the TIFF data.</para>
        /// <para>Входной поток TIFF, доступный для чтения и поиска, позиционированный на начало данных TIFF.</para>
        /// </param>
        /// <param name="djvuOutput">
        /// <para>The writable and seekable DjVu output stream. The stream is truncated and written from position zero, and it is left open.</para>
        /// <para>Выходной поток DjVu, доступный для записи и поиска. Поток усекается и записывается с позиции ноль, а затем остается открытым.</para>
        /// </param>
        /// <param name="encodeOptions">
        /// <para>The DjVu encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования DjVu или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        public void ConvertDocument(
            Stream tiff,
            Stream djvuOutput,
            DjVuEncodeOptions? encodeOptions = null) {

            this.ConvertDocumentToStreamCore(tiff, djvuOutput, encodeOptions, null);
        }

        /// <summary>
        /// <para>Converts a TIFF stream to a bundled DjVu file and publishes the result atomically.</para>
        /// <para>Преобразует поток TIFF в объединенный файл DjVu и атомарно публикует результат.</para>
        /// </summary>
        /// <param name="tiff">
        /// <para>The readable and seekable TIFF input stream, positioned at the start of the TIFF data.</para>
        /// <para>Входной поток TIFF, доступный для чтения и поиска, позиционированный на начало данных TIFF.</para>
        /// </param>
        /// <param name="outputPath">
        /// <para>The path of the destination DjVu file.</para>
        /// <para>Путь к целевому файлу DjVu.</para>
        /// </param>
        /// <param name="encodeOptions">
        /// <para>The DjVu encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования DjVu или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        public void ConvertDocumentToFile(
            Stream tiff,
            string outputPath,
            DjVuEncodeOptions? encodeOptions = null) {

            if (outputPath == null) {
                throw new ArgumentNullException(nameof(outputPath));
            }

            string fullPath = Path.GetFullPath(outputPath);
            string temporaryPath = CreateTemporaryPath(fullPath);
            try {
                using (var output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    this.ConvertDocumentToStreamCore(tiff, output, encodeOptions, null);
                    output.Flush();
                }
                CommitTemporaryFile(temporaryPath, fullPath);
            } catch {
                TryDelete(temporaryPath);
                throw;
            }
        }

        /// <summary>
        /// <para>Opens a TIFF file and converts it to a DjVu byte array. When <see cref="TiffToDjVuOptions.ReadSidecar"/> is enabled, the sidecar next to the TIFF file is restored.</para>
        /// <para>Открывает файл TIFF и преобразует его в массив байтов DjVu. Если включен <see cref="TiffToDjVuOptions.ReadSidecar"/>, восстанавливается sidecar рядом с файлом TIFF.</para>
        /// </summary>
        /// <param name="tiffPath">
        /// <para>The path to the source TIFF file.</para>
        /// <para>Путь к исходному файлу TIFF.</para>
        /// </param>
        /// <param name="encodeOptions">
        /// <para>The DjVu encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования DjVu или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The encoded DjVu document.</para>
        /// <para>Закодированный документ DjVu.</para>
        /// </returns>
        public byte[] ConvertFile(string tiffPath, DjVuEncodeOptions? encodeOptions = null) {
            if (tiffPath == null) {
                throw new ArgumentNullException(nameof(tiffPath));
            }

            string fullPath = Path.GetFullPath(tiffPath);
            using (var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                return this.ConvertDocumentCore(stream, encodeOptions, ResolveSidecarPath(fullPath));
            }
        }

        /// <summary>
        /// <para>Converts a TIFF file to a DjVu file and publishes the result atomically. When <see cref="TiffToDjVuOptions.ReadSidecar"/> is enabled, the sidecar next to the TIFF file is restored.</para>
        /// <para>Преобразует файл TIFF в файл DjVu и атомарно публикует результат. Если включен <see cref="TiffToDjVuOptions.ReadSidecar"/>, восстанавливается sidecar рядом с файлом TIFF.</para>
        /// </summary>
        /// <param name="tiffPath">
        /// <para>The path to the source TIFF file.</para>
        /// <para>Путь к исходному файлу TIFF.</para>
        /// </param>
        /// <param name="djvuPath">
        /// <para>The path of the destination DjVu file.</para>
        /// <para>Путь к целевому файлу DjVu.</para>
        /// </param>
        /// <param name="encodeOptions">
        /// <para>The DjVu encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования DjVu или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        public void ConvertFile(
            string tiffPath,
            string djvuPath,
            DjVuEncodeOptions? encodeOptions = null) {

            if (tiffPath == null) {
                throw new ArgumentNullException(nameof(tiffPath));
            }
            if (djvuPath == null) {
                throw new ArgumentNullException(nameof(djvuPath));
            }

            string tiffFullPath = Path.GetFullPath(tiffPath);
            string fullPath = Path.GetFullPath(djvuPath);
            string temporaryPath = CreateTemporaryPath(fullPath);
            try {
                using (var input = new FileStream(tiffFullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    this.ConvertDocumentToStreamCore(input, output, encodeOptions, ResolveSidecarPath(tiffFullPath));
                    output.Flush();
                }
                CommitTemporaryFile(temporaryPath, fullPath);
            } catch {
                TryDelete(temporaryPath);
                throw;
            }
        }

        /// <summary>
        /// <para>Converts a TIFF stream to an indirect DjVu document with separate page files.</para>
        /// <para>Преобразует поток TIFF в косвенный документ DjVu с отдельными файлами страниц.</para>
        /// </summary>
        /// <param name="outputDirectory">
        /// <para>The directory that receives the index file and page components.</para>
        /// <para>Каталог, в который записываются индексный файл и компоненты страниц.</para>
        /// </param>
        /// <param name="documentName">
        /// <para>The relative file name of the index document.</para>
        /// <para>Относительное имя файла индексного документа.</para>
        /// </param>
        /// <param name="tiff">
        /// <para>The readable and seekable TIFF input stream, positioned at the start of the TIFF data.</para>
        /// <para>Входной поток TIFF, доступный для чтения и поиска, позиционированный на начало данных TIFF.</para>
        /// </param>
        /// <param name="encodeOptions">
        /// <para>The DjVu encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования DjVu или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The result that describes the written indirect document.</para>
        /// <para>Результат, описывающий записанный косвенный документ.</para>
        /// </returns>
        public DjVuIndirectDocumentResult ConvertDocument(
            string outputDirectory,
            string documentName,
            Stream tiff,
            DjVuEncodeOptions? encodeOptions = null) {

            if (outputDirectory == null) {
                throw new ArgumentNullException(nameof(outputDirectory));
            }
            if (documentName == null) {
                throw new ArgumentNullException(nameof(documentName));
            }
            IndirectPathPolicy.ValidateDocumentName(documentName);
            string directory = IndirectPathPolicy.ValidateOutputDirectory(outputDirectory);
            DjVuTiffSidecar? sidecar = this.LoadSidecar(null);
            if (sidecar != null && !string.IsNullOrWhiteSpace(sidecar.Outline)) {
                throw new NotSupportedException(
                    "Indirect DjVu documents do not support restoring an outline from a sidecar.");
            }

            var encoder = new DjVuEncoder(this._options.EncoderOptions);
            var pages = new List<byte[]>();
            using (TiffReader reader = CreateReader(tiff)) {
                reader.ReadHeader();
                List<TiffPageInfo> infos = this.ReadPages(reader);
                try {
                    int includedIndex = 0;
                    foreach (TiffPageInfo page in infos) {
                        if (IsSkipped(page)) {
                            continue;
                        }
                        DjVuBitmap bitmap = TiffRasterBuilder.Build(page, reader, this._options, out DjVuRotation rotation);
                        byte[] data = Encode(encoder, bitmap, encodeOptions, rotation);
                        data = ApplyPageData(encoder, data, page, sidecar, includedIndex, encodeOptions);
                        includedIndex++;
                        pages.Add(data);
                    }
                } finally {
                    DisposePages(infos);
                }
            }

            if (pages.Count == 0) {
                throw new TiffFormatException("The TIFF file does not contain any supported image directories.");
            }

            return encoder.EncodeIndirectDocument(directory, documentName, pages, encodeOptions);
        }

        private byte[] ConvertPageCore(
            Stream tiff,
            int pageIndex,
            DjVuEncodeOptions? encodeOptions,
            string? sidecarPath) {

            if (tiff == null) {
                throw new ArgumentNullException(nameof(tiff));
            }
            if (pageIndex < 0) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }
            if (!tiff.CanRead || !tiff.CanSeek) {
                throw new ArgumentException("The TIFF stream must be readable and seekable.", nameof(tiff));
            }

            DjVuTiffSidecar? sidecar = this.LoadSidecar(sidecarPath);
            var encoder = new DjVuEncoder(this._options.EncoderOptions);
            using (TiffReader reader = CreateReader(tiff)) {
                reader.ReadHeader();
                List<TiffPageInfo> pages = this.ReadPages(reader);
                try {
                    int includedIndex = 0;
                    foreach (TiffPageInfo page in pages) {
                        if (IsSkipped(page)) {
                            continue;
                        }
                        if (includedIndex == pageIndex) {
                            DjVuBitmap bitmap = TiffRasterBuilder.Build(page, reader, this._options, out DjVuRotation rotation);
                            byte[] data = Encode(encoder, bitmap, encodeOptions, rotation);
                            data = ApplyPageData(encoder, data, page, sidecar, includedIndex, encodeOptions);
                            if (this._options.MaxTotalBytes > 0 && data.LongLength > this._options.MaxTotalBytes) {
                                throw new DjVuLimitExceededException(
                                    $"The encoded page exceeds the configured limit of {this._options.MaxTotalBytes} bytes.");
                            }
                            return data;
                        }
                        includedIndex++;
                    }
                } finally {
                    DisposePages(pages);
                }
            }

            throw new ArgumentOutOfRangeException(nameof(pageIndex), "The TIFF page index is outside the document.");
        }

        private byte[] ConvertDocumentCore(
            Stream tiff,
            DjVuEncodeOptions? encodeOptions,
            string? sidecarPath) {

            if (tiff == null) {
                throw new ArgumentNullException(nameof(tiff));
            }
            if (!tiff.CanRead || !tiff.CanSeek) {
                throw new ArgumentException("The TIFF stream must be readable and seekable.", nameof(tiff));
            }

            DjVuTiffSidecar? sidecar = this.LoadSidecar(sidecarPath);
            var encoder = new DjVuEncoder(this._options.EncoderOptions);
            var pages = new List<byte[]>();
            long totalBytes = 0;
            using (TiffReader reader = CreateReader(tiff)) {
                reader.ReadHeader();
                List<TiffPageInfo> infos = this.ReadPages(reader);
                try {
                    int includedIndex = 0;
                    foreach (TiffPageInfo page in infos) {
                        if (IsSkipped(page)) {
                            continue;
                        }
                        DjVuBitmap bitmap = TiffRasterBuilder.Build(page, reader, this._options, out DjVuRotation rotation);
                        byte[] data = Encode(encoder, bitmap, encodeOptions, rotation);
                        data = ApplyPageData(encoder, data, page, sidecar, includedIndex, encodeOptions);
                        includedIndex++;
                        if (data.LongLength > long.MaxValue - totalBytes) {
                            throw new DjVuLimitExceededException("The encoded document is too large.");
                        }
                        totalBytes += data.LongLength;
                        if (this._options.MaxTotalBytes > 0 && totalBytes > this._options.MaxTotalBytes) {
                            throw new DjVuLimitExceededException(
                                $"The encoded document exceeds the configured limit of {this._options.MaxTotalBytes} bytes.");
                        }
                        pages.Add(data);
                    }
                } finally {
                    DisposePages(infos);
                }
            }

            if (pages.Count == 0) {
                throw new TiffFormatException("The TIFF file does not contain any supported image directories.");
            }

            byte[] document = encoder.EncodeDocument(pages, encodeOptions);
            return ApplyOutline(encoder, document, sidecar, encodeOptions);
        }

        private void ConvertDocumentToStreamCore(
            Stream tiff,
            Stream djvuOutput,
            DjVuEncodeOptions? encodeOptions,
            string? sidecarPath) {

            if (tiff == null) {
                throw new ArgumentNullException(nameof(tiff));
            }
            if (djvuOutput == null) {
                throw new ArgumentNullException(nameof(djvuOutput));
            }
            if (!tiff.CanRead || !tiff.CanSeek) {
                throw new ArgumentException("The TIFF stream must be readable and seekable.", nameof(tiff));
            }
            if (!djvuOutput.CanWrite || !djvuOutput.CanSeek) {
                throw new ArgumentException(
                    "The DjVu output stream must be writable and seekable.",
                    nameof(djvuOutput));
            }

            DjVuTiffSidecar? sidecar = this.LoadSidecar(sidecarPath);
            var encoder = new DjVuEncoder(this._options.EncoderOptions);
            string root = string.IsNullOrEmpty(this._options.TempDirectory)
                ? Path.GetTempPath()
                : this._options.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            var pageFiles = new List<string>();
            long totalBytes = 0;

            Directory.CreateDirectory(directory);
            try {
                using (TiffReader reader = CreateReader(tiff)) {
                    reader.ReadHeader();
                    List<TiffPageInfo> infos = this.ReadPages(reader);
                    try {
                        int pageIndex = 0;
                        int includedIndex = 0;
                        foreach (TiffPageInfo page in infos) {
                            encodeOptions?.CancellationToken.ThrowIfCancellationRequested();
                            if (IsSkipped(page)) {
                                continue;
                            }

                            DjVuBitmap bitmap = TiffRasterBuilder.Build(page, reader, this._options, out DjVuRotation rotation);
                            byte[] data = Encode(encoder, bitmap, encodeOptions, rotation);
                            data = ApplyPageData(encoder, data, page, sidecar, includedIndex, encodeOptions);
                            includedIndex++;
                            if (data.LongLength > long.MaxValue - totalBytes) {
                                throw new DjVuLimitExceededException("The encoded document is too large.");
                            }
                            totalBytes += data.LongLength;
                            if (this._options.MaxTotalBytes > 0 && totalBytes > this._options.MaxTotalBytes) {
                                throw new DjVuLimitExceededException(
                                    $"The encoded document exceeds the configured limit of {this._options.MaxTotalBytes} bytes.");
                            }

                            string pagePath = Path.Combine(
                                directory,
                                "page" + pageIndex.ToString("D4", CultureInfo.InvariantCulture) + ".djvu");
                            pageIndex++;
                            File.WriteAllBytes(pagePath, data);
                            pageFiles.Add(pagePath);
                        }
                    } finally {
                        DisposePages(infos);
                    }
                }

                if (pageFiles.Count == 0) {
                    throw new TiffFormatException("The TIFF file does not contain any supported image directories.");
                }

                if (sidecar != null && !string.IsNullOrWhiteSpace(sidecar.Outline)) {
                    using (var buffer = new MemoryStream()) {
                        encoder.EncodeDocumentToStream(pageFiles, buffer, encodeOptions);
                        byte[] document = ApplyOutline(encoder, buffer.ToArray(), sidecar, encodeOptions);
                        djvuOutput.SetLength(0);
                        djvuOutput.Position = 0;
                        djvuOutput.Write(document, 0, document.Length);
                    }
                } else {
                    encoder.EncodeDocumentToStream(pageFiles, djvuOutput, encodeOptions);
                }
            } finally {
                DeleteTemporaryDirectory(directory);
            }
        }

        private byte[] ApplyPageData(
            DjVuEncoder encoder,
            byte[] data,
            TiffPageInfo page,
            DjVuTiffSidecar? sidecar,
            int pageIndex,
            DjVuEncodeOptions? encodeOptions) {

            DjVuTiffPageMetadata? sidecarPage = FindPage(sidecar, pageIndex);
            if (sidecarPage != null) {
                if (!string.IsNullOrWhiteSpace(sidecarPage.Annotations)) {
                    data = encoder.SetPageAnnotations(data, sidecarPage.Annotations!, encodeOptions);
                }
                if (!string.IsNullOrWhiteSpace(sidecarPage.Text)) {
                    DjVuPageText? text = null;
                    try {
                        text = DjVuPageText.Parse(sidecarPage.Text);
                    } catch (DjVuFormatException exception) {
                        if (!this._options.IgnoreInvalidSidecar) {
                            throw new DjVuTiffSidecarException(
                                $"The sidecar text of page {pageIndex} is not a valid DjVu text layer.",
                                exception);
                        }
                    }
                    if (text != null) {
                        data = encoder.SetPageText(data, text, encodeOptions);
                    }
                }
            }

            Dictionary<string, string> metadata = BuildMetadata(page, sidecar, sidecarPage);
            if (metadata.Count != 0) {
                data = encoder.SetMetadata(data, metadata, encodeOptions);
            }
            return data;
        }

        private byte[] ApplyOutline(
            DjVuEncoder encoder,
            byte[] document,
            DjVuTiffSidecar? sidecar,
            DjVuEncodeOptions? encodeOptions) {

            if (sidecar == null || string.IsNullOrWhiteSpace(sidecar.Outline)) {
                return document;
            }
            try {
                return encoder.SetOutline(document, sidecar.Outline!, encodeOptions);
            } catch (DjVuFormatException exception) {
                if (this._options.IgnoreInvalidSidecar) {
                    return document;
                }
                throw new DjVuTiffSidecarException(
                    "The sidecar outline is not a valid DjVu outline.",
                    exception);
            }
        }

        private static Dictionary<string, string> BuildMetadata(
            TiffPageInfo page,
            DjVuTiffSidecar? sidecar,
            DjVuTiffPageMetadata? sidecarPage) {

            var metadata = DjVuTiffSidecar.NewMetadata();
            AddMetadata(metadata, "title", page.DocumentName);
            AddMetadata(metadata, "subject", page.ImageDescription);
            AddMetadata(metadata, "author", page.Artist);
            AddMetadata(metadata, "producer", page.Software);
            AddMetadata(metadata, "creationdate", page.DateTime);
            MergeMetadata(metadata, sidecar?.DocumentMetadata);
            MergeMetadata(metadata, sidecarPage?.Metadata);
            return metadata;
        }

        private static void AddMetadata(
            Dictionary<string, string> metadata,
            string key,
            string? value) {

            if (!string.IsNullOrWhiteSpace(value)) {
                metadata[key] = value!;
            }
        }

        private static void MergeMetadata(
            Dictionary<string, string> target,
            IReadOnlyDictionary<string, string>? source) {

            if (source == null) {
                return;
            }
            foreach (KeyValuePair<string, string> pair in source) {
                target[pair.Key] = pair.Value;
            }
        }

        private static DjVuTiffPageMetadata? FindPage(DjVuTiffSidecar? sidecar, int index) {
            if (sidecar == null || index < 0) {
                return null;
            }
            DjVuTiffPageMetadata? match = null;
            int matches = 0;
            for (int i = 0; i < sidecar.Pages.Count; i++) {
                DjVuTiffPageMetadata page = sidecar.Pages[i];
                if (page.Index == index) {
                    if (i == index) {
                        return page;
                    }
                    match = page;
                    matches++;
                }
            }
            return matches == 1 ? match : null;
        }

        private DjVuTiffSidecar? LoadSidecar(string? sidecarPath) {
            if (!this._options.ReadSidecar) {
                return null;
            }

            string? path = string.IsNullOrWhiteSpace(sidecarPath) ? this._options.SidecarPath : sidecarPath;
            if (string.IsNullOrWhiteSpace(path)) {
                throw new DjVuTiffSidecarException(
                    "SidecarPath must be set when ReadSidecar is enabled for stream input. "
                    + "Use ConvertFile(tiffPath, ...) to derive the sidecar path automatically.");
            }

            try {
                if (!File.Exists(path)) {
                    throw new DjVuTiffSidecarException(
                        $"The DjVu/TIFF sidecar '{path}' was not found.");
                }
                return DjVuTiffSidecarSerializer.ReadFile(path!);
            } catch (DjVuTiffSidecarException) {
                if (this._options.IgnoreInvalidSidecar) {
                    return null;
                }
                throw;
            }
        }

        private string? ResolveSidecarPath(string tiffFullPath) {
            if (!this._options.ReadSidecar) {
                return null;
            }
            return string.IsNullOrWhiteSpace(this._options.SidecarPath)
                ? tiffFullPath + ".metadata.json"
                : this._options.SidecarPath;
        }

        private static string CreateTemporaryPath(string fullPath) {
            string directory = Path.GetDirectoryName(fullPath) ?? Directory.GetCurrentDirectory();
            return Path.Combine(
                directory,
                "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        }

        private static void CommitTemporaryFile(string temporaryPath, string fullPath) {
            if (File.Exists(fullPath)) {
                File.Replace(temporaryPath, fullPath, null);
            } else {
                File.Move(temporaryPath, fullPath);
            }
        }

        private static void TryDelete(string path) {
            try {
                File.Delete(path);
            } catch (IOException) {
            } catch (UnauthorizedAccessException) {
            }
        }

        private static void DeleteTemporaryDirectory(string directory) {
            for (int attempt = 0; attempt < 10; attempt++) {
                try {
                    if (Directory.Exists(directory)) {
                        Directory.Delete(directory, true);
                    }
                    return;
                } catch (IOException) when (attempt < 9) {
                    System.Threading.Thread.Sleep(20);
                } catch (UnauthorizedAccessException) when (attempt < 9) {
                    System.Threading.Thread.Sleep(20);
                } catch (IOException) {
                    return;
                } catch (UnauthorizedAccessException) {
                    return;
                }
            }
        }

        private List<TiffPageInfo> ReadPages(TiffReader reader) {
            var pages = new List<TiffPageInfo>();
            try {
                while (true) {
                    TiffPageInfo? page = TiffDirectoryReader.ReadNext(reader, this._options);
                    if (page == null) {
                        break;
                    }
                    AddPage(pages, page);
                }

                if (this._options.IncludeReducedImages) {
                    var seen = new HashSet<long>();
                    TiffPageInfo[] topLevel = pages.ToArray();
                    foreach (TiffPageInfo page in topLevel) {
                        seen.Add(page.IfdOffset);
                    }
                    foreach (TiffPageInfo page in topLevel) {
                        foreach (long offset in page.SubIfdOffsets) {
                            this.VisitSubIfd(reader, offset, 1, pages, seen);
                        }
                    }
                }
                return pages;
            } catch {
                DisposePages(pages);
                throw;
            }
        }

        private void VisitSubIfd(
            TiffReader reader,
            long offset,
            int depth,
            List<TiffPageInfo> pages,
            HashSet<long> seen) {

            if (offset <= 0 || !seen.Add(offset)) {
                return;
            }
            if (this._options.MaxSubIfdDepth > 0 && depth > this._options.MaxSubIfdDepth) {
                throw new DjVuLimitExceededException(
                    $"The TIFF SubIFD depth exceeds the configured limit of {this._options.MaxSubIfdDepth}.");
            }

            TiffPageInfo? page = TiffDirectoryReader.ReadAt(reader, offset, this._options);
            if (page == null) {
                return;
            }
            seen.Add(page.IfdOffset);
            AddPage(pages, page);
            foreach (long child in page.SubIfdOffsets) {
                this.VisitSubIfd(reader, child, depth + 1, pages, seen);
            }
        }

        private void AddPage(List<TiffPageInfo> pages, TiffPageInfo page) {
            pages.Add(page);
            if (this._options.MaxPages > 0 && pages.Count > this._options.MaxPages) {
                throw new DjVuLimitExceededException(
                    $"The TIFF file contains more than the configured limit of {this._options.MaxPages} directories.");
            }
        }

        private static void DisposePages(List<TiffPageInfo> pages) {
            foreach (TiffPageInfo page in pages) {
                page.Dispose();
            }
            pages.Clear();
        }

        private TiffReader CreateReader(Stream stream) {
            return TiffReader.Create(stream, new TiffReaderOptions {
                LeaveOpen = true,
                Codecs = this._options.Codecs,
                BaseOffset = this._options.BaseOffset
            });
        }

        private bool IsSkipped(TiffPageInfo page) {
            if (this._options.IncludeReducedImages) {
                return false;
            }
            if (page.NewSubfileType.HasValue
                && (page.NewSubfileType.Value
                    & (uint)(TiffNewSubFileType.REDUCEDIMAGE | TiffNewSubFileType.MASK)) != 0) {
                return true;
            }
            if (page.SubfileType.HasValue && page.SubfileType.Value == (ushort)TiffSubFileType.REDUCEDIMAGE) {
                return true;
            }
            return false;
        }

        private static byte[] Encode(
            DjVuEncoder encoder,
            DjVuBitmap bitmap,
            DjVuEncodeOptions? encodeOptions,
            DjVuRotation rotation) {

            DjVuEncodeOptions options = CloneEncodeOptions(encodeOptions);
            if (rotation != DjVuRotation.None
                && options.Rotation != DjVuRotation.None
                && options.Rotation != rotation) {
                throw new ArgumentException(
                    $"The requested rotation {options.Rotation} conflicts with the rotation {rotation} required by the source image.",
                    nameof(encodeOptions));
            }
            options.Rotation = rotation != DjVuRotation.None ? rotation : options.Rotation;
            if (options.Dpi == 0) {
                options.Dpi = bitmap.Dpi;
            }

            if (bitmap.PixelFormat == DjVuPixelFormat.BilevelMsb
                || bitmap.PixelFormat == DjVuPixelFormat.BilevelLsb) {
                return encoder.EncodePage(bitmap, options);
            }
            return encoder.EncodePhotoPage(bitmap, options);
        }

        private static DjVuEncodeOptions CloneEncodeOptions(DjVuEncodeOptions? source) {
            if (source == null) {
                return new DjVuEncodeOptions();
            }
            return new DjVuEncodeOptions {
                Dpi = source.Dpi,
                Rotation = source.Rotation,
                Lossless = source.Lossless,
                LossLevel = source.LossLevel,
                Clean = source.Clean,
                Quality = source.Quality,
                PaletteColors = source.PaletteColors,
                MaxPixels = source.MaxPixels,
                Timeout = source.Timeout,
                CancellationToken = source.CancellationToken
            };
        }
    }
}

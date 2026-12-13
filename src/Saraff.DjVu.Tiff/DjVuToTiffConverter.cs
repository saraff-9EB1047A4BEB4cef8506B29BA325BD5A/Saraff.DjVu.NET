// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Converts DjVu pages and documents to TIFF.</para>
    /// <para>Преобразует страницы и документы DjVu в TIFF.</para>
    /// </summary>
    public sealed class DjVuToTiffConverter {

        private readonly DjVuToTiffOptions _options;

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuToTiffConverter"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuToTiffConverter"/>.</para>
        /// </summary>
        /// <param name="options">
        /// <para>The default conversion options, or <see langword="null"/> to use a new <see cref="DjVuToTiffOptions"/> instance.</para>
        /// <para>Параметры преобразования по умолчанию или <see langword="null"/> для использования нового экземпляра <see cref="DjVuToTiffOptions"/>.</para>
        /// </param>
        public DjVuToTiffConverter(DjVuToTiffOptions? options = null) {
            this._options = options ?? new DjVuToTiffOptions();
        }

        /// <summary>
        /// <para>Gets the default options used when a conversion call does not supply its own options.</para>
        /// <para>Возвращает параметры по умолчанию, используемые, когда вызов преобразования не передает собственные параметры.</para>
        /// </summary>
        public DjVuToTiffOptions Options => this._options;

        /// <summary>
        /// <para>Converts a single DjVu page to a TIFF stream.</para>
        /// <para>Преобразует одну страницу DjVu в поток TIFF.</para>
        /// </summary>
        /// <param name="document">
        /// <para>The source DjVu document.</para>
        /// <para>Исходный документ DjVu.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based index of the page to convert.</para>
        /// <para>Отсчитываемый от нуля индекс преобразуемой страницы.</para>
        /// </param>
        /// <param name="output">
        /// <para>The writable and seekable TIFF output stream. The stream is left open.</para>
        /// <para>Выходной поток TIFF, доступный для записи и поиска. Поток остается открытым.</para>
        /// </param>
        /// <param name="options">
        /// <para>The conversion options, or <see langword="null"/> to use <see cref="Options"/>.</para>
        /// <para>Параметры преобразования или <see langword="null"/> для использования <see cref="Options"/>.</para>
        /// </param>
        public void ConvertPage(
            DjVuDocument document,
            int pageIndex,
            Stream output,
            DjVuToTiffOptions? options = null) {

            if (document == null) {
                throw new ArgumentNullException(nameof(document));
            }
            if (output == null) {
                throw new ArgumentNullException(nameof(output));
            }
            if (!output.CanWrite || !output.CanSeek) {
                throw new ArgumentException("The TIFF output stream must be writable and seekable.", nameof(output));
            }
            if (pageIndex < 0 || pageIndex >= document.PageCount) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }

            DjVuToTiffOptions settings = options ?? this._options;
            RequireSidecarPath(settings);
            this.ConvertPageCore(document, pageIndex, output, settings, settings.SidecarPath);
        }

        /// <summary>
        /// <para>Converts all pages of a DjVu document to a multipage TIFF stream.</para>
        /// <para>Преобразует все страницы документа DjVu в многостраничный поток TIFF.</para>
        /// </summary>
        /// <param name="document">
        /// <para>The source DjVu document.</para>
        /// <para>Исходный документ DjVu.</para>
        /// </param>
        /// <param name="output">
        /// <para>The writable and seekable TIFF output stream. The stream is left open.</para>
        /// <para>Выходной поток TIFF, доступный для записи и поиска. Поток остается открытым.</para>
        /// </param>
        /// <param name="options">
        /// <para>The conversion options, or <see langword="null"/> to use <see cref="Options"/>.</para>
        /// <para>Параметры преобразования или <see langword="null"/> для использования <see cref="Options"/>.</para>
        /// </param>
        public void ConvertDocument(
            DjVuDocument document,
            Stream output,
            DjVuToTiffOptions? options = null) {

            if (document == null) {
                throw new ArgumentNullException(nameof(document));
            }
            if (output == null) {
                throw new ArgumentNullException(nameof(output));
            }
            if (!output.CanWrite || !output.CanSeek) {
                throw new ArgumentException("The TIFF output stream must be writable and seekable.", nameof(output));
            }
            if (document.PageCount == 0) {
                throw new DjVuFormatException("The DjVu document does not contain any pages.");
            }

            DjVuToTiffOptions settings = options ?? this._options;
            if (settings.MaxPages > 0 && document.PageCount > settings.MaxPages) {
                throw new DjVuLimitExceededException(
                    $"The DjVu document contains {document.PageCount} pages, more than the configured limit of {settings.MaxPages}.");
            }
            RequireSidecarPath(settings);
            this.ConvertDocumentCore(document, output, settings, settings.SidecarPath);
        }

        /// <summary>
        /// <para>Opens a DjVu file and writes all of its pages to a TIFF stream.</para>
        /// <para>Открывает файл DjVu и записывает все его страницы в поток TIFF.</para>
        /// </summary>
        /// <param name="djvuPath">
        /// <para>The path to the source DjVu file. Indirect documents are resolved relative to the index file.</para>
        /// <para>Путь к исходному файлу DjVu. Косвенные документы разрешаются относительно индексного файла.</para>
        /// </param>
        /// <param name="output">
        /// <para>The writable and seekable TIFF output stream. The stream is left open.</para>
        /// <para>Выходной поток TIFF, доступный для записи и поиска. Поток остается открытым.</para>
        /// </param>
        /// <param name="options">
        /// <para>The conversion options, or <see langword="null"/> to use <see cref="Options"/>.</para>
        /// <para>Параметры преобразования или <see langword="null"/> для использования <see cref="Options"/>.</para>
        /// </param>
        public void ConvertFile(
            string djvuPath,
            Stream output,
            DjVuToTiffOptions? options = null) {

            if (djvuPath == null) {
                throw new ArgumentNullException(nameof(djvuPath));
            }
            DjVuToTiffOptions settings = options ?? this._options;
            using (DjVuDocument document = DjVuDocument.Open(djvuPath, CreateReaderOptions(settings))) {
                this.ConvertDocument(document, output, settings);
            }
        }

        /// <summary>
        /// <para>Converts a DjVu file to a TIFF file and publishes the result atomically.</para>
        /// <para>Преобразует файл DjVu в файл TIFF и атомарно публикует результат.</para>
        /// </summary>
        /// <param name="djvuPath">
        /// <para>The path to the source DjVu file. Indirect documents are resolved relative to the index file.</para>
        /// <para>Путь к исходному файлу DjVu. Косвенные документы разрешаются относительно индексного файла.</para>
        /// </param>
        /// <param name="tiffPath">
        /// <para>The path of the destination TIFF file. When <see cref="DjVuToTiffOptions.WriteSidecar"/> is enabled without an explicit sidecar path, the sidecar is written next to this file.</para>
        /// <para>Путь к целевому файлу TIFF. Если <see cref="DjVuToTiffOptions.WriteSidecar"/> включен без явного пути к sidecar, sidecar записывается рядом с этим файлом.</para>
        /// </param>
        /// <param name="options">
        /// <para>The conversion options, or <see langword="null"/> to use <see cref="Options"/>.</para>
        /// <para>Параметры преобразования или <see langword="null"/> для использования <see cref="Options"/>.</para>
        /// </param>
        public void ConvertFile(
            string djvuPath,
            string tiffPath,
            DjVuToTiffOptions? options = null) {

            if (djvuPath == null) {
                throw new ArgumentNullException(nameof(djvuPath));
            }
            if (tiffPath == null) {
                throw new ArgumentNullException(nameof(tiffPath));
            }

            DjVuToTiffOptions settings = options ?? this._options;
            string fullPath = Path.GetFullPath(tiffPath);
            string? sidecarPath = settings.WriteSidecar
                ? settings.SidecarPath ?? fullPath + ".metadata.json"
                : null;
            string temporaryPath = CreateTemporaryPath(fullPath);
            try {
                using (DjVuDocument document = DjVuDocument.Open(djvuPath, CreateReaderOptions(settings)))
                using (var output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    this.ConvertDocumentCore(document, output, settings, sidecarPath);
                    output.Flush();
                }
                CommitTemporaryFile(temporaryPath, fullPath);
            } catch {
                TryDelete(temporaryPath);
                throw;
            }
        }

        private void ConvertPageCore(
            DjVuDocument document,
            int pageIndex,
            Stream output,
            DjVuToTiffOptions settings,
            string? sidecarPath) {

            DjVuTiffSidecar? sidecar = null;
            if (settings.WriteSidecar) {
                try {
                    sidecar = BuildSidecar(document, new[] { pageIndex });
                } catch (DjVuTiffSidecarException) {
                    throw;
                } catch (Exception exception) {
                    throw new DjVuTiffSidecarException(
                        "The DjVu page metadata could not be extracted for the sidecar.",
                        exception);
                }
            }

            using (TiffWriter writer = CreateWriter(output, settings)) {
                TiffHandle header = writer.WriteHeader();
                TiffOrientation orientation;
                DjVuBitmap bitmap = Render(document, pageIndex, settings, out orientation);
                DjVuTiffTags? tagValues = CreateTagValues(document, sidecar, 0, pageIndex);
                TiffPageWriter.WritePage(
                    writer,
                    header,
                    bitmap,
                    settings,
                    0,
                    1,
                    orientation,
                    tagValues);
                writer.Flush();
            }

            if (sidecar != null) {
                WriteSidecar(sidecar, settings, sidecarPath!);
            }
        }

        private void ConvertDocumentCore(
            DjVuDocument document,
            Stream output,
            DjVuToTiffOptions settings,
            string? sidecarPath) {

            if (settings.WritePageNumber && document.PageCount > ushort.MaxValue) {
                throw new DjVuLimitExceededException(
                    $"The DjVu document contains {document.PageCount} pages, more than the maximum of "
                    + $"{ushort.MaxValue} supported by the TIFF PageNumber tag.");
            }

            int[] sources = new int[document.PageCount];
            for (int i = 0; i < sources.Length; i++) {
                sources[i] = i;
            }

            DjVuTiffSidecar? sidecar = null;
            if (settings.WriteSidecar) {
                try {
                    sidecar = BuildSidecar(document, sources);
                } catch (DjVuTiffSidecarException) {
                    throw;
                } catch (Exception exception) {
                    throw new DjVuTiffSidecarException(
                        "The DjVu document metadata could not be extracted for the sidecar.",
                        exception);
                }
            }

            using (TiffWriter writer = CreateWriter(output, settings)) {
                TiffHandle owner = writer.WriteHeader();
                for (int i = 0; i < document.PageCount; i++) {
                    TiffOrientation orientation;
                    DjVuBitmap bitmap = Render(document, i, settings, out orientation);
                    DjVuTiffTags? tagValues = CreateTagValues(document, sidecar, i, i);
                    owner = TiffPageWriter.WritePage(
                        writer,
                        owner,
                        bitmap,
                        settings,
                        i,
                        document.PageCount,
                        orientation,
                        tagValues);
                }
                writer.Flush();
            }

            if (sidecar != null) {
                WriteSidecar(sidecar, settings, sidecarPath!);
            }
        }

        private static DjVuTiffSidecar BuildSidecar(
            DjVuDocument document,
            IReadOnlyList<int> sourcePageIndexes) {

            var sidecar = new DjVuTiffSidecar {
                Source = new DjVuTiffSourceInfo {
                    Format = "djvu",
                    FileName = document.SourcePath == null ? null : Path.GetFileName(document.SourcePath),
                    DocumentType = document.DocumentType.ToString(),
                    Application = "Saraff.DjVu.Tiff"
                },
                DocumentMetadata = SafeReadMetadata(document.GetDocumentMetadata),
                Outline = document.GetOutline(),
                Shared = BuildSharedReferences(document)
            };
            for (int i = 0; i < sourcePageIndexes.Count; i++) {
                int sourceIndex = sourcePageIndexes[i];
                sidecar.Pages.Add(new DjVuTiffPageMetadata {
                    Index = i,
                    Metadata = SafeReadMetadata(() => document.GetPageMetadata(sourceIndex)),
                    Text = document.GetPageText(sourceIndex),
                    Annotations = document.GetPageAnnotations(sourceIndex)
                });
            }
            return sidecar;
        }

        private static DjVuTiffSharedReferences? BuildSharedReferences(DjVuDocument document) {
            var chunks = new List<string>();
            var includes = new List<string>();
            CollectShared(document, document.Chunks, chunks, includes);
            if (chunks.Count == 0 && includes.Count == 0) {
                return null;
            }
            return new DjVuTiffSharedReferences {
                Chunks = chunks,
                Includes = includes
            };
        }

        private static void CollectShared(
            DjVuDocument document,
            IEnumerable<DjVuChunkNode> nodes,
            List<string> chunks,
            List<string> includes) {

            foreach (DjVuChunkNode node in nodes) {
                if (node.Id == DjVuChunkIds.Anta
                    || node.Id == DjVuChunkIds.Antz
                    || node.Id == DjVuChunkIds.Txtz
                    || node.Id == DjVuChunkIds.Navm
                    || node.Id == DjVuChunkIds.Incl) {
                    AddUnique(chunks, node.Id);
                }
                if (node.Id == DjVuChunkIds.Incl) {
                    try {
                        string name = Encoding.UTF8.GetString(document.ReadChunkData(node))
                            .Trim('\0', ' ', '\r', '\n');
                        if (name.Length != 0) {
                            AddUnique(includes, name);
                        }
                    } catch (Exception exception) when (
                        exception is DjVuException
                        || exception is IOException
                        || exception is InvalidOperationException) {
                    }
                }
                CollectShared(document, node.Children, chunks, includes);
            }
        }

        private static void AddUnique(List<string> values, string value) {
            if (!values.Contains(value)) {
                values.Add(value);
            }
        }

        private static DjVuTiffTags? CreateTagValues(
            DjVuDocument document,
            DjVuTiffSidecar? sidecar,
            int outputIndex,
            int sourceIndex) {

            Dictionary<string, string> metadata;
            if (sidecar != null) {
                metadata = CopyMetadata(sidecar.DocumentMetadata);
                DjVuTiffPageMetadata? page = FindPage(sidecar, outputIndex);
                if (page != null) {
                    MergeMetadata(metadata, page.Metadata);
                }
            } else {
                metadata = SafeReadMetadata(document.GetDocumentMetadata);
                MergeMetadata(metadata, SafeReadMetadata(() => document.GetPageMetadata(sourceIndex)));
            }
            return DjVuTiffTags.FromMetadata(metadata);
        }

        private static Dictionary<string, string> SafeReadMetadata(
            Func<IReadOnlyDictionary<string, string>> reader) {

            try {
                return CopyMetadata(reader());
            } catch (Exception) {
                return DjVuTiffSidecar.NewMetadata();
            }
        }

        private static Dictionary<string, string> CopyMetadata(
            IReadOnlyDictionary<string, string>? metadata) {

            var copy = DjVuTiffSidecar.NewMetadata();
            if (metadata != null) {
                foreach (KeyValuePair<string, string> pair in metadata) {
                    copy[pair.Key] = pair.Value;
                }
            }
            return copy;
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

        private static DjVuTiffPageMetadata? FindPage(DjVuTiffSidecar sidecar, int index) {
            if (index < 0) {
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

        private static void WriteSidecar(
            DjVuTiffSidecar sidecar,
            DjVuToTiffOptions settings,
            string path) {

            try {
                DjVuTiffSidecarSerializer.WriteFile(path, sidecar, settings.SidecarIndented);
            } catch (DjVuTiffSidecarException) {
                throw;
            } catch (Exception exception) {
                throw new DjVuTiffSidecarException(
                    $"The DjVu/TIFF sidecar '{path}' could not be written.",
                    exception);
            }
        }

        private static void RequireSidecarPath(DjVuToTiffOptions settings) {
            if (settings.WriteSidecar && string.IsNullOrWhiteSpace(settings.SidecarPath)) {
                throw new DjVuTiffSidecarException(
                    "SidecarPath must be set when WriteSidecar is enabled for stream output. "
                    + "Use ConvertFile(djvuPath, tiffPath, options) to derive the sidecar path automatically.");
            }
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

        private static DjVuReaderOptions CreateReaderOptions(DjVuToTiffOptions options) {
            return new DjVuReaderOptions {
                MaxPages = options.MaxPages,
                IndirectRoot = options.IndirectRoot,
                MaxIndirectFiles = options.MaxIndirectFiles,
                MaxIndirectBytes = options.MaxIndirectBytes,
                AllowReparsePoints = options.AllowReparsePoints
            };
        }

        private static TiffWriter CreateWriter(Stream output, DjVuToTiffOptions options) {
            return TiffWriter.Create(output, new TiffWriterOptions {
                LeaveOpen = true,
                ByteOrder = options.BigEndian ? TiffByteOrder.BigEndian : TiffByteOrder.LittleEndian,
                Codecs = options.Codecs,
                BaseOffset = options.BaseOffset
            });
        }

        private static DjVuBitmap Render(
            DjVuDocument document,
            int pageIndex,
            DjVuToTiffOptions options,
            out TiffOrientation orientation) {

            DjVuPage page = document.OpenPage(pageIndex);
            orientation = options.OrientationHandling == DjVuOrientationHandling.Preserve
                ? OrientationTransform.FromDjVuRotation(page.Info.Rotation)
                : TiffOrientation.TOPLEFT;
            bool bilevel = options.PixelFormat == DjVuTiffPixelFormat.Bilevel
                || options.RenderMode == DjVuRenderMode.MaskOnly
                || options.RenderMode == DjVuRenderMode.Black
                || (options.PixelFormat == DjVuTiffPixelFormat.Auto && page.Type == DjVuPageType.Bitonal);
            bool gray = options.PixelFormat == DjVuTiffPixelFormat.Grey8;

            DjVuRenderMode mode;
            if (bilevel) {
                mode = options.RenderMode == DjVuRenderMode.Black || page.Type != DjVuPageType.Bitonal
                    ? DjVuRenderMode.Black
                    : DjVuRenderMode.MaskOnly;
            } else {
                mode = options.RenderMode;
            }

            int dpi = options.Dpi > 0 ? options.Dpi : page.Info.Dpi;
            if (dpi <= 0) {
                dpi = 300;
            } else if (dpi < 25) {
                dpi = 25;
            } else if (dpi > 6000) {
                dpi = 6000;
            }

            var renderOptions = new DjVuRenderOptions {
                Mode = mode,
                PixelFormat = bilevel
                    ? DjVuPixelFormat.BilevelMsb
                    : gray ? DjVuPixelFormat.Grey8 : DjVuPixelFormat.Rgb24,
                Rotation = DjVuRotation.None,
                ApplyInitialRotation = options.OrientationHandling != DjVuOrientationHandling.Preserve,
                Dpi = dpi,
                MaxPixels = options.MaxPixels
            };
            return document.RenderPage(pageIndex, renderOptions);
        }
    }
}

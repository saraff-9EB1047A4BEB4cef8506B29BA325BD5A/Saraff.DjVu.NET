// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using Saraff.DjVu.Native;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Represents a DjVu document and provides access to its pages, text, annotations, and metadata.</para>
    /// <para>Представляет документ DjVu и предоставляет доступ к его страницам, тексту, аннотациям и метаданным.</para>
    /// </summary>
    public sealed class DjVuDocument : IDisposable {

        private readonly Stream _stream;
        private readonly DjVuReaderOptions _options;
        private readonly List<DjVuChunkNode> _chunks;
        private readonly List<IReadOnlyList<DjVuChunkNode>> _pages;
        private readonly string? _sourcePath;
        private readonly bool _ownsStream;
        private readonly bool _indirect;
        private DjVuLibreSession? _nativeSession;
        private string? _tempFile;
        private volatile bool _disposed;

        private DjVuDocument(
            Stream stream,
            DjVuReaderOptions options,
            DjVuHeader header,
            List<DjVuChunkNode> chunks,
            List<IReadOnlyList<DjVuChunkNode>> pages,
            string? sourcePath,
            bool ownsStream,
            bool indirect) {

            this._stream = stream;
            this._options = options;
            this.Header = header;
            this._chunks = chunks;
            this._pages = pages;
            this._sourcePath = sourcePath;
            this._ownsStream = ownsStream;
            this._indirect = indirect;
        }

        /// <summary>
        /// <para>Gets the header of the document.</para>
        /// <para>Возвращает заголовок документа.</para>
        /// </summary>
        public DjVuHeader Header { get; }

        /// <summary>
        /// <para>Gets the kind of the document.</para>
        /// <para>Возвращает вид документа.</para>
        /// </summary>
        public DjVuDocumentType DocumentType => this._indirect
            ? DjVuDocumentType.Indirect
            : this.Header.DocumentType;

        /// <summary>
        /// <para>Gets a value indicating whether the pages are stored in external files.</para>
        /// <para>Возвращает значение, указывающее, хранятся ли страницы во внешних файлах.</para>
        /// </summary>
        public bool IsIndirect => this._indirect;

        /// <summary>
        /// <para>Gets the top-level chunk nodes of the document.</para>
        /// <para>Возвращает узлы чанков верхнего уровня документа.</para>
        /// </summary>
        public IReadOnlyList<DjVuChunkNode> Chunks => this._chunks;

        /// <summary>
        /// <para>Gets the number of pages in the document.</para>
        /// <para>Возвращает число страниц в документе.</para>
        /// </summary>
        public int PageCount => this._pages.Count;

        /// <summary>
        /// <para>Gets the path of the source file, or <see langword="null"/> when the document was opened from a stream.</para>
        /// <para>Возвращает путь к исходному файлу или <see langword="null"/>, если документ был открыт из потока.</para>
        /// </summary>
        public string? SourcePath => this._sourcePath;

        /// <summary>
        /// <para>Opens a DjVu document from a file.</para>
        /// <para>Открывает документ DjVu из файла.</para>
        /// </summary>
        /// <param name="fileName">
        /// <para>The path to the DjVu file.</para>
        /// <para>Путь к файлу DjVu.</para>
        /// </param>
        /// <param name="options">
        /// <para>The reader options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры чтения или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The opened document.</para>
        /// <para>Открытый документ.</para>
        /// </returns>
        public static DjVuDocument Open(string fileName, DjVuReaderOptions? options = null) {
            if (fileName == null) {
                throw new ArgumentNullException(nameof(fileName));
            }

            string fullPath = Path.GetFullPath(fileName);
            var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            try {
                return OpenCore(stream, options, fullPath, true);
            } catch {
                stream.Dispose();
                throw;
            }
        }

        /// <summary>
        /// <para>Opens a DjVu document from a stream.</para>
        /// <para>Открывает документ DjVu из потока.</para>
        /// </summary>
        /// <param name="stream">
        /// <para>The readable and seekable source stream.</para>
        /// <para>Исходный поток, доступный для чтения и поиска.</para>
        /// </param>
        /// <param name="options">
        /// <para>The reader options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры чтения или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The opened document.</para>
        /// <para>Открытый документ.</para>
        /// </returns>
        public static DjVuDocument Open(Stream stream, DjVuReaderOptions? options = null) {
            if (stream == null) {
                throw new ArgumentNullException(nameof(stream));
            }
            return OpenCore(stream, options, null, false);
        }

        private static DjVuDocument OpenCore(
            Stream stream,
            DjVuReaderOptions? options,
            string? sourcePath,
            bool ownsStream) {

            DjVuReaderOptions settings = options ?? new DjVuReaderOptions();
            var readerOptions = new DjVuReaderOptions {
                Codecs = settings.Codecs,
                LeaveOpen = true,
                RequireMagic = settings.RequireMagic,
                MaxChunkBytes = settings.MaxChunkBytes,
                MaxDocumentBytes = settings.MaxDocumentBytes,
                MaxDecodedBytes = settings.MaxDecodedBytes,
                MaxDepth = settings.MaxDepth,
                MaxPages = settings.MaxPages,
                IndirectRoot = settings.IndirectRoot,
                MaxIndirectFiles = settings.MaxIndirectFiles,
                MaxIndirectBytes = settings.MaxIndirectBytes,
                AllowReparsePoints = settings.AllowReparsePoints,
                NativeTimeout = settings.NativeTimeout
            };

            DjVuHeader header;
            var root = new List<DjVuChunkNode>();
            var stack = new List<DjVuChunkNode>();

            try {
                using (DjVuReader reader = DjVuReader.Create(stream, readerOptions)) {
                    header = reader.ReadHeader();
                    DjVuChunk? chunk;
                    while ((chunk = reader.ReadChunk()) != null) {
                        while (stack.Count >= chunk.Depth) {
                            stack.RemoveAt(stack.Count - 1);
                        }

                        var node = new DjVuChunkNode(chunk);
                        if (stack.Count == 0) {
                            root.Add(node);
                        } else {
                            stack[stack.Count - 1].AddChild(node);
                        }
                        if (chunk.IsForm) {
                            stack.Add(node);
                        }
                    }
                }

                byte[]? directoryData = string.Equals(header.FormType, DjVuChunkIds.FormDjVm, StringComparison.Ordinal)
                    ? ReadDirectoryData(stream, root, readerOptions)
                    : null;
                bool indirect;
                List<IReadOnlyList<DjVuChunkNode>> pages;
                bool hasPageForms = HasPageForms(root);
                if (directoryData != null && directoryData.Length >= 3
                    && (directoryData[0] & 0x7F) == 1) {
                    // A DIRM that claims indirect storage but still contains page
                    // forms is malformed or a placeholder; keep managed traversal.
                    indirect = (directoryData[0] & 0x80) == 0 && !hasPageForms;
                    if (indirect) {
                        pages = new List<IReadOnlyList<DjVuChunkNode>>();
                    } else {
                        pages = BuildBundledPages(root, directoryData);
                        int count = (directoryData[1] << 8) | directoryData[2];
                        if (pages.Count == 0 && count == 0 && hasPageForms) {
                            pages = BuildPages(header, root);
                        }
                    }
                } else {
                    indirect = string.Equals(header.FormType, DjVuChunkIds.FormDjVm, StringComparison.Ordinal)
                        && !hasPageForms;
                    pages = indirect
                        ? new List<IReadOnlyList<DjVuChunkNode>>()
                        : BuildPages(header, root);
                }
                if (indirect) {
                    if (sourcePath == null) {
                        throw new NotSupportedException(
                            "Indirect DjVu documents require a file path so that INCL files can be resolved.");
                    }

                    string validatedPath = DjVuIndirectPathPolicy.ValidateIndirectDocument(
                        sourcePath,
                        settings,
                        true);
                    var indirectPages = new List<IReadOnlyList<DjVuChunkNode>>();
                    var indirectDocument = new DjVuDocument(
                        stream,
                        settings,
                        header,
                        root,
                        indirectPages,
                        validatedPath,
                        ownsStream,
                        true);
                    try {
                        int pageCount = indirectDocument.EnsureNativeSession().PageCount;
                        if (settings.MaxPages > 0 && pageCount > settings.MaxPages) {
                            throw new DjVuLimitExceededException(
                                $"The document contains more pages than the configured limit of {settings.MaxPages}.");
                        }
                        for (int i = 0; i < pageCount; i++) {
                            indirectPages.Add(Array.Empty<DjVuChunkNode>());
                        }
                        return indirectDocument;
                    } catch {
                        indirectDocument.Dispose();
                        throw;
                    }
                }

                if (settings.MaxPages > 0 && pages.Count > settings.MaxPages) {
                    throw new DjVuLimitExceededException(
                        $"The document contains more pages than the configured limit of {settings.MaxPages}.");
                }

                return new DjVuDocument(
                    stream,
                    settings,
                    header,
                    root,
                    pages,
                    sourcePath,
                    ownsStream,
                    false);
            } catch {
                if (ownsStream || !settings.LeaveOpen) {
                    stream.Dispose();
                }
                throw;
            }
        }

        /// <summary>
        /// <para>Gets the chunk nodes that make up the specified page.</para>
        /// <para>Возвращает узлы чанков, составляющие указанную страницу.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The page chunk nodes.</para>
        /// <para>Узлы чанков страницы.</para>
        /// </returns>
        public IReadOnlyList<DjVuChunkNode> GetPageChunks(int pageIndex) {
            this.ThrowIfDisposed();
            if (pageIndex < 0 || pageIndex >= this._pages.Count) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }
            return this._pages[pageIndex];
        }

        /// <summary>
        /// <para>Reads the geometry and encoding information of the specified page.</para>
        /// <para>Читает сведения о геометрии и кодировании указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The page information.</para>
        /// <para>Сведения о странице.</para>
        /// </returns>
        public DjVuPageInfo ReadPageInfo(int pageIndex) {
            this.ThrowIfDisposed();
            if (this._indirect) {
                if (pageIndex < 0 || pageIndex >= this._pages.Count) {
                    throw new ArgumentOutOfRangeException(nameof(pageIndex));
                }
                return this.WithNativeSession(session => session.GetPageInfo(pageIndex, this._options.NativeTimeout));
            }

            foreach (DjVuChunkNode chunk in this.GetPageChunks(pageIndex)) {
                if (string.Equals(chunk.Id, DjVuChunkIds.Info, StringComparison.Ordinal)) {
                    return DjVuPageInfo.Parse(this.ReadChunkData(chunk));
                }
            }
            throw new DjVuFormatException($"Page {pageIndex} does not contain an INFO chunk.");
        }

        /// <summary>
        /// <para>Creates a page object for the specified page index.</para>
        /// <para>Создает объект страницы для указанного индекса страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The page object.</para>
        /// <para>Объект страницы.</para>
        /// </returns>
        public DjVuPage OpenPage(int pageIndex) {
            this.ThrowIfDisposed();
            return new DjVuPage(
                this,
                pageIndex,
                this.ReadPageInfo(pageIndex),
                this.GetPageType(pageIndex));
        }

        /// <summary>
        /// <para>Gets the serialized text layer of the specified page.</para>
        /// <para>Возвращает сериализованный текстовый слой указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The serialized page text, or <see langword="null"/> when the page has no text layer.</para>
        /// <para>Сериализованный текст страницы или <see langword="null"/>, если страница не имеет текстового слоя.</para>
        /// </returns>
        public string? GetPageText(int pageIndex) {
            return this.WithNativeSession(session => session.GetPageText(pageIndex, this._options.NativeTimeout));
        }

        /// <summary>
        /// <para>Gets the parsed text layer of the specified page.</para>
        /// <para>Возвращает разобранный текстовый слой указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The parsed page text, or <see langword="null"/> when the page has no text layer.</para>
        /// <para>Разобранный текст страницы или <see langword="null"/>, если страница не имеет текстового слоя.</para>
        /// </returns>
        public DjVuPageText? GetPageTextInfo(int pageIndex) {
            return DjVuPageText.Parse(this.GetPageText(pageIndex));
        }

        /// <summary>
        /// <para>Gets the plain text of the specified page.</para>
        /// <para>Возвращает простой текст указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The plain page text, or <see langword="null"/> when the page has no text layer.</para>
        /// <para>Простой текст страницы или <see langword="null"/>, если страница не имеет текстового слоя.</para>
        /// </returns>
        public string? GetPagePlainText(int pageIndex) {
            return this.GetPageTextInfo(pageIndex)?.Text;
        }

        /// <summary>
        /// <para>Gets the serialized annotations of the specified page.</para>
        /// <para>Возвращает сериализованные аннотации указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The serialized annotations, or <see langword="null"/> when there are none.</para>
        /// <para>Сериализованные аннотации или <see langword="null"/>, если их нет.</para>
        /// </returns>
        public string? GetPageAnnotations(int pageIndex) {
            return this.WithNativeSession(session => session.GetPageAnnotations(pageIndex, this._options.NativeTimeout));
        }

        /// <summary>
        /// <para>Gets the parsed annotations of the specified page.</para>
        /// <para>Возвращает разобранные аннотации указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The parsed annotations.</para>
        /// <para>Разобранные аннотации.</para>
        /// </returns>
        public DjVuPageAnnotations GetPageAnnotationsInfo(int pageIndex) {
            return DjVuPageAnnotations.Parse(this.GetPageAnnotations(pageIndex));
        }

        /// <summary>
        /// <para>Gets the links of the specified page.</para>
        /// <para>Возвращает ссылки указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The page links.</para>
        /// <para>Ссылки страницы.</para>
        /// </returns>
        public IReadOnlyList<DjVuLink> GetLinks(int pageIndex) {
            return this.GetPageAnnotationsInfo(pageIndex).Links;
        }

        /// <summary>
        /// <para>Gets the background color of the specified page.</para>
        /// <para>Возвращает цвет фона указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The background color, or <see langword="null"/> when it is not specified.</para>
        /// <para>Цвет фона или <see langword="null"/>, если он не задан.</para>
        /// </returns>
        public string? GetBackgroundColor(int pageIndex) {
            return this.GetPageAnnotationsInfo(pageIndex).BackgroundColor;
        }

        /// <summary>
        /// <para>Gets the metadata of the specified page.</para>
        /// <para>Возвращает метаданные указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The page metadata.</para>
        /// <para>Метаданные страницы.</para>
        /// </returns>
        public IReadOnlyDictionary<string, string> GetPageMetadata(int pageIndex) {
            return this.WithNativeSession(session => session.GetPageMetadata(pageIndex, this._options.NativeTimeout));
        }

        /// <summary>
        /// <para>Gets the metadata of the document.</para>
        /// <para>Возвращает метаданные документа.</para>
        /// </summary>
        /// <returns>
        /// <para>The document metadata.</para>
        /// <para>Метаданные документа.</para>
        /// </returns>
        public IReadOnlyDictionary<string, string> GetDocumentMetadata() {
            return this.WithNativeSession(session => {
                IReadOnlyDictionary<string, string> metadata = session.GetDocumentMetadata(this._options.NativeTimeout);
                return metadata.Count == 0 && this.PageCount > 0
                    ? session.GetPageMetadata(0, this._options.NativeTimeout)
                    : metadata;
            });
        }

        /// <summary>
        /// <para>Gets the serialized outline (bookmarks) of the document.</para>
        /// <para>Возвращает сериализованную структуру (закладки) документа.</para>
        /// </summary>
        /// <returns>
        /// <para>The serialized outline, or <see langword="null"/> when the document has no outline.</para>
        /// <para>Сериализованная структура или <see langword="null"/>, если документ не имеет структуры.</para>
        /// </returns>
        public string? GetOutline() {
            return this.WithNativeSession(session => session.GetOutline(this._options.NativeTimeout));
        }

        /// <summary>
        /// <para>Gets the bookmarks of the document.</para>
        /// <para>Возвращает закладки документа.</para>
        /// </summary>
        /// <returns>
        /// <para>The document bookmarks.</para>
        /// <para>Закладки документа.</para>
        /// </returns>
        public IReadOnlyList<DjVuBookmark> GetBookmarks() {
            return DjVuBookmarks.Parse(this.GetOutline());
        }

        /// <summary>
        /// <para>Gets the encoding type of the specified page.</para>
        /// <para>Возвращает тип кодирования указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <returns>
        /// <para>The page type.</para>
        /// <para>Тип страницы.</para>
        /// </returns>
        public DjVuPageType GetPageType(int pageIndex) {
            this.ThrowIfDisposed();
            if (this._indirect) {
                if (pageIndex < 0 || pageIndex >= this._pages.Count) {
                    throw new ArgumentOutOfRangeException(nameof(pageIndex));
                }
                return this.WithNativeSession(session => session.GetPageType(pageIndex, this._options.NativeTimeout));
            }

            bool hasSjbz = false;
            bool hasBackground = false;
            bool hasForeground = false;
            bool hasPalette = false;

            foreach (DjVuChunkNode chunk in this.GetPageChunks(pageIndex)) {
                switch (chunk.Id) {
                    case DjVuChunkIds.Sjbz:
                        hasSjbz = true;
                        break;
                    case DjVuChunkIds.Bg44:
                    case DjVuChunkIds.Bgjp:
                        hasBackground = true;
                        break;
                    case DjVuChunkIds.Fg44:
                    case DjVuChunkIds.Fgjp:
                        hasForeground = true;
                        break;
                    case DjVuChunkIds.Fgbz:
                        hasPalette = true;
                        break;
                }
            }

            if (hasSjbz && (hasBackground || hasForeground || hasPalette)) {
                return DjVuPageType.Compound;
            }
            if (hasSjbz) {
                return DjVuPageType.Bitonal;
            }
            if (hasBackground || hasForeground) {
                return DjVuPageType.Photo;
            }
            return DjVuPageType.Unknown;
        }

        /// <summary>
        /// <para>Renders the specified page to a bitmap.</para>
        /// <para>Отображает указанную страницу в растровое изображение.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <param name="options">
        /// <para>The render options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры отображения или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The rendered bitmap.</para>
        /// <para>Отображенное растровое изображение.</para>
        /// </returns>
        public DjVuBitmap RenderPage(int pageIndex, DjVuRenderOptions? options = null) {
            this.ThrowIfDisposed();
            if (pageIndex < 0 || pageIndex >= this._pages.Count) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }

            return this.WithNativeSession(session => session.RenderPage(pageIndex, options ?? new DjVuRenderOptions()));
        }

        /// <summary>
        /// <para>Renders the thumbnail of the specified page.</para>
        /// <para>Отображает эскиз указанной страницы.</para>
        /// </summary>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <param name="options">
        /// <para>The render options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры отображения или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The rendered thumbnail, or <see langword="null"/> when the page has no embedded thumbnail.</para>
        /// <para>Отображенный эскиз или <see langword="null"/>, если страница не имеет встроенного эскиза.</para>
        /// </returns>
        public DjVuBitmap? RenderThumbnail(int pageIndex, DjVuRenderOptions? options = null) {
            return this.WithNativeSession(session => session.RenderThumbnail(pageIndex, options ?? new DjVuRenderOptions()));
        }

        private T WithNativeSession<T>(Func<DjVuLibreSession, T> operation) {
            lock (DjVuNativeGate.Sync) {
                this.ThrowIfDisposed();
                return operation(this.EnsureNativeSession());
            }
        }

        // Call under the native gate, or before OpenCore publishes the document.
        private DjVuLibreSession EnsureNativeSession() {
            if (this._sourcePath == null && this._indirect) {
                throw new NotSupportedException(
                    "Indirect DjVu documents require a file path so that INCL files can be resolved.");
            }
            if (this._nativeSession == null) {
                try {
                    string path = this._sourcePath ?? this.StageStream();
                    this._nativeSession = DjVuLibreSession.Open(path, this._options.NativeTimeout);
                } catch {
                    this.DeleteTempFile();
                    throw;
                }
            }
            return this._nativeSession;
        }

        private string StageStream() {
            string path = Path.Combine(
                Path.GetTempPath(),
                "saraff-djvu-" + Guid.NewGuid().ToString("N") + ".djvu");
            long saved = this._stream.Position;
            try {
                this._stream.Position = this.Header.StartOffset;
                using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    // Track the file as soon as it exists, so the caller can clean up on failure.
                    this._tempFile = path;
                    long remaining = this.Header.EndOffset - this.Header.StartOffset;
                    var buffer = new byte[81920];
                    while (remaining > 0) {
                        int count = (int)Math.Min(remaining, buffer.Length);
                        StreamHelper.ReadExactly(this._stream, buffer, 0, count);
                        file.Write(buffer, 0, count);
                        remaining -= count;
                    }
                }
            } finally {
                this._stream.Position = saved;
            }
            return path;
        }

        private void DeleteTempFile() {
            if (this._tempFile != null) {
                try {
                    File.Delete(this._tempFile);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
                this._tempFile = null;
            }
        }

        /// <summary>
        /// <para>Reads the payload of the specified chunk node.</para>
        /// <para>Читает данные указанного узла чанка.</para>
        /// </summary>
        /// <param name="node">
        /// <para>The chunk node whose payload is read. FORM chunks are not supported.</para>
        /// <para>Узел чанка, данные которого читаются. Чанки FORM не поддерживаются.</para>
        /// </param>
        /// <returns>
        /// <para>The chunk payload.</para>
        /// <para>Данные чанка.</para>
        /// </returns>
        public byte[] ReadChunkData(DjVuChunkNode node) {
            // Both chunk reads and native staging temporarily change the stream position.
            lock (DjVuNativeGate.Sync) {
                return this.ReadChunkDataCore(node);
            }
        }

        private byte[] ReadChunkDataCore(DjVuChunkNode node) {
            this.ThrowIfDisposed();
            if (node == null) {
                throw new ArgumentNullException(nameof(node));
            }
            if (node.IsForm) {
                throw new InvalidOperationException("FORM chunk data is accessed through its child chunks.");
            }
            if (node.DataLength < 0 || node.DataLength > int.MaxValue) {
                throw new DjVuLimitExceededException("The chunk is too large to be loaded into a byte array.");
            }
            if (this._options.MaxChunkBytes > 0 && node.DataLength > this._options.MaxChunkBytes) {
                throw new DjVuLimitExceededException(
                    $"The chunk '{node.Id}' is larger than the configured limit of {this._options.MaxChunkBytes} bytes.");
            }
            if (!this._stream.CanSeek) {
                throw new InvalidOperationException("The underlying stream is no longer seekable.");
            }
            if (node.DataOffset + node.DataLength > this._stream.Length) {
                throw new DjVuFormatException(
                    $"The chunk '{node.Id}' extends past the end of the stream.",
                    node.HeaderOffset);
            }

            long saved = this._stream.Position;
            try {
                this._stream.Position = node.DataOffset;
                byte[] data = new byte[(int)node.DataLength];
                StreamHelper.ReadExactly(this._stream, data, 0, data.Length);
                return data;
            } finally {
                this._stream.Position = saved;
            }
        }

        /// <summary>
        /// <para>Enumerates all chunk nodes of the document in depth-first order.</para>
        /// <para>Перечисляет все узлы чанков документа в порядке обхода в глубину.</para>
        /// </summary>
        /// <returns>
        /// <para>The chunk nodes of the document.</para>
        /// <para>Узлы чанков документа.</para>
        /// </returns>
        public IEnumerable<DjVuChunkNode> Descendants() {
            foreach (DjVuChunkNode node in this._chunks) {
                foreach (DjVuChunkNode descendant in Walk(node)) {
                    yield return descendant;
                }
            }
        }

        /// <summary>
        /// <para>Enumerates all chunk nodes with the specified identifier.</para>
        /// <para>Перечисляет все узлы чанков с указанным идентификатором.</para>
        /// </summary>
        /// <param name="id">
        /// <para>The four-character chunk identifier.</para>
        /// <para>Четырехсимвольный идентификатор чанка.</para>
        /// </param>
        /// <returns>
        /// <para>The matching chunk nodes.</para>
        /// <para>Совпадающие узлы чанков.</para>
        /// </returns>
        public IEnumerable<DjVuChunkNode> FindChunks(string id) {
            if (id == null) {
                throw new ArgumentNullException(nameof(id));
            }

            foreach (DjVuChunkNode node in this.Descendants()) {
                if (string.Equals(node.Id, id, StringComparison.Ordinal)) {
                    yield return node;
                }
            }
        }

        /// <summary>
        /// <para>Enumerates all FORM chunk nodes with the specified form type.</para>
        /// <para>Перечисляет все узлы чанков FORM с указанным типом формы.</para>
        /// </summary>
        /// <param name="formType">
        /// <para>The four-character form type.</para>
        /// <para>Четырехсимвольный тип формы.</para>
        /// </param>
        /// <returns>
        /// <para>The matching FORM chunk nodes.</para>
        /// <para>Совпадающие узлы чанков FORM.</para>
        /// </returns>
        public IEnumerable<DjVuChunkNode> FindForms(string formType) {
            if (formType == null) {
                throw new ArgumentNullException(nameof(formType));
            }

            foreach (DjVuChunkNode node in this.Descendants()) {
                if (node.IsForm && string.Equals(node.FormType, formType, StringComparison.Ordinal)) {
                    yield return node;
                }
            }
        }

        private static IEnumerable<DjVuChunkNode> Walk(DjVuChunkNode node) {
            yield return node;
            foreach (DjVuChunkNode child in node.Children) {
                foreach (DjVuChunkNode descendant in Walk(child)) {
                    yield return descendant;
                }
            }
        }

        private static byte[]? ReadDirectoryData(
            Stream stream,
            List<DjVuChunkNode> chunks,
            DjVuReaderOptions options) {

            DjVuChunkNode? directory = null;
            foreach (DjVuChunkNode node in chunks) {
                if (!node.IsForm && string.Equals(node.Id, DjVuChunkIds.Dirm, StringComparison.Ordinal)) {
                    if (directory != null) {
                        throw new DjVuFormatException("The bundled document contains multiple DIRM chunks.");
                    }
                    directory = node;
                }
            }
            if (directory == null) {
                return null;
            }
            if (directory.DataLength < 0 || directory.DataLength > int.MaxValue) {
                throw new DjVuLimitExceededException("The DIRM chunk is too large.");
            }
            if (options.MaxChunkBytes > 0 && directory.DataLength > options.MaxChunkBytes) {
                throw new DjVuLimitExceededException(
                    $"The chunk '{directory.Id}' is larger than the configured limit of {options.MaxChunkBytes} bytes.");
            }
            long saved = stream.Position;
            try {
                stream.Position = directory.DataOffset;
                byte[] data = new byte[(int)directory.DataLength];
                StreamHelper.ReadExactly(stream, data, 0, data.Length);
                return data;
            } finally {
                stream.Position = saved;
            }
        }

        private static List<IReadOnlyList<DjVuChunkNode>> BuildBundledPages(
            List<DjVuChunkNode> chunks,
            byte[] directory) {

            int count = (directory[1] << 8) | directory[2];
            if (directory.Length < 3 + count * 4) {
                throw new DjVuFormatException("The bundled DIRM chunk has truncated offsets.");
            }
            var forms = new Dictionary<long, DjVuChunkNode>();
            foreach (DjVuChunkNode node in chunks) {
                if (node.IsForm) {
                    forms[node.HeaderOffset] = node;
                }
            }

            var pages = new List<IReadOnlyList<DjVuChunkNode>>(count);
            for (int i = 0; i < count; i++) {
                int index = 3 + i * 4;
                long offset = ((long)directory[index] << 24)
                    | ((long)directory[index + 1] << 16)
                    | ((long)directory[index + 2] << 8)
                    | directory[index + 3];
                if (forms.TryGetValue(offset, out DjVuChunkNode? form)
                    && form.FormType == DjVuChunkIds.FormDjVu) {
                    pages.Add(form.Children);
                }
            }
            return pages;
        }

        private static List<IReadOnlyList<DjVuChunkNode>> BuildPages(
            DjVuHeader header,
            List<DjVuChunkNode> chunks) {

            var pages = new List<IReadOnlyList<DjVuChunkNode>>();
            if (header.DocumentType == DjVuDocumentType.SinglePage) {
                pages.Add(chunks);
                return pages;
            }
            if (header.DocumentType == DjVuDocumentType.Bundled) {
                foreach (DjVuChunkNode node in AllNodes(chunks)) {
                    if (node.IsForm
                        && string.Equals(node.FormType, DjVuChunkIds.FormDjVu, StringComparison.Ordinal)) {
                        pages.Add(node.Children);
                    }
                }
            }
            return pages;
        }

        private static IEnumerable<DjVuChunkNode> AllNodes(IEnumerable<DjVuChunkNode> nodes) {
            foreach (DjVuChunkNode node in nodes) {
                foreach (DjVuChunkNode descendant in Walk(node)) {
                    yield return descendant;
                }
            }
        }

        private static bool HasPageForms(IEnumerable<DjVuChunkNode> nodes) {
            foreach (DjVuChunkNode node in nodes) {
                if (node.IsForm
                    && string.Equals(node.FormType, DjVuChunkIds.FormDjVu, StringComparison.Ordinal)) {
                    return true;
                }
                if (HasPageForms(node.Children)) {
                    return true;
                }
            }
            return false;
        }

        private void ThrowIfDisposed() {
            if (this._disposed) {
                throw new ObjectDisposedException(nameof(DjVuDocument));
            }
        }

        /// <summary>
        /// <para>Releases the resources used by the document and optionally closes the source stream.</para>
        /// <para>Освобождает ресурсы, используемые документом, и при необходимости закрывает исходный поток.</para>
        /// </summary>
        public void Dispose() {
            lock (DjVuNativeGate.Sync) {
                if (this._disposed) {
                    return;
                }
                this._disposed = true;

                try {
                    this._nativeSession?.Dispose();
                } finally {
                    this._nativeSession = null;
                    this.DeleteTempFile();
                    if (this._ownsStream || !this._options.LeaveOpen) {
                        this._stream.Dispose();
                    }
                }
            }
        }
    }
}

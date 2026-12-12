// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Reads the IFF chunk structure of a DjVu document from a seekable stream.</para>
    /// <para>Читает структуру чанков IFF документа DjVu из потока с поддержкой поиска.</para>
    /// </summary>
    public sealed class DjVuReader : IDisposable {

        private readonly Stream _stream;
        private readonly DjVuReaderOptions _options;
        private readonly Stack<long> _frames = new Stack<long>();
        private DjVuHeader? _header;
        private DjVuChunk? _current;
        private bool _disposed;

        private DjVuReader(Stream stream, DjVuReaderOptions options) {
            if (stream == null) {
                throw new ArgumentNullException(nameof(stream));
            }
            if (options == null) {
                throw new ArgumentNullException(nameof(options));
            }
            if (!stream.CanRead) {
                throw new ArgumentException("The stream must be readable.", nameof(stream));
            }
            if (!stream.CanSeek) {
                throw new ArgumentException("The stream must be seekable.", nameof(stream));
            }

            this._stream = stream;
            this._options = options;
        }

        /// <summary>
        /// <para>Creates a reader for the specified stream.</para>
        /// <para>Создает средство чтения для указанного потока.</para>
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
        /// <para>The created reader.</para>
        /// <para>Созданное средство чтения.</para>
        /// </returns>
        public static DjVuReader Create(Stream stream, DjVuReaderOptions? options = null) {
            return new DjVuReader(stream, options ?? new DjVuReaderOptions());
        }

        /// <summary>
        /// <para>Gets the options used by the reader.</para>
        /// <para>Возвращает параметры, используемые средством чтения.</para>
        /// </summary>
        public DjVuReaderOptions Options => this._options;

        /// <summary>
        /// <para>Reads the outermost FORM header of the document.</para>
        /// <para>Читает заголовок внешнего чанка FORM документа.</para>
        /// </summary>
        /// <returns>
        /// <para>The document header.</para>
        /// <para>Заголовок документа.</para>
        /// </returns>
        public DjVuHeader ReadHeader() {
            this.ThrowIfDisposed();
            if (this._header != null) {
                throw new InvalidOperationException("The DjVu header has already been read.");
            }

            long start = this._stream.Position;
            string magic = StreamHelper.ReadFourCc(this._stream);
            bool hasMagic = string.Equals(magic, DjVuChunkIds.Magic, StringComparison.Ordinal);
            if (!hasMagic) {
                if (this._options.RequireMagic) {
                    throw new DjVuFormatException("The DjVu magic 'AT&T' is missing.", start);
                }
                this._stream.Position = start;
            }

            long formOffset = this._stream.Position;
            string id = StreamHelper.ReadFourCc(this._stream);
            if (!string.Equals(id, DjVuChunkIds.Form, StringComparison.Ordinal)) {
                throw new DjVuFormatException("The outermost IFF chunk must be FORM.", formOffset);
            }

            uint length = BigEndian.ReadUInt32(this._stream);
            if (length < 4) {
                throw new DjVuFormatException("The FORM chunk is too short.", formOffset);
            }

            long rawStart = this._stream.Position;
            long rawEnd = rawStart + length;
            if (rawEnd < rawStart || rawEnd > this._stream.Length) {
                throw new DjVuFormatException("The FORM chunk extends past the end of the stream.", formOffset);
            }

            string formType = StreamHelper.ReadFourCc(this._stream);
            long dataOffset = this._stream.Position;
            long end = start + StreamHelper.Align2(rawEnd - start);
            if (end > this._stream.Length) {
                end = this._stream.Length;
            }

            if (this._options.MaxDocumentBytes > 0 && end - start > this._options.MaxDocumentBytes) {
                throw new DjVuLimitExceededException(
                    $"The document is larger than the configured limit of {this._options.MaxDocumentBytes} bytes.");
            }

            this._header = new DjVuHeader(start, hasMagic, formType, length, dataOffset, end);
            this._frames.Push(end);
            return this._header;
        }

        /// <summary>
        /// <para>Reads the next chunk header in the current FORM frame.</para>
        /// <para>Читает заголовок следующего чанка в текущем фрейме FORM.</para>
        /// </summary>
        /// <returns>
        /// <para>The next chunk, or <see langword="null"/> when the document has been fully read.</para>
        /// <para>Следующий чанк или <see langword="null"/>, если документ полностью прочитан.</para>
        /// </returns>
        public DjVuChunk? ReadChunk() {
            this.ThrowIfDisposed();
            this.EnsureHeader();
            this._current = null;

            while (true) {
                if (this._frames.Count == 0) {
                    return null;
                }

                long frameEnd = this._frames.Peek();
                long position = this._stream.Position;
                if (position >= frameEnd) {
                    this._frames.Pop();
                    continue;
                }

                long startOffset = this._header!.StartOffset;
                if (((position - startOffset) & 1) != 0) {
                    if (position + 1 > frameEnd) {
                        this._stream.Position = frameEnd;
                        this._frames.Pop();
                        continue;
                    }
                    this._stream.Position = position + 1;
                    position++;
                    if (position >= frameEnd) {
                        this._frames.Pop();
                        continue;
                    }
                }

                int depth = this._frames.Count;
                if (depth > this._options.MaxDepth) {
                    throw new DjVuLimitExceededException(
                        $"The form nesting depth exceeds the configured limit of {this._options.MaxDepth}.");
                }

                long headerOffset = position;
                string id = StreamHelper.ReadFourCc(this._stream);
                uint length = BigEndian.ReadUInt32(this._stream);
                long rawStart = this._stream.Position;
                long rawEnd = rawStart + length;
                if (rawEnd < rawStart || rawEnd > frameEnd) {
                    throw new DjVuFormatException(
                        $"The chunk '{id}' extends past the end of its container.",
                        headerOffset);
                }

                long nextOffset = startOffset + StreamHelper.Align2(rawEnd - startOffset);
                if (nextOffset > frameEnd) {
                    nextOffset = frameEnd;
                }

                if (string.Equals(id, DjVuChunkIds.Form, StringComparison.Ordinal)) {
                    if (length < 4) {
                        throw new DjVuFormatException(
                            $"The FORM chunk at offset {headerOffset} is too short.",
                            headerOffset);
                    }

                    string formType = StreamHelper.ReadFourCc(this._stream);
                    long dataOffset = this._stream.Position;
                    long dataLength = (long)length - 4;
                    var form = new DjVuChunk(
                        id,
                        formType,
                        length,
                        headerOffset,
                        dataOffset,
                        dataLength,
                        nextOffset,
                        depth);

                    if (dataOffset == rawEnd) {
                        this._stream.Position = nextOffset;
                    }
                    this._frames.Push(nextOffset);
                    this._current = form;
                    return form;
                }

                var chunk = new DjVuChunk(
                    id,
                    null,
                    length,
                    headerOffset,
                    rawStart,
                    length,
                    nextOffset,
                    depth);
                this._stream.Position = nextOffset;
                this._current = chunk;
                return chunk;
            }
        }

        /// <summary>
        /// <para>Reads the payload of the chunk returned by the most recent call to <see cref="ReadChunk"/>.</para>
        /// <para>Читает данные чанка, возвращенного последним вызовом <see cref="ReadChunk"/>.</para>
        /// </summary>
        /// <returns>
        /// <para>The chunk payload.</para>
        /// <para>Данные чанка.</para>
        /// </returns>
        public byte[] ReadChunkData() {
            this.ThrowIfDisposed();
            this.EnsureHeader();
            if (this._current == null) {
                throw new InvalidOperationException("ReadChunk must be called before ReadChunkData.");
            }
            if (this._current.IsForm) {
                throw new InvalidOperationException("FORM chunk data is accessed through its child chunks.");
            }

            byte[] data = this.ReadChunkDataCore(this._current);
            this._stream.Position = this._current.NextOffset;
            this._current = null;
            return data;
        }

        /// <summary>
        /// <para>Skips the remaining contents of the FORM chunk returned by the most recent call to <see cref="ReadChunk"/>.</para>
        /// <para>Пропускает оставшееся содержимое чанка FORM, возвращенного последним вызовом <see cref="ReadChunk"/>.</para>
        /// </summary>
        public void SkipForm() {
            this.ThrowIfDisposed();
            this.EnsureHeader();
            if (this._current == null || !this._current.IsForm) {
                throw new InvalidOperationException("SkipForm can only be called immediately after a FORM chunk.");
            }

            int depth = this._current.Depth;
            while (this._frames.Count > depth) {
                this._frames.Pop();
            }
            this._stream.Position = this._current.NextOffset;
            this._current = null;
        }

        internal byte[] ReadChunkData(DjVuChunk chunk) {
            if (chunk == null) {
                throw new ArgumentNullException(nameof(chunk));
            }
            if (chunk.IsForm) {
                throw new InvalidOperationException("FORM chunk data is accessed through its child chunks.");
            }

            long saved = this._stream.Position;
            try {
                return this.ReadChunkDataCore(chunk);
            } finally {
                this._stream.Position = saved;
            }
        }

        private byte[] ReadChunkDataCore(DjVuChunk chunk) {
            if (chunk.DataLength < 0 || chunk.DataLength > int.MaxValue) {
                throw new DjVuLimitExceededException("The chunk is too large to be loaded into a byte array.");
            }
            if (this._options.MaxChunkBytes > 0 && chunk.DataLength > this._options.MaxChunkBytes) {
                throw new DjVuLimitExceededException(
                    $"The chunk '{chunk.Id}' is larger than the configured limit of {this._options.MaxChunkBytes} bytes.");
            }
            if (chunk.DataOffset + chunk.DataLength > this._stream.Length) {
                throw new DjVuFormatException(
                    $"The chunk '{chunk.Id}' extends past the end of the stream.",
                    chunk.HeaderOffset);
            }

            this._stream.Position = chunk.DataOffset;
            byte[] data = new byte[(int)chunk.DataLength];
            StreamHelper.ReadExactly(this._stream, data, 0, data.Length);
            return data;
        }

        private void EnsureHeader() {
            if (this._header == null) {
                throw new InvalidOperationException("ReadHeader must be called before reading chunks.");
            }
        }

        private void ThrowIfDisposed() {
            if (this._disposed) {
                throw new ObjectDisposedException(nameof(DjVuReader));
            }
        }

        /// <summary>
        /// <para>Releases the resources used by the reader and optionally closes the source stream.</para>
        /// <para>Освобождает ресурсы, используемые средством чтения, и при необходимости закрывает исходный поток.</para>
        /// </summary>
        public void Dispose() {
            if (this._disposed) {
                return;
            }
            this._disposed = true;
            if (!this._options.LeaveOpen) {
                this._stream.Dispose();
            }
        }
    }
}

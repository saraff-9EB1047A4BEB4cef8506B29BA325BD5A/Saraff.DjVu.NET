// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Writes the IFF chunk structure of a DjVu document to a seekable stream.</para>
    /// <para>Записывает структуру чанков IFF документа DjVu в поток с поддержкой поиска.</para>
    /// </summary>
    public sealed class DjVuWriter : IDisposable {

        private sealed class FormFrame {

            public FormFrame(long formOffset, long dataOffset, bool isRoot) {
                this.FormOffset = formOffset;
                this.DataOffset = dataOffset;
                this.IsRoot = isRoot;
            }

            public long FormOffset { get; }

            public long DataOffset { get; }

            public bool IsRoot { get; }
        }

        private readonly Stream _stream;
        private readonly DjVuWriterOptions _options;
        private readonly Stack<FormFrame> _forms = new Stack<FormFrame>();
        private DjVuHeader? _rootHeader;
        private bool _disposed;

        private DjVuWriter(Stream stream, DjVuWriterOptions options) {
            if (stream == null) {
                throw new ArgumentNullException(nameof(stream));
            }
            if (options == null) {
                throw new ArgumentNullException(nameof(options));
            }
            if (!stream.CanWrite) {
                throw new ArgumentException("The stream must be writable.", nameof(stream));
            }
            if (!stream.CanSeek) {
                throw new ArgumentException("The stream must be seekable.", nameof(stream));
            }

            this._stream = stream;
            this._options = options;
        }

        /// <summary>
        /// <para>Creates a writer for the specified stream.</para>
        /// <para>Создает средство записи для указанного потока.</para>
        /// </summary>
        /// <param name="stream">
        /// <para>The writable and seekable target stream.</para>
        /// <para>Целевой поток, доступный для записи и поиска.</para>
        /// </param>
        /// <param name="options">
        /// <para>The writer options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры записи или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The created writer.</para>
        /// <para>Созданное средство записи.</para>
        /// </returns>
        public static DjVuWriter Create(Stream stream, DjVuWriterOptions? options = null) {
            return new DjVuWriter(stream, options ?? new DjVuWriterOptions());
        }

        /// <summary>
        /// <para>Gets the options used by the writer.</para>
        /// <para>Возвращает параметры, используемые средством записи.</para>
        /// </summary>
        public DjVuWriterOptions Options => this._options;

        /// <summary>
        /// <para>Writes the outermost FORM header of the document.</para>
        /// <para>Записывает заголовок внешнего чанка FORM документа.</para>
        /// </summary>
        /// <param name="formType">
        /// <para>The four-character form type, for example <c>DJVU</c> or <c>DJVM</c>.</para>
        /// <para>Четырехсимвольный тип формы, например <c>DJVU</c> или <c>DJVM</c>.</para>
        /// </param>
        /// <returns>
        /// <para>The header of the document being written.</para>
        /// <para>Заголовок записываемого документа.</para>
        /// </returns>
        public DjVuHeader WriteHeader(string formType) {
            this.ThrowIfDisposed();
            if (this._rootHeader != null) {
                throw new InvalidOperationException("The DjVu header has already been written.");
            }

            long start = this._stream.Position;
            if (this._options.WriteMagic) {
                StreamHelper.WriteFourCc(this._stream, DjVuChunkIds.Magic);
            }

            long dataOffset = this.OpenForm(formType, true);
            this._rootHeader = new DjVuHeader(
                start,
                this._options.WriteMagic,
                formType,
                0,
                dataOffset,
                -1);
            return this._rootHeader;
        }

        /// <summary>
        /// <para>Begins a nested FORM chunk.</para>
        /// <para>Начинает вложенный чанк FORM.</para>
        /// </summary>
        /// <param name="formType">
        /// <para>The four-character form type.</para>
        /// <para>Четырехсимвольный тип формы.</para>
        /// </param>
        public void BeginForm(string formType) {
            this.ThrowIfDisposed();
            this.EnsureHeader();
            this.EnsureOpenForm();
            this.OpenForm(formType, false);
        }

        /// <summary>
        /// <para>Writes a chunk with the specified identifier and payload.</para>
        /// <para>Записывает чанк с указанным идентификатором и данными.</para>
        /// </summary>
        /// <param name="id">
        /// <para>The four-character chunk identifier.</para>
        /// <para>Четырехсимвольный идентификатор чанка.</para>
        /// </param>
        /// <param name="data">
        /// <para>The chunk payload.</para>
        /// <para>Данные чанка.</para>
        /// </param>
        public void WriteChunk(string id, byte[] data) {
            this.ThrowIfDisposed();
            this.EnsureHeader();
            this.EnsureOpenForm();
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }
            if (string.Equals(id, DjVuChunkIds.Form, StringComparison.Ordinal)) {
                throw new ArgumentException("Use BeginForm to write a FORM chunk.", nameof(id));
            }
            if (this._options.MaxChunkBytes > 0 && data.LongLength > this._options.MaxChunkBytes) {
                throw new DjVuLimitExceededException(
                    $"The chunk '{id}' is larger than the configured limit of {this._options.MaxChunkBytes} bytes.");
            }
            if (data.LongLength > uint.MaxValue) {
                throw new DjVuLimitExceededException("The chunk is too large for the IFF length field.");
            }

            this.Align();
            StreamHelper.WriteFourCc(this._stream, id);
            BigEndian.WriteUInt32(this._stream, (uint)data.Length);
            this._stream.Write(data, 0, data.Length);
            if ((data.Length & 1) != 0) {
                this._stream.WriteByte(0);
            }
        }

        /// <summary>
        /// <para>Ends the most recently opened FORM chunk and updates its declared length.</para>
        /// <para>Завершает последний открытый чанк FORM и обновляет объявленную длину.</para>
        /// </summary>
        public void EndForm() {
            this.ThrowIfDisposed();
            if (this._forms.Count == 0) {
                throw new InvalidOperationException("There is no open FORM chunk.");
            }

            FormFrame frame = this._forms.Pop();
            long lengthLong = this._stream.Position - (frame.FormOffset + 8);
            if (lengthLong < 4) {
                throw new InvalidOperationException("The FORM chunk is too short.");
            }
            if (lengthLong > uint.MaxValue) {
                throw new DjVuLimitExceededException("The FORM chunk is too large for the IFF length field.");
            }

            long end = this._stream.Position;
            this._stream.Position = frame.FormOffset + 4;
            BigEndian.WriteUInt32(this._stream, (uint)lengthLong);
            this._stream.Position = end;

            if ((lengthLong & 1) != 0) {
                this._stream.WriteByte(0);
            }

            if (frame.IsRoot && this._rootHeader != null) {
                this._rootHeader.Length = (uint)lengthLong;
                this._rootHeader.EndOffset = this._stream.Position;
            }
        }

        /// <summary>
        /// <para>Ends all open FORM chunks and flushes the target stream.</para>
        /// <para>Завершает все открытые чанки FORM и сбрасывает данные в целевой поток.</para>
        /// </summary>
        public void Complete() {
            this.ThrowIfDisposed();
            while (this._forms.Count > 0) {
                this.EndForm();
            }
            this._stream.Flush();
        }

        /// <summary>
        /// <para>Flushes buffered data to the target stream.</para>
        /// <para>Сбрасывает буферизованные данные в целевой поток.</para>
        /// </summary>
        public void Flush() {
            this.ThrowIfDisposed();
            this._stream.Flush();
        }

        private long OpenForm(string formType, bool isRoot) {
            this.Align();
            long formOffset = this._stream.Position;
            StreamHelper.WriteFourCc(this._stream, DjVuChunkIds.Form);
            BigEndian.WriteUInt32(this._stream, 0);
            StreamHelper.WriteFourCc(this._stream, formType);
            long dataOffset = this._stream.Position;
            this._forms.Push(new FormFrame(formOffset, dataOffset, isRoot));
            return dataOffset;
        }

        private void Align() {
            if ((this._stream.Position & 1) != 0) {
                this._stream.WriteByte(0);
            }
        }

        private void EnsureHeader() {
            if (this._rootHeader == null) {
                throw new InvalidOperationException("WriteHeader must be called before writing chunks.");
            }
        }

        private void EnsureOpenForm() {
            if (this._forms.Count == 0) {
                throw new InvalidOperationException("There is no open FORM chunk.");
            }
        }

        private void ThrowIfDisposed() {
            if (this._disposed) {
                throw new ObjectDisposedException(nameof(DjVuWriter));
            }
        }

        /// <summary>
        /// <para>Completes the document, releases the resources used by the writer, and optionally closes the target stream.</para>
        /// <para>Завершает документ, освобождает ресурсы средства записи и при необходимости закрывает целевой поток.</para>
        /// </summary>
        public void Dispose() {
            if (this._disposed) {
                return;
            }
            try {
                while (this._forms.Count > 0) {
                    this.EndForm();
                }
                this._stream.Flush();
            } finally {
                this._disposed = true;
                if (!this._options.LeaveOpen) {
                    this._stream.Dispose();
                }
            }
        }
    }
}

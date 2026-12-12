// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Describes an IFF chunk found in a DjVu document.</para>
    /// <para>Описывает чанк IFF, обнаруженный в документе DjVu.</para>
    /// </summary>
    public sealed class DjVuChunk {

        internal DjVuChunk(
            string id,
            string? formType,
            uint length,
            long headerOffset,
            long dataOffset,
            long dataLength,
            long nextOffset,
            int depth) {

            this.Id = id;
            this.FormType = formType;
            this.Length = length;
            this.HeaderOffset = headerOffset;
            this.DataOffset = dataOffset;
            this.DataLength = dataLength;
            this.NextOffset = nextOffset;
            this.Depth = depth;
        }

        /// <summary>
        /// <para>Gets the four-character chunk identifier.</para>
        /// <para>Возвращает четырехсимвольный идентификатор чанка.</para>
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// <para>Gets the form type of a FORM chunk, or <see langword="null"/> for other chunks.</para>
        /// <para>Возвращает тип формы для чанка FORM или <see langword="null"/> для других чанков.</para>
        /// </summary>
        public string? FormType { get; }

        /// <summary>
        /// <para>Gets the length declared by the chunk header.</para>
        /// <para>Возвращает длину, объявленную в заголовке чанка.</para>
        /// </summary>
        public uint Length { get; }

        /// <summary>
        /// <para>Gets the offset of the chunk header in the stream.</para>
        /// <para>Возвращает смещение заголовка чанка в потоке.</para>
        /// </summary>
        public long HeaderOffset { get; }

        /// <summary>
        /// <para>Gets the offset of the chunk payload in the stream.</para>
        /// <para>Возвращает смещение данных чанка в потоке.</para>
        /// </summary>
        public long DataOffset { get; }

        /// <summary>
        /// <para>Gets the length of the chunk payload in bytes.</para>
        /// <para>Возвращает длину данных чанка в байтах.</para>
        /// </summary>
        public long DataLength { get; }

        /// <summary>
        /// <para>Gets the offset of the next chunk in the stream.</para>
        /// <para>Возвращает смещение следующего чанка в потоке.</para>
        /// </summary>
        public long NextOffset { get; }

        /// <summary>
        /// <para>Gets the nesting depth of the chunk.</para>
        /// <para>Возвращает глубину вложенности чанка.</para>
        /// </summary>
        public int Depth { get; }

        /// <summary>
        /// <para>Gets a value indicating whether the chunk is a FORM chunk.</para>
        /// <para>Возвращает значение, указывающее, является ли чанк чанком FORM.</para>
        /// </summary>
        public bool IsForm => string.Equals(this.Id, DjVuChunkIds.Form, StringComparison.Ordinal);
    }
}

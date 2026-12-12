// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System.Collections.Generic;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Represents a node in the hierarchical chunk tree of a DjVu document.</para>
    /// <para>Представляет узел иерархического дерева чанков документа DjVu.</para>
    /// </summary>
    public sealed class DjVuChunkNode {

        private readonly List<DjVuChunkNode> _children = new List<DjVuChunkNode>();

        internal DjVuChunkNode(DjVuChunk chunk) {
            this.Id = chunk.Id;
            this.FormType = chunk.FormType;
            this.Length = chunk.Length;
            this.HeaderOffset = chunk.HeaderOffset;
            this.DataOffset = chunk.DataOffset;
            this.DataLength = chunk.DataLength;
            this.NextOffset = chunk.NextOffset;
            this.Depth = chunk.Depth;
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
        public bool IsForm => string.Equals(this.Id, DjVuChunkIds.Form, System.StringComparison.Ordinal);

        /// <summary>
        /// <para>Gets the child chunks of a FORM chunk.</para>
        /// <para>Возвращает дочерние чанки чанка FORM.</para>
        /// </summary>
        public IReadOnlyList<DjVuChunkNode> Children => this._children;

        internal void AddChild(DjVuChunkNode child) {
            this._children.Add(child);
        }
    }
}

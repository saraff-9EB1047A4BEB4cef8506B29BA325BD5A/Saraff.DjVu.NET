// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Describes the outermost FORM chunk of a DjVu document.</para>
    /// <para>Описывает внешний чанк FORM документа DjVu.</para>
    /// </summary>
    public sealed class DjVuHeader {

        internal DjVuHeader(
            long startOffset,
            bool hasMagic,
            string formType,
            uint length,
            long dataOffset,
            long endOffset) {

            this.StartOffset = startOffset;
            this.HasMagic = hasMagic;
            this.FormType = formType;
            this.Length = length;
            this.DataOffset = dataOffset;
            this.EndOffset = endOffset;
        }

        /// <summary>
        /// <para>Gets the stream offset at which the document starts.</para>
        /// <para>Возвращает смещение в потоке, с которого начинается документ.</para>
        /// </summary>
        public long StartOffset { get; }

        /// <summary>
        /// <para>Gets a value indicating whether the document starts with the DjVu magic signature.</para>
        /// <para>Возвращает значение, указывающее, начинается ли документ с сигнатуры DjVu.</para>
        /// </summary>
        public bool HasMagic { get; }

        /// <summary>
        /// <para>Gets the form type of the outermost FORM chunk.</para>
        /// <para>Возвращает тип формы внешнего чанка FORM.</para>
        /// </summary>
        public string FormType { get; }

        /// <summary>
        /// <para>Gets or sets the length declared by the outermost FORM chunk.</para>
        /// <para>Возвращает или задает длину, объявленную внешним чанком FORM.</para>
        /// </summary>
        public uint Length { get; internal set; }

        /// <summary>
        /// <para>Gets or sets the offset of the document payload in the stream.</para>
        /// <para>Возвращает или задает смещение данных документа в потоке.</para>
        /// </summary>
        public long DataOffset { get; internal set; }

        /// <summary>
        /// <para>Gets or sets the offset at which the document ends in the stream.</para>
        /// <para>Возвращает или задает смещение в потоке, на котором документ заканчивается.</para>
        /// </summary>
        public long EndOffset { get; internal set; }

        /// <summary>
        /// <para>Gets the kind of document represented by the form type.</para>
        /// <para>Возвращает вид документа, определяемый типом формы.</para>
        /// </summary>
        public DjVuDocumentType DocumentType {
            get {
                switch (this.FormType) {
                    case DjVuChunkIds.FormDjVu:
                        return DjVuDocumentType.SinglePage;
                    case DjVuChunkIds.FormDjVm:
                        return DjVuDocumentType.Bundled;
                    case DjVuChunkIds.FormThum:
                        return DjVuDocumentType.Thumbnail;
                    default:
                        return DjVuDocumentType.Unknown;
                }
            }
        }
    }
}

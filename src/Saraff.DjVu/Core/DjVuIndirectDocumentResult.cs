// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Represents the result of creating or editing an indirect DjVu document.</para>
    /// <para>Представляет результат создания или изменения косвенного документа DjVu.</para>
    /// </summary>
    public sealed class DjVuIndirectDocumentResult {

        internal DjVuIndirectDocumentResult(
            string documentPath,
            IReadOnlyList<string> associatedFiles) {

            this.DocumentPath = documentPath;
            this.AssociatedFiles = associatedFiles;
        }

        /// <summary>
        /// <para>Gets the full path to the main index document.</para>
        /// <para>Возвращает полный путь к основному индексному документу.</para>
        /// </summary>
        public string DocumentPath { get; }

        /// <summary>
        /// <para>Gets the paths to the page and shared component files that belong to the document.</para>
        /// <para>Возвращает пути к файлам страниц и общих компонентов, принадлежащих документу.</para>
        /// </summary>
        public IReadOnlyList<string> AssociatedFiles { get; }

        /// <summary>
        /// <para>Opens the resulting indirect document.</para>
        /// <para>Открывает полученный косвенный документ.</para>
        /// </summary>
        /// <returns>
        /// <para>The opened document.</para>
        /// <para>Открытый документ.</para>
        /// </returns>
        public DjVuDocument Open() {
            return DjVuDocument.Open(this.DocumentPath);
        }
    }
}

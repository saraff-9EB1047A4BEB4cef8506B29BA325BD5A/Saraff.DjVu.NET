// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Represents a page of a DjVu document.</para>
    /// <para>Представляет страницу документа DjVu.</para>
    /// </summary>
    public sealed class DjVuPage {

        private readonly DjVuDocument _document;

        internal DjVuPage(DjVuDocument document, int index, DjVuPageInfo info, DjVuPageType type) {
            this._document = document;
            this.Index = index;
            this.Info = info;
            this.Type = type;
        }

        /// <summary>
        /// <para>Gets the zero-based page index.</para>
        /// <para>Возвращает отсчитываемый от нуля индекс страницы.</para>
        /// </summary>
        public int Index { get; }

        /// <summary>
        /// <para>Gets the page geometry and encoding information.</para>
        /// <para>Возвращает сведения о геометрии и кодировании страницы.</para>
        /// </summary>
        public DjVuPageInfo Info { get; }

        /// <summary>
        /// <para>Gets the encoding type of the page.</para>
        /// <para>Возвращает тип кодирования страницы.</para>
        /// </summary>
        public DjVuPageType Type { get; }

        /// <summary>
        /// <para>Renders the page to a bitmap.</para>
        /// <para>Отображает страницу в растровое изображение.</para>
        /// </summary>
        /// <param name="options">
        /// <para>The render options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры отображения или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The rendered bitmap.</para>
        /// <para>Отображенное растровое изображение.</para>
        /// </returns>
        public DjVuBitmap Render(DjVuRenderOptions? options = null) {
            return this._document.RenderPage(this.Index, options ?? new DjVuRenderOptions());
        }
    }
}

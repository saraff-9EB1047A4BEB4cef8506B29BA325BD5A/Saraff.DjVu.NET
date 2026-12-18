// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Describes the stage of a DjVu to TIFF conversion reported through progress.</para>
    /// <para>Описывает этап преобразования DjVu в TIFF, передаваемый через прогресс.</para>
    /// </summary>
    public enum DjVuToTiffStage {
        /// <summary>
        /// <para>A page is being rendered.</para>
        /// <para>Страница отрисовывается.</para>
        /// </summary>
        Rendering,

        /// <summary>
        /// <para>A rendered page is being written to TIFF.</para>
        /// <para>Отрисованная страница записывается в TIFF.</para>
        /// </summary>
        Writing,

        /// <summary>
        /// <para>A page has been written.</para>
        /// <para>Страница записана.</para>
        /// </summary>
        Completed,
    }

    /// <summary>
    /// <para>Describes progress of a DjVu to TIFF conversion.</para>
    /// <para>Описывает ход преобразования DjVu в TIFF.</para>
    /// </summary>
    public readonly struct DjVuToTiffProgress {

        /// <summary>
        /// <para>Initializes a new progress value.</para>
        /// <para>Инициализирует новое значение прогресса.</para>
        /// </summary>
        public DjVuToTiffProgress(
            int sourcePageIndex,
            int outputPageIndex,
            int outputPageCount,
            DjVuToTiffStage stage) {

            this.SourcePageIndex = sourcePageIndex;
            this.OutputPageIndex = outputPageIndex;
            this.OutputPageCount = outputPageCount;
            this.Stage = stage;
        }

        /// <summary>
        /// <para>Gets the zero-based index of the source DjVu page.</para>
        /// <para>Возвращает отсчитываемый от нуля индекс исходной страницы DjVu.</para>
        /// </summary>
        public int SourcePageIndex { get; }

        /// <summary>
        /// <para>Gets the zero-based index of the page in the TIFF output.</para>
        /// <para>Возвращает отсчитываемый от нуля индекс страницы в выходном TIFF.</para>
        /// </summary>
        public int OutputPageIndex { get; }

        /// <summary>
        /// <para>Gets the total number of pages in the TIFF output.</para>
        /// <para>Возвращает общее число страниц в выходном TIFF.</para>
        /// </summary>
        public int OutputPageCount { get; }

        /// <summary>
        /// <para>Gets the conversion stage.</para>
        /// <para>Возвращает этап преобразования.</para>
        /// </summary>
        public DjVuToTiffStage Stage { get; }
    }
}

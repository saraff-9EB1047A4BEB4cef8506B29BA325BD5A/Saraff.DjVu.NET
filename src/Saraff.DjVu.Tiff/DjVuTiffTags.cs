// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Represents the direct TIFF tag equivalents of DjVu metadata.</para>
    /// <para>Представляет прямые аналоги тегов TIFF для метаданных DjVu.</para>
    /// </summary>
    public sealed class DjVuTiffTags {

        private static readonly string[] DateTimeFormats = {
            "yyyy:MM:dd HH:mm:ss",
            "yyyyMMddHHmmss",
            "yyyyMMdd",
            "yyyy-MM-dd'T'HH:mm:ss",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd"
        };

        /// <summary>
        /// <para>Gets or sets the value of the TIFF DocumentName tag.</para>
        /// <para>Возвращает или задает значение тега TIFF DocumentName.</para>
        /// </summary>
        public string? DocumentName { get; set; }

        /// <summary>
        /// <para>Gets or sets the value of the TIFF ImageDescription tag.</para>
        /// <para>Возвращает или задает значение тега TIFF ImageDescription.</para>
        /// </summary>
        public string? ImageDescription { get; set; }

        /// <summary>
        /// <para>Gets or sets the value of the TIFF Artist tag.</para>
        /// <para>Возвращает или задает значение тега TIFF Artist.</para>
        /// </summary>
        public string? Artist { get; set; }

        /// <summary>
        /// <para>Gets or sets the value of the TIFF Software tag.</para>
        /// <para>Возвращает или задает значение тега TIFF Software.</para>
        /// </summary>
        public string? Software { get; set; }

        /// <summary>
        /// <para>Gets or sets the value of the TIFF DateTime tag. The value is normalized by <see cref="FromMetadata"/>.</para>
        /// <para>Возвращает или задает значение тега TIFF DateTime. Значение нормализуется методом <see cref="FromMetadata"/>.</para>
        /// </summary>
        public string? DateTime { get; set; }

        /// <summary>
        /// <para>Creates TIFF tag values from raw DjVu metadata.</para>
        /// <para>Создает значения тегов TIFF из необработанных метаданных DjVu.</para>
        /// </summary>
        /// <param name="metadata">
        /// <para>The raw metadata, or <see langword="null"/> to return <see langword="null"/>.</para>
        /// <para>Необработанные метаданные или <see langword="null"/> для возврата <see langword="null"/>.</para>
        /// </param>
        /// <returns>
        /// <para>The TIFF tag values, or <see langword="null"/> when no direct equivalent exists.</para>
        /// <para>Значения тегов TIFF или <see langword="null"/>, если прямых аналогов нет.</para>
        /// </returns>
        public static DjVuTiffTags? FromMetadata(IReadOnlyDictionary<string, string>? metadata) {
            if (metadata == null || metadata.Count == 0) {
                return null;
            }

            var tags = new DjVuTiffTags();
            if (TryGet(metadata, "title", out string? value)) {
                tags.DocumentName = value;
            }
            if (TryGet(metadata, "subject", out value) || TryGet(metadata, "description", out value)) {
                tags.ImageDescription = value;
            }
            if (TryGet(metadata, "author", out value) || TryGet(metadata, "creator", out value)) {
                tags.Artist = value;
            }
            if (TryGet(metadata, "producer", out value)) {
                tags.Software = value;
            }
            if (TryGet(metadata, "creationdate", out value)
                || TryGet(metadata, "moddate", out value)
                || TryGet(metadata, "date", out value)) {
                tags.DateTime = FormatDateTime(value);
            }

            return tags.HasValue ? tags : null;
        }

        internal static string? FormatDateTime(string? value) {
            if (string.IsNullOrWhiteSpace(value)) {
                return null;
            }

            string text = value!.Trim();
            if (System.DateTime.TryParseExact(
                    text,
                    DateTimeFormats,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.RoundtripKind,
                    out System.DateTime date)
                || System.DateTime.TryParse(
                    text,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.RoundtripKind,
                    out date)) {
                return date.ToString("yyyy:MM:dd HH:mm:ss", CultureInfo.InvariantCulture);
            }
            return null;
        }

        internal bool HasValue => !string.IsNullOrWhiteSpace(this.DocumentName)
            || !string.IsNullOrWhiteSpace(this.ImageDescription)
            || !string.IsNullOrWhiteSpace(this.Artist)
            || !string.IsNullOrWhiteSpace(this.Software)
            || !string.IsNullOrWhiteSpace(this.DateTime);

        private static bool TryGet(
            IReadOnlyDictionary<string, string> metadata,
            string key,
            out string? value) {

            if (metadata.TryGetValue(key, out string? text) && !string.IsNullOrWhiteSpace(text)) {
                value = text;
                return true;
            }
            value = null;
            return false;
        }
    }
}

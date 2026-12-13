// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Represents the versioned JSON sidecar that preserves DjVu data which has no direct TIFF equivalent.</para>
    /// <para>Представляет версионированный JSON sidecar, сохраняющий данные DjVu без прямого аналога в TIFF.</para>
    /// </summary>
    public sealed class DjVuTiffSidecar {

        /// <summary>
        /// <para>The schema identifier written to every sidecar file.</para>
        /// <para>Идентификатор схемы, записываемый в каждый sidecar-файл.</para>
        /// </summary>
        public const string SchemaId = "saraff.djvu.tiff.metadata";

        /// <summary>
        /// <para>The current sidecar schema version.</para>
        /// <para>Текущая версия схемы sidecar.</para>
        /// </summary>
        public const int CurrentVersion = 1;

        /// <summary>
        /// <para>Gets or sets the sidecar schema identifier.</para>
        /// <para>Возвращает или задает идентификатор схемы sidecar.</para>
        /// </summary>
        public string Schema { get; set; } = SchemaId;

        /// <summary>
        /// <para>Gets or sets the sidecar schema version.</para>
        /// <para>Возвращает или задает версию схемы sidecar.</para>
        /// </summary>
        public int Version { get; set; } = CurrentVersion;

        /// <summary>
        /// <para>Gets or sets the optional information about the source document.</para>
        /// <para>Возвращает или задает необязательные сведения об исходном документе.</para>
        /// </summary>
        public DjVuTiffSourceInfo? Source { get; set; }

        /// <summary>
        /// <para>Gets or sets the raw document metadata.</para>
        /// <para>Возвращает или задает необработанные метаданные документа.</para>
        /// </summary>
        public Dictionary<string, string> DocumentMetadata { get; set; } = NewMetadata();

        /// <summary>
        /// <para>Gets or sets the serialized document outline, or <see langword="null"/> when there is none.</para>
        /// <para>Возвращает или задает сериализованную структуру документа или <see langword="null"/>, если ее нет.</para>
        /// </summary>
        public string? Outline { get; set; }

        /// <summary>
        /// <para>Gets or sets the per-page DjVu data.</para>
        /// <para>Возвращает или задает постраничные данные DjVu.</para>
        /// </summary>
        public List<DjVuTiffPageMetadata> Pages { get; set; } = new List<DjVuTiffPageMetadata>();

        /// <summary>
        /// <para>Gets or sets the optional references to shared or INCL components.</para>
        /// <para>Возвращает или задает необязательные ссылки на общие компоненты или компоненты INCL.</para>
        /// </summary>
        public DjVuTiffSharedReferences? Shared { get; set; }

        internal static Dictionary<string, string> NewMetadata() {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }

    /// <summary>
    /// <para>Describes the source of a sidecar file.</para>
    /// <para>Описывает источник sidecar-файла.</para>
    /// </summary>
    public sealed class DjVuTiffSourceInfo {

        /// <summary>
        /// <para>Gets or sets the source format, for example <c>djvu</c> or <c>tiff</c>.</para>
        /// <para>Возвращает или задает формат источника, например <c>djvu</c> или <c>tiff</c>.</para>
        /// </summary>
        public string? Format { get; set; }

        /// <summary>
        /// <para>Gets or sets the source file name, or <see langword="null"/> when unknown.</para>
        /// <para>Возвращает или задает имя исходного файла или <see langword="null"/>, если оно неизвестно.</para>
        /// </summary>
        public string? FileName { get; set; }

        /// <summary>
        /// <para>Gets or sets the DjVu document type, or <see langword="null"/> when not applicable.</para>
        /// <para>Возвращает или задает тип документа DjVu или <see langword="null"/>, если он неприменим.</para>
        /// </summary>
        public string? DocumentType { get; set; }

        /// <summary>
        /// <para>Gets or sets the application that produced the sidecar.</para>
        /// <para>Возвращает или задает приложение, создавшее sidecar.</para>
        /// </summary>
        public string? Application { get; set; }
    }

    /// <summary>
    /// <para>Represents the preserved DjVu data of a single page.</para>
    /// <para>Представляет сохраненные данные DjVu одной страницы.</para>
    /// </summary>
    public sealed class DjVuTiffPageMetadata {

        /// <summary>
        /// <para>Gets or sets the zero-based output page index.</para>
        /// <para>Возвращает или задает отсчитываемый от нуля индекс выходной страницы.</para>
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// <para>Gets or sets the optional page label.</para>
        /// <para>Возвращает или задает необязательную метку страницы.</para>
        /// </summary>
        public string? Label { get; set; }

        /// <summary>
        /// <para>Gets or sets the raw page metadata.</para>
        /// <para>Возвращает или задает необработанные метаданные страницы.</para>
        /// </summary>
        public Dictionary<string, string> Metadata { get; set; } = DjVuTiffSidecar.NewMetadata();

        /// <summary>
        /// <para>Gets or sets the serialized DjVu text layer, or <see langword="null"/> when the page has none.</para>
        /// <para>Возвращает или задает сериализованный текстовый слой DjVu или <see langword="null"/>, если его нет.</para>
        /// </summary>
        public string? Text { get; set; }

        /// <summary>
        /// <para>Gets or sets the serialized DjVu annotations, or <see langword="null"/> when the page has none.</para>
        /// <para>Возвращает или задает сериализованные аннотации DjVu или <see langword="null"/>, если их нет.</para>
        /// </summary>
        public string? Annotations { get; set; }
    }

    /// <summary>
    /// <para>Describes shared and INCL references without embedding binary payloads.</para>
    /// <para>Описывает общие ссылки и ссылки INCL без встраивания двоичных данных.</para>
    /// </summary>
    public sealed class DjVuTiffSharedReferences {

        /// <summary>
        /// <para>Gets or sets the chunk identifiers of shared components.</para>
        /// <para>Возвращает или задает идентификаторы чанков общих компонентов.</para>
        /// </summary>
        public List<string>? Chunks { get; set; }

        /// <summary>
        /// <para>Gets or sets the file names referenced by INCL chunks.</para>
        /// <para>Возвращает или задает имена файлов, на которые ссылаются чанки INCL.</para>
        /// </summary>
        public List<string>? Includes { get; set; }
    }
}

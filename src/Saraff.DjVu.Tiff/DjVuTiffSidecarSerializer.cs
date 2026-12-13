// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Serializes and deserializes <see cref="DjVuTiffSidecar"/> instances as JSON.</para>
    /// <para>Сериализует и десериализует экземпляры <see cref="DjVuTiffSidecar"/> в формат JSON.</para>
    /// </summary>
    public static class DjVuTiffSidecarSerializer {

        private static readonly UTF8Encoding Utf8WithoutBom = new UTF8Encoding(false);
        private static readonly JsonSerializerOptions CompactOptions = CreateOptions(false);
        private static readonly JsonSerializerOptions IndentedOptions = CreateOptions(true);
        private const int MaxSidecarBytes = 16 * 1024 * 1024;

        /// <summary>
        /// <para>Serializes a sidecar to JSON.</para>
        /// <para>Сериализует sidecar в JSON.</para>
        /// </summary>
        /// <param name="sidecar">
        /// <para>The sidecar to serialize.</para>
        /// <para>Сериализуемый sidecar.</para>
        /// </param>
        /// <param name="indented">
        /// <para><see langword="true"/> to produce indented JSON; otherwise compact JSON.</para>
        /// <para><see langword="true"/> для форматированного JSON; иначе компактный JSON.</para>
        /// </param>
        /// <returns>
        /// <para>The serialized JSON text.</para>
        /// <para>Сериализованный текст JSON.</para>
        /// </returns>
        public static string Serialize(DjVuTiffSidecar sidecar, bool indented = false) {
            if (sidecar == null) {
                throw new ArgumentNullException(nameof(sidecar));
            }
            Normalize(sidecar);
            Validate(sidecar);
            return JsonSerializer.Serialize(sidecar, indented ? IndentedOptions : CompactOptions);
        }

        /// <summary>
        /// <para>Deserializes and validates a sidecar from JSON.</para>
        /// <para>Десериализует и проверяет sidecar из JSON.</para>
        /// </summary>
        /// <param name="json">
        /// <para>The JSON text.</para>
        /// <para>Текст JSON.</para>
        /// </param>
        /// <returns>
        /// <para>The deserialized sidecar.</para>
        /// <para>Десериализованный sidecar.</para>
        /// </returns>
        public static DjVuTiffSidecar Deserialize(string json) {
            if (json == null) {
                throw new ArgumentNullException(nameof(json));
            }
            if (json.Length > MaxSidecarBytes) {
                throw new DjVuTiffSidecarException(
                    $"The DjVu/TIFF sidecar exceeds the maximum size of {MaxSidecarBytes} bytes.");
            }
            if (string.IsNullOrWhiteSpace(json)) {
                throw new DjVuTiffSidecarException("The DjVu/TIFF sidecar is empty.");
            }

            DjVuTiffSidecar? sidecar;
            try {
                sidecar = JsonSerializer.Deserialize<DjVuTiffSidecar>(json, CompactOptions);
            } catch (JsonException exception) {
                throw new DjVuTiffSidecarException("The DjVu/TIFF sidecar is not valid JSON.", exception);
            }
            if (sidecar == null) {
                throw new DjVuTiffSidecarException("The DjVu/TIFF sidecar is empty.");
            }

            Normalize(sidecar);
            Validate(sidecar);
            return sidecar;
        }

        /// <summary>
        /// <para>Reads and validates a sidecar file.</para>
        /// <para>Читает и проверяет sidecar-файл.</para>
        /// </summary>
        /// <param name="path">
        /// <para>The sidecar file path.</para>
        /// <para>Путь к sidecar-файлу.</para>
        /// </param>
        /// <returns>
        /// <para>The deserialized sidecar.</para>
        /// <para>Десериализованный sidecar.</para>
        /// </returns>
        public static DjVuTiffSidecar ReadFile(string path) {
            if (path == null) {
                throw new ArgumentNullException(nameof(path));
            }
            try {
                var info = new FileInfo(path);
                if (info.Length > MaxSidecarBytes) {
                    throw new DjVuTiffSidecarException(
                        $"The DjVu/TIFF sidecar '{path}' exceeds the maximum size of {MaxSidecarBytes} bytes.");
                }
                return Deserialize(File.ReadAllText(path, Encoding.UTF8));
            } catch (DjVuTiffSidecarException) {
                throw;
            } catch (Exception exception) when (IsFileException(exception)) {
                throw new DjVuTiffSidecarException(
                    $"The DjVu/TIFF sidecar '{path}' could not be read.",
                    exception);
            }
        }

        /// <summary>
        /// <para>Serializes and writes a sidecar file.</para>
        /// <para>Сериализует и записывает sidecar-файл.</para>
        /// </summary>
        /// <param name="path">
        /// <para>The sidecar file path.</para>
        /// <para>Путь к sidecar-файлу.</para>
        /// </param>
        /// <param name="sidecar">
        /// <para>The sidecar to write.</para>
        /// <para>Записываемый sidecar.</para>
        /// </param>
        /// <param name="indented">
        /// <para><see langword="true"/> to produce indented JSON; otherwise compact JSON.</para>
        /// <para><see langword="true"/> для форматированного JSON; иначе компактный JSON.</para>
        /// </param>
        public static void WriteFile(string path, DjVuTiffSidecar sidecar, bool indented = false) {
            if (path == null) {
                throw new ArgumentNullException(nameof(path));
            }
            if (sidecar == null) {
                throw new ArgumentNullException(nameof(sidecar));
            }

            string json = Serialize(sidecar, indented);
            string? temporaryPath = null;
            try {
                string fullPath = Path.GetFullPath(path);
                string directory = Path.GetDirectoryName(fullPath) ?? Directory.GetCurrentDirectory();
                temporaryPath = Path.Combine(
                    directory,
                    "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllText(temporaryPath, json, Utf8WithoutBom);
                if (File.Exists(fullPath)) {
                    File.Replace(temporaryPath, fullPath, null);
                } else {
                    File.Move(temporaryPath, fullPath);
                }
            } catch (Exception exception) {
                if (temporaryPath != null) {
                    TryDeleteFile(temporaryPath);
                }
                if (IsFileException(exception)) {
                    throw new DjVuTiffSidecarException(
                        $"The DjVu/TIFF sidecar '{path}' could not be written.",
                        exception);
                }
                throw;
            }
        }

        private static JsonSerializerOptions CreateOptions(bool indented) {
            return new JsonSerializerOptions {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true,
                WriteIndented = indented,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
        }

        private static void Normalize(DjVuTiffSidecar sidecar) {
            if (sidecar.DocumentMetadata == null) {
                sidecar.DocumentMetadata = DjVuTiffSidecar.NewMetadata();
            }
            if (sidecar.Pages == null) {
                sidecar.Pages = new System.Collections.Generic.List<DjVuTiffPageMetadata>();
            }
            for (int i = 0; i < sidecar.Pages.Count; i++) {
                DjVuTiffPageMetadata? page = sidecar.Pages[i];
                if (page == null) {
                    page = new DjVuTiffPageMetadata { Index = i };
                    sidecar.Pages[i] = page;
                }
                if (page.Metadata == null) {
                    page.Metadata = DjVuTiffSidecar.NewMetadata();
                }
            }
            if (sidecar.Shared != null) {
                if (sidecar.Shared.Chunks == null) {
                    sidecar.Shared.Chunks = new System.Collections.Generic.List<string>();
                }
                if (sidecar.Shared.Includes == null) {
                    sidecar.Shared.Includes = new System.Collections.Generic.List<string>();
                }
            }
        }

        private static void Validate(DjVuTiffSidecar sidecar) {
            if (!string.Equals(sidecar.Schema, DjVuTiffSidecar.SchemaId, StringComparison.Ordinal)) {
                throw new DjVuTiffSidecarException(
                    $"Unsupported sidecar schema '{sidecar.Schema}'. "
                    + $"The supported schema is '{DjVuTiffSidecar.SchemaId}'.");
            }
            if (sidecar.Version != DjVuTiffSidecar.CurrentVersion) {
                throw new DjVuTiffSidecarException(
                    $"Unsupported sidecar version {sidecar.Version}. "
                    + $"Only version {DjVuTiffSidecar.CurrentVersion} is supported.");
            }
        }

        private static void TryDeleteFile(string path) {
            try {
                File.Delete(path);
            } catch (IOException) {
            } catch (UnauthorizedAccessException) {
            }
        }

        private static bool IsFileException(Exception exception) {
            return exception is IOException
                || exception is UnauthorizedAccessException
                || exception is ArgumentException
                || exception is NotSupportedException;
        }
    }
}

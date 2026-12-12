// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;

namespace Saraff.DjVu.Cli {

    /// <summary>
    /// <para>Provides options for locating and invoking the DjVuLibre command-line tools.</para>
    /// <para>Предоставляет параметры поиска и запуска средств командной строки DjVuLibre.</para>
    /// </summary>
    public sealed class DjVuCliOptions {

        /// <summary>
        /// <para>Gets or sets the directory that contains the DjVuLibre tools.</para>
        /// <para>Возвращает или задает каталог, содержащий средства DjVuLibre.</para>
        /// </summary>
        public string? ToolDirectory { get; set; }

        /// <summary>
        /// <para>Gets or sets the directory used for temporary files.</para>
        /// <para>Возвращает или задает каталог для временных файлов.</para>
        /// </summary>
        public string? TempDirectory { get; set; }

        /// <summary>
        /// <para>Gets or sets the file name of the <c>cjb2</c> tool.</para>
        /// <para>Возвращает или задает имя файла средства <c>cjb2</c>.</para>
        /// </summary>
        public string Cjb2FileName { get; set; } = "cjb2";

        /// <summary>
        /// <para>Gets or sets the file name of the <c>c44</c> tool.</para>
        /// <para>Возвращает или задает имя файла средства <c>c44</c>.</para>
        /// </summary>
        public string C44FileName { get; set; } = "c44";

        /// <summary>
        /// <para>Gets or sets the file name of the <c>cpaldjvu</c> tool.</para>
        /// <para>Возвращает или задает имя файла средства <c>cpaldjvu</c>.</para>
        /// </summary>
        public string CpaldjvuFileName { get; set; } = "cpaldjvu";

        /// <summary>
        /// <para>Gets or sets the file name of the <c>djvumake</c> tool.</para>
        /// <para>Возвращает или задает имя файла средства <c>djvumake</c>.</para>
        /// </summary>
        public string DjvuMakeFileName { get; set; } = "djvumake";

        /// <summary>
        /// <para>Gets or sets the file name of the <c>djvused</c> tool.</para>
        /// <para>Возвращает или задает имя файла средства <c>djvused</c>.</para>
        /// </summary>
        public string DjvuUsedFileName { get; set; } = "djvused";

        /// <summary>
        /// <para>Gets or sets the file name of the <c>djvm</c> tool.</para>
        /// <para>Возвращает или задает имя файла средства <c>djvm</c>.</para>
        /// </summary>
        public string DjvmFileName { get; set; } = "djvm";

        /// <summary>
        /// <para>Gets or sets the file name of the <c>ddjvu</c> tool.</para>
        /// <para>Возвращает или задает имя файла средства <c>ddjvu</c>.</para>
        /// </summary>
        public string DdjvuFileName { get; set; } = "ddjvu";

        /// <summary>
        /// <para>Gets or sets the timeout for command-line operations.</para>
        /// <para>Возвращает или задает время ожидания операций командной строки.</para>
        /// </summary>
        public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);

        /// <summary>
        /// <para>Resolves the full path of a DjVuLibre tool.</para>
        /// <para>Определяет полный путь к средству DjVuLibre.</para>
        /// </summary>
        /// <param name="fileName">
        /// <para>The tool file name without a directory.</para>
        /// <para>Имя файла средства без каталога.</para>
        /// </param>
        /// <returns>
        /// <para>The full path to the tool, or <see langword="null"/> when the tool cannot be found.</para>
        /// <para>Полный путь к средству или <see langword="null"/>, если средство не найдено.</para>
        /// </returns>
        public string? ResolveTool(string fileName) {
            if (string.IsNullOrEmpty(fileName)) {
                throw new ArgumentException("A tool file name is required.", nameof(fileName));
            }

            string? toolDirectory = this.ToolDirectory;
            if (string.IsNullOrEmpty(toolDirectory)) {
                toolDirectory = Environment.GetEnvironmentVariable("SARAFF_DJVU_TOOL_DIR");
            }
            if (!string.IsNullOrEmpty(toolDirectory)) {
                foreach (string candidateName in GetCandidateNames(fileName)) {
                    string candidate = Path.Combine(toolDirectory!, candidateName);
                    if (File.Exists(candidate)) {
                        return candidate;
                    }
                }
            }

            string? path = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(path)) {
                foreach (string directory in path!.Split(Path.PathSeparator)) {
                    if (string.IsNullOrEmpty(directory)) {
                        continue;
                    }
                    foreach (string candidateName in GetCandidateNames(fileName)) {
                        string candidate = Path.Combine(directory, candidateName);
                        if (File.Exists(candidate)) {
                            return candidate;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// <para>Resolves the full path of the <c>cjb2</c> tool.</para>
        /// <para>Определяет полный путь к средству <c>cjb2</c>.</para>
        /// </summary>
        /// <returns>
        /// <para>The full path to the tool, or <see langword="null"/> when it cannot be found.</para>
        /// <para>Полный путь к средству или <see langword="null"/>, если оно не найдено.</para>
        /// </returns>
        public string? ResolveCjb2() => this.ResolveTool(this.Cjb2FileName);

        /// <summary>
        /// <para>Resolves the full path of the <c>c44</c> tool.</para>
        /// <para>Определяет полный путь к средству <c>c44</c>.</para>
        /// </summary>
        /// <returns>
        /// <para>The full path to the tool, or <see langword="null"/> when it cannot be found.</para>
        /// <para>Полный путь к средству или <see langword="null"/>, если оно не найдено.</para>
        /// </returns>
        public string? ResolveC44() => this.ResolveTool(this.C44FileName);

        /// <summary>
        /// <para>Resolves the full path of the <c>cpaldjvu</c> tool.</para>
        /// <para>Определяет полный путь к средству <c>cpaldjvu</c>.</para>
        /// </summary>
        /// <returns>
        /// <para>The full path to the tool, or <see langword="null"/> when it cannot be found.</para>
        /// <para>Полный путь к средству или <see langword="null"/>, если оно не найдено.</para>
        /// </returns>
        public string? ResolveCpaldjvu() => this.ResolveTool(this.CpaldjvuFileName);

        /// <summary>
        /// <para>Resolves the full path of the <c>djvumake</c> tool.</para>
        /// <para>Определяет полный путь к средству <c>djvumake</c>.</para>
        /// </summary>
        /// <returns>
        /// <para>The full path to the tool, or <see langword="null"/> when it cannot be found.</para>
        /// <para>Полный путь к средству или <see langword="null"/>, если оно не найдено.</para>
        /// </returns>
        public string? ResolveDjvuMake() => this.ResolveTool(this.DjvuMakeFileName);

        /// <summary>
        /// <para>Resolves the full path of the <c>djvused</c> tool.</para>
        /// <para>Определяет полный путь к средству <c>djvused</c>.</para>
        /// </summary>
        /// <returns>
        /// <para>The full path to the tool, or <see langword="null"/> when it cannot be found.</para>
        /// <para>Полный путь к средству или <see langword="null"/>, если оно не найдено.</para>
        /// </returns>
        public string? ResolveDjvuUsed() => this.ResolveTool(this.DjvuUsedFileName);

        /// <summary>
        /// <para>Resolves the full path of the <c>djvm</c> tool.</para>
        /// <para>Определяет полный путь к средству <c>djvm</c>.</para>
        /// </summary>
        /// <returns>
        /// <para>The full path to the tool, or <see langword="null"/> when it cannot be found.</para>
        /// <para>Полный путь к средству или <see langword="null"/>, если оно не найдено.</para>
        /// </returns>
        public string? ResolveDjvm() => this.ResolveTool(this.DjvmFileName);

        /// <summary>
        /// <para>Resolves the full path of the <c>ddjvu</c> tool.</para>
        /// <para>Определяет полный путь к средству <c>ddjvu</c>.</para>
        /// </summary>
        /// <returns>
        /// <para>The full path to the tool, or <see langword="null"/> when it cannot be found.</para>
        /// <para>Полный путь к средству или <see langword="null"/>, если оно не найдено.</para>
        /// </returns>
        public string? ResolveDdjvu() => this.ResolveTool(this.DdjvuFileName);

        private static IEnumerable<string> GetCandidateNames(string fileName) {
            yield return fileName;
            if (Path.DirectorySeparatorChar == '\\'
                && string.IsNullOrEmpty(Path.GetExtension(fileName))) {
                yield return fileName + ".exe";
            }
        }
    }
}

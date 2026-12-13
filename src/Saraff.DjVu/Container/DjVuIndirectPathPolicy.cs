// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Saraff.DjVu.Native;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Validates indirect DjVu documents and their external component paths before they are opened.</para>
    /// <para>Проверяет косвенные документы DjVu и пути их внешних компонентов до открытия.</para>
    /// </summary>
    public static class DjVuIndirectPathPolicy {

        private const int MaxIncludeNameBytes = 64 * 1024;

        private static readonly string[] ReservedNames = {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        private static readonly bool IsWindows = Path.DirectorySeparatorChar == '\\';
        private static readonly StringComparison PathComparison =
            IsWindows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        private static readonly StringComparer PathComparer =
            IsWindows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        /// <summary>
        /// <para>Validates an indirect DjVu index file and all of its reachable components.</para>
        /// <para>Проверяет индексный файл косвенного документа DjVu и все его достижимые компоненты.</para>
        /// </summary>
        /// <param name="fileName">
        /// <para>The path to the indirect document index file.</para>
        /// <para>Путь к индексному файлу косвенного документа.</para>
        /// </param>
        /// <param name="options">
        /// <para>The reader options that define the allowed root and limits, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры чтения, задающие разрешенный корень и ограничения, или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The canonical path of the index file.</para>
        /// <para>Канонический путь индексного файла.</para>
        /// </returns>
        public static string ValidateIndirectDocument(string fileName, DjVuReaderOptions? options = null) {
            return ValidateIndirectDocumentCore(fileName, options ?? new DjVuReaderOptions(), false);
        }

        internal static string ValidateIndirectDocument(
            string fileName,
            DjVuReaderOptions options,
            bool knownIndirect) {

            return ValidateIndirectDocumentCore(fileName, options, knownIndirect);
        }

        /// <summary>
        /// <para>Validates a relative component file name.</para>
        /// <para>Проверяет относительное имя файла компонента.</para>
        /// </summary>
        /// <param name="name">
        /// <para>The relative file name to validate.</para>
        /// <para>Проверяемое относительное имя файла.</para>
        /// </param>
        public static void ValidateRelativeName(string name) {
            if (string.IsNullOrWhiteSpace(name)) {
                throw new ArgumentException("The file name is empty.", nameof(name));
            }
            if (string.Equals(name, ".", StringComparison.Ordinal)
                || string.Equals(name, "..", StringComparison.Ordinal)) {
                throw new ArgumentException("The file name must not be a relative path.", nameof(name));
            }
            if (Path.IsPathRooted(name)
                || name.IndexOf('/') >= 0
                || name.IndexOf('\\') >= 0
                || name.IndexOf(':') >= 0
                || name.IndexOfAny(new[] { '<', '>', '"', '|', '?', '*' }) >= 0) {
                throw new ArgumentException(
                    "The file name must not contain a path, volume, or stream separator.",
                    nameof(name));
            }
            if (name.EndsWith(".", StringComparison.Ordinal)
                || name.EndsWith(" ", StringComparison.Ordinal)) {
                throw new ArgumentException("The file name must not end with a dot or space.", nameof(name));
            }
            foreach (char character in name) {
                if (char.IsControl(character)) {
                    throw new ArgumentException("The file name must not contain control characters.", nameof(name));
                }
            }

            string baseName = name;
            int dot = baseName.IndexOf('.');
            if (dot >= 0) {
                baseName = baseName.Substring(0, dot);
            }
            baseName = baseName.TrimEnd(' ', '.');
            for (int i = 0; i < ReservedNames.Length; i++) {
                if (string.Equals(baseName, ReservedNames[i], StringComparison.OrdinalIgnoreCase)) {
                    throw new ArgumentException("The file name is reserved by the operating system.", nameof(name));
                }
            }
        }

        /// <summary>
        /// <para>Resolves a relative component name inside the specified root directory.</para>
        /// <para>Разрешает относительное имя компонента внутри указанного корневого каталога.</para>
        /// </summary>
        /// <param name="rootDirectory">
        /// <para>The allowed root directory.</para>
        /// <para>Разрешенный корневой каталог.</para>
        /// </param>
        /// <param name="name">
        /// <para>The relative component file name.</para>
        /// <para>Относительное имя файла компонента.</para>
        /// </param>
        /// <returns>
        /// <para>The canonical component path.</para>
        /// <para>Канонический путь компонента.</para>
        /// </returns>
        public static string ResolveWithin(string rootDirectory, string name) {
            if (rootDirectory == null) {
                throw new ArgumentNullException(nameof(rootDirectory));
            }
            ValidateRelativeName(name);
            string root = Path.GetFullPath(rootDirectory);
            string candidate = Path.GetFullPath(Path.Combine(root, name));
            if (!IsWithin(root, candidate)) {
                throw new ArgumentException("The file name escapes the root directory.", nameof(name));
            }
            return candidate;
        }

        private static string ValidateIndirectDocumentCore(
            string fileName,
            DjVuReaderOptions options,
            bool knownIndirect) {

            if (fileName == null) {
                throw new ArgumentNullException(nameof(fileName));
            }
            if (options == null) {
                throw new ArgumentNullException(nameof(options));
            }

            string index = Path.GetFullPath(fileName);
            if (!File.Exists(index)) {
                if (knownIndirect) {
                    throw new FileNotFoundException($"The indirect document '{index}' does not exist.", index);
                }
                return index;
            }

            IndexInspection inspection;
            if (knownIndirect) {
                inspection = InspectIndex(index, options);
            } else {
                try {
                    inspection = InspectIndex(index, options);
                } catch (DjVuFormatException) {
                    return index;
                }
                if (!inspection.IsIndirect) {
                    return index;
                }
            }

            string root = ResolveRoot(index, options.IndirectRoot);
            ValidateRoot(root, options.AllowReparsePoints);
            if (!IsWithin(root, index)) {
                throw new ArgumentException(
                    $"The indirect document '{index}' is outside the allowed root directory.",
                    nameof(fileName));
            }
            if (options.MaxIndirectFiles > 0
                && inspection.ComponentCount > options.MaxIndirectFiles) {
                throw new DjVuLimitExceededException(
                    $"The indirect document declares more than the configured limit of {options.MaxIndirectFiles} files.");
            }

            string documentDirectory = Path.GetDirectoryName(index) ?? Directory.GetCurrentDirectory();
            IReadOnlyList<DjVuDirmFileInfo> components = DecodeComponents(inspection, index);
            if (components.Count != inspection.ComponentCount) {
                throw new DjVuFormatException(
                    $"The DIRM chunk of '{index}' declares {inspection.ComponentCount} components but contains {components.Count}.");
            }

            var files = new List<string>();
            var fileSet = new HashSet<string>(PathComparer);
            long totalBytes = 0;
            AddFile(files, fileSet, index, root, ref totalBytes, options);
            foreach (DjVuDirmFileInfo component in components) {
                ValidateRelativeName(component.Name);
                string target = ResolveWithin(documentDirectory, component.Name);
                if (!File.Exists(target)) {
                    throw new FileNotFoundException(
                        $"The indirect component '{component.Name}' does not exist in the document directory.",
                        target);
                }
                AddFile(files, fileSet, target, root, ref totalBytes, options);
            }

            var scanned = new HashSet<string>(PathComparer);
            for (int i = 0; i < files.Count; i++) {
                if (!scanned.Contains(files[i])) {
                    ScanIncludes(
                        files[i],
                        documentDirectory,
                        root,
                        options,
                        files,
                        fileSet,
                        scanned,
                        ref totalBytes,
                        new HashSet<string>(PathComparer));
                }
            }
            return index;
        }

        private static IReadOnlyList<DjVuDirmFileInfo> DecodeComponents(
            IndexInspection inspection,
            string index) {

            if (inspection.DirectoryData == null || inspection.ComponentCount == 0) {
                return Array.Empty<DjVuDirmFileInfo>();
            }
            try {
                return new NativeDjVuEncoderBackend().DecodeDirmFiles(inspection.DirectoryData);
            } catch (DjVuBackendUnavailableException) {
                throw;
            } catch (DjVuException exception) {
                throw new DjVuFormatException(
                    $"The DIRM chunk of '{index}' could not be decoded.",
                    0,
                    exception);
            }
        }

        private static string ResolveRoot(string index, string? configuredRoot) {
            string directory = string.IsNullOrWhiteSpace(configuredRoot)
                ? Path.GetDirectoryName(index) ?? Directory.GetCurrentDirectory()
                : configuredRoot!;
            return Path.GetFullPath(directory);
        }

        private static void ValidateRoot(string root, bool allowReparsePoints) {
            if (!Directory.Exists(root)) {
                throw new ArgumentException(
                    $"The indirect root directory '{root}' does not exist.",
                    nameof(root));
            }
            FileAttributes attributes = File.GetAttributes(root);
            if ((attributes & FileAttributes.Directory) == 0) {
                throw new ArgumentException(
                    $"The indirect root '{root}' is not a directory.",
                    nameof(root));
            }
            if (!allowReparsePoints && (attributes & FileAttributes.ReparsePoint) != 0) {
                throw new IOException($"The indirect root '{root}' is a reparse point.");
            }
        }

        private static void AddFile(
            List<string> files,
            HashSet<string> fileSet,
            string path,
            string root,
            ref long totalBytes,
            DjVuReaderOptions options) {

            string fullPath = Path.GetFullPath(path);
            if (!IsWithin(root, fullPath)) {
                throw new ArgumentException(
                    $"The indirect component '{fullPath}' is outside the allowed root directory.",
                    nameof(path));
            }
            if (!fileSet.Add(fullPath)) {
                return;
            }
            if (options.MaxIndirectFiles > 0 && files.Count >= options.MaxIndirectFiles) {
                throw new DjVuLimitExceededException(
                    $"The indirect document contains more than the configured limit of {options.MaxIndirectFiles} files.");
            }

            ValidatePathComponents(root, fullPath, options.AllowReparsePoints);
            FileAttributes attributes = File.GetAttributes(fullPath);
            if ((attributes & FileAttributes.Directory) != 0) {
                throw new IOException($"'{fullPath}' is not an ordinary file.");
            }
            if (!options.AllowReparsePoints && (attributes & FileAttributes.ReparsePoint) != 0) {
                throw new IOException($"'{fullPath}' is a reparse point.");
            }

            long length = new FileInfo(fullPath).Length;
            if (length < 0 || length > long.MaxValue - totalBytes) {
                throw new DjVuLimitExceededException(
                    $"The indirect document exceeds the configured limit of {options.MaxIndirectBytes} bytes.");
            }
            totalBytes += length;
            if (options.MaxIndirectBytes > 0 && totalBytes > options.MaxIndirectBytes) {
                throw new DjVuLimitExceededException(
                    $"The indirect document exceeds the configured limit of {options.MaxIndirectBytes} bytes.");
            }
            files.Add(fullPath);
        }

        private static void ValidatePathComponents(string root, string path, bool allowReparsePoints) {
            if (allowReparsePoints) {
                return;
            }
            string normalizedRoot = NormalizeDirectory(root);
            string fullPath = Path.GetFullPath(path);
            if (!IsWithin(normalizedRoot, fullPath)) {
                return;
            }

            string current = normalizedRoot;
            string[] segments = fullPath
                .Substring(normalizedRoot.Length)
                .Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                    StringSplitOptions.RemoveEmptyEntries);
            foreach (string segment in segments) {
                current = Path.Combine(current, segment);
                FileAttributes attributes = File.GetAttributes(current);
                if ((attributes & FileAttributes.ReparsePoint) != 0) {
                    throw new IOException($"'{current}' is a reparse point.");
                }
            }
        }

        private static void ScanIncludes(
            string path,
            string baseDirectory,
            string root,
            DjVuReaderOptions options,
            List<string> files,
            HashSet<string> fileSet,
            HashSet<string> scanned,
            ref long totalBytes,
            HashSet<string> stack) {

            if (scanned.Contains(path)) {
                return;
            }
            if (!stack.Add(path)) {
                throw new DjVuFormatException($"The indirect document contains a cyclic INCL reference to '{path}'.");
            }
            try {
                ScanFileContents(path, baseDirectory, root, options, files, fileSet, scanned, ref totalBytes, stack);
            } finally {
                stack.Remove(path);
            }
            scanned.Add(path);
        }

        private static void ScanFileContents(
            string path,
            string baseDirectory,
            string root,
            DjVuReaderOptions options,
            List<string> files,
            HashSet<string> fileSet,
            HashSet<string> scanned,
            ref long totalBytes,
            HashSet<string> stack) {

            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (DjVuReader reader = DjVuReader.Create(stream, CreateReaderOptions(options))) {
                try {
                    reader.ReadHeader();
                } catch (DjVuFormatException exception) {
                    throw MalformedComponent(path, exception);
                }

                while (true) {
                    DjVuChunk? chunk;
                    try {
                        chunk = reader.ReadChunk();
                    } catch (DjVuFormatException exception) {
                        throw MalformedComponent(path, exception);
                    }
                    if (chunk == null) {
                        break;
                    }
                    if (chunk.IsForm) {
                        try {
                            reader.SkipForm();
                        } catch (DjVuFormatException exception) {
                            throw MalformedComponent(path, exception);
                        }
                        continue;
                    }
                    if (!string.Equals(chunk.Id, DjVuChunkIds.Incl, StringComparison.Ordinal)) {
                        continue;
                    }

                    if (chunk.DataLength < 0 || chunk.DataLength > MaxIncludeNameBytes) {
                        throw new DjVuFormatException(
                            $"The INCL chunk in '{path}' is too large for a file name.",
                            chunk.HeaderOffset);
                    }
                    byte[] data;
                    try {
                        data = reader.ReadChunkData();
                    } catch (DjVuFormatException exception) {
                        throw MalformedComponent(path, exception);
                    }

                    string name = DecodeIncludeName(data);
                    ValidateRelativeName(name);
                    string target = ResolveWithin(baseDirectory, name);
                    if (!File.Exists(target)) {
                        throw new DjVuFormatException(
                            $"The INCL file '{name}' does not exist in the document root.");
                    }
                    AddFile(files, fileSet, target, root, ref totalBytes, options);
                    if (stack.Contains(target)) {
                        throw new DjVuFormatException(
                            $"The indirect document contains a cyclic INCL reference to '{name}'.");
                    }
                    ScanIncludes(
                        target,
                        baseDirectory,
                        root,
                        options,
                        files,
                        fileSet,
                        scanned,
                        ref totalBytes,
                        stack);
                }
            }
        }

        private static DjVuFormatException MalformedComponent(
            string path,
            DjVuFormatException exception) {

            return new DjVuFormatException(
                $"The indirect component '{path}' is malformed: {exception.Message}",
                exception.Offset,
                exception);
        }

        private static string DecodeIncludeName(byte[] data) {
            int length = Array.IndexOf(data, (byte)0);
            if (length < 0) {
                length = data.Length;
            }
            if (length == 0) {
                throw new DjVuFormatException("An INCL chunk has an empty file name.");
            }
            return Encoding.UTF8.GetString(data, 0, length).Trim('\r', '\n');
        }

        private static DjVuReaderOptions CreateReaderOptions(DjVuReaderOptions source) {
            return new DjVuReaderOptions {
                Codecs = source.Codecs,
                LeaveOpen = true,
                RequireMagic = source.RequireMagic,
                MaxChunkBytes = source.MaxChunkBytes,
                MaxDocumentBytes = source.MaxDocumentBytes,
                MaxDecodedBytes = source.MaxDecodedBytes,
                MaxDepth = source.MaxDepth,
                MaxPages = source.MaxPages,
                IndirectRoot = source.IndirectRoot,
                MaxIndirectFiles = source.MaxIndirectFiles,
                MaxIndirectBytes = source.MaxIndirectBytes,
                AllowReparsePoints = source.AllowReparsePoints,
                NativeTimeout = source.NativeTimeout
            };
        }

        private static IndexInspection InspectIndex(string index, DjVuReaderOptions options) {
            using (var stream = new FileStream(index, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (DjVuReader reader = DjVuReader.Create(stream, CreateReaderOptions(options))) {
                DjVuHeader header = reader.ReadHeader();
                if (!string.Equals(header.FormType, DjVuChunkIds.FormDjVm, StringComparison.Ordinal)) {
                    return new IndexInspection(false, -1, null);
                }

                bool hasPageForm = false;
                bool hasDirm = false;
                int dirmVersion = -1;
                bool dirmBundled = false;
                int componentCount = -1;
                byte[]? directoryData = null;
                DjVuChunk? chunk;
                while ((chunk = reader.ReadChunk()) != null) {
                    if (chunk.IsForm) {
                        if (string.Equals(chunk.FormType, DjVuChunkIds.FormDjVu, StringComparison.Ordinal)) {
                            hasPageForm = true;
                        }
                        reader.SkipForm();
                        continue;
                    }
                    if (!string.Equals(chunk.Id, DjVuChunkIds.Dirm, StringComparison.Ordinal)) {
                        continue;
                    }
                    if (hasDirm) {
                        throw new DjVuFormatException("The document contains multiple DIRM chunks.");
                    }
                    if (chunk.DataLength < 3) {
                        throw new DjVuFormatException("The DIRM chunk is too short.");
                    }
                    directoryData = reader.ReadChunkData(chunk);
                    hasDirm = true;
                    dirmVersion = directoryData[0] & 0x7F;
                    dirmBundled = (directoryData[0] & 0x80) != 0;
                    componentCount = (directoryData[1] << 8) | directoryData[2];
                }

                bool indirect = !hasPageForm;
                if (hasDirm && dirmVersion == 1 && dirmBundled) {
                    indirect = false;
                }
                return new IndexInspection(indirect, componentCount, directoryData);
            }
        }

        private static bool IsWithin(string rootDirectory, string path) {
            string root = NormalizeDirectory(rootDirectory);
            string fullPath = Path.GetFullPath(path);
            if (fullPath.Length <= root.Length || !fullPath.StartsWith(root, PathComparison)) {
                return false;
            }
            char separator = fullPath[root.Length];
            return separator == Path.DirectorySeparatorChar || separator == Path.AltDirectorySeparatorChar;
        }

        private static string NormalizeDirectory(string directory) {
            string fullPath = Path.GetFullPath(directory);
            return fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private sealed class IndexInspection {

            public IndexInspection(bool isIndirect, int componentCount, byte[]? directoryData) {
                this.IsIndirect = isIndirect;
                this.ComponentCount = componentCount;
                this.DirectoryData = directoryData;
            }

            public bool IsIndirect { get; }

            public int ComponentCount { get; }

            public byte[]? DirectoryData { get; }
        }
    }
}

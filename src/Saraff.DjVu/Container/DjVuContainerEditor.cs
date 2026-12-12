// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using Saraff.DjVu.Native;

namespace Saraff.DjVu {

    internal static class DjVuContainerEditor {

        public static DjVuChunkNode GetBundledPage(
            DjVuDocument parsed, int pageIndex, NativeDjVuEncoderBackend backend) {
            return FindPage(ReadBundledDirectory(parsed, backend).Entries, pageIndex);
        }

        private static DjVuChunkNode FindPage(
            List<(DjVuDirmFileInfo File, DjVuChunkNode Node)> entries, int pageIndex) {
            int current = 0;
            foreach (var entry in entries) {
                if (entry.File.Type == DjVuDirmFileType.Page && current++ == pageIndex) {
                    return entry.Node;
                }
            }
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        public static byte[] EditBundledPage(
            byte[] document, int pageIndex, IReadOnlyList<string> oldIds,
            string? newId, byte[]? data, NativeDjVuEncoderBackend backend) {
            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                return RewriteBundle(document, parsed, backend, pageIndex, oldIds, newId, data);
            }
        }

        public static byte[] EditBundledRoot(
            byte[] document, string? chunkId, byte[]? data, NativeDjVuEncoderBackend backend,
            bool removeThumbnails = false) {
            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                return RewriteBundle(document, parsed, backend, rootId: chunkId, data: data,
                    removeThumbnails: removeThumbnails);
            }
        }

        private static (DjVuChunkNode Directory, byte[] Data, List<(DjVuDirmFileInfo File, DjVuChunkNode Node)> Entries)
            ReadBundledDirectory(DjVuDocument parsed, NativeDjVuEncoderBackend backend) {
            DjVuChunkNode? directory = null;
            var nodes = new Dictionary<long, DjVuChunkNode>();
            foreach (DjVuChunkNode chunk in parsed.Chunks) {
                if (chunk.Id == DjVuChunkIds.Dirm) {
                    if (directory != null) {
                        throw new DjVuFormatException("Multiple bundled DIRM chunks.");
                    }
                    directory = chunk;
                } else if (chunk.IsForm) {
                    nodes.Add(chunk.HeaderOffset, chunk);
                }
            }
            if (directory == null) {
                throw new DjVuFormatException("Missing bundled DIRM chunk.");
            }
            byte[] data = parsed.ReadChunkData(directory);
            if (data.Length < 3 || data[0] != 0x81) {
                throw new DjVuFormatException("Editing requires a version 1 bundled DIRM chunk.");
            }
            int count = (data[1] << 8) | data[2];
            if (data.Length < 3 + count * 4) {
                throw new DjVuFormatException("Truncated bundled DIRM offsets.");
            }
            IReadOnlyList<DjVuDirmFileInfo> files = backend.DecodeDirmFiles(data);
            if (files.Count != count) {
                throw new DjVuFormatException("The bundled DIRM entry count is inconsistent.");
            }
            var entries = new List<(DjVuDirmFileInfo, DjVuChunkNode)>(count);
            for (int i = 0; i < count; i++) {
                uint offset = ReadUInt32(data, 3 + i * 4);
                if (!nodes.TryGetValue(offset, out DjVuChunkNode? node) || node == null
                    || (files[i].Type == DjVuDirmFileType.Page) != IsPageForm(node)
                    || (files[i].Type == DjVuDirmFileType.Thumbnails) != (node.FormType == DjVuChunkIds.FormThum)) {
                    throw new DjVuFormatException("A bundled DIRM entry does not identify a matching component.");
                }
                nodes.Remove(offset);
                entries.Add((files[i], node));
            }
            return (directory, data, entries);
        }

        private static byte[] RewriteBundle(
            byte[] document, DjVuDocument parsed, NativeDjVuEncoderBackend backend,
            int? pageIndex = null, IReadOnlyList<string>? oldIds = null,
            string? newId = null, byte[]? data = null, string? rootId = null,
            bool removeThumbnails = false) {
            var original = ReadBundledDirectory(parsed, backend);
            byte[] directory = original.Data;
            DjVuChunkNode? page = pageIndex.HasValue ? FindPage(original.Entries, pageIndex.Value) : null;
            byte[]? edited = null;
            if (page != null) {
                edited = newId == null
                    ? WriteFormRemove(page.FormType!, page.Children, oldIds!, parsed)
                    : WriteForm(page.FormType!, page.Children, oldIds!, newId, data!, parsed);
            }

            var entries = new List<DjVuChunkNode>(original.Entries.Count);
            bool removed = false;
            foreach (var entry in original.Entries) {
                if (removeThumbnails && entry.File.Type == DjVuDirmFileType.Thumbnails) {
                    removed = true;
                    continue;
                }
                entries.Add(entry.Node);
                int componentSize = page == entry.Node && edited != null
                    ? checked((int)ReadUInt32(edited, 8) + 8)
                    : checked((int)entry.Node.Length + 8);
                if (componentSize > 0xFFFFFF) {
                    throw new DjVuLimitExceededException("A bundled component is too large for DIRM.");
                }
                if (page == entry.Node && componentSize != entry.File.Size) {
                    directory = backend.UpdateDirmSize(directory, true, entry.File.Name, componentSize);
                }
            }
            if (removed) {
                directory = backend.RemoveDirmThumbnails(directory);
            }

            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(DjVuChunkIds.FormDjVm);
                long directoryOffset = output.Position + 8;
                writer.WriteChunk(DjVuChunkIds.Dirm, directory);
                if (rootId != null && data != null) {
                    writer.WriteChunk(rootId, data);
                }
                var offsets = new Dictionary<DjVuChunkNode, long>();
                foreach (DjVuChunkNode chunk in parsed.Chunks) {
                    if (chunk == original.Directory || chunk.Id == rootId
                        || (removeThumbnails && chunk.FormType == DjVuChunkIds.FormThum)) {
                        continue;
                    }
                    offsets.Add(chunk, output.Position);
                    if (chunk == page && edited != null) {
                        WriteRawChunk(output, edited, 4, checked((int)ReadUInt32(edited, 8) + 8));
                    } else {
                        WriteRawChunk(output, document, checked((int)chunk.HeaderOffset), checked((int)chunk.Length + 8));
                    }
                }
                writer.Complete();
                byte[] result = output.ToArray();
                var orderedOffsets = new List<long>(entries.Count);
                foreach (DjVuChunkNode entry in entries) {
                    orderedOffsets.Add(offsets[entry]);
                }
                PatchDirmOffsets(result, (int)directoryOffset, orderedOffsets);
                return result;
            }
        }

        private static void WriteRawChunk(Stream output, byte[] source, int offset, int length) {
            output.Write(source, offset, length);
            if ((length & 1) != 0) {
                output.WriteByte(0);
            }
        }

        private static uint ReadUInt32(byte[] data, int index) {
            return ((uint)data[index] << 24) | ((uint)data[index + 1] << 16)
                | ((uint)data[index + 2] << 8) | data[index + 3];
        }

        public static byte[] ReplacePageChunk(
            byte[] document,
            IReadOnlyList<string> oldIds,
            string newId,
            byte[] data) {

            return ReplacePageChunk(document, 0, oldIds, newId, data);
        }

        public static byte[] ReplacePageChunk(
            byte[] document,
            int pageIndex,
            IReadOnlyList<string> oldIds,
            string newId,
            byte[] data) {

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType == DjVuDocumentType.SinglePage) {
                    if (pageIndex != 0) {
                        throw new ArgumentOutOfRangeException(nameof(pageIndex));
                    }
                    return WriteForm(
                        parsed.Header.FormType,
                        parsed.Chunks,
                        oldIds,
                        newId,
                        data,
                        parsed);
                }

                if (parsed.DocumentType == DjVuDocumentType.Bundled) {
                    using (var output = new MemoryStream())
                    using (DjVuWriter writer = DjVuWriter.Create(output)) {
                        writer.WriteHeader(parsed.Header.FormType);
                        int pageCounter = 0;
                        bool replacedPage = false;

                        foreach (DjVuChunkNode chunk in parsed.Chunks) {
                            if (IsPageForm(chunk)) {
                                if (pageCounter == pageIndex) {
                                    writer.BeginForm(DjVuChunkIds.FormDjVu);
                                    WriteChunksReplace(
                                        writer,
                                        parsed,
                                        chunk.Children,
                                        oldIds,
                                        newId,
                                        data);
                                    writer.EndForm();
                                    replacedPage = true;
                                } else {
                                    WriteNode(writer, parsed, chunk);
                                }
                                pageCounter++;
                            } else {
                                WriteNode(writer, parsed, chunk);
                            }
                        }

                        if (!replacedPage) {
                            throw new ArgumentOutOfRangeException(nameof(pageIndex));
                        }
                        writer.Complete();
                        return output.ToArray();
                    }
                }

                throw new NotSupportedException(
                    "Native page editing requires a single-page or bundled document.");
            }
        }

        public static byte[] ReplacePageChunkWithDirm(
            byte[] document,
            int pageIndex,
            IReadOnlyList<string> oldIds,
            string newId,
            byte[] data,
            Func<IReadOnlyList<int>, byte[]> dirMFactory) {

            if (dirMFactory == null) {
                throw new ArgumentNullException(nameof(dirMFactory));
            }

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType != DjVuDocumentType.Bundled) {
                    throw new NotSupportedException("This operation requires a bundled document.");
                }
                foreach (DjVuChunkNode shared in parsed.FindForms(DjVuChunkIds.FormDjVi)) {
                    throw new NotSupportedException(
                        "Native page editing does not support documents with shared annotations.");
                }
                foreach (DjVuChunkNode include in parsed.FindChunks(DjVuChunkIds.Incl)) {
                    throw new NotSupportedException(
                        "Native page editing does not support documents with INCL chunks.");
                }

                var pageForms = new List<byte[]>();
                int pageCounter = 0;
                bool replaced = false;
                foreach (DjVuChunkNode chunk in parsed.Chunks) {
                    if (IsPageForm(chunk)) {
                        pageForms.Add(WriteStandalonePage(
                            parsed,
                            chunk,
                            pageCounter == pageIndex ? oldIds : Array.Empty<string>(),
                            pageCounter == pageIndex ? newId : null,
                            pageCounter == pageIndex ? data : null));
                        if (pageCounter == pageIndex) {
                            replaced = true;
                        }
                        pageCounter++;
                    }
                }

                if (!replaced) {
                    throw new ArgumentOutOfRangeException(nameof(pageIndex));
                }

                var sizes = new List<int>(pageForms.Count);
                foreach (byte[] page in pageForms) {
                    sizes.Add(page.Length - 4);
                }
                byte[] dirM = dirMFactory(sizes);

                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    long dirMDataOffset = output.Position + 8;
                    writer.WriteChunk(DjVuChunkIds.Dirm, dirM);

                    foreach (DjVuChunkNode chunk in parsed.Chunks) {
                        if (IsPageForm(chunk)
                            || (!chunk.IsForm && string.Equals(chunk.Id, DjVuChunkIds.Dirm, StringComparison.Ordinal))) {
                            continue;
                        }
                        WriteNode(writer, parsed, chunk);
                    }

                    var pageOffsets = new List<long>(pageForms.Count);
                    foreach (byte[] page in pageForms) {
                        pageOffsets.Add(output.Position);
                        using (var pageStream = new MemoryStream(page))
                        using (DjVuDocument pageDocument = DjVuDocument.Open(pageStream)) {
                            writer.BeginForm(DjVuChunkIds.FormDjVu);
                            foreach (DjVuChunkNode chunk in pageDocument.Chunks) {
                                WriteNode(writer, pageDocument, chunk);
                            }
                            writer.EndForm();
                        }
                    }

                    writer.Complete();
                    byte[] result = output.ToArray();
                    PatchDirmOffsets(result, (int)dirMDataOffset, pageOffsets);
                    return result;
                }
            }
        }

        private static byte[] WriteStandalonePage(
            DjVuDocument document,
            DjVuChunkNode page,
            IReadOnlyList<string> oldIds,
            string? newId,
            byte[]? data) {

            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(DjVuChunkIds.FormDjVu);
                if (newId != null && data != null) {
                    WriteChunksReplace(writer, document, page.Children, oldIds, newId, data);
                } else {
                    foreach (DjVuChunkNode child in page.Children) {
                        WriteNode(writer, document, child);
                    }
                }
                writer.Complete();
                return output.ToArray();
            }
        }

        public static byte[] ReplaceSharedChunk(
            byte[] document,
            IReadOnlyList<string> oldIds,
            string newId,
            byte[] data) {

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType != DjVuDocumentType.Bundled) {
                    throw new NotSupportedException(
                        "Shared annotation editing requires a bundled document.");
                }

                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    bool replaced = false;
                    foreach (DjVuChunkNode chunk in parsed.Chunks) {
                        if (chunk.IsForm
                            && string.Equals(chunk.FormType, DjVuChunkIds.FormDjVi, StringComparison.Ordinal)) {
                            writer.BeginForm(DjVuChunkIds.FormDjVi);
                            if (!replaced) {
                                WriteChunksReplace(
                                    writer,
                                    parsed,
                                    chunk.Children,
                                    oldIds,
                                    newId,
                                    data);
                                replaced = true;
                            } else {
                                foreach (DjVuChunkNode child in chunk.Children) {
                                    WriteNode(writer, parsed, child);
                                }
                            }
                            writer.EndForm();
                        } else {
                            WriteNode(writer, parsed, chunk);
                        }
                    }

                    if (!replaced) {
                        throw new NotSupportedException(
                            "The document does not contain an embedded shared annotation form.");
                    }
                    writer.Complete();
                    return output.ToArray();
                }
            }
        }

        public static byte[] RemovePageChunks(
            byte[] document,
            int pageIndex,
            IReadOnlyList<string> chunkIds) {

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType == DjVuDocumentType.SinglePage) {
                    if (pageIndex != 0) {
                        throw new ArgumentOutOfRangeException(nameof(pageIndex));
                    }
                    return WriteFormRemove(
                        parsed.Header.FormType,
                        parsed.Chunks,
                        chunkIds,
                        parsed);
                }

                if (parsed.DocumentType == DjVuDocumentType.Bundled) {
                    using (var output = new MemoryStream())
                    using (DjVuWriter writer = DjVuWriter.Create(output)) {
                        writer.WriteHeader(parsed.Header.FormType);
                        int pageCounter = 0;
                        bool removed = false;

                        foreach (DjVuChunkNode chunk in parsed.Chunks) {
                            if (IsPageForm(chunk)) {
                                if (pageCounter == pageIndex) {
                                    writer.BeginForm(DjVuChunkIds.FormDjVu);
                                    WriteChunksRemove(writer, parsed, chunk.Children, chunkIds);
                                    writer.EndForm();
                                    removed = true;
                                } else {
                                    WriteNode(writer, parsed, chunk);
                                }
                                pageCounter++;
                            } else {
                                WriteNode(writer, parsed, chunk);
                            }
                        }

                        if (!removed) {
                            throw new ArgumentOutOfRangeException(nameof(pageIndex));
                        }
                        writer.Complete();
                        return output.ToArray();
                    }
                }

                throw new NotSupportedException(
                    "Native page editing requires a single-page or bundled document.");
            }
        }

        public static byte[] RemoveSharedChunks(byte[] document, IReadOnlyList<string> chunkIds) {
            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType != DjVuDocumentType.Bundled) {
                    throw new NotSupportedException(
                        "Shared annotation editing requires a bundled document.");
                }

                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    bool removed = false;
                    foreach (DjVuChunkNode chunk in parsed.Chunks) {
                        if (chunk.IsForm
                            && string.Equals(chunk.FormType, DjVuChunkIds.FormDjVi, StringComparison.Ordinal)) {
                            writer.BeginForm(DjVuChunkIds.FormDjVi);
                            if (!removed) {
                                WriteChunksRemove(writer, parsed, chunk.Children, chunkIds);
                                removed = true;
                            } else {
                                foreach (DjVuChunkNode child in chunk.Children) {
                                    WriteNode(writer, parsed, child);
                                }
                            }
                            writer.EndForm();
                        } else {
                            WriteNode(writer, parsed, chunk);
                        }
                    }

                    if (!removed) {
                        throw new NotSupportedException(
                            "The document does not contain an embedded shared annotation form.");
                    }
                    writer.Complete();
                    return output.ToArray();
                }
            }
        }

        public static byte[] ReplaceSharedAnnotations(
            byte[] document,
            string newId,
            byte[] data,
            Func<IReadOnlyList<int>, int, string, byte[]> dirMFactory) {

            if (dirMFactory == null) {
                throw new ArgumentNullException(nameof(dirMFactory));
            }

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType != DjVuDocumentType.Bundled) {
                    throw new NotSupportedException("Shared annotation editing requires a bundled document.");
                }

                DjVuChunkNode? sharedForm = null;
                int sharedCount = 0;
                foreach (DjVuChunkNode chunk in parsed.Chunks) {
                    if (chunk.IsForm
                        && string.Equals(chunk.FormType, DjVuChunkIds.FormDjVi, StringComparison.Ordinal)) {
                        sharedForm = chunk;
                        sharedCount++;
                    }
                }
                if (sharedForm == null || sharedCount != 1) {
                    throw new NotSupportedException(
                        "The document must contain exactly one embedded shared annotation form.");
                }

                var pageForms = new List<byte[]>();
                var pageNodes = new List<DjVuChunkNode>();
                foreach (DjVuChunkNode chunk in parsed.Chunks) {
                    if (IsPageForm(chunk)) {
                        pageForms.Add(WriteStandalonePage(
                            parsed,
                            chunk,
                            Array.Empty<string>(),
                            null,
                            null));
                        pageNodes.Add(chunk);
                    }
                }

                byte[] sharedBytes = WriteStandaloneForm(
                    DjVuChunkIds.FormDjVi,
                    parsed,
                    sharedForm.Children,
                    new[] { DjVuChunkIds.Anta, DjVuChunkIds.Antz },
                    newId,
                    data);

                string sharedName = FindSharedName(parsed) ?? "shared_anno.iff";
                var sizes = new List<int>(pageForms.Count);
                foreach (byte[] page in pageForms) {
                    sizes.Add(page.Length - 4);
                }
                int sharedSize = sharedBytes.Length - 4;
                byte[] dirM = dirMFactory(sizes, sharedSize, sharedName);

                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    long dirMDataOffset = output.Position + 8;
                    writer.WriteChunk(DjVuChunkIds.Dirm, dirM);

                    foreach (DjVuChunkNode chunk in parsed.Chunks) {
                        if (IsPageForm(chunk)
                            || (!chunk.IsForm && string.Equals(chunk.Id, DjVuChunkIds.Dirm, StringComparison.Ordinal))
                            || (chunk.IsForm
                                && string.Equals(chunk.FormType, DjVuChunkIds.FormDjVi, StringComparison.Ordinal))) {
                            continue;
                        }
                        WriteNode(writer, parsed, chunk);
                    }

                    long sharedOffset = output.Position;
                    using (var sharedStream = new MemoryStream(sharedBytes))
                    using (DjVuDocument sharedDocument = DjVuDocument.Open(sharedStream)) {
                        writer.BeginForm(DjVuChunkIds.FormDjVi);
                        foreach (DjVuChunkNode chunk in sharedDocument.Chunks) {
                            WriteNode(writer, sharedDocument, chunk);
                        }
                        writer.EndForm();
                    }

                    var offsets = new List<long>(pageForms.Count + 1);
                    foreach (byte[] page in pageForms) {
                        offsets.Add(output.Position);
                        using (var pageStream = new MemoryStream(page))
                        using (DjVuDocument pageDocument = DjVuDocument.Open(pageStream)) {
                            writer.BeginForm(DjVuChunkIds.FormDjVu);
                            foreach (DjVuChunkNode chunk in pageDocument.Chunks) {
                                WriteNode(writer, pageDocument, chunk);
                            }
                            writer.EndForm();
                        }
                    }
                    offsets.Add(sharedOffset);

                    writer.Complete();
                    byte[] result = output.ToArray();
                    PatchDirmOffsets(result, (int)dirMDataOffset, offsets);
                    return result;
                }
            }
        }

        public static byte[] RemovePageChunksWithDirm(
            byte[] document,
            int pageIndex,
            IReadOnlyList<string> chunkIds,
            Func<IReadOnlyList<int>, byte[]> dirMFactory) {

            if (dirMFactory == null) {
                throw new ArgumentNullException(nameof(dirMFactory));
            }

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType != DjVuDocumentType.Bundled) {
                    throw new NotSupportedException("This operation requires a bundled document.");
                }
                foreach (DjVuChunkNode shared in parsed.FindForms(DjVuChunkIds.FormDjVi)) {
                    throw new NotSupportedException(
                        "Native page editing does not support documents with shared annotations.");
                }
                foreach (DjVuChunkNode include in parsed.FindChunks(DjVuChunkIds.Incl)) {
                    throw new NotSupportedException(
                        "Native page editing does not support documents with INCL chunks.");
                }

                var pageForms = new List<byte[]>();
                int pageCounter = 0;
                bool removed = false;
                foreach (DjVuChunkNode chunk in parsed.Chunks) {
                    if (IsPageForm(chunk)) {
                        if (pageCounter == pageIndex) {
                            pageForms.Add(WriteStandalonePageRemove(parsed, chunk, chunkIds));
                            removed = true;
                        } else {
                            pageForms.Add(WriteStandalonePage(
                                parsed,
                                chunk,
                                Array.Empty<string>(),
                                null,
                                null));
                        }
                        pageCounter++;
                    }
                }
                if (!removed) {
                    throw new ArgumentOutOfRangeException(nameof(pageIndex));
                }

                var sizes = new List<int>(pageForms.Count);
                foreach (byte[] page in pageForms) {
                    sizes.Add(page.Length - 4);
                }
                byte[] dirM = dirMFactory(sizes);

                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    long dirMDataOffset = output.Position + 8;
                    writer.WriteChunk(DjVuChunkIds.Dirm, dirM);

                    foreach (DjVuChunkNode chunk in parsed.Chunks) {
                        if (IsPageForm(chunk)
                            || (!chunk.IsForm && string.Equals(chunk.Id, DjVuChunkIds.Dirm, StringComparison.Ordinal))) {
                            continue;
                        }
                        WriteNode(writer, parsed, chunk);
                    }

                    var pageOffsets = new List<long>(pageForms.Count);
                    foreach (byte[] page in pageForms) {
                        pageOffsets.Add(output.Position);
                        using (var pageStream = new MemoryStream(page))
                        using (DjVuDocument pageDocument = DjVuDocument.Open(pageStream)) {
                            writer.BeginForm(DjVuChunkIds.FormDjVu);
                            foreach (DjVuChunkNode chunk in pageDocument.Chunks) {
                                WriteNode(writer, pageDocument, chunk);
                            }
                            writer.EndForm();
                        }
                    }

                    writer.Complete();
                    byte[] result = output.ToArray();
                    PatchDirmOffsets(result, (int)dirMDataOffset, pageOffsets);
                    return result;
                }
            }
        }

        public static byte[] RemoveSharedAnnotationsWithDirm(
            byte[] document,
            IReadOnlyList<string> chunkIds,
            Func<IReadOnlyList<int>, int, string, byte[]> dirMFactory) {

            if (dirMFactory == null) {
                throw new ArgumentNullException(nameof(dirMFactory));
            }

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType != DjVuDocumentType.Bundled) {
                    throw new NotSupportedException("Shared annotation editing requires a bundled document.");
                }
                DjVuChunkNode? sharedForm = null;
                int sharedCount = 0;
                foreach (DjVuChunkNode chunk in parsed.Chunks) {
                    if (chunk.IsForm
                        && string.Equals(chunk.FormType, DjVuChunkIds.FormDjVi, StringComparison.Ordinal)) {
                        sharedForm = chunk;
                        sharedCount++;
                    }
                }
                if (sharedForm == null || sharedCount != 1) {
                    throw new NotSupportedException(
                        "The document must contain exactly one embedded shared annotation form.");
                }

                var pageForms = new List<byte[]>();
                foreach (DjVuChunkNode chunk in parsed.Chunks) {
                    if (IsPageForm(chunk)) {
                        pageForms.Add(WriteStandalonePage(
                            parsed,
                            chunk,
                            Array.Empty<string>(),
                            null,
                            null));
                    }
                }

                byte[] sharedBytes = WriteStandaloneFormRemove(
                    DjVuChunkIds.FormDjVi,
                    parsed,
                    sharedForm.Children,
                    chunkIds);
                string sharedName = FindSharedName(parsed) ?? "shared_anno.iff";

                var sizes = new List<int>(pageForms.Count);
                foreach (byte[] page in pageForms) {
                    sizes.Add(page.Length - 4);
                }
                int sharedSize = sharedBytes.Length - 4;
                byte[] dirM = dirMFactory(sizes, sharedSize, sharedName);

                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    long dirMDataOffset = output.Position + 8;
                    writer.WriteChunk(DjVuChunkIds.Dirm, dirM);

                    foreach (DjVuChunkNode chunk in parsed.Chunks) {
                        if (IsPageForm(chunk)
                            || (!chunk.IsForm && string.Equals(chunk.Id, DjVuChunkIds.Dirm, StringComparison.Ordinal))
                            || (chunk.IsForm
                                && string.Equals(chunk.FormType, DjVuChunkIds.FormDjVi, StringComparison.Ordinal))) {
                            continue;
                        }
                        WriteNode(writer, parsed, chunk);
                    }

                    long sharedOffset = output.Position;
                    using (var sharedStream = new MemoryStream(sharedBytes))
                    using (DjVuDocument sharedDocument = DjVuDocument.Open(sharedStream)) {
                        writer.BeginForm(DjVuChunkIds.FormDjVi);
                        foreach (DjVuChunkNode chunk in sharedDocument.Chunks) {
                            WriteNode(writer, sharedDocument, chunk);
                        }
                        writer.EndForm();
                    }

                    var offsets = new List<long>(pageForms.Count + 1);
                    foreach (byte[] page in pageForms) {
                        offsets.Add(output.Position);
                        using (var pageStream = new MemoryStream(page))
                        using (DjVuDocument pageDocument = DjVuDocument.Open(pageStream)) {
                            writer.BeginForm(DjVuChunkIds.FormDjVu);
                            foreach (DjVuChunkNode chunk in pageDocument.Chunks) {
                                WriteNode(writer, pageDocument, chunk);
                            }
                            writer.EndForm();
                        }
                    }
                    offsets.Add(sharedOffset);

                    writer.Complete();
                    byte[] result = output.ToArray();
                    PatchDirmOffsets(result, (int)dirMDataOffset, offsets);
                    return result;
                }
            }
        }

        private static byte[] WriteStandalonePageRemove(
            DjVuDocument document,
            DjVuChunkNode page,
            IReadOnlyList<string> chunkIds) {

            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(DjVuChunkIds.FormDjVu);
                WriteChunksRemove(writer, document, page.Children, chunkIds);
                writer.Complete();
                return output.ToArray();
            }
        }

        private static byte[] WriteStandaloneFormRemove(
            string formType,
            DjVuDocument document,
            IReadOnlyList<DjVuChunkNode> chunks,
            IReadOnlyList<string> chunkIds) {

            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(formType);
                WriteChunksRemove(writer, document, chunks, chunkIds);
                writer.Complete();
                return output.ToArray();
            }
        }

        private static byte[] WriteStandaloneForm(
            string formType,
            DjVuDocument document,
            IReadOnlyList<DjVuChunkNode> chunks,
            IReadOnlyList<string> oldIds,
            string newId,
            byte[] data) {

            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(formType);
                WriteChunksReplace(writer, document, chunks, oldIds, newId, data);
                writer.Complete();
                return output.ToArray();
            }
        }

        private static string? FindSharedName(DjVuDocument document) {
            foreach (DjVuChunkNode page in document.FindForms(DjVuChunkIds.FormDjVu)) {
                foreach (DjVuChunkNode node in page.Children) {
                    if (!string.Equals(node.Id, DjVuChunkIds.Incl, StringComparison.Ordinal)) {
                        continue;
                    }
                    byte[] data = document.ReadChunkData(node);
                    if (data.Length == 0) {
                        continue;
                    }
                    if (data.Length >= 4) {
                        int length = (data[0] << 24) | (data[1] << 16) | (data[2] << 8) | data[3];
                        if (length == data.Length - 4) {
                            return System.Text.Encoding.UTF8.GetString(data, 4, length);
                        }
                    }
                    return System.Text.Encoding.UTF8.GetString(data);
                }
            }
            return null;
        }
        public static byte[] ReplaceRootFormChunk(
            byte[] document,
            IReadOnlyList<string> oldIds,
            string newId,
            byte[] data) {

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    WriteChunksReplace(writer, parsed, parsed.Chunks, oldIds, newId, data);
                    writer.Complete();
                    return output.ToArray();
                }
            }
        }

        public static byte[] ReplaceRootChunk(
            DjVuDocument parsed,
            string oldId,
            string newId,
            byte[] data) {

            if (parsed == null) {
                throw new ArgumentNullException(nameof(parsed));
            }

            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(parsed.Header.FormType);
                bool replaced = false;
                foreach (DjVuChunkNode chunk in parsed.Chunks) {
                    if (!chunk.IsForm
                        && string.Equals(chunk.Id, oldId, StringComparison.Ordinal)) {
                        if (!replaced) {
                            writer.WriteChunk(newId, data);
                            replaced = true;
                        }
                        continue;
                    }

                    WriteNode(writer, parsed, chunk);

                    if (!replaced
                        && string.Equals(newId, DjVuChunkIds.Navm, StringComparison.Ordinal)
                        && !chunk.IsForm
                        && string.Equals(chunk.Id, DjVuChunkIds.Dirm, StringComparison.Ordinal)) {
                        writer.WriteChunk(newId, data);
                        replaced = true;
                    }
                }
                if (!replaced) {
                    writer.WriteChunk(newId, data);
                }
                writer.Complete();
                return output.ToArray();
            }
        }

        public static byte[] RemoveRootFormChunks(
            byte[] document,
            IReadOnlyList<string> chunkIds) {

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    WriteChunksRemove(writer, parsed, parsed.Chunks, chunkIds);
                    writer.Complete();
                    return output.ToArray();
                }
            }
        }


        public static byte[] RemoveRootChunk(byte[] document, string chunkId) {
            return RewriteRoot(document, chunk =>
                !(!chunk.IsForm && string.Equals(chunk.Id, chunkId, StringComparison.Ordinal)));
        }

        public static byte[] ReplaceRootChunk(
            byte[] document,
            string oldId,
            string newId,
            byte[] data) {

            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType != DjVuDocumentType.Bundled) {
                    throw new NotSupportedException("Root chunk editing requires a bundled document.");
                }

                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    bool replaced = false;
                    foreach (DjVuChunkNode chunk in parsed.Chunks) {
                        if (!chunk.IsForm
                            && string.Equals(chunk.Id, oldId, StringComparison.Ordinal)) {
                            if (!replaced) {
                                writer.WriteChunk(newId, data);
                                replaced = true;
                            }
                            continue;
                        }

                        WriteNode(writer, parsed, chunk);

                        if (!replaced
                            && string.Equals(newId, DjVuChunkIds.Navm, StringComparison.Ordinal)
                            && !chunk.IsForm
                            && string.Equals(chunk.Id, DjVuChunkIds.Dirm, StringComparison.Ordinal)) {
                            writer.WriteChunk(newId, data);
                            replaced = true;
                        }
                    }
                    if (!replaced) {
                        writer.WriteChunk(newId, data);
                    }
                    writer.Complete();
                    return output.ToArray();
                }
            }
        }

        public static byte[] RemoveRootForm(byte[] document, string formType) {
            return RewriteRoot(document, chunk =>
                !(chunk.IsForm && string.Equals(chunk.FormType, formType, StringComparison.Ordinal)));
        }

        public static byte[] CreateBundled(byte[] page, byte[] dirM, byte[] navM) {
            return CreateBundled(new[] { page }, dirM, navM);
        }

        public static byte[] CreateBundled(
            IReadOnlyList<byte[]> pages,
            byte[] dirM,
            byte[]? navM) {

            if (pages == null) {
                throw new ArgumentNullException(nameof(pages));
            }
            if (pages.Count == 0) {
                throw new ArgumentException("At least one page is required.", nameof(pages));
            }

            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(DjVuChunkIds.FormDjVm);
                long dirMDataOffset = output.Position + 8;
                writer.WriteChunk(DjVuChunkIds.Dirm, dirM);
                if (navM != null) {
                    writer.WriteChunk(DjVuChunkIds.Navm, navM);
                }

                var pageOffsets = new List<long>(pages.Count);
                foreach (byte[] page in pages) {
                    pageOffsets.Add(output.Position);
                    using (var stream = new MemoryStream(page))
                    using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                        if (parsed.DocumentType != DjVuDocumentType.SinglePage) {
                            throw new NotSupportedException(
                                "Each page must be a single-page FORM:DJVU document.");
                        }
                        int headerOffset = checked((int)parsed.Header.DataOffset - 12);
                        WriteRawChunk(output, page, headerOffset, checked((int)parsed.Header.Length + 8));
                    }
                }

                writer.Complete();
                byte[] result = output.ToArray();
                PatchDirmOffsets(result, (int)dirMDataOffset, pageOffsets);
                return result;
            }
        }

        public static byte[] CreateContainer(byte[] dirM, byte[]? navM) {
            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(DjVuChunkIds.FormDjVm);
                writer.WriteChunk(DjVuChunkIds.Dirm, dirM);
                if (navM != null) {
                    writer.WriteChunk(DjVuChunkIds.Navm, navM);
                }
                writer.Complete();
                return output.ToArray();
            }
        }

        private static byte[] RewriteRoot(byte[] document, Func<DjVuChunkNode, bool> keep) {
            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType != DjVuDocumentType.Bundled) {
                    return document;
                }

                using (var output = new MemoryStream())
                using (DjVuWriter writer = DjVuWriter.Create(output)) {
                    writer.WriteHeader(parsed.Header.FormType);
                    foreach (DjVuChunkNode chunk in parsed.Chunks) {
                        if (keep(chunk)) {
                            WriteNode(writer, parsed, chunk);
                        }
                    }
                    writer.Complete();
                    return output.ToArray();
                }
            }
        }

        private static byte[] WriteForm(
            string formType,
            IReadOnlyList<DjVuChunkNode> chunks,
            IReadOnlyList<string> oldIds,
            string newId,
            byte[] data,
            DjVuDocument document) {

            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(formType);
                WriteChunksReplace(writer, document, chunks, oldIds, newId, data);
                writer.Complete();
                return output.ToArray();
            }
        }

        private static byte[] WriteFormRemove(
            string formType,
            IReadOnlyList<DjVuChunkNode> chunks,
            IReadOnlyList<string> chunkIds,
            DjVuDocument document) {

            using (var output = new MemoryStream())
            using (DjVuWriter writer = DjVuWriter.Create(output)) {
                writer.WriteHeader(formType);
                WriteChunksRemove(writer, document, chunks, chunkIds);
                writer.Complete();
                return output.ToArray();
            }
        }

        private static void WriteChunksReplace(
            DjVuWriter writer,
            DjVuDocument document,
            IReadOnlyList<DjVuChunkNode> chunks,
            IReadOnlyList<string> oldIds,
            string newId,
            byte[] data) {

            bool replaced = false;
            foreach (DjVuChunkNode chunk in chunks) {
                if (!chunk.IsForm && IsReplaced(chunk.Id, oldIds)) {
                    if (!replaced) {
                        writer.WriteChunk(newId, data);
                        replaced = true;
                    }
                    continue;
                }

                WriteNode(writer, document, chunk);
            }

            if (!replaced) {
                writer.WriteChunk(newId, data);
            }
        }

        private static void WriteChunksRemove(
            DjVuWriter writer,
            DjVuDocument document,
            IReadOnlyList<DjVuChunkNode> chunks,
            IReadOnlyList<string> chunkIds) {

            foreach (DjVuChunkNode chunk in chunks) {
                if (!chunk.IsForm && IsReplaced(chunk.Id, chunkIds)) {
                    continue;
                }

                WriteNode(writer, document, chunk);
            }
        }

        private static void WriteNode(DjVuWriter writer, DjVuDocument document, DjVuChunkNode node) {
            if (node.IsForm) {
                writer.BeginForm(node.FormType!);
                foreach (DjVuChunkNode child in node.Children) {
                    WriteNode(writer, document, child);
                }
                writer.EndForm();
            } else {
                writer.WriteChunk(node.Id, document.ReadChunkData(node));
            }
        }

        private static bool IsPageForm(DjVuChunkNode node) {
            return node.IsForm
                && string.Equals(node.FormType, DjVuChunkIds.FormDjVu, StringComparison.Ordinal);
        }

        private static bool IsReplaced(string id, IReadOnlyList<string> ids) {
            for (int i = 0; i < ids.Count; i++) {
                if (string.Equals(id, ids[i], StringComparison.Ordinal)) {
                    return true;
                }
            }
            return false;
        }

        private static void PatchDirmOffsets(byte[] data, int dirMDataOffset, IReadOnlyList<long> pageOffsets) {
            if (pageOffsets.Count == 0) {
                return;
            }
            if (dirMDataOffset + 3 + pageOffsets.Count * 4 > data.Length) {
                throw new DjVuFormatException("The DIRM chunk is too short for page offsets.");
            }

            for (int i = 0; i < pageOffsets.Count; i++) {
                if (pageOffsets[i] > uint.MaxValue) {
                    throw new DjVuLimitExceededException("The bundled document is too large.");
                }
                int offset = dirMDataOffset + 3 + i * 4;
                uint value = (uint)pageOffsets[i];
                data[offset] = (byte)(value >> 24);
                data[offset + 1] = (byte)(value >> 16);
                data[offset + 2] = (byte)(value >> 8);
                data[offset + 3] = (byte)value;
            }
        }
    }
}






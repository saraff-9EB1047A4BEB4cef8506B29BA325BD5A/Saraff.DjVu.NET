// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu;

namespace Saraff.DjVu.Tiff {

    internal static class IndirectPathPolicy {

        internal static void ValidateDocumentName(string name) {
            DjVuIndirectPathPolicy.ValidateRelativeName(name);
        }

        internal static void ValidateRelativeName(string name) {
            DjVuIndirectPathPolicy.ValidateRelativeName(name);
        }

        internal static string ValidateOutputDirectory(string directory) {
            string fullPath = Path.GetFullPath(directory);
            if (File.Exists(fullPath)) {
                throw new ArgumentException("The output path is a file, not a directory.", nameof(directory));
            }
            return fullPath;
        }

        internal static void ValidateIndirectDocument(string indexPath, DjVuToTiffOptions options) {
            DjVuIndirectPathPolicy.ValidateIndirectDocument(
                indexPath,
                new DjVuReaderOptions {
                    IndirectRoot = options.IndirectRoot,
                    MaxIndirectFiles = options.MaxIndirectFiles,
                    MaxIndirectBytes = options.MaxIndirectBytes,
                    AllowReparsePoints = options.AllowReparsePoints
                });
        }

        internal static string ResolveWithin(string baseDirectory, string name) {
            return DjVuIndirectPathPolicy.ResolveWithin(baseDirectory, name);
        }
    }
}

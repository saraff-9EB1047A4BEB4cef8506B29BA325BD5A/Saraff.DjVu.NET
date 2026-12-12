// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Text;

namespace Saraff.DjVu {

    internal static class DjVuMetadataText {

        public static string Serialize(IReadOnlyDictionary<string, string> metadata) {
            if (metadata == null) {
                throw new ArgumentNullException(nameof(metadata));
            }

            var keys = new List<string>(metadata.Keys);
            keys.Sort(StringComparer.Ordinal);

            var builder = new StringBuilder("(metadata");
            foreach (string key in keys) {
                ValidateKey(key);
                builder.Append(" (");
                builder.Append(key);
                builder.Append(' ');
                new DjVuSString(metadata[key] ?? string.Empty).Write(builder);
                builder.Append(')');
            }
            builder.Append(')');
            return builder.ToString();
        }

        private static void ValidateKey(string key) {
            if (string.IsNullOrEmpty(key)) {
                throw new ArgumentException("Metadata keys cannot be empty.");
            }
            foreach (char c in key) {
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != '#') {
                    throw new ArgumentException(
                        $"Metadata key '{key}' contains an unsupported character.",
                        nameof(key));
                }
            }
        }
    }
}

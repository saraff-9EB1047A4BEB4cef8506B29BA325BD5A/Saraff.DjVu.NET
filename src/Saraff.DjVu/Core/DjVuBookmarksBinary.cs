// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Saraff.DjVu {

    internal static class DjVuBookmarksBinary {

        public static byte[] Serialize(IEnumerable<DjVuBookmark> bookmarks) {
            if (bookmarks == null) {
                throw new ArgumentNullException(nameof(bookmarks));
            }

            using (var stream = new MemoryStream()) {
                using (var writer = new BinaryWriter(stream, Encoding.UTF8, true)) {
                    var list = new List<DjVuBookmark>(bookmarks);
                    WriteList(writer, list);
                }
                return stream.ToArray();
            }
        }

        private static void WriteList(BinaryWriter writer, IReadOnlyList<DjVuBookmark> bookmarks) {
            writer.Write(bookmarks.Count);
            foreach (DjVuBookmark bookmark in bookmarks) {
                if (bookmark == null) {
                    throw new ArgumentException("A bookmark cannot be null.", nameof(bookmarks));
                }

                byte[] title = Encoding.UTF8.GetBytes(bookmark.Title);
                byte[] target = Encoding.UTF8.GetBytes(bookmark.Target);
                writer.Write(title.Length);
                writer.Write(title);
                writer.Write(target.Length);
                writer.Write(target);
                WriteList(writer, bookmark.Children);
            }
        }
    }
}

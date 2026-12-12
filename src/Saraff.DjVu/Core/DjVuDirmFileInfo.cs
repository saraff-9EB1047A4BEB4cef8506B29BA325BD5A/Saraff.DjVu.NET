// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

namespace Saraff.DjVu {

    internal enum DjVuDirmFileType {
        Include = 0,
        Page = 1,
        Thumbnails = 2,
        SharedAnnotation = 3
    }

    internal sealed class DjVuDirmFileInfo {

        public DjVuDirmFileInfo(string name, DjVuDirmFileType type, int size) {
            this.Name = name;
            this.Type = type;
            this.Size = size;
        }

        public string Name { get; }

        public DjVuDirmFileType Type { get; }

        public int Size { get; }
    }
}

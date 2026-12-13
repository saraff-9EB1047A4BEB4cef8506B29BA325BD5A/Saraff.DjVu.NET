// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using Saraff.Tiff.Compression.Ccitt;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Provides the default TIFF codec registry used by the DjVu/TIFF bridge.</para>
    /// <para>Предоставляет реестр кодеков TIFF по умолчанию, используемый мостом DjVu/TIFF.</para>
    /// </summary>
    public static class TiffDjVuCodecs {

        /// <summary>
        /// <para>Creates a codec registry that contains the built-in TIFF codecs and the CCITT RLE, Group 3, and Group 4 codecs.</para>
        /// <para>Создает реестр кодеков, содержащий встроенные кодеки TIFF и кодеки CCITT RLE, Group 3 и Group 4.</para>
        /// </summary>
        /// <returns>
        /// <para>A new codec registry with the default bridge codecs registered.</para>
        /// <para>Новый реестр кодеков с зарегистрированными кодеками моста по умолчанию.</para>
        /// </returns>
        public static TiffCodecRegistry CreateRegistry() {
            var registry = new TiffCodecRegistry();
            CcittCodecs.Register(registry);
            return registry;
        }
    }
}

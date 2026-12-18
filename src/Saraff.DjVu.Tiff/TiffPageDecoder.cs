// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Threading;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Decodes TIFF pages into DjVu rasters for preview and image editing.</para>
    /// <para>Декодирует страницы TIFF в растры DjVu для предпросмотра и редактирования изображений.</para>
    /// </summary>
    public static class TiffPageDecoder {

        /// <summary>
        /// <para>Decodes a page from a TIFF file. The returned bitmap is normalized to top-left orientation.</para>
        /// <para>Декодирует страницу из файла TIFF. Возвращаемый растр нормализуется к ориентации top-left.</para>
        /// </summary>
        /// <param name="path">
        /// <para>The path to the TIFF file.</para>
        /// <para>Путь к файлу TIFF.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based index among the decoded TIFF pages; reduced and mask images are skipped unless <see cref="TiffToDjVuOptions.IncludeReducedImages"/> is enabled.</para>
        /// <para>Отсчитываемый от нуля индекс среди декодируемых страниц TIFF; уменьшенные изображения и маски пропускаются, если не включен <see cref="TiffToDjVuOptions.IncludeReducedImages"/>.</para>
        /// </param>
        /// <param name="options">
        /// <para>The decoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры декодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <param name="cancellationToken">
        /// <para>The token used to cancel decoding.</para>
        /// <para>Токен для отмены декодирования.</para>
        /// </param>
        /// <returns>
        /// <para>The decoded bitmap in top-left orientation.</para>
        /// <para>Декодированный растр в ориентации top-left.</para>
        /// </returns>
        public static DjVuBitmap DecodeFile(
            string path,
            int pageIndex = 0,
            TiffToDjVuOptions? options = null,
            CancellationToken cancellationToken = default) {

            if (path == null) {
                throw new ArgumentNullException(nameof(path));
            }
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                return DecodePage(stream, pageIndex, options, cancellationToken);
            }
        }

        /// <summary>
        /// <para>Decodes a page from a TIFF stream, leaving the stream open. The returned bitmap is normalized to top-left orientation.</para>
        /// <para>Декодирует страницу из потока TIFF, оставляя поток открытым. Возвращаемый растр нормализуется к ориентации top-left.</para>
        /// </summary>
        /// <param name="stream">
        /// <para>The readable and seekable TIFF input stream. The stream is left open.</para>
        /// <para>Входной поток TIFF, доступный для чтения и поиска. Поток остается открытым.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based index among the decoded TIFF pages; reduced and mask images are skipped unless <see cref="TiffToDjVuOptions.IncludeReducedImages"/> is enabled.</para>
        /// <para>Отсчитываемый от нуля индекс среди декодируемых страниц TIFF; уменьшенные изображения и маски пропускаются, если не включен <see cref="TiffToDjVuOptions.IncludeReducedImages"/>.</para>
        /// </param>
        /// <param name="options">
        /// <para>The decoding options, or <see langword="null"/> to use the defaults. Orientation is always normalized.</para>
        /// <para>Параметры декодирования или <see langword="null"/> для использования значений по умолчанию. Ориентация всегда нормализуется.</para>
        /// </param>
        /// <param name="cancellationToken">
        /// <para>The token used to cancel decoding.</para>
        /// <para>Токен для отмены декодирования.</para>
        /// </param>
        /// <returns>
        /// <para>The decoded bitmap in top-left orientation.</para>
        /// <para>Декодированный растр в ориентации top-left.</para>
        /// </returns>
        public static DjVuBitmap DecodePage(
            Stream stream,
            int pageIndex = 0,
            TiffToDjVuOptions? options = null,
            CancellationToken cancellationToken = default) {

            if (stream == null) {
                throw new ArgumentNullException(nameof(stream));
            }
            if (pageIndex < 0) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }
            TiffToDjVuOptions settings = NormalizeOptions(options ?? new TiffToDjVuOptions());
            using (TiffReader reader = TiffReader.Create(stream, new TiffReaderOptions {
                LeaveOpen = true,
                Codecs = settings.Codecs,
                BaseOffset = settings.BaseOffset
            })) {
                reader.ReadHeader();
                int index = 0;
                foreach (TiffPageInfo page in TiffDirectoryReader.ReadPages(
                    reader,
                    settings,
                    cancellationToken)) {
                    using (page) {
                        if (!settings.IncludeReducedImages && TiffDirectoryReader.IsReducedOrMask(page)) {
                            continue;
                        }
                        if (index == pageIndex) {
                            return TiffRasterBuilder.Build(page, reader, settings, cancellationToken);
                        }
                        index++;
                    }
                }
            }
            throw new ArgumentOutOfRangeException(
                nameof(pageIndex),
                "The TIFF file does not contain page index " + pageIndex + ".");
        }

        private static TiffToDjVuOptions NormalizeOptions(TiffToDjVuOptions options) {
            if (options.OrientationHandling == DjVuOrientationHandling.Normalize) {
                return options;
            }
            return new TiffToDjVuOptions {
                DpiFallback = options.DpiFallback,
                DpiSelection = options.DpiSelection,
                DpiOverride = options.DpiOverride,
                InvertBilevel = options.InvertBilevel,
                OrientationHandling = DjVuOrientationHandling.Normalize,
                AllowSeparatePlanes = options.AllowSeparatePlanes,
                AllowTiles = options.AllowTiles,
                AllowMirror = options.AllowMirror,
                IncludeReducedImages = options.IncludeReducedImages,
                MaxSubIfdDepth = options.MaxSubIfdDepth,
                MaxPages = options.MaxPages,
                MaxStripsPerPage = options.MaxStripsPerPage,
                MaxTilesPerPage = options.MaxTilesPerPage,
                MaxTagsPerPage = options.MaxTagsPerPage,
                MaxPixels = options.MaxPixels,
                MaxPageBytes = options.MaxPageBytes,
                BaseOffset = options.BaseOffset,
                TempDirectory = options.TempDirectory,
                MaxTotalBytes = options.MaxTotalBytes,
                ReadSidecar = options.ReadSidecar,
                SidecarPath = options.SidecarPath,
                IgnoreInvalidSidecar = options.IgnoreInvalidSidecar,
                Codecs = options.Codecs,
                EncoderOptions = options.EncoderOptions
            };
        }
    }
}

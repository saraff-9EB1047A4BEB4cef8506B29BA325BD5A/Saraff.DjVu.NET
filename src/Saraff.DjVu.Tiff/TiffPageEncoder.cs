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
    /// <para>Encodes a single DjVu raster into a TIFF stream.</para>
    /// <para>Кодирует один растровый слой DjVu в поток TIFF.</para>
    /// </summary>
    public static class TiffPageEncoder {

        /// <summary>
        /// <para>Encodes a bitmap as a single-page TIFF, leaving the output stream open.</para>
        /// <para>Кодирует растр как одностраничный TIFF, оставляя выходной поток открытым.</para>
        /// </summary>
        /// <param name="bitmap">
        /// <para>The raster to encode.</para>
        /// <para>Кодируемый растровый слой.</para>
        /// </param>
        /// <param name="output">
        /// <para>The writable and seekable TIFF output stream. The stream is left open and may contain partial data if encoding is cancelled.</para>
        /// <para>Выходной поток TIFF, доступный для записи и поиска. Поток остается открытым и может содержать частичные данные при отмене.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <param name="cancellationToken">
        /// <para>The token used to cancel encoding.</para>
        /// <para>Токен для отмены кодирования.</para>
        /// </param>
        public static void EncodePage(
            DjVuBitmap bitmap,
            Stream output,
            DjVuToTiffOptions? options = null,
            CancellationToken cancellationToken = default) {

            if (bitmap == null) {
                throw new ArgumentNullException(nameof(bitmap));
            }
            if (output == null) {
                throw new ArgumentNullException(nameof(output));
            }
            if (!output.CanWrite || !output.CanSeek) {
                throw new ArgumentException("The TIFF output stream must be writable and seekable.", nameof(output));
            }
            options ??= new DjVuToTiffOptions();
            cancellationToken.ThrowIfCancellationRequested();
            using (TiffWriter writer = TiffWriter.Create(output, new TiffWriterOptions {
                LeaveOpen = true,
                ByteOrder = options.BigEndian ? TiffByteOrder.BigEndian : TiffByteOrder.LittleEndian,
                Codecs = options.Codecs,
                BaseOffset = options.BaseOffset
            })) {
                TiffHandle header = writer.WriteHeader();
                TiffPageWriter.WritePage(
                    writer,
                    header,
                    bitmap,
                    options,
                    0,
                    1,
                    TiffOrientation.TOPLEFT,
                    tagValues: null,
                    cancellationToken: cancellationToken);
                writer.Flush();
            }
        }
    }
}

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;

namespace Saraff.DjVu.Tiff {

    /// <summary>
    /// <para>Represents an error that occurred while reading, validating, or writing a DjVu/TIFF sidecar.</para>
    /// <para>Представляет ошибку при чтении, проверке или записи sidecar DjVu/TIFF.</para>
    /// </summary>
    public sealed class DjVuTiffSidecarException : Exception {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuTiffSidecarException"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuTiffSidecarException"/>.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The error message.</para>
        /// <para>Сообщение об ошибке.</para>
        /// </param>
        public DjVuTiffSidecarException(string message)
            : base(message) {
        }

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuTiffSidecarException"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuTiffSidecarException"/>.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The error message.</para>
        /// <para>Сообщение об ошибке.</para>
        /// </param>
        /// <param name="innerException">
        /// <para>The exception that caused this error.</para>
        /// <para>Исключение, вызвавшее эту ошибку.</para>
        /// </param>
        public DjVuTiffSidecarException(string message, Exception? innerException)
            : base(message, innerException) {
        }
    }
}

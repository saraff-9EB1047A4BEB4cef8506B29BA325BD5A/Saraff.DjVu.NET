// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Serves as the base class for all DjVu-related exceptions.</para>
    /// <para>Служит базовым классом для всех исключений, связанных с DjVu.</para>
    /// </summary>
    public class DjVuException : Exception {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuException"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuException"/>.</para>
        /// </summary>
        public DjVuException() {
        }

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuException"/> class with a message.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuException"/> с сообщением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        public DjVuException(string message) : base(message) {
        }

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuException"/> class with a message and an inner exception.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuException"/> с сообщением и внутренним исключением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        /// <param name="innerException">
        /// <para>The exception that caused the current exception.</para>
        /// <para>Исключение, вызвавшее текущее исключение.</para>
        /// </param>
        public DjVuException(string message, Exception innerException) : base(message, innerException) {
        }
    }

    /// <summary>
    /// <para>The exception that is thrown when a DjVu document is malformed.</para>
    /// <para>Исключение, создаваемое при нарушении формата документа DjVu.</para>
    /// </summary>
    public sealed class DjVuFormatException : DjVuException {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuFormatException"/> class with a message.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuFormatException"/> с сообщением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        public DjVuFormatException(string message) : base(message) {
        }

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuFormatException"/> class with a message and an offset.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuFormatException"/> с сообщением и смещением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        /// <param name="offset">
        /// <para>The stream offset at which the format error was detected.</para>
        /// <para>Смещение в потоке, на котором обнаружена ошибка формата.</para>
        /// </param>
        public DjVuFormatException(string message, long offset) : base(message) {
            this.Offset = offset;
        }

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuFormatException"/> class with a message, an offset, and an inner exception.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuFormatException"/> с сообщением, смещением и внутренним исключением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        /// <param name="offset">
        /// <para>The stream offset at which the format error was detected.</para>
        /// <para>Смещение в потоке, на котором обнаружена ошибка формата.</para>
        /// </param>
        /// <param name="innerException">
        /// <para>The exception that caused the current exception.</para>
        /// <para>Исключение, вызвавшее текущее исключение.</para>
        /// </param>
        public DjVuFormatException(string message, long offset, Exception innerException)
            : base(message, innerException) {
            this.Offset = offset;
        }

        /// <summary>
        /// <para>Gets the stream offset at which the format error was detected, or -1 when unknown.</para>
        /// <para>Возвращает смещение в потоке, на котором обнаружена ошибка формата, или -1, если оно неизвестно.</para>
        /// </summary>
        public long Offset { get; } = -1;
    }

    /// <summary>
    /// <para>The exception that is thrown when a configured size or count limit is exceeded.</para>
    /// <para>Исключение, создаваемое при превышении настроенного ограничения размера или количества.</para>
    /// </summary>
    public sealed class DjVuLimitExceededException : DjVuException {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuLimitExceededException"/> class with a message.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuLimitExceededException"/> с сообщением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        public DjVuLimitExceededException(string message) : base(message) {
        }
    }

    /// <summary>
    /// <para>The exception that is thrown when no suitable DjVu backend is available.</para>
    /// <para>Исключение, создаваемое при отсутствии подходящего механизма DjVu.</para>
    /// </summary>
    public sealed class DjVuBackendUnavailableException : DjVuException {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuBackendUnavailableException"/> class with a message.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuBackendUnavailableException"/> с сообщением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        public DjVuBackendUnavailableException(string message) : base(message) {
        }

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuBackendUnavailableException"/> class with a message and an inner exception.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuBackendUnavailableException"/> с сообщением и внутренним исключением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        /// <param name="innerException">
        /// <para>The exception that caused the current exception.</para>
        /// <para>Исключение, вызвавшее текущее исключение.</para>
        /// </param>
        public DjVuBackendUnavailableException(string message, Exception innerException)
            : base(message, innerException) {
        }
    }

    /// <summary>
    /// <para>The exception that is thrown when DjVu encoding fails.</para>
    /// <para>Исключение, создаваемое при сбое кодирования DjVu.</para>
    /// </summary>
    public sealed class DjVuEncodingException : DjVuException {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuEncodingException"/> class with a message.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuEncodingException"/> с сообщением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        public DjVuEncodingException(string message) : base(message) {
        }

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuEncodingException"/> class with a message and an inner exception.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuEncodingException"/> с сообщением и внутренним исключением.</para>
        /// </summary>
        /// <param name="message">
        /// <para>The message that describes the error.</para>
        /// <para>Сообщение, описывающее ошибку.</para>
        /// </param>
        /// <param name="innerException">
        /// <para>The exception that caused the current exception.</para>
        /// <para>Исключение, вызвавшее текущее исключение.</para>
        /// </param>
        public DjVuEncodingException(string message, Exception innerException)
            : base(message, innerException) {
        }
    }
}

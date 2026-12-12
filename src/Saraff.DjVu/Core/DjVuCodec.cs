// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Provides contextual information about a DjVu chunk being encoded or decoded.</para>
    /// <para>Предоставляет контекстные сведения о чанке DjVu при кодировании или декодировании.</para>
    /// </summary>
    public sealed class DjVuCodecContext {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuCodecContext"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuCodecContext"/>.</para>
        /// </summary>
        /// <param name="width">
        /// <para>The image width in pixels.</para>
        /// <para>Ширина изображения в пикселях.</para>
        /// </param>
        /// <param name="height">
        /// <para>The image height in pixels.</para>
        /// <para>Высота изображения в пикселях.</para>
        /// </param>
        /// <param name="dpi">
        /// <para>The image resolution in dots per inch.</para>
        /// <para>Разрешение изображения в точках на дюйм.</para>
        /// </param>
        /// <param name="pageType">
        /// <para>The encoding type of the page.</para>
        /// <para>Тип кодирования страницы.</para>
        /// </param>
        /// <param name="rotation">
        /// <para>The page rotation.</para>
        /// <para>Поворот страницы.</para>
        /// </param>
        /// <param name="chunkSerial">
        /// <para>The serial number of the chunk within its sequence.</para>
        /// <para>Порядковый номер чанка в его последовательности.</para>
        /// </param>
        /// <param name="chunkSlices">
        /// <para>The total number of slices in the chunk sequence.</para>
        /// <para>Общее число фрагментов в последовательности чанков.</para>
        /// </param>
        /// <param name="tags">
        /// <para>Additional codec-specific tags, or <see langword="null"/> when there are none.</para>
        /// <para>Дополнительные теги кодеков или <see langword="null"/>, если их нет.</para>
        /// </param>
        public DjVuCodecContext(
            int width,
            int height,
            int dpi = 0,
            DjVuPageType pageType = DjVuPageType.Unknown,
            DjVuRotation rotation = DjVuRotation.None,
            int chunkSerial = 0,
            int chunkSlices = 0,
            IReadOnlyDictionary<string, object>? tags = null) {

            this.Width = width;
            this.Height = height;
            this.Dpi = dpi;
            this.PageType = pageType;
            this.Rotation = rotation;
            this.ChunkSerial = chunkSerial;
            this.ChunkSlices = chunkSlices;
            this.Tags = tags ?? EmptyTags;
        }

        private static readonly IReadOnlyDictionary<string, object> EmptyTags =
            new Dictionary<string, object>();

        /// <summary>
        /// <para>Gets the image width in pixels.</para>
        /// <para>Возвращает ширину изображения в пикселях.</para>
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// <para>Gets the image height in pixels.</para>
        /// <para>Возвращает высоту изображения в пикселях.</para>
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// <para>Gets the image resolution in dots per inch.</para>
        /// <para>Возвращает разрешение изображения в точках на дюйм.</para>
        /// </summary>
        public int Dpi { get; }

        /// <summary>
        /// <para>Gets the encoding type of the page.</para>
        /// <para>Возвращает тип кодирования страницы.</para>
        /// </summary>
        public DjVuPageType PageType { get; }

        /// <summary>
        /// <para>Gets the page rotation.</para>
        /// <para>Возвращает поворот страницы.</para>
        /// </summary>
        public DjVuRotation Rotation { get; }

        /// <summary>
        /// <para>Gets the serial number of the chunk within its sequence.</para>
        /// <para>Возвращает порядковый номер чанка в его последовательности.</para>
        /// </summary>
        public int ChunkSerial { get; }

        /// <summary>
        /// <para>Gets the total number of slices in the chunk sequence.</para>
        /// <para>Возвращает общее число фрагментов в последовательности чанков.</para>
        /// </summary>
        public int ChunkSlices { get; }

        /// <summary>
        /// <para>Gets additional codec-specific tags.</para>
        /// <para>Возвращает дополнительные теги, зависящие от кодека.</para>
        /// </summary>
        public IReadOnlyDictionary<string, object> Tags { get; }
    }

    /// <summary>
    /// <para>Represents the result of a DjVu chunk codec operation.</para>
    /// <para>Представляет результат операции кодека чанка DjVu.</para>
    /// </summary>
    public sealed class DjVuCodecResult {

        private DjVuCodecResult(byte[]? data, DjVuBitmap? bitmap) {
            this.Data = data;
            this.Bitmap = bitmap;
        }

        /// <summary>
        /// <para>Gets the encoded chunk data, or <see langword="null"/> when the result contains a bitmap.</para>
        /// <para>Возвращает закодированные данные чанка или <see langword="null"/>, если результат содержит растровое изображение.</para>
        /// </summary>
        public byte[]? Data { get; }

        /// <summary>
        /// <para>Gets the decoded bitmap, or <see langword="null"/> when the result contains chunk data.</para>
        /// <para>Возвращает декодированное растровое изображение или <see langword="null"/>, если результат содержит данные чанка.</para>
        /// </summary>
        public DjVuBitmap? Bitmap { get; }

        /// <summary>
        /// <para>Gets a value indicating whether the result contains chunk data.</para>
        /// <para>Возвращает значение, указывающее, содержит ли результат данные чанка.</para>
        /// </summary>
        public bool IsData => this.Data != null;

        /// <summary>
        /// <para>Gets a value indicating whether the result contains a bitmap.</para>
        /// <para>Возвращает значение, указывающее, содержит ли результат растровое изображение.</para>
        /// </summary>
        public bool IsBitmap => this.Bitmap != null;

        /// <summary>
        /// <para>Creates a result that contains encoded chunk data.</para>
        /// <para>Создает результат, содержащий закодированные данные чанка.</para>
        /// </summary>
        /// <param name="data">
        /// <para>The encoded chunk data.</para>
        /// <para>Закодированные данные чанка.</para>
        /// </param>
        /// <returns>
        /// <para>A result that contains the specified data.</para>
        /// <para>Результат, содержащий указанные данные.</para>
        /// </returns>
        public static DjVuCodecResult FromData(byte[] data) {
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }
            return new DjVuCodecResult(data, null);
        }

        /// <summary>
        /// <para>Creates a result that contains a decoded bitmap.</para>
        /// <para>Создает результат, содержащий декодированное растровое изображение.</para>
        /// </summary>
        /// <param name="bitmap">
        /// <para>The decoded bitmap.</para>
        /// <para>Декодированное растровое изображение.</para>
        /// </param>
        /// <returns>
        /// <para>A result that contains the specified bitmap.</para>
        /// <para>Результат, содержащий указанное растровое изображение.</para>
        /// </returns>
        public static DjVuCodecResult FromBitmap(DjVuBitmap bitmap) {
            if (bitmap == null) {
                throw new ArgumentNullException(nameof(bitmap));
            }
            return new DjVuCodecResult(null, bitmap);
        }
    }

    /// <summary>
    /// <para>Defines a codec that encodes and decodes a specific DjVu chunk type.</para>
    /// <para>Определяет кодек, кодирующий и декодирующий определенный тип чанка DjVu.</para>
    /// </summary>
    public interface IDjVuChunkCodec {

        /// <summary>
        /// <para>Gets the four-character DjVu chunk identifier handled by the codec.</para>
        /// <para>Возвращает четырехсимвольный идентификатор чанка DjVu, обрабатываемого кодеком.</para>
        /// </summary>
        string ChunkId { get; }

        /// <summary>
        /// <para>Gets a value indicating whether the codec supports decoding.</para>
        /// <para>Возвращает значение, указывающее, поддерживает ли кодек декодирование.</para>
        /// </summary>
        bool CanDecode { get; }

        /// <summary>
        /// <para>Gets a value indicating whether the codec supports encoding.</para>
        /// <para>Возвращает значение, указывающее, поддерживает ли кодек кодирование.</para>
        /// </summary>
        bool CanEncode { get; }

        /// <summary>
        /// <para>Decodes a DjVu chunk payload.</para>
        /// <para>Декодирует данные чанка DjVu.</para>
        /// </summary>
        /// <param name="data">
        /// <para>The chunk payload to decode.</para>
        /// <para>Данные чанка для декодирования.</para>
        /// </param>
        /// <param name="context">
        /// <para>The codec context.</para>
        /// <para>Контекст кодека.</para>
        /// </param>
        /// <returns>
        /// <para>The decoded result.</para>
        /// <para>Результат декодирования.</para>
        /// </returns>
        DjVuCodecResult Decode(byte[] data, DjVuCodecContext context);

        /// <summary>
        /// <para>Encodes a value into one or more DjVu chunk payloads.</para>
        /// <para>Кодирует значение в один или несколько фрагментов данных чанка DjVu.</para>
        /// </summary>
        /// <param name="value">
        /// <para>The value to encode.</para>
        /// <para>Значение для кодирования.</para>
        /// </param>
        /// <param name="context">
        /// <para>The codec context.</para>
        /// <para>Контекст кодека.</para>
        /// </param>
        /// <returns>
        /// <para>The encoded chunk payloads.</para>
        /// <para>Закодированные данные чанков.</para>
        /// </returns>
        IReadOnlyList<byte[]> Encode(DjVuCodecResult value, DjVuCodecContext context);
    }

    /// <summary>
    /// <para>Maintains a thread-safe collection of DjVu chunk codecs.</para>
    /// <para>Содержит потокобезопасную коллекцию кодеков чанков DjVu.</para>
    /// </summary>
    public sealed class DjVuCodecRegistry {

        private readonly Dictionary<string, IDjVuChunkCodec> _codecs =
            new Dictionary<string, IDjVuChunkCodec>(StringComparer.Ordinal);
        private readonly object _sync = new object();

        /// <summary>
        /// <para>Gets the shared default codec registry.</para>
        /// <para>Возвращает общий реестр кодеков по умолчанию.</para>
        /// </summary>
        public static DjVuCodecRegistry Default { get; } = new DjVuCodecRegistry();

        /// <summary>
        /// <para>Creates an empty codec registry.</para>
        /// <para>Создает пустой реестр кодеков.</para>
        /// </summary>
        /// <returns>
        /// <para>The new empty registry.</para>
        /// <para>Новый пустой реестр.</para>
        /// </returns>
        public static DjVuCodecRegistry CreateEmpty() {
            return new DjVuCodecRegistry();
        }

        /// <summary>
        /// <para>Registers a codec, replacing any existing codec with the same chunk identifier.</para>
        /// <para>Регистрирует кодек, заменяя существующий кодек с тем же идентификатором чанка.</para>
        /// </summary>
        /// <param name="codec">
        /// <para>The codec to register.</para>
        /// <para>Регистрируемый кодек.</para>
        /// </param>
        public void RegisterOrReplace(IDjVuChunkCodec codec) {
            if (codec == null) {
                throw new ArgumentNullException(nameof(codec));
            }
            if (string.IsNullOrEmpty(codec.ChunkId) || codec.ChunkId.Length != 4) {
                throw new ArgumentException("A DjVu chunk identifier must contain exactly four characters.", nameof(codec));
            }

            lock (this._sync) {
                this._codecs[codec.ChunkId] = codec;
            }
        }

        /// <summary>
        /// <para>Tries to get the codec registered for the specified chunk identifier.</para>
        /// <para>Пытается получить кодек, зарегистрированный для указанного идентификатора чанка.</para>
        /// </summary>
        /// <param name="chunkId">
        /// <para>The four-character chunk identifier.</para>
        /// <para>Четырехсимвольный идентификатор чанка.</para>
        /// </param>
        /// <param name="codec">
        /// <para>When this method returns, contains the registered codec or <see langword="null"/>.</para>
        /// <para>При возврате метода содержит зарегистрированный кодек или <see langword="null"/>.</para>
        /// </param>
        /// <returns>
        /// <para><see langword="true"/> when a codec was found; otherwise, <see langword="false"/>.</para>
        /// <para><see langword="true"/>, если кодек найден; в противном случае <see langword="false"/>.</para>
        /// </returns>
        public bool TryGet(string chunkId, out IDjVuChunkCodec? codec) {
            if (chunkId == null) {
                throw new ArgumentNullException(nameof(chunkId));
            }

            lock (this._sync) {
                return this._codecs.TryGetValue(chunkId, out codec);
            }
        }

        /// <summary>
        /// <para>Removes the codec registered for the specified chunk identifier.</para>
        /// <para>Удаляет кодек, зарегистрированный для указанного идентификатора чанка.</para>
        /// </summary>
        /// <param name="chunkId">
        /// <para>The four-character chunk identifier.</para>
        /// <para>Четырехсимвольный идентификатор чанка.</para>
        /// </param>
        /// <returns>
        /// <para><see langword="true"/> when a codec was removed; otherwise, <see langword="false"/>.</para>
        /// <para><see langword="true"/>, если кодек удален; в противном случае <see langword="false"/>.</para>
        /// </returns>
        public bool Remove(string chunkId) {
            if (chunkId == null) {
                throw new ArgumentNullException(nameof(chunkId));
            }

            lock (this._sync) {
                return this._codecs.Remove(chunkId);
            }
        }

        /// <summary>
        /// <para>Gets the identifiers of all registered codecs.</para>
        /// <para>Возвращает идентификаторы всех зарегистрированных кодеков.</para>
        /// </summary>
        public IReadOnlyCollection<string> ChunkIds {
            get {
                lock (this._sync) {
                    return new List<string>(this._codecs.Keys);
                }
            }
        }
    }
}

// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Saraff.DjVu.Cli;
using Saraff.DjVu.Native;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Encodes bitmaps, pages, and documents in the DjVu format and edits existing DjVu data.</para>
    /// <para>Кодирует растровые изображения, страницы и документы в формате DjVu и изменяет существующие данные DjVu.</para>
    /// </summary>
    public sealed class DjVuEncoder {

        private readonly DjVuEncoderOptions _options;
        private readonly NativeDjVuEncoderBackend _native;
        private readonly CliDjVuEncoderBackend _cli;
        private readonly CliDjVuTextBackend _text;

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuEncoder"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuEncoder"/>.</para>
        /// </summary>
        /// <param name="options">
        /// <para>The encoder options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодера или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        public DjVuEncoder(DjVuEncoderOptions? options = null) {
            this._options = options ?? new DjVuEncoderOptions();
            if (this._options.Cli == null) {
                this._options.Cli = new DjVuCliOptions();
            }
            this._native = new NativeDjVuEncoderBackend();
            this._cli = new CliDjVuEncoderBackend(this._options.Cli);
            this._text = new CliDjVuTextBackend(this._options.Cli);
        }

        /// <summary>
        /// <para>Creates a new DjVu encoder.</para>
        /// <para>Создает новый кодер DjVu.</para>
        /// </summary>
        /// <param name="options">
        /// <para>The encoder options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодера или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The created encoder.</para>
        /// <para>Созданный кодер.</para>
        /// </returns>
        public static DjVuEncoder Create(DjVuEncoderOptions? options = null) {
            return new DjVuEncoder(options);
        }

        /// <summary>
        /// <para>Gets the options used by the encoder.</para>
        /// <para>Возвращает параметры, используемые кодером.</para>
        /// </summary>
        public DjVuEncoderOptions Options => this._options;

        /// <summary>
        /// <para>Encodes a bilevel bitmap as a bitonal DjVu page.</para>
        /// <para>Кодирует двухуровневое растровое изображение как битональную страницу DjVu.</para>
        /// </summary>
        /// <param name="bitmap">
        /// <para>The bilevel bitmap to encode.</para>
        /// <para>Двухуровневое растровое изображение для кодирования.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The encoded single-page DjVu document.</para>
        /// <para>Закодированный одностраничный документ DjVu.</para>
        /// </returns>
        public byte[] EncodePage(DjVuBitmap bitmap, DjVuEncodeOptions? options = null) {
            if (bitmap == null) {
                throw new ArgumentNullException(nameof(bitmap));
            }
            if (!IsBitonal(bitmap.PixelFormat)) {
                throw new NotSupportedException(
                    "EncodePage expects a bilevel bitmap. Use EncodePhotoPage for photo pages.");
            }

            options ??= new DjVuEncodeOptions();
            options.CancellationToken.ThrowIfCancellationRequested();
            ValidateSize(bitmap, options);
            int dpi = ResolveDpi(bitmap, options, 1200);

            byte[] sjbz = this.EncodeSjbz(bitmap, dpi, options);
            byte[] page = AssemblePage(
                bitmap.Width,
                bitmap.Height,
                dpi,
                options.Rotation,
                new[] {
                    Chunk(DjVuChunkIds.Sjbz, sjbz)
                });
            options.CancellationToken.ThrowIfCancellationRequested();
            return page;
        }

        /// <summary>
        /// <para>Encodes a bitmap as a photographic DjVu page using IW44.</para>
        /// <para>Кодирует растровое изображение как фотографическую страницу DjVu с помощью IW44.</para>
        /// </summary>
        /// <param name="bitmap">
        /// <para>The bitmap to encode. Grayscale and color formats are supported; bilevel formats are converted.</para>
        /// <para>Растровое изображение для кодирования. Поддерживаются форматы градаций серого и цветные; двухуровневые форматы преобразуются.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The encoded single-page DjVu document.</para>
        /// <para>Закодированный одностраничный документ DjVu.</para>
        /// </returns>
        public byte[] EncodePhotoPage(DjVuBitmap bitmap, DjVuEncodeOptions? options = null) {
            if (bitmap == null) {
                throw new ArgumentNullException(nameof(bitmap));
            }

            options ??= new DjVuEncodeOptions();
            options.CancellationToken.ThrowIfCancellationRequested();
            DjVuBitmap photo = ToPhotoBitmap(bitmap);
            ValidateSize(photo, options);
            ValidateQuality(options);
            int dpi = ResolveDpi(photo, options, 6000);

            IReadOnlyList<byte[]> background = this.EncodeIw44(photo, dpi, options);
            var chunks = new List<KeyValuePair<string, byte[]>>();
            foreach (byte[] chunk in background) {
                chunks.Add(Chunk(DjVuChunkIds.Bg44, chunk));
            }
            byte[] page = AssemblePage(photo.Width, photo.Height, dpi, options.Rotation, chunks);
            options.CancellationToken.ThrowIfCancellationRequested();
            return page;
        }

        /// <summary>
        /// <para>Encodes a bitmap as a palette DjVu page.</para>
        /// <para>Кодирует растровое изображение как палитровую страницу DjVu.</para>
        /// </summary>
        /// <param name="bitmap">
        /// <para>The bitmap to encode.</para>
        /// <para>Растровое изображение для кодирования.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The encoded single-page DjVu document.</para>
        /// <para>Закодированный одностраничный документ DjVu.</para>
        /// </returns>
        public byte[] EncodePalettePage(DjVuBitmap bitmap, DjVuEncodeOptions? options = null) {
            if (bitmap == null) {
                throw new ArgumentNullException(nameof(bitmap));
            }

            options ??= new DjVuEncodeOptions();
            options.CancellationToken.ThrowIfCancellationRequested();
            DjVuBitmap photo = ToPhotoBitmap(bitmap);
            ValidateSize(photo, options);
            if (options.PaletteColors < 2 || options.PaletteColors > 256) {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    "PaletteColors must be in the range 2 to 256.");
            }

            int dpi = ResolveDpi(photo, options, 6000);
            Exception? nativeError = null;

            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        options.CancellationToken.ThrowIfCancellationRequested();
                        IReadOnlyList<KeyValuePair<string, byte[]>> nativeChunks =
                            this._native.EncodePalette(photo, dpi, options.PaletteColors);
                        options.CancellationToken.ThrowIfCancellationRequested();
                        byte[] page = AssemblePage(photo.Width, photo.Height, dpi, options.Rotation, nativeChunks);
                        options.CancellationToken.ThrowIfCancellationRequested();
                        return page;
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        options.CancellationToken.ThrowIfCancellationRequested();
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                        nativeError = exception;
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim palette encoder is not available.");
                }
            }

            options.CancellationToken.ThrowIfCancellationRequested();
            if (!this._cli.CanEncodePalette(photo)) {
                if (nativeError != null) {
                    throw new DjVuEncodingException(
                        $"Native encoding failed: {nativeError.Message}",
                        nativeError);
                }
                throw new DjVuBackendUnavailableException(
                    "No palette encoder is available. Build the native shim or install cpaldjvu.");
            }

            IReadOnlyList<KeyValuePair<string, byte[]>> chunks;
            try {
                chunks = this._cli.EncodePalette(photo, dpi, options.PaletteColors, options);
            } catch (OperationCanceledException) {
                throw;
            } catch (Exception exception) when (nativeError != null) {
                throw new DjVuEncodingException(
                    $"Native encoding failed: {nativeError.Message}. "
                    + $"CLI encoding failed: {exception.Message}",
                    exception);
            }
            options.CancellationToken.ThrowIfCancellationRequested();
            byte[] cliPage = AssemblePage(photo.Width, photo.Height, dpi, options.Rotation, chunks);
            options.CancellationToken.ThrowIfCancellationRequested();
            return cliPage;
        }

        /// <summary>
        /// <para>Encodes a compound DjVu page from background, foreground, and mask layers.</para>
        /// <para>Кодирует составную страницу DjVu из слоев заднего плана, переднего плана и маски.</para>
        /// </summary>
        /// <param name="background">
        /// <para>The background layer.</para>
        /// <para>Слой заднего плана.</para>
        /// </param>
        /// <param name="foreground">
        /// <para>The foreground layer.</para>
        /// <para>Слой переднего плана.</para>
        /// </param>
        /// <param name="mask">
        /// <para>The bilevel mask layer.</para>
        /// <para>Двухуровневый слой маски.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The encoded single-page DjVu document.</para>
        /// <para>Закодированный одностраничный документ DjVu.</para>
        /// </returns>
        public byte[] EncodeCompoundPage(
            DjVuBitmap background,
            DjVuBitmap foreground,
            DjVuBitmap mask,
            DjVuEncodeOptions? options = null) {

            if (background == null) {
                throw new ArgumentNullException(nameof(background));
            }
            if (foreground == null) {
                throw new ArgumentNullException(nameof(foreground));
            }
            if (mask == null) {
                throw new ArgumentNullException(nameof(mask));
            }
            if (!IsBitonal(mask.PixelFormat)) {
                throw new NotSupportedException("The compound-page mask must be bilevel.");
            }
            if (background.Width != foreground.Width || background.Height != foreground.Height
                || background.Width != mask.Width || background.Height != mask.Height) {
                throw new ArgumentException("Compound-page layers must have identical dimensions.");
            }

            options ??= new DjVuEncodeOptions();
            options.CancellationToken.ThrowIfCancellationRequested();
            DjVuBitmap backgroundPhoto = ToPhotoBitmap(background);
            options.CancellationToken.ThrowIfCancellationRequested();
            DjVuBitmap foregroundPhoto = ToPhotoBitmap(foreground);
            ValidateSize(backgroundPhoto, options);
            ValidateQuality(options);
            int dpi = ResolveDpi(backgroundPhoto, options, 6000);

            byte[] maskData = this.EncodeSjbz(mask, dpi, options);
            IReadOnlyList<byte[]> backgroundChunks = this.EncodeIw44(backgroundPhoto, dpi, options);
            IReadOnlyList<byte[]> foregroundChunks = this.EncodeIw44(foregroundPhoto, dpi, options);

            var chunks = new List<KeyValuePair<string, byte[]>> {
                Chunk(DjVuChunkIds.Sjbz, maskData)
            };
            foreach (byte[] chunk in backgroundChunks) {
                chunks.Add(Chunk(DjVuChunkIds.Bg44, chunk));
            }
            foreach (byte[] chunk in foregroundChunks) {
                chunks.Add(Chunk(DjVuChunkIds.Fg44, chunk));
            }

            byte[] page = AssemblePage(backgroundPhoto.Width, backgroundPhoto.Height, dpi, options.Rotation, chunks);
            options.CancellationToken.ThrowIfCancellationRequested();
            return page;
        }

        /// <summary>
        /// <para>Sets the text layer of the first page from a serialized DjVu text expression.</para>
        /// <para>Задает текстовый слой первой страницы из сериализованного выражения текста DjVu.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page data to update.</para>
        /// <para>Данные страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="text">
        /// <para>The serialized text layer in DjVu s-expression form.</para>
        /// <para>Сериализованный текстовый слой в виде s-выражения DjVu.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetPageText(byte[] page, string text, DjVuEncodeOptions? options = null) {
            if (text == null) {
                throw new ArgumentNullException(nameof(text));
            }
            return this.EditPage(page, text, null, false, false, options);
        }

        /// <summary>
        /// <para>Sets the text layer of the first page.</para>
        /// <para>Задает текстовый слой первой страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page data to update.</para>
        /// <para>Данные страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="text">
        /// <para>The text layer to set.</para>
        /// <para>Устанавливаемый текстовый слой.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetPageText(byte[] page, DjVuPageText text, DjVuEncodeOptions? options = null) {
            return this.SetPageText(page, 0, text, options);
        }

        /// <summary>
        /// <para>Sets the text layer of the specified page.</para>
        /// <para>Задает текстовый слой указанной страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu document or page data to update.</para>
        /// <para>Данные документа или страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <param name="text">
        /// <para>The text layer to set.</para>
        /// <para>Устанавливаемый текстовый слой.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetPageText(
            byte[] page,
            int pageIndex,
            DjVuPageText text,
            DjVuEncodeOptions? options = null) {

            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }
            if (text == null) {
                throw new ArgumentNullException(nameof(text));
            }
            if (pageIndex < 0) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }

            options ??= new DjVuEncodeOptions();
            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        byte[] payload = this._native.EncodeText(text.ToNative());
                        return this.ReplacePageChunkNative(
                            page,
                            pageIndex,
                            new[] { DjVuChunkIds.Txta, DjVuChunkIds.Txtz },
                            DjVuChunkIds.Txtz,
                            payload);
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim text encoder is not available.");
                }
            }

            if (pageIndex != 0) {
                throw new NotSupportedException(
                    "Multipage page editing requires the native DjVu shim.");
            }
            return this.SetPageText(page, text.Serialize(), options);
        }

        /// <summary>
        /// <para>Sets the annotations of the first page from a serialized annotation expression.</para>
        /// <para>Задает аннотации первой страницы из сериализованного выражения аннотаций.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page data to update.</para>
        /// <para>Данные страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="annotations">
        /// <para>The serialized annotations.</para>
        /// <para>Сериализованные аннотации.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetPageAnnotations(byte[] page, string annotations, DjVuEncodeOptions? options = null) {
            return this.SetPageAnnotations(page, 0, annotations, options);
        }

        /// <summary>
        /// <para>Sets the annotations of the specified page from a serialized annotation expression.</para>
        /// <para>Задает аннотации указанной страницы из сериализованного выражения аннотаций.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu document or page data to update.</para>
        /// <para>Данные документа или страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <param name="annotations">
        /// <para>The serialized annotations.</para>
        /// <para>Сериализованные аннотации.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetPageAnnotations(
            byte[] page,
            int pageIndex,
            string annotations,
            DjVuEncodeOptions? options = null) {

            if (annotations == null) {
                throw new ArgumentNullException(nameof(annotations));
            }
            return this.EditPageAnnotations(page, pageIndex, annotations, null, options);
        }

        /// <summary>
        /// <para>Sets the annotations of the first page.</para>
        /// <para>Задает аннотации первой страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page data to update.</para>
        /// <para>Данные страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="annotations">
        /// <para>The annotations to set.</para>
        /// <para>Устанавливаемые аннотации.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetPageAnnotationsInfo(
            byte[] page,
            DjVuPageAnnotations annotations,
            DjVuEncodeOptions? options = null) {

            return this.SetPageAnnotationsInfo(page, 0, annotations, options);
        }

        /// <summary>
        /// <para>Sets the annotations of the specified page.</para>
        /// <para>Задает аннотации указанной страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu document or page data to update.</para>
        /// <para>Данные документа или страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <param name="annotations">
        /// <para>The annotations to set.</para>
        /// <para>Устанавливаемые аннотации.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetPageAnnotationsInfo(
            byte[] page,
            int pageIndex,
            DjVuPageAnnotations annotations,
            DjVuEncodeOptions? options = null) {

            if (annotations == null) {
                throw new ArgumentNullException(nameof(annotations));
            }
            return this.EditPageAnnotations(page, pageIndex, null,
                existing => DjVuPageAnnotations.Filter(existing, name => name == "metadata",
                    annotations.Serialize()), options);
        }

        /// <summary>
        /// <para>Sets the links of the first page.</para>
        /// <para>Задает ссылки первой страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page data to update.</para>
        /// <para>Данные страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="links">
        /// <para>The links to set.</para>
        /// <para>Устанавливаемые ссылки.</para>
        /// </param>
        /// <param name="backgroundColor">
        /// <para>The optional page background color, or <see langword="null"/> to keep the existing color.</para>
        /// <para>Необязательный цвет фона страницы или <see langword="null"/>, чтобы сохранить существующий цвет.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetLinks(
            byte[] page,
            IEnumerable<DjVuLink> links,
            string? backgroundColor = null,
            DjVuEncodeOptions? options = null) {

            return this.SetLinks(page, 0, links, backgroundColor, options);
        }

        /// <summary>
        /// <para>Sets the links of the specified page.</para>
        /// <para>Задает ссылки указанной страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu document or page data to update.</para>
        /// <para>Данные документа или страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <param name="links">
        /// <para>The links to set.</para>
        /// <para>Устанавливаемые ссылки.</para>
        /// </param>
        /// <param name="backgroundColor">
        /// <para>The optional page background color, or <see langword="null"/> to keep the existing color.</para>
        /// <para>Необязательный цвет фона страницы или <see langword="null"/>, чтобы сохранить существующий цвет.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetLinks(
            byte[] page,
            int pageIndex,
            IEnumerable<DjVuLink> links,
            string? backgroundColor = null,
            DjVuEncodeOptions? options = null) {

            if (links == null) {
                throw new ArgumentNullException(nameof(links));
            }
            var annotations = new DjVuPageAnnotations(backgroundColor, links);
            return this.EditPageAnnotations(page, pageIndex, null,
                existing => DjVuPageAnnotations.Filter(existing,
                    name => name != "maparea" && (backgroundColor == null || name != "background"),
                    annotations.Serialize()), options);
        }

        /// <summary>
        /// <para>Removes the text layer from the first page.</para>
        /// <para>Удаляет текстовый слой с первой страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page data to update.</para>
        /// <para>Данные страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] RemovePageText(byte[] page, DjVuEncodeOptions? options = null) {
            return this.EditPage(page, null, null, true, false, options);
        }

        /// <summary>
        /// <para>Removes the annotations from the first page.</para>
        /// <para>Удаляет аннотации с первой страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page data to update.</para>
        /// <para>Данные страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] RemovePageAnnotations(byte[] page, DjVuEncodeOptions? options = null) {
            return this.RemovePageAnnotations(page, 0, options);
        }

        /// <summary>
        /// <para>Removes the annotations from the specified page.</para>
        /// <para>Удаляет аннотации с указанной страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu document or page data to update.</para>
        /// <para>Данные документа или страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] RemovePageAnnotations(byte[] page, int pageIndex, DjVuEncodeOptions? options = null) {
            return this.EditPageAnnotations(page, pageIndex, null, null, options);
        }

        /// <summary>
        /// <para>Sets the metadata of the first page.</para>
        /// <para>Задает метаданные первой страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page data to update.</para>
        /// <para>Данные страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="metadata">
        /// <para>The metadata entries to set.</para>
        /// <para>Устанавливаемые записи метаданных.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetMetadata(
            byte[] page,
            IReadOnlyDictionary<string, string> metadata,
            DjVuEncodeOptions? options = null) {

            return this.SetMetadata(page, 0, metadata, options);
        }

        /// <summary>
        /// <para>Sets the metadata of the specified page.</para>
        /// <para>Задает метаданные указанной страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu document or page data to update.</para>
        /// <para>Данные документа или страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <param name="metadata">
        /// <para>The metadata entries to set.</para>
        /// <para>Устанавливаемые записи метаданных.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] SetMetadata(
            byte[] page,
            int pageIndex,
            IReadOnlyDictionary<string, string> metadata,
            DjVuEncodeOptions? options = null) {

            if (metadata == null) {
                throw new ArgumentNullException(nameof(metadata));
            }
            return this.EditPageAnnotations(page, pageIndex, null,
                existing => DjVuPageAnnotations.Filter(existing, name => name != "metadata",
                    DjVuMetadataText.Serialize(metadata)), options);
        }

        /// <summary>
        /// <para>Removes the metadata from the first page.</para>
        /// <para>Удаляет метаданные с первой страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page data to update.</para>
        /// <para>Данные страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] RemoveMetadata(byte[] page, DjVuEncodeOptions? options = null) {
            return this.RemoveMetadata(page, 0, options);
        }

        /// <summary>
        /// <para>Removes the metadata from the specified page.</para>
        /// <para>Удаляет метаданные с указанной страницы.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu document or page data to update.</para>
        /// <para>Данные документа или страницы DjVu для обновления.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based page index.</para>
        /// <para>Отсчитываемый от нуля индекс страницы.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated page data.</para>
        /// <para>Обновленные данные страницы.</para>
        /// </returns>
        public byte[] RemoveMetadata(byte[] page, int pageIndex, DjVuEncodeOptions? options = null) {
            return this.EditPageAnnotations(page, pageIndex, null,
                existing => DjVuPageAnnotations.Filter(existing, name => name != "metadata"), options);
        }

        /// <summary>
        /// <para>Sets the outline of the document from a serialized outline expression.</para>
        /// <para>Задает структуру документа из сериализованного выражения структуры.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page or document data to update.</para>
        /// <para>Данные страницы или документа DjVu для обновления.</para>
        /// </param>
        /// <param name="outline">
        /// <para>The serialized outline in DjVu s-expression form.</para>
        /// <para>Сериализованная структура в виде s-выражения DjVu.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated document data.</para>
        /// <para>Обновленные данные документа.</para>
        /// </returns>
        public byte[] SetOutline(byte[] page, string outline, DjVuEncodeOptions? options = null) {
            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }
            if (outline == null) {
                throw new ArgumentNullException(nameof(outline));
            }

            options ??= new DjVuEncodeOptions();
            if (this._options.BackendPreference != DjVuBackendPreference.Cli
                && this._native.IsAvailable) {
                try {
                    IReadOnlyList<DjVuBookmark> bookmarks = DjVuBookmarks.Parse(outline);
                    return this.SetBookmarksNative(page, bookmarks, options);
                } catch (DjVuFormatException) {
                } catch (OperationCanceledException) {
                    throw;
                } catch (Exception exception) when (
                    exception is DjVuException || exception is TimeoutException) {
                    if (!this._options.AllowCliFallback) {
                        throw;
                    }
                }
            }

            return this.SetOutlineCli(page, outline, options);
        }

        /// <summary>
        /// <para>Sets the bookmarks of the document.</para>
        /// <para>Задает закладки документа.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page or document data to update.</para>
        /// <para>Данные страницы или документа DjVu для обновления.</para>
        /// </param>
        /// <param name="bookmarks">
        /// <para>The bookmarks to set.</para>
        /// <para>Устанавливаемые закладки.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated document data.</para>
        /// <para>Обновленные данные документа.</para>
        /// </returns>
        public byte[] SetBookmarks(
            byte[] page,
            IEnumerable<DjVuBookmark> bookmarks,
            DjVuEncodeOptions? options = null) {

            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }
            if (bookmarks == null) {
                throw new ArgumentNullException(nameof(bookmarks));
            }

            options ??= new DjVuEncodeOptions();
            var list = new List<DjVuBookmark>(bookmarks);
            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        return this.SetBookmarksNative(page, list, options);
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim outline encoder is not available.");
                }
            }

            return this.SetOutlineCli(page, DjVuBookmarks.Serialize(list), options);
        }

        private byte[] SetBookmarksNative(
            byte[] page,
            IReadOnlyList<DjVuBookmark> bookmarks,
            DjVuEncodeOptions options) {

            if (!this._native.IsAvailable) {
                throw new DjVuBackendUnavailableException(
                    "The native DjVu shim outline encoder is not available.");
            }

            DjVuDocumentType documentType;
            int pageDataSize = page.Length;
            using (var stream = new MemoryStream(page))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                documentType = parsed.DocumentType;
                pageDataSize = page.Length - (parsed.Header.HasMagic ? 4 : 0);
            }

            byte[] navigation = this._native.EncodeOutline(
                DjVuBookmarksBinary.Serialize(bookmarks));

            if (documentType == DjVuDocumentType.SinglePage) {
                byte[] directory = this._native.EncodeDirm(
                    new[] { pageDataSize },
                    true,
                    "page");
                return DjVuContainerEditor.CreateBundled(page, directory, navigation);
            }
            if (documentType == DjVuDocumentType.Bundled) {
                return DjVuContainerEditor.EditBundledRoot(page, DjVuChunkIds.Navm, navigation, this._native);
            }

            throw new NotSupportedException(
                "Native outline editing requires a single-page or bundled document.");
        }

        private byte[] SetOutlineCli(byte[] page, string outline, DjVuEncodeOptions? options) {
            options ??= new DjVuEncodeOptions();
            return this.EditPage(page, options,
                settings => this._text.SetOutline(page, outline, settings.Timeout, settings.CancellationToken));
        }

        /// <summary>
        /// <para>Removes the outline from the document.</para>
        /// <para>Удаляет структуру из документа.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page or document data to update.</para>
        /// <para>Данные страницы или документа DjVu для обновления.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated document data.</para>
        /// <para>Обновленные данные документа.</para>
        /// </returns>
        public byte[] RemoveOutline(byte[] page, DjVuEncodeOptions? options = null) {
            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }

            options ??= new DjVuEncodeOptions();
            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        using (var stream = new MemoryStream(page))
                        using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                            if (parsed.DocumentType == DjVuDocumentType.Bundled) {
                                return DjVuContainerEditor.EditBundledRoot(page, DjVuChunkIds.Navm, null, this._native);
                            }
                            if (parsed.DocumentType == DjVuDocumentType.SinglePage) {
                                return page;
                            }
                            throw new NotSupportedException(
                                "Native outline removal requires a single-page or bundled document.");
                        }
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim outline encoder is not available.");
                }
            }

            return this.EditPage(page, options,
                settings => this._text.RemoveOutline(page, settings.Timeout, settings.CancellationToken));
        }

        /// <summary>
        /// <para>Creates or replaces the embedded thumbnails of the document.</para>
        /// <para>Создает или заменяет встроенные эскизы документа.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page or document data to update.</para>
        /// <para>Данные страницы или документа DjVu для обновления.</para>
        /// </param>
        /// <param name="size">
        /// <para>The maximum thumbnail size in pixels.</para>
        /// <para>Максимальный размер эскиза в пикселях.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated document data.</para>
        /// <para>Обновленные данные документа.</para>
        /// </returns>
        public byte[] SetThumbnails(byte[] page, int size, DjVuEncodeOptions? options = null) {
            return this.EditPage(page, options,
                settings => this._text.SetThumbnails(page, size, settings.Timeout, settings.CancellationToken));
        }

        /// <summary>
        /// <para>Removes the embedded thumbnails from the document.</para>
        /// <para>Удаляет встроенные эскизы из документа.</para>
        /// </summary>
        /// <param name="page">
        /// <para>The DjVu page or document data to update.</para>
        /// <para>Данные страницы или документа DjVu для обновления.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The updated document data.</para>
        /// <para>Обновленные данные документа.</para>
        /// </returns>
        public byte[] RemoveThumbnails(byte[] page, DjVuEncodeOptions? options = null) {
            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }

            options ??= new DjVuEncodeOptions();
            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        using (var stream = new MemoryStream(page))
                        using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                            if (parsed.DocumentType == DjVuDocumentType.Bundled) {
                                return DjVuContainerEditor.EditBundledRoot(page, null, null, this._native, removeThumbnails: true);
                            }
                            if (parsed.DocumentType == DjVuDocumentType.SinglePage) {
                                return page;
                            }
                            throw new NotSupportedException(
                                "Native thumbnail removal requires a single-page or bundled document.");
                        }
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim is not available.");
                }
            }

            return this.EditPage(page, options,
                settings => this._text.RemoveThumbnails(page, settings.Timeout, settings.CancellationToken));
        }

        /// <summary>
        /// <para>Combines encoded single-page documents into a bundled multi-page DjVu document.</para>
        /// <para>Объединяет закодированные одностраничные документы в объединенный многостраничный документ DjVu.</para>
        /// </summary>
        /// <param name="pages">
        /// <para>The encoded single-page DjVu documents.</para>
        /// <para>Закодированные одностраничные документы DjVu.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The bundled document, or the original page when only one page is supplied.</para>
        /// <para>Объединенный документ или исходная страница, если передана только одна страница.</para>
        /// </returns>
        public byte[] EncodeDocument(
            IEnumerable<byte[]> pages,
            DjVuEncodeOptions? options = null) {
            options ??= new DjVuEncodeOptions();
            List<byte[]> pageData = ValidateSinglePages(pages);
            if (pageData.Count == 1) {
                return pageData[0];
            }

            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        var sizes = new List<int>(pageData.Count);
                        foreach (byte[] page in pageData) {
                            sizes.Add(GetPageDataSize(page));
                        }
                        byte[] directoryData = this._native.EncodeDirm(sizes, true, "page");
                        return DjVuContainerEditor.CreateBundled(pageData, directoryData, null);
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim bundler is not available.");
                }
            }

            string? tool = this._options.Cli.ResolveDjvm();
            if (tool == null) {
                throw new DjVuBackendUnavailableException(
                    "The djvm tool is not available. Install DjVuLibre or configure its directory.");
            }

            string root = string.IsNullOrEmpty(this._options.Cli.TempDirectory)
                ? Path.GetTempPath()
                : this._options.Cli.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            string output = Path.Combine(directory, "document.djvu");

            Directory.CreateDirectory(directory);
            try {
                var arguments = new List<string> { "-create", output };
                for (int i = 0; i < pageData.Count; i++) {
                    string pagePath = Path.Combine(directory, "page" + i + ".djvu");
                    File.WriteAllBytes(pagePath, pageData[i]);
                    arguments.Add(pagePath);
                }

                ProcessResult result = ProcessRunner.Run(
                    tool,
                    arguments,
                    options.Timeout,
                    options.CancellationToken);

                if (result.ExitCode != 0) {
                    throw new DjVuEncodingException(
                        $"djvm failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
                }
                if (!File.Exists(output)) {
                    throw new DjVuEncodingException("djvm did not produce an output file.");
                }
                return File.ReadAllBytes(output);
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        /// <summary>
        /// <para>Writes a bundled multi-page document from encoded single-page files without loading all pages into memory.</para>
        /// <para>Writes the result from position zero and truncates any existing content in the target stream.</para>
        /// <para>Записывает объединенный многостраничный документ из закодированных одностраничных файлов без загрузки всех страниц в память.</para>
        /// <para>Записывает результат с позиции ноль и усекает существующее содержимое целевого потока.</para>
        /// </summary>
        /// <param name="pageFiles">
        /// <para>The paths of encoded single-page FORM:DJVU files. Every file must contain exactly one page and must not reference external INCL components.</para>
        /// <para>Пути закодированных одностраничных файлов FORM:DJVU. Каждый файл должен содержать ровно одну страницу и не ссылаться на внешние компоненты INCL.</para>
        /// </param>
        /// <param name="output">
        /// <para>The writable and seekable target stream. The stream is truncated and written from position zero, and it is left open.</para>
        /// <para>Целевой поток, доступный для записи и поиска. Поток усекается и записывается с позиции ноль, а затем остается открытым.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        public void EncodeDocumentToStream(
            IEnumerable<string> pageFiles,
            Stream output,
            DjVuEncodeOptions? options = null) {

            if (pageFiles == null) {
                throw new ArgumentNullException(nameof(pageFiles));
            }
            if (output == null) {
                throw new ArgumentNullException(nameof(output));
            }
            if (!output.CanWrite) {
                throw new ArgumentException("The output stream must be writable.", nameof(output));
            }
            if (!output.CanSeek) {
                throw new ArgumentException("The output stream must be seekable.", nameof(output));
            }

            options ??= new DjVuEncodeOptions();
            options.CancellationToken.ThrowIfCancellationRequested();

            List<PageFileInfo> pages = this.ValidatePageFiles(pageFiles, options);
            if (pages.Count == 1) {
                output.SetLength(0);
                output.Position = 0;
                this.CopySinglePage(pages[0], output, options);
                return;
            }

            var sizes = new List<int>(pages.Count);
            foreach (PageFileInfo page in pages) {
                if (page.DataSize > 0xFFFFFF) {
                    throw new DjVuLimitExceededException(
                        $"The page file '{page.Path}' is too large for a bundled DIRM entry.");
                }
                sizes.Add((int)page.DataSize);
            }

            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        byte[] directoryData = this._native.EncodeDirm(sizes, true, "page");
                        output.SetLength(0);
                        output.Position = 0;
                        this.WriteBundledStream(pages, directoryData, output, options);
                        return;
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim directory encoder is not available.");
                }
            }

            this.WriteBundledStreamWithCli(pages, output, options);
        }

        private List<PageFileInfo> ValidatePageFiles(
            IEnumerable<string> pageFiles,
            DjVuEncodeOptions options) {

            var pages = new List<PageFileInfo>();
            foreach (string? fileName in pageFiles) {
                options.CancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(fileName)) {
                    throw new ArgumentException("A page file path cannot be empty.", nameof(pageFiles));
                }

                string path = Path.GetFullPath(fileName!);
                if (!File.Exists(path)) {
                    throw new FileNotFoundException("The encoded page file was not found.", path);
                }
                if (pages.Count >= ushort.MaxValue) {
                    throw new DjVuLimitExceededException(
                        $"A bundled document cannot contain more than {ushort.MaxValue} pages.");
                }

                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (DjVuReader reader = DjVuReader.Create(stream, new DjVuReaderOptions { LeaveOpen = true })) {
                    DjVuHeader header = reader.ReadHeader();
                    if (header.DocumentType != DjVuDocumentType.SinglePage
                        || !string.Equals(header.FormType, DjVuChunkIds.FormDjVu, StringComparison.Ordinal)) {
                        throw new ArgumentException(
                            $"The page file '{path}' must be a single-page FORM:DJVU document.",
                            nameof(pageFiles));
                    }

                    DjVuChunk? chunk;
                    while ((chunk = reader.ReadChunk()) != null) {
                        options.CancellationToken.ThrowIfCancellationRequested();
                        if (!chunk.IsForm && string.Equals(chunk.Id, DjVuChunkIds.Incl, StringComparison.Ordinal)) {
                            throw new ArgumentException(
                                $"The page file '{path}' references an external INCL component.",
                                nameof(pageFiles));
                        }
                        if (chunk.IsForm
                            && string.Equals(chunk.FormType, DjVuChunkIds.FormDjVm, StringComparison.Ordinal)) {
                            throw new ArgumentException(
                                $"The page file '{path}' contains a nested bundled document.",
                                nameof(pageFiles));
                        }
                    }

                    long formOffset = header.DataOffset - 12;
                    long formLength = (long)header.Length + 8;
                    long sourceLength = header.EndOffset - header.StartOffset;
                    long dataSize = sourceLength - (header.HasMagic ? 4 : 0);
                    if (formOffset < 0 || formLength < 4
                        || formOffset + formLength > stream.Length
                        || dataSize <= 0 || dataSize > uint.MaxValue) {
                        throw new DjVuFormatException($"The page file '{path}' has an invalid FORM layout.");
                    }

                    pages.Add(new PageFileInfo(
                        path,
                        formOffset,
                        formLength,
                        header.StartOffset,
                        sourceLength,
                        dataSize));
                }
            }

            if (pages.Count == 0) {
                throw new ArgumentException("At least one page is required.", nameof(pageFiles));
            }
            return pages;
        }

        private void CopySinglePage(PageFileInfo page, Stream output, DjVuEncodeOptions options) {
            options.CancellationToken.ThrowIfCancellationRequested();
            using (var input = new FileStream(page.Path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                input.Position = page.SourceStart;
                CopyRange(input, output, page.SourceLength, options.CancellationToken);
            }
            output.Flush();
        }

        private void WriteBundledStream(
            IReadOnlyList<PageFileInfo> pages,
            byte[] directoryData,
            Stream output,
            DjVuEncodeOptions options) {

            if (output.Position != 0) {
                throw new NotSupportedException(
                    "The bundled encoder requires the output stream position to be zero.");
            }
            if (directoryData.Length < 3
                || (directoryData[0] & 0x7F) != 1
                || (directoryData[0] & 0x80) == 0) {
                throw new DjVuFormatException("The native DIRM encoder returned an invalid bundled directory.");
            }
            int directoryCount = (directoryData[1] << 8) | directoryData[2];
            if (directoryCount != pages.Count || directoryData.Length < 3 + pages.Count * 4) {
                throw new DjVuFormatException("The native DIRM encoder returned an unexpected page count.");
            }

            using (DjVuWriter writer = DjVuWriter.Create(output, new DjVuWriterOptions { LeaveOpen = true })) {
                writer.WriteHeader(DjVuChunkIds.FormDjVm);
                long directoryOffset = output.Position + 8;
                writer.WriteChunk(DjVuChunkIds.Dirm, directoryData);

                var offsets = new List<long>(pages.Count);
                foreach (PageFileInfo page in pages) {
                    options.CancellationToken.ThrowIfCancellationRequested();
                    offsets.Add(output.Position);
                    using (var input = new FileStream(page.Path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                        input.Position = page.FormOffset;
                        CopyRange(input, output, page.FormLength, options.CancellationToken);
                    }
                    if ((page.FormLength & 1) != 0) {
                        output.WriteByte(0);
                    }
                }

                writer.Complete();
                long end = output.Position;
                PatchDirectoryOffsets(output, directoryOffset, offsets);
                output.Position = end;
            }
            output.Flush();
        }

        private void WriteBundledStreamWithCli(
            IReadOnlyList<PageFileInfo> pages,
            Stream output,
            DjVuEncodeOptions options) {

            string? tool = this._options.Cli.ResolveDjvm();
            if (tool == null) {
                throw new DjVuBackendUnavailableException(
                    "The djvm tool is not available. Install DjVuLibre or configure its directory.");
            }

            string root = string.IsNullOrEmpty(this._options.Cli.TempDirectory)
                ? Path.GetTempPath()
                : this._options.Cli.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            string file = Path.Combine(directory, "document.djvu");

            Directory.CreateDirectory(directory);
            try {
                var pagePaths = new List<string>(pages.Count);
                foreach (PageFileInfo page in pages) {
                    pagePaths.Add(page.Path);
                }

                int batchSize = ResolveDjvmBatchSize(tool, file, pagePaths, null);
                if (batchSize >= pagePaths.Count) {
                    RunDjvmCreate(tool, file, pagePaths, 0, pagePaths.Count, null, options);
                } else {
                    var chunks = new List<string>();
                    try {
                        for (int start = 0; start < pagePaths.Count; start += batchSize) {
                            string chunk = Path.Combine(
                                directory,
                                "chunk" + chunks.Count.ToString("D4", CultureInfo.InvariantCulture) + ".djvu");
                            RunDjvmCreate(
                                tool,
                                chunk,
                                pagePaths,
                                start,
                                Math.Min(batchSize, pagePaths.Count - start),
                                null,
                                options);
                            chunks.Add(chunk);
                        }

                        File.Move(chunks[0], file);
                        chunks[0] = file;
                        for (int i = 1; i < chunks.Count; i++) {
                            RunDjvmInsert(tool, file, chunks[i], null, options);
                        }
                    } finally {
                        foreach (string chunk in chunks) {
                            if (!string.Equals(chunk, file, StringComparison.Ordinal)) {
                                TryDeleteFile(chunk);
                            }
                        }
                    }
                }
                if (!File.Exists(file)) {
                    throw new DjVuEncodingException("djvm did not produce an output file.");
                }

                output.SetLength(0);
                output.Position = 0;
                using (var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                    CopyRange(input, output, input.Length, options.CancellationToken);
                }
                output.Flush();
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        private static int ResolveDjvmBatchSize(
            string tool,
            string output,
            IReadOnlyList<string> fileNames,
            string? workingDirectory) {

            int limit = Path.DirectorySeparatorChar == '\\' ? 30_000 : 1_000_000;
            long length = tool.Length + output.Length + 32 + (workingDirectory?.Length ?? 0);
            int count = 0;
            foreach (string fileName in fileNames) {
                long addition = fileName.Length + 3;
                if (length + addition > limit) {
                    break;
                }
                length += addition;
                count++;
            }
            return Math.Max(1, count);
        }

        private static void RunDjvmCreate(
            string tool,
            string output,
            IReadOnlyList<string> fileNames,
            int start,
            int count,
            string? workingDirectory,
            DjVuEncodeOptions options) {

            var arguments = new List<string>(count + 2) { "-create", output };
            for (int i = start; i < start + count; i++) {
                options.CancellationToken.ThrowIfCancellationRequested();
                arguments.Add(fileNames[i]);
            }
            ProcessResult result = ProcessRunner.Run(
                tool,
                arguments,
                options.Timeout,
                options.CancellationToken,
                workingDirectory);
            if (result.ExitCode != 0) {
                throw new DjVuEncodingException(
                    $"djvm failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
            }
        }

        private static void RunDjvmInsert(
            string tool,
            string output,
            string input,
            string? workingDirectory,
            DjVuEncodeOptions options) {

            options.CancellationToken.ThrowIfCancellationRequested();
            ProcessResult result = ProcessRunner.Run(
                tool,
                new[] { "-insert", output, input },
                options.Timeout,
                options.CancellationToken,
                workingDirectory);
            if (result.ExitCode != 0) {
                throw new DjVuEncodingException(
                    $"djvm failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
            }
        }

        private static void CreateCliBundle(
            string tool,
            string directory,
            string bundleName,
            IReadOnlyList<string> pageNames,
            DjVuEncodeOptions options) {

            int batchSize = ResolveDjvmBatchSize(tool, bundleName, pageNames, directory);
            if (batchSize >= pageNames.Count) {
                RunDjvmCreate(tool, bundleName, pageNames, 0, pageNames.Count, directory, options);
                return;
            }

            string bundlePath = Path.Combine(directory, bundleName);
            var chunks = new List<string>();
            try {
                for (int start = 0; start < pageNames.Count; start += batchSize) {
                    string chunk = "chunk" + chunks.Count.ToString("D4", CultureInfo.InvariantCulture) + ".djvu";
                    RunDjvmCreate(
                        tool,
                        chunk,
                        pageNames,
                        start,
                        Math.Min(batchSize, pageNames.Count - start),
                        directory,
                        options);
                    chunks.Add(chunk);
                }

                File.Move(Path.Combine(directory, chunks[0]), bundlePath);
                chunks[0] = bundleName;
                for (int i = 1; i < chunks.Count; i++) {
                    RunDjvmInsert(tool, bundleName, chunks[i], directory, options);
                }
            } finally {
                foreach (string chunk in chunks) {
                    if (!string.Equals(chunk, bundleName, StringComparison.Ordinal)) {
                        TryDeleteFile(Path.Combine(directory, chunk));
                    }
                }
            }
        }

        private static void TryDeleteFile(string path) {
            try {
                File.Delete(path);
            } catch (IOException) {
            } catch (UnauthorizedAccessException) {
            }
        }

        private static void PatchDirectoryOffsets(
            Stream output,
            long directoryOffset,
            IReadOnlyList<long> pageOffsets) {

            if (pageOffsets.Count == 0) {
                return;
            }

            long end = output.Position;
            try {
                var buffer = new byte[4];
                for (int i = 0; i < pageOffsets.Count; i++) {
                    if (pageOffsets[i] < 0 || pageOffsets[i] > uint.MaxValue) {
                        throw new DjVuLimitExceededException("The bundled document is too large.");
                    }
                    uint value = (uint)pageOffsets[i];
                    buffer[0] = (byte)(value >> 24);
                    buffer[1] = (byte)(value >> 16);
                    buffer[2] = (byte)(value >> 8);
                    buffer[3] = (byte)value;
                    output.Position = directoryOffset + 3 + i * 4;
                    output.Write(buffer, 0, buffer.Length);
                }
            } finally {
                output.Position = end;
            }
        }

        private static void CopyRange(
            Stream input,
            Stream output,
            long count,
            System.Threading.CancellationToken cancellationToken) {

            var buffer = new byte[81920];
            long remaining = count;
            while (remaining > 0) {
                cancellationToken.ThrowIfCancellationRequested();
                int read = input.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                if (read <= 0) {
                    throw new DjVuFormatException("Unexpected end of the encoded page file.");
                }
                output.Write(buffer, 0, read);
                remaining -= read;
            }
        }

        private sealed class PageFileInfo {

            public PageFileInfo(
                string path,
                long formOffset,
                long formLength,
                long sourceStart,
                long sourceLength,
                long dataSize) {

                this.Path = path;
                this.FormOffset = formOffset;
                this.FormLength = formLength;
                this.SourceStart = sourceStart;
                this.SourceLength = sourceLength;
                this.DataSize = dataSize;
            }

            public string Path { get; }

            public long FormOffset { get; }

            public long FormLength { get; }

            public long SourceStart { get; }

            public long SourceLength { get; }

            public long DataSize { get; }
        }

        /// <summary>
        /// <para>Sets the annotations in the external shared annotation component of an indirect document.</para>
        /// <para>Задает аннотации во внешнем общем компоненте аннотаций косвенного документа.</para>
        /// </summary>
        /// <param name="documentPath">
        /// <para>The path to the main index document of the indirect document.</para>
        /// <para>Путь к основному индексному документу косвенного документа.</para>
        /// </param>
        /// <param name="annotations">
        /// <para>The serialized annotations to set.</para>
        /// <para>Устанавливаемые сериализованные аннотации.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The result that describes the updated document and its files.</para>
        /// <para>Результат, описывающий обновленный документ и его файлы.</para>
        /// </returns>
        public DjVuIndirectDocumentResult SetExternalSharedAnnotations(
            string documentPath,
            string annotations,
            DjVuEncodeOptions? options = null) {

            if (documentPath == null) {
                throw new ArgumentNullException(nameof(documentPath));
            }
            if (annotations == null) {
                throw new ArgumentNullException(nameof(annotations));
            }

            return this.EditExternalShared(documentPath, options, (shared, sharedDocument) => {
                byte[] payload = this._native.EncodeAnnotationText(
                    Encoding.UTF8.GetBytes(annotations));
                return DjVuContainerEditor.ReplaceRootFormChunk(
                    shared,
                    new[] { DjVuChunkIds.Anta, DjVuChunkIds.Antz },
                    DjVuChunkIds.Antz,
                    payload);
            });
        }

        /// <summary>
        /// <para>Sets the metadata in the external shared annotation component of an indirect document.</para>
        /// <para>Задает метаданные во внешнем общем компоненте аннотаций косвенного документа.</para>
        /// </summary>
        /// <param name="documentPath">
        /// <para>The path to the main index document of the indirect document.</para>
        /// <para>Путь к основному индексному документу косвенного документа.</para>
        /// </param>
        /// <param name="metadata">
        /// <para>The metadata entries to set.</para>
        /// <para>Устанавливаемые записи метаданных.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The result that describes the updated document and its files.</para>
        /// <para>Результат, описывающий обновленный документ и его файлы.</para>
        /// </returns>
        public DjVuIndirectDocumentResult SetExternalSharedMetadata(
            string documentPath,
            IReadOnlyDictionary<string, string> metadata,
            DjVuEncodeOptions? options = null) {

            if (documentPath == null) {
                throw new ArgumentNullException(nameof(documentPath));
            }
            if (metadata == null) {
                throw new ArgumentNullException(nameof(metadata));
            }

            return this.EditExternalShared(documentPath, options, (shared, sharedDocument) => {
                byte[]? existing = null;
                bool compressed = false;
                foreach (DjVuChunkNode node in WalkNodes(sharedDocument.Chunks)) {
                    if (IsAnnotationChunk(node)) {
                        existing = sharedDocument.ReadChunkData(node);
                        compressed = string.Equals(node.Id, DjVuChunkIds.Antz, StringComparison.Ordinal);
                        break;
                    }
                }

                byte[] payload = this._native.EncodeMetadata(
                    existing,
                    compressed,
                    Encoding.UTF8.GetBytes(DjVuMetadataText.Serialize(metadata)));
                return DjVuContainerEditor.ReplaceRootFormChunk(
                    shared,
                    new[] { DjVuChunkIds.Anta, DjVuChunkIds.Antz },
                    DjVuChunkIds.Antz,
                    payload);
            });
        }
        /// <summary>
        /// <para>Removes all annotations from the external shared annotation component of an indirect document.</para>
        /// <para>Удаляет все аннотации из внешнего общего компонента аннотаций косвенного документа.</para>
        /// </summary>
        /// <param name="documentPath">
        /// <para>The path to the main index document of the indirect document.</para>
        /// <para>Путь к основному индексному документу косвенного документа.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The result that describes the updated document and its files.</para>
        /// <para>Результат, описывающий обновленный документ и его файлы.</para>
        /// </returns>
        public DjVuIndirectDocumentResult RemoveExternalSharedAnnotations(
            string documentPath,
            DjVuEncodeOptions? options = null) {

            if (documentPath == null) {
                throw new ArgumentNullException(nameof(documentPath));
            }

            return this.EditExternalShared(documentPath, options, (shared, sharedDocument) =>
                DjVuContainerEditor.RemoveRootFormChunks(
                    shared,
                    new[] { DjVuChunkIds.Anta, DjVuChunkIds.Antz }));
        }

        /// <summary>
        /// <para>Removes metadata from the external shared annotation component of an indirect document.</para>
        /// <para>Удаляет метаданные из внешнего общего компонента аннотаций косвенного документа.</para>
        /// </summary>
        /// <param name="documentPath">
        /// <para>The path to the main index document of the indirect document.</para>
        /// <para>Путь к основному индексному документу косвенного документа.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The result that describes the updated document and its files.</para>
        /// <para>Результат, описывающий обновленный документ и его файлы.</para>
        /// </returns>
        public DjVuIndirectDocumentResult RemoveExternalSharedMetadata(
            string documentPath,
            DjVuEncodeOptions? options = null) {

            if (documentPath == null) {
                throw new ArgumentNullException(nameof(documentPath));
            }

            return this.EditExternalShared(documentPath, options, (shared, sharedDocument) => {
                byte[]? existing = null;
                bool compressed = false;
                foreach (DjVuChunkNode node in WalkNodes(sharedDocument.Chunks)) {
                    if (IsAnnotationChunk(node)) {
                        existing = sharedDocument.ReadChunkData(node);
                        compressed = string.Equals(node.Id, DjVuChunkIds.Antz, StringComparison.Ordinal);
                        break;
                    }
                }
                if (existing == null) {
                    return shared;
                }

                byte[]? payload = this._native.StripMetadata(existing, compressed);
                if (payload == null) {
                    return DjVuContainerEditor.RemoveRootFormChunks(
                        shared,
                        new[] { DjVuChunkIds.Anta, DjVuChunkIds.Antz });
                }
                return DjVuContainerEditor.ReplaceRootFormChunk(
                    shared,
                    new[] { DjVuChunkIds.Anta, DjVuChunkIds.Antz },
                    DjVuChunkIds.Antz,
                    payload);
            });
        }


        private static readonly object IndirectPublicationGate = new object();

        private DjVuIndirectDocumentResult EditExternalShared(
            string documentPath,
            DjVuEncodeOptions? options,
            Func<byte[], DjVuDocument, byte[]> editShared) {

            if (!this._native.IsAvailable) {
                throw new DjVuBackendUnavailableException(
                    "The native DjVu shim is required for external shared annotation editing.");
            }
            options ??= new DjVuEncodeOptions();
            options.CancellationToken.ThrowIfCancellationRequested();

            string fullPath = Path.GetFullPath(documentPath);
            string directory = Path.GetDirectoryName(fullPath)!;
            lock (IndirectPublicationGate) {
                options.CancellationToken.ThrowIfCancellationRequested();
                CheckIndirectPath(directory, true);
                CheckIndirectPath(fullPath, false);
                byte[] dirM = ReadIndirectDirectory(fullPath, out int componentCount);
                IReadOnlyList<DjVuDirmFileInfo> files = this._native.DecodeDirmFiles(dirM);
                ValidateIndirectManifest(files, componentCount, Path.GetFileName(fullPath));
                var associated = new List<string>();
                DjVuDirmFileInfo? sharedInfo = null;
                foreach (DjVuDirmFileInfo file in files) {
                    if (file.Type == DjVuDirmFileType.SharedAnnotation) {
                        sharedInfo = file;
                    } else if (file.Type == DjVuDirmFileType.Page) {
                        associated.Add(Path.Combine(directory, file.Name));
                    }
                }
                if (sharedInfo == null) {
                    throw new NotSupportedException("The document does not have an external shared annotation file.");
                }

                string sharedPath = Path.Combine(directory, sharedInfo.Name);
                CheckIndirectPath(sharedPath, false);
                byte[] shared = File.ReadAllBytes(sharedPath);
                byte[] edited;
                int sharedSize;
                using (var sharedStream = new MemoryStream(shared))
                using (DjVuDocument sharedDocument = DjVuDocument.Open(sharedStream)) {
                    if (sharedDocument.Header.FormType != DjVuChunkIds.FormDjVi) {
                        throw new DjVuFormatException("The external shared annotation component must be a FORM:DJVI.");
                    }
                    edited = editShared(shared, sharedDocument);
                    if (!sharedDocument.Header.HasMagic && !ReferenceEquals(edited, shared)) {
                        // The container editor emits magic even for a magicless input.
                        var withoutMagic = new byte[edited.Length - 4];
                        Buffer.BlockCopy(edited, 4, withoutMagic, 0, withoutMagic.Length);
                        edited = withoutMagic;
                    }
                    sharedSize = edited.Length - (sharedDocument.Header.HasMagic ? 4 : 0);
                }
                associated.Add(sharedPath);
                options.CancellationToken.ThrowIfCancellationRequested();
                if (!ReferenceEquals(shared, edited)) {
                    byte[]? newDirM = null;
                    if (sharedInfo.Size != sharedSize) {
                        if (sharedSize > 0xffffff) {
                            throw new DjVuLimitExceededException("The shared annotation component exceeds the DIRM size limit.");
                        }
                        newDirM = this._native.UpdateDirmSize(dirM, false, sharedInfo.Name, sharedSize);
                        IReadOnlyList<DjVuDirmFileInfo> updated = this._native.DecodeDirmFiles(newDirM);
                        ValidateIndirectManifest(updated, componentCount, Path.GetFileName(fullPath));
                        for (int i = 0; i < files.Count; i++) {
                            if (updated[i].Name != files[i].Name || updated[i].Type != files[i].Type
                                || updated[i].Size != (files[i] == sharedInfo ? sharedSize : files[i].Size)) {
                                throw new DjVuFormatException("Updating the shared size changes other DIRM entries.");
                            }
                        }
                    }
                    PublishExternalShared(fullPath, sharedPath, shared, edited, newDirM, options);
                }
                return new DjVuIndirectDocumentResult(fullPath, associated);
            }
        }

        private static void PublishExternalShared(
            string index, string shared, byte[] original, byte[] edited, byte[]? newDirM, DjVuEncodeOptions options) {

            string stage = CreateIndirectStage(Path.GetDirectoryName(index)!);
            string stagedShared = Path.Combine(stage, "shared.new");
            string stagedIndex = Path.Combine(stage, "index.new");
            string backup = Path.Combine(stage, "shared.original");
            bool retainBackup = false;
            try {
                WriteIndirectStageFile(stagedShared, edited);
                if (newDirM != null) {
                    using (var input = File.OpenRead(index))
                    using (DjVuReader reader = DjVuReader.Create(input)) {
                        DjVuHeader header = reader.ReadHeader();
                        using (var output = new FileStream(stagedIndex, FileMode.CreateNew, FileAccess.Write))
                        using (DjVuWriter writer = DjVuWriter.Create(output, new DjVuWriterOptions {
                            WriteMagic = header.HasMagic,
                            LeaveOpen = true
                        })) {
                            writer.WriteHeader(header.FormType);
                            DjVuChunk? chunk;
                            while ((chunk = reader.ReadChunk()) != null) {
                                writer.WriteChunk(chunk.Id, chunk.Id == DjVuChunkIds.Dirm ? newDirM : reader.ReadChunkData());
                            }
                            writer.Complete();
                            output.Flush(true);
                        }
                    }
                    WriteIndirectStageFile(backup, original);
                }

                options.CancellationToken.ThrowIfCancellationRequested();
                CheckIndirectPath(shared, false);
                CheckIndirectPath(index, false);
                // DjVuLibre may keep the annotation component open for the lifetime of
                // another document handle, which denies delete access on Windows. Copy
                // the staged bytes into the existing file instead of renaming over it.
                File.Copy(stagedShared, shared, true);
                if (newDirM != null) {
                    // Fixed component names require two renames. Do not honor cancellation
                    // between them. On an index failure restore the original shared bytes.
                    try {
                        // DjVuLibre can retain indirect-document handles for the process
                        // lifetime, which denies delete access on Windows. Overwrite the
                        // index in place so a previously opened document does not block
                        // a later edit.
                        File.Copy(stagedIndex, index, true);
                    } catch (Exception commitError) when (commitError is IOException || commitError is UnauthorizedAccessException) {
                        try {
                            File.Copy(backup, shared, true);
                        } catch (Exception rollbackError) when (rollbackError is IOException || rollbackError is UnauthorizedAccessException) {
                            retainBackup = true;
                            throw new IOException(
                                $"Could not update '{index}' or restore '{shared}'. The original shared file is at '{backup}'.",
                                new AggregateException(commitError, rollbackError));
                        }
                        throw;
                    }
                }
            } finally {
                if (!retainBackup) {
                    DeleteIndirectStage(stage);
                }
            }
        }

        /// <summary>
        /// <para>Creates an indirect DjVu document whose pages are stored as separate files.</para>
        /// <para>Создает косвенный документ DjVu, страницы которого хранятся в отдельных файлах.</para>
        /// </summary>
        /// <param name="directory">
        /// <para>The destination directory for the document and its page files.</para>
        /// <para>Целевой каталог для документа и его файлов страниц.</para>
        /// </param>
        /// <param name="documentName">
        /// <para>The safe file name of the main index document.</para>
        /// <para>Безопасное имя файла основного индексного документа.</para>
        /// </param>
        /// <param name="pages">
        /// <para>The encoded single-page DjVu documents.</para>
        /// <para>Закодированные одностраничные документы DjVu.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The result that describes the created document and its files.</para>
        /// <para>Результат, описывающий созданный документ и его файлы.</para>
        /// </returns>
        public DjVuIndirectDocumentResult EncodeIndirectDocument(
            string directory,
            string documentName,
            IEnumerable<byte[]> pages,
            DjVuEncodeOptions? options = null) {

            if (directory == null) {
                throw new ArgumentNullException(nameof(directory));
            }
            if (documentName == null) {
                throw new ArgumentNullException(nameof(documentName));
            }

            if (!IsIndirectFileName(documentName)) {
                throw new ArgumentException(
                    "The document name must be a safe file name without a path.",
                    nameof(documentName));
            }

            options ??= new DjVuEncodeOptions();
            options.CancellationToken.ThrowIfCancellationRequested();
            List<byte[]> pageData = ValidateSinglePages(pages);
            string destination = Path.GetFullPath(directory);
            string generation = "saraff-" + Guid.NewGuid().ToString("N") + "-";
            var sizes = new List<int>(pageData.Count);
            foreach (byte[] page in pageData) {
                options.CancellationToken.ThrowIfCancellationRequested();
                using (var stream = new MemoryStream(page))
                using (DjVuReader reader = DjVuReader.Create(stream)) {
                    DjVuHeader header = reader.ReadHeader();
                    for (DjVuChunk? chunk = reader.ReadChunk(); chunk != null; chunk = reader.ReadChunk()) {
                        if (chunk.Id == DjVuChunkIds.Incl) {
                            throw new DjVuFormatException("An indirect encoder input must not reference external INCL files.");
                        }
                    }
                    sizes.Add(page.Length - (header.HasMagic ? 4 : 0));
                }
            }

            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        byte[] directoryData = this._native.EncodeDirm(sizes, false, generation);
                        IReadOnlyList<DjVuDirmFileInfo> files = this._native.DecodeDirmFiles(directoryData);
                        ValidateIndirectManifest(files, pageData.Count, documentName);
                        for (int i = 0; i < files.Count; i++) {
                            string expected = generation + (i + 1).ToString("D4", CultureInfo.InvariantCulture) + ".djvu";
                            if (files[i].Name != expected || files[i].Type != DjVuDirmFileType.Page || files[i].Size != sizes[i]) {
                                throw new DjVuFormatException("The native DIRM does not match the input pages.");
                            }
                        }

                        byte[] mainDocument = DjVuContainerEditor.CreateContainer(directoryData, null);
                        return PublishIndirect(destination, documentName, files, options,
                            staged => WriteIndirectStageFile(staged, mainDocument),
                            (i, staged) => WriteIndirectStageFile(staged, pageData[i]));
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim indirect bundler is not available.");
                }
            }

            string? djvm = this._options.Cli.ResolveDjvm();
            if (djvm == null) {
                throw new DjVuBackendUnavailableException(
                    "The djvm tool is not available. Install DjVuLibre or configure its directory.");
            }
            string? djvused = this._options.Cli.ResolveDjvuUsed();
            if (djvused == null) {
                throw new DjVuBackendUnavailableException(
                    "The djvused tool is not available. Install DjVuLibre or configure its directory.");
            }

            string root = string.IsNullOrEmpty(this._options.Cli.TempDirectory)
                ? Path.GetTempPath()
                : this._options.Cli.TempDirectory!;
            string temp = CreateIndirectStage(root);
            const string bundleName = "bundle.djvu";
            const string indirectName = "index.djvu";
            const string expandedName = "expanded";
            string expanded = Path.Combine(temp, expandedName);

            var pageNames = new List<string>();
            for (int i = 0; i < pageData.Count; i++) {
                pageNames.Add(generation + (i + 1).ToString("D4", CultureInfo.InvariantCulture) + ".djvu");
            }

            try {
                Directory.CreateDirectory(expanded);
                for (int i = 0; i < pageData.Count; i++) {
                    options.CancellationToken.ThrowIfCancellationRequested();
                    File.WriteAllBytes(Path.Combine(temp, pageNames[i]), pageData[i]);
                }

                CreateCliBundle(djvm, temp, bundleName, pageNames, options);

                ProcessResult indirectResult = ProcessRunner.Run(
                    djvused,
                    new[] {
                        bundleName,
                        "-e",
                        "save-indirect " + expandedName + "/" + indirectName,
                        "-s"
                    },
                    options.Timeout,
                    options.CancellationToken,
                    temp);
                if (indirectResult.ExitCode != 0) {
                    throw new DjVuEncodingException(
                        $"djvused failed with exit code {indirectResult.ExitCode}: {Trim(indirectResult.StandardError)}");
                }

                CheckIndirectPath(expanded, true);
                string indirectPath = Path.Combine(expanded, indirectName);
                if (!File.Exists(indirectPath)) {
                    throw new DjVuEncodingException("djvused did not produce an indirect document.");
                }
                CheckIndirectPath(indirectPath, false);
                ReadIndirectDirectory(indirectPath, out int componentCount);
                IReadOnlyList<DjVuDirmFileInfo> files = ReadCliIndirectManifest(djvused, expanded, indirectName, options);
                ValidateIndirectManifest(files, componentCount, indirectName);
                ValidateIndirectManifest(files, componentCount, documentName);
                int pageIndex = 0;
                foreach (DjVuDirmFileInfo file in files) {
                    if (!file.Name.StartsWith(generation, StringComparison.Ordinal)
                        || (file.Type == DjVuDirmFileType.Page
                            && (pageIndex >= pageNames.Count || file.Name != pageNames[pageIndex++]))) {
                        throw new DjVuFormatException("The CLI DIRM does not match the input pages or output generation.");
                    }
                    CheckIndirectPath(Path.Combine(expanded, file.Name), false);
                }
                if (pageIndex != pageNames.Count) {
                    throw new DjVuFormatException("The CLI DIRM does not contain all input pages.");
                }

                return PublishIndirect(destination, documentName, files, options,
                    staged => CopyIndirectStageFile(indirectPath, staged, options),
                    (i, staged) => CopyIndirectStageFile(Path.Combine(expanded, files[i].Name), staged, options));
            } finally {
                DeleteIndirectStage(temp);
            }
        }

        private static byte[] ReadIndirectDirectory(string index, out int componentCount) {
            // Read only the index bytes; opening a DjVuDocument could resolve external files.
            using (var stream = File.OpenRead(index))
            using (DjVuReader reader = DjVuReader.Create(stream)) {
                DjVuHeader header = reader.ReadHeader();
                if (header.FormType != DjVuChunkIds.FormDjVm) {
                    throw new NotSupportedException("An indirect FORM:DJVM index is required.");
                }

                byte[]? directory = null;
                DjVuChunk? chunk;
                while ((chunk = reader.ReadChunk()) != null) {
                    if (chunk.IsForm || chunk.Id == DjVuChunkIds.Incl) {
                        throw new DjVuFormatException("An indirect index cannot contain embedded forms or INCL chunks.");
                    }
                    if (chunk.Id == DjVuChunkIds.Dirm) {
                        if (directory != null) {
                            throw new DjVuFormatException("The index has more than one DIRM chunk.");
                        }
                        directory = reader.ReadChunkData();
                    }
                }
                if (directory == null || directory.Length < 3) {
                    throw new DjVuFormatException("The index has no valid DIRM chunk.");
                }
                if ((directory[0] & 0x80) != 0) {
                    throw new NotSupportedException("A bundled DIRM cannot reference an external shared annotation component.");
                }
                if (directory[0] != 1) {
                    throw new NotSupportedException("Only version 1 indirect DIRM indexes are supported.");
                }
                componentCount = (directory[1] << 8) | directory[2];
                return directory;
            }
        }

        private static IReadOnlyList<DjVuDirmFileInfo> ReadCliIndirectManifest(
            string djvused, string directory, string index, DjVuEncodeOptions options) {

            // `showsel` includes thumbnails; `ls` silently omits them.
            ProcessResult result = ProcessRunner.Run(djvused, new[] { index, "-u", "-e", "select; showsel" },
                options.Timeout, options.CancellationToken, directory);
            if (result.ExitCode != 0) {
                throw new DjVuEncodingException($"djvused could not read its output manifest: {Trim(result.StandardError)}");
            }
            var files = new List<DjVuDirmFileInfo>();
            using (var output = new StringReader(result.StandardOutput)) {
                string? line;
                while ((line = output.ReadLine()) != null) {
                    if (line.Trim() == "T           <thumbnails>") {
                        continue; // djvused's synthetic summary, not a component record.
                    }
                    var match = System.Text.RegularExpressions.Regex.Match(line, @"^\s*(?:[0-9]+ )?([PIAT]) +([0-9]+)  (\S+)$");
                    if (!match.Success || !int.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int size)) {
                        throw new DjVuFormatException("djvused returned an invalid or ambiguous output manifest.");
                    }
                    DjVuDirmFileType type = match.Groups[1].Value switch {
                        "P" => DjVuDirmFileType.Page,
                        "A" => DjVuDirmFileType.SharedAnnotation,
                        "T" => DjVuDirmFileType.Thumbnails,
                        _ => DjVuDirmFileType.Include
                    };
                    files.Add(new DjVuDirmFileInfo(match.Groups[3].Value, type, size));
                }
            }
            return files;
        }

        private static void ValidateIndirectManifest(IReadOnlyList<DjVuDirmFileInfo> files, int count, string indexName) {
            if (count == 0 || count != files.Count) {
                throw new DjVuFormatException("The number of indirect components does not match the DIRM header.");
            }

            // Conservative across case-folding and Unicode-normalizing filesystems.
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { indexName.Normalize() };
            int sharedCount = 0;
            foreach (DjVuDirmFileInfo file in files) {
                if (!IsIndirectFileName(file.Name) || !names.Add(file.Name.Normalize())) {
                    throw new DjVuFormatException("The DIRM contains an unsafe or colliding component name.");
                }
                if (file.Type == DjVuDirmFileType.SharedAnnotation && ++sharedCount > 1) {
                    throw new DjVuFormatException("The DIRM contains more than one shared annotation component.");
                }
            }
        }

        private static bool IsIndirectFileName(string name) {
            if (name.Length == 0 || name.EndsWith(".", StringComparison.Ordinal) || name.EndsWith(" ", StringComparison.Ordinal)
                || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.IndexOfAny("/\\:<>\"|?*".ToCharArray()) >= 0) {
                return false;
            }
            foreach (char character in name) {
                if (char.IsControl(character)) {
                    return false;
                }
            }
            string stem = name.Split('.')[0].TrimEnd(' ').ToUpperInvariant();
            return stem != "CON" && stem != "PRN" && stem != "AUX" && stem != "NUL"
                && !(stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal))
                    && "123456789\u00b9\u00b2\u00b3".IndexOf(stem[3]) >= 0);
        }

        private static void CheckIndirectPath(string path, bool directory) {
            FileAttributes attributes = File.GetAttributes(path);
            if ((attributes & (FileAttributes.ReparsePoint | FileAttributes.Device)) != 0
                || ((attributes & FileAttributes.Directory) != 0) != directory) {
                throw new IOException($"'{path}' is not an ordinary {(directory ? "directory" : "file")}.");
            }
        }

        private static DjVuIndirectDocumentResult PublishIndirect(
            string directory, string name, IReadOnlyList<DjVuDirmFileInfo> files, DjVuEncodeOptions options,
            Action<string> stageIndex, Action<int, string> stageComponent) {

            options.CancellationToken.ThrowIfCancellationRequested();
            Directory.CreateDirectory(directory);
            CheckIndirectPath(directory, true);
            string stage = CreateIndirectStage(directory);
            string index = Path.Combine(directory, name);
            string stagedIndex = Path.Combine(stage, "index.new");
            var published = new List<string>(files.Count);
            bool committed = false;
            try {
                stageIndex(stagedIndex);
                for (int i = 0; i < files.Count; i++) {
                    options.CancellationToken.ThrowIfCancellationRequested();
                    stageComponent(i, Path.Combine(stage, i.ToString(CultureInfo.InvariantCulture)));
                }
                lock (IndirectPublicationGate) {
                    try {
                        for (int i = 0; i < files.Count; i++) {
                            options.CancellationToken.ThrowIfCancellationRequested();
                            string path = Path.Combine(directory, files[i].Name);
                            File.Move(Path.Combine(stage, i.ToString(CultureInfo.InvariantCulture)), path);
                            published.Add(path);
                        }
                        options.CancellationToken.ThrowIfCancellationRequested();
                        if (File.Exists(index)) {
                            CheckIndirectPath(index, false);
                            File.Replace(stagedIndex, index, null);
                        } else {
                            File.Move(stagedIndex, index);
                        }
                        committed = true;
                    } finally {
                        if (!committed) {
                            foreach (string path in published) {
                                try {
                                    File.Delete(path);
                                } catch (IOException) {
                                } catch (UnauthorizedAccessException) {
                                }
                            }
                        }
                    }
                }
                return new DjVuIndirectDocumentResult(index, published);
            } finally {
                DeleteIndirectStage(stage);
            }
        }

        private static string CreateIndirectStage(string directory) {
            return Directory.CreateDirectory(Path.Combine(directory, "saraff-djvu-stage-" + Guid.NewGuid().ToString("N"))).FullName;
        }

        private static void WriteIndirectStageFile(string path, byte[] contents) {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write)) {
                stream.Write(contents, 0, contents.Length);
                stream.Flush(true);
            }
        }

        private static void CopyIndirectStageFile(string source, string destination, DjVuEncodeOptions options) {
            using (var input = File.OpenRead(source))
            using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write)) {
                var buffer = new byte[81920];
                int count;
                while ((count = input.Read(buffer, 0, buffer.Length)) != 0) {
                    options.CancellationToken.ThrowIfCancellationRequested();
                    output.Write(buffer, 0, count);
                }
                output.Flush(true);
            }
        }

        private static void DeleteIndirectStage(string stage) {
            try {
                Directory.Delete(stage, true);
            } catch (IOException) {
            } catch (UnauthorizedAccessException) {
            }
        }

        /// <summary>
        /// <para>Extracts a page from a DjVu document represented as a byte array.</para>
        /// <para>Извлекает страницу из документа DjVu, представленного массивом байтов.</para>
        /// </summary>
        /// <param name="document">
        /// <para>The DjVu document data.</para>
        /// <para>Данные документа DjVu.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based index of the page to extract.</para>
        /// <para>Отсчитываемый от нуля индекс извлекаемой страницы.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The extracted single-page DjVu document.</para>
        /// <para>Извлеченный одностраничный документ DjVu.</para>
        /// </returns>
        public byte[] ExtractPage(
            byte[] document,
            int pageIndex,
            DjVuEncodeOptions? options = null) {

            if (document == null) {
                throw new ArgumentNullException(nameof(document));
            }

            options ??= new DjVuEncodeOptions();
            int pageCount = GetPageCount(document);
            ValidatePageIndex(pageIndex, pageCount);
            return this.ExtractPagesCore(document, new[] { pageIndex }, options)[0];
        }

        /// <summary>
        /// <para>Extracts a page from a DjVu document stored in a file.</para>
        /// <para>Извлекает страницу из документа DjVu, хранящегося в файле.</para>
        /// </summary>
        /// <param name="documentPath">
        /// <para>The path to the DjVu document.</para>
        /// <para>Путь к документу DjVu.</para>
        /// </param>
        /// <param name="pageIndex">
        /// <para>The zero-based index of the page to extract.</para>
        /// <para>Отсчитываемый от нуля индекс извлекаемой страницы.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The extracted single-page DjVu document.</para>
        /// <para>Извлеченный одностраничный документ DjVu.</para>
        /// </returns>
        public byte[] ExtractPage(
            string documentPath,
            int pageIndex,
            DjVuEncodeOptions? options = null) {

            if (documentPath == null) {
                throw new ArgumentNullException(nameof(documentPath));
            }

            options ??= new DjVuEncodeOptions();
            string fullPath = Path.GetFullPath(documentPath);
            string sourceDirectory = Path.GetDirectoryName(fullPath)!;
            string sourceName = Path.GetFileName(fullPath);

            int pageCount;
            using (DjVuDocument document = DjVuDocument.Open(fullPath)) {
                pageCount = document.PageCount;
            }
            ValidatePageIndex(pageIndex, pageCount);

            string? tool = this._options.Cli.ResolveDjvuUsed();
            if (tool == null) {
                throw new DjVuBackendUnavailableException(
                    "The djvused tool is not available. Install DjVuLibre or configure its directory.");
            }

            string root = string.IsNullOrEmpty(this._options.Cli.TempDirectory)
                ? Path.GetTempPath()
                : this._options.Cli.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            string output = Path.Combine(directory, "page.djvu");

            Directory.CreateDirectory(directory);
            try {
                string script = "select " + (pageIndex + 1).ToString(CultureInfo.InvariantCulture) +
                    "; save-page-with " + QuoteScriptString(output);
                ProcessResult result = ProcessRunner.Run(
                    tool,
                    new[] { sourceName, "-e", script, "-s" },
                    options.Timeout,
                    options.CancellationToken,
                    sourceDirectory);
                if (result.ExitCode != 0) {
                    throw new DjVuEncodingException(
                        $"djvused failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
                }
                if (!File.Exists(output)) {
                    throw new DjVuEncodingException("djvused did not extract the page.");
                }
                return File.ReadAllBytes(output);
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        /// <summary>
        /// <para>Creates a new bundled document with the pages in the specified order.</para>
        /// <para>Создает новый объединенный документ со страницами в указанном порядке.</para>
        /// </summary>
        /// <param name="document">
        /// <para>The source DjVu document data.</para>
        /// <para>Данные исходного документа DjVu.</para>
        /// </param>
        /// <param name="pageOrder">
        /// <para>The zero-based page indices in the desired order. Indices may be repeated.</para>
        /// <para>Отсчитываемые от нуля индексы страниц в нужном порядке. Индексы могут повторяться.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The reordered document.</para>
        /// <para>Документ с измененным порядком страниц.</para>
        /// </returns>
        public byte[] ReorderPages(
            byte[] document,
            IEnumerable<int> pageOrder,
            DjVuEncodeOptions? options = null) {

            if (document == null) {
                throw new ArgumentNullException(nameof(document));
            }
            if (pageOrder == null) {
                throw new ArgumentNullException(nameof(pageOrder));
            }

            options ??= new DjVuEncodeOptions();
            int pageCount = GetPageCount(document);
            var order = new List<int>();
            foreach (int index in pageOrder) {
                ValidatePageIndex(index, pageCount);
                order.Add(index);
            }
            if (order.Count == 0) {
                throw new ArgumentException("At least one page is required.", nameof(pageOrder));
            }

            IReadOnlyList<byte[]> pages = this.ExtractPagesCore(document, order, options);
            return this.EncodeDocument(pages, options);
        }

        /// <summary>
        /// <para>Creates a new document without the specified pages.</para>
        /// <para>Создает новый документ без указанных страниц.</para>
        /// </summary>
        /// <param name="document">
        /// <para>The source DjVu document data.</para>
        /// <para>Данные исходного документа DjVu.</para>
        /// </param>
        /// <param name="pageIndices">
        /// <para>The zero-based indices of the pages to remove.</para>
        /// <para>Отсчитываемые от нуля индексы удаляемых страниц.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The document without the removed pages.</para>
        /// <para>Документ без удаленных страниц.</para>
        /// </returns>
        public byte[] RemovePages(
            byte[] document,
            IEnumerable<int> pageIndices,
            DjVuEncodeOptions? options = null) {

            if (document == null) {
                throw new ArgumentNullException(nameof(document));
            }
            if (pageIndices == null) {
                throw new ArgumentNullException(nameof(pageIndices));
            }

            options ??= new DjVuEncodeOptions();
            int pageCount = GetPageCount(document);
            var remove = new bool[pageCount];
            int removeCount = 0;
            foreach (int index in pageIndices) {
                ValidatePageIndex(index, pageCount);
                if (!remove[index]) {
                    remove[index] = true;
                    removeCount++;
                }
            }
            if (removeCount == 0) {
                throw new ArgumentException("At least one page must be removed.", nameof(pageIndices));
            }
            if (removeCount == pageCount) {
                throw new ArgumentException("At least one page must remain.", nameof(pageIndices));
            }

            var keep = new List<int>();
            for (int i = 0; i < pageCount; i++) {
                if (!remove[i]) {
                    keep.Add(i);
                }
            }

            IReadOnlyList<byte[]> pages = this.ExtractPagesCore(document, keep, options);
            return this.EncodeDocument(pages, options);
        }

        /// <summary>
        /// <para>Creates a new document with a page inserted at the specified position.</para>
        /// <para>Создает новый документ со страницей, вставленной в указанную позицию.</para>
        /// </summary>
        /// <param name="document">
        /// <para>The source DjVu document data.</para>
        /// <para>Данные исходного документа DjVu.</para>
        /// </param>
        /// <param name="index">
        /// <para>The zero-based position at which to insert the page.</para>
        /// <para>Отсчитываемая от нуля позиция вставки страницы.</para>
        /// </param>
        /// <param name="page">
        /// <para>The encoded single-page DjVu document to insert.</para>
        /// <para>Вставляемый закодированный одностраничный документ DjVu.</para>
        /// </param>
        /// <param name="options">
        /// <para>The encoding options, or <see langword="null"/> to use the defaults.</para>
        /// <para>Параметры кодирования или <see langword="null"/> для использования значений по умолчанию.</para>
        /// </param>
        /// <returns>
        /// <para>The document with the inserted page.</para>
        /// <para>Документ с вставленной страницей.</para>
        /// </returns>
        public byte[] InsertPage(
            byte[] document,
            int index,
            byte[] page,
            DjVuEncodeOptions? options = null) {

            if (document == null) {
                throw new ArgumentNullException(nameof(document));
            }
            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }

            options ??= new DjVuEncodeOptions();
            int pageCount = GetPageCount(document);
            if (index < 0 || index > pageCount) {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            var order = new List<int>();
            for (int i = 0; i < pageCount; i++) {
                order.Add(i);
            }
            IReadOnlyList<byte[]> existing = this.ExtractPagesCore(document, order, options);
            var pages = new List<byte[]>(pageCount + 1);
            for (int i = 0; i < index; i++) {
                pages.Add(existing[i]);
            }
            pages.Add(page);
            for (int i = index; i < existing.Count; i++) {
                pages.Add(existing[i]);
            }
            return this.EncodeDocument(pages, options);
        }

        private IReadOnlyList<byte[]> ExtractPagesCore(
            byte[] document,
            IReadOnlyList<int> pageIndices,
            DjVuEncodeOptions options) {

            string? tool = this._options.Cli.ResolveDjvuUsed();
            if (tool == null) {
                throw new DjVuBackendUnavailableException(
                    "The djvused tool is not available. Install DjVuLibre or configure its directory.");
            }

            string root = string.IsNullOrEmpty(this._options.Cli.TempDirectory)
                ? Path.GetTempPath()
                : this._options.Cli.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            var names = new List<string>();
            var script = new StringBuilder();

            Directory.CreateDirectory(directory);
            try {
                File.WriteAllBytes(Path.Combine(directory, "document.djvu"), document);
                for (int i = 0; i < pageIndices.Count; i++) {
                    string name = "page" + i.ToString("D4") + ".djvu";
                    names.Add(name);
                    script.Append("select ");
                    script.Append((pageIndices[i] + 1).ToString(CultureInfo.InvariantCulture));
                    script.Append("; save-page-with ");
                    script.Append(name);
                    script.Append("; ");
                }

                ProcessResult result = ProcessRunner.Run(
                    tool,
                    new[] { "document.djvu", "-e", script.ToString(), "-s" },
                    options.Timeout,
                    options.CancellationToken,
                    directory);
                if (result.ExitCode != 0) {
                    throw new DjVuEncodingException(
                        $"djvused failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
                }

                var pages = new List<byte[]>();
                foreach (string name in names) {
                    string path = Path.Combine(directory, name);
                    if (!File.Exists(path)) {
                        throw new DjVuEncodingException(
                            $"djvused did not extract page '{name}'.");
                    }
                    pages.Add(File.ReadAllBytes(path));
                }
                return pages;
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        private static int GetPageCount(byte[] document) {
            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                return parsed.PageCount;
            }
        }

        private static void ValidatePageIndex(int index, int pageCount) {
            if (index < 0 || index >= pageCount) {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        private static string QuoteScriptString(string value) {
            var builder = new StringBuilder(value.Length + 2);
            builder.Append('"');
            foreach (char c in value) {
                if (c == '\\' || c == '"') {
                    builder.Append('\\');
                }
                builder.Append(c);
            }
            builder.Append('"');
            return builder.ToString();
        }

        private byte[] EditPage(
            byte[] page,
            DjVuEncodeOptions? options,
            Func<DjVuEncodeOptions, byte[]> operation) {

            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }
            if (!this._text.IsAvailable) {
                throw new DjVuBackendUnavailableException(
                    "The djvused tool is not available. Install DjVuLibre or configure its directory.");
            }

            options ??= new DjVuEncodeOptions();
            return operation(options);
        }

        private byte[] EditPage(
            byte[] page,
            string? text,
            string? annotations,
            bool removeText,
            bool removeAnnotations,
            DjVuEncodeOptions? options) {

            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }
            if (!this._text.IsAvailable) {
                throw new DjVuBackendUnavailableException(
                    "The djvused tool is not available. Install DjVuLibre or configure its directory.");
            }

            options ??= new DjVuEncodeOptions();
            return this._text.Edit(
                page,
                text,
                annotations,
                removeText,
                removeAnnotations,
                options.Timeout,
                options.CancellationToken);
        }

        private byte[] ReplacePageChunkNative(
            byte[] page,
            int pageIndex,
            string[] oldIds,
            string newId,
            byte[] data) {

            using (var stream = new MemoryStream(page))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType == DjVuDocumentType.Bundled) {
                    return DjVuContainerEditor.EditBundledPage(page, pageIndex, oldIds, newId, data, this._native);
                }
            }
            return DjVuContainerEditor.ReplacePageChunk(page, pageIndex, oldIds, newId, data);
        }

        private byte[] RemovePageChunksNative(byte[] page, int pageIndex, string[] ids) {
            if (!IsSinglePage(page)) {
                return DjVuContainerEditor.EditBundledPage(page, pageIndex, ids, null, null, this._native);
            }
            return DjVuContainerEditor.RemovePageChunks(page, pageIndex, ids);
        }

        private static int GetPageDataSize(byte[] page) {
            using (var stream = new MemoryStream(page))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                return page.Length - (parsed.Header.HasMagic ? 4 : 0);
            }
        }

        private static List<byte[]> ValidateSinglePages(IEnumerable<byte[]> pages) {
            if (pages == null) {
                throw new ArgumentNullException(nameof(pages));
            }

            var pageData = new List<byte[]>();
            foreach (byte[] page in pages) {
                if (page == null) {
                    throw new ArgumentException("A page cannot be null.", nameof(pages));
                }
                using (var stream = new MemoryStream(page))
                using (DjVuDocument document = DjVuDocument.Open(stream)) {
                    if (document.PageCount != 1) {
                        throw new ArgumentException(
                            "Every input page must be a single-page FORM:DJVU document.",
                            nameof(pages));
                    }
                }
                pageData.Add(page);
            }

            if (pageData.Count == 0) {
                throw new ArgumentException("At least one page is required.", nameof(pages));
            }
            return pageData;
        }

        private static bool IsSinglePage(byte[] document) {
            using (var stream = new MemoryStream(document))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                return parsed.DocumentType == DjVuDocumentType.SinglePage;
            }
        }

        private byte[] EditPageAnnotations(byte[] page, int pageIndex, string? replacement,
            Func<string, string>? edit, DjVuEncodeOptions? options) {

            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }
            if (pageIndex < 0) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }

            options ??= new DjVuEncodeOptions();
            using (var stream = new MemoryStream(page))
            using (DjVuDocument parsed = DjVuDocument.Open(stream)) {
                if (parsed.DocumentType != DjVuDocumentType.SinglePage
                    && parsed.DocumentType != DjVuDocumentType.Bundled) {
                    throw new NotSupportedException("Annotation editing requires a single-page or bundled document.");
                }
                if (pageIndex >= parsed.PageCount) {
                    throw new ArgumentOutOfRangeException(nameof(pageIndex));
                }
                options.CancellationToken.ThrowIfCancellationRequested();

                if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                    if (this._native.IsAvailable) {
                        try {
                            IReadOnlyList<DjVuChunkNode> chunks = parsed.DocumentType == DjVuDocumentType.SinglePage
                                ? parsed.Chunks
                                : DjVuContainerEditor.GetBundledPage(parsed, pageIndex, this._native).Children;
                            string? annotations = replacement;
                            if (edit != null) {
                                string existing = ReadAnnotationData(parsed, chunks, options);
                                annotations = edit(existing);
                                if (annotations == existing) {
                                    return page;
                                }
                            }
                            string[] ids = { DjVuChunkIds.Anta, DjVuChunkIds.Antz };
                            options.CancellationToken.ThrowIfCancellationRequested();
                            byte[] result;
                            if (string.IsNullOrWhiteSpace(annotations)) {
                                result = this.RemovePageChunksNative(page, pageIndex, ids);
                            } else {
                                byte[] payload = this._native.EncodeAnnotationText(Encoding.UTF8.GetBytes(annotations!));
                                result = this.ReplacePageChunkNative(page, pageIndex, ids, DjVuChunkIds.Antz, payload);
                            }
                            options.CancellationToken.ThrowIfCancellationRequested();
                            return result;
                        } catch (Exception exception) when (this._options.AllowCliFallback
                            && (exception is DjVuException || exception is TimeoutException)) {
                        }
                    } else if (!this._options.AllowCliFallback
                        && this._options.BackendPreference == DjVuBackendPreference.Native) {
                        throw new DjVuBackendUnavailableException("The native DjVu shim annotation encoder is not available.");
                    }
                }

                return this._text.EditAnnotations(page, pageIndex, replacement, edit,
                    options.Timeout, options.CancellationToken);
            }
        }

        private static string ReadAnnotationData(DjVuDocument parsed, IReadOnlyList<DjVuChunkNode> chunks,
            DjVuEncodeOptions options) {

            DjVuChunkNode? info = null;
            foreach (DjVuChunkNode node in chunks) {
                if (node.Id == DjVuChunkIds.Info) {
                    info = node;
                    break;
                }
            }
            var result = new StringBuilder();
            foreach (DjVuChunkNode node in chunks) {
                if (!IsAnnotationChunk(node)) {
                    continue;
                }
                options.CancellationToken.ThrowIfCancellationRequested();
                byte[] data = parsed.ReadChunkData(node);
                if (node.Id == DjVuChunkIds.Anta) {
                    result.AppendLine(Encoding.UTF8.GetString(data));
                    continue;
                }

                // DjVuLibre normally merges INCL annotations. Decode each local compressed
                // chunk in isolation so neither inherited nor nested annotations are copied.
                using (var probe = new MemoryStream()) {
                    using (DjVuWriter writer = DjVuWriter.Create(probe)) {
                        writer.WriteHeader(DjVuChunkIds.FormDjVu);
                        if (info != null) {
                            writer.WriteChunk(DjVuChunkIds.Info, parsed.ReadChunkData(info));
                        }
                        writer.WriteChunk(node.Id, data);
                        writer.Complete();
                    }
                    probe.Position = 0;
                    using (DjVuDocument local = DjVuDocument.Open(probe,
                        new DjVuReaderOptions { NativeTimeout = options.Timeout })) {
                        string? expressions = local.GetPageAnnotations(0)?.Trim();
                        if (!string.IsNullOrEmpty(expressions)) {
                            if (expressions![0] != '(' || expressions[expressions.Length - 1] != ')') {
                                throw new DjVuFormatException("Invalid decoded page annotations.");
                            }
                            result.Append(expressions, 1, expressions.Length - 2).AppendLine();
                        }
                    }
                }
            }
            return result.ToString();
        }

        private static IEnumerable<DjVuChunkNode> WalkNodes(IEnumerable<DjVuChunkNode> nodes) {
            foreach (DjVuChunkNode node in nodes) {
                yield return node;
                foreach (DjVuChunkNode child in WalkNodes(node.Children)) {
                    yield return child;
                }
            }
        }

        private static bool IsAnnotationChunk(DjVuChunkNode node) {
            return string.Equals(node.Id, DjVuChunkIds.Anta, StringComparison.Ordinal)
                || string.Equals(node.Id, DjVuChunkIds.Antz, StringComparison.Ordinal);
        }

        internal static bool IsBitonal(DjVuPixelFormat format) {
            return format == DjVuPixelFormat.BilevelMsb
                || format == DjVuPixelFormat.BilevelLsb;
        }

        private byte[] EncodeSjbz(DjVuBitmap bitmap, int dpi, DjVuEncodeOptions options) {
            options.CancellationToken.ThrowIfCancellationRequested();
            options = Normalize(options);
            Exception? nativeError = null;

            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        options.CancellationToken.ThrowIfCancellationRequested();
                        byte[] sjbz = this._native.EncodeJb2(bitmap, dpi, options);
                        options.CancellationToken.ThrowIfCancellationRequested();
                        return sjbz;
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        options.CancellationToken.ThrowIfCancellationRequested();
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                        nativeError = exception;
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim encoder is not available.");
                }
            }

            options.CancellationToken.ThrowIfCancellationRequested();
            if (CanUseCli(this._options) && this._cli.CanEncodeJb2(bitmap)) {
                try {
                    byte[] sjbz = this._cli.EncodeJb2(bitmap, dpi, options);
                    options.CancellationToken.ThrowIfCancellationRequested();
                    return sjbz;
                } catch (OperationCanceledException) {
                    throw;
                } catch (Exception exception) when (nativeError != null) {
                    throw new DjVuEncodingException(
                        $"Native encoding failed: {nativeError.Message}. "
                        + $"CLI encoding failed: {exception.Message}",
                        exception);
                }
            }

            if (nativeError != null) {
                throw new DjVuEncodingException(
                    $"Native encoding failed: {nativeError.Message}",
                    nativeError);
            }

            throw new DjVuBackendUnavailableException(
                "No bitonal encoder is available. Build the native shim or install cjb2.");
        }

        private IReadOnlyList<byte[]> EncodeIw44(DjVuBitmap bitmap, int dpi, DjVuEncodeOptions options) {
            options.CancellationToken.ThrowIfCancellationRequested();
            Exception? nativeError = null;

            if (this._options.BackendPreference != DjVuBackendPreference.Cli) {
                if (this._native.IsAvailable) {
                    try {
                        options.CancellationToken.ThrowIfCancellationRequested();
                        IReadOnlyList<byte[]> chunks = this._native.EncodeIw44(bitmap, dpi, options.Quality);
                        options.CancellationToken.ThrowIfCancellationRequested();
                        return chunks;
                    } catch (OperationCanceledException) {
                        throw;
                    } catch (Exception exception) when (
                        exception is DjVuException || exception is TimeoutException) {
                        options.CancellationToken.ThrowIfCancellationRequested();
                        if (!this._options.AllowCliFallback) {
                            throw;
                        }
                        nativeError = exception;
                    }
                } else if (!this._options.AllowCliFallback
                    && this._options.BackendPreference == DjVuBackendPreference.Native) {
                    throw new DjVuBackendUnavailableException(
                        "The native DjVu shim IW44 encoder is not available.");
                }
            }

            options.CancellationToken.ThrowIfCancellationRequested();
            if (CanUseCli(this._options) && this._cli.CanEncodeIw44(bitmap)) {
                try {
                    IReadOnlyList<byte[]> chunks = this._cli.EncodeIw44(bitmap, dpi, options);
                    options.CancellationToken.ThrowIfCancellationRequested();
                    return chunks;
                } catch (OperationCanceledException) {
                    throw;
                } catch (Exception exception) when (nativeError != null) {
                    throw new DjVuEncodingException(
                        $"Native encoding failed: {nativeError.Message}. "
                        + $"CLI encoding failed: {exception.Message}",
                        exception);
                }
            }

            if (nativeError != null) {
                throw new DjVuEncodingException(
                    $"Native encoding failed: {nativeError.Message}",
                    nativeError);
            }

            throw new DjVuBackendUnavailableException(
                "No IW44 encoder is available. Build the native shim or install c44.");
        }

        private static bool CanUseCli(DjVuEncoderOptions options) {
            return options.BackendPreference != DjVuBackendPreference.Native
                || options.AllowCliFallback;
        }

        private static void ValidateSize(DjVuBitmap bitmap, DjVuEncodeOptions options) {
            if (bitmap.Width > ushort.MaxValue || bitmap.Height > ushort.MaxValue) {
                throw new DjVuLimitExceededException(
                    "DjVu INFO supports page dimensions up to 65535 pixels.");
            }
            if (options.MaxPixels > 0 && (long)bitmap.Width * bitmap.Height > options.MaxPixels) {
                throw new DjVuLimitExceededException(
                    $"The page has {(long)bitmap.Width * bitmap.Height} pixels, "
                    + $"more than the configured limit of {options.MaxPixels}.");
            }
        }

        private static int ResolveDpi(DjVuBitmap bitmap, DjVuEncodeOptions options, int maximum) {
            int dpi = options.Dpi > 0 ? options.Dpi : bitmap.Dpi;
            if (dpi <= 0) {
                dpi = 300;
            }
            if (dpi < 25 || dpi > maximum) {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    $"DPI must be in the range 25 to {maximum}.");
            }
            return dpi;
        }

        private static DjVuEncodeOptions Normalize(DjVuEncodeOptions options) {
            if (options.LossLevel < 0 || options.LossLevel > 200) {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    "LossLevel must be in the range 0 to 200.");
            }
            bool clean = !options.Lossless && options.Clean;
            int lossLevel = options.Lossless ? 0 : options.LossLevel;
            if (!options.Lossless && lossLevel == 0 && !clean) {
                lossLevel = 100;
            }
            if (clean == options.Clean && lossLevel == options.LossLevel) {
                return options;
            }
            return new DjVuEncodeOptions {
                Dpi = options.Dpi,
                Rotation = options.Rotation,
                Lossless = options.Lossless,
                LossLevel = lossLevel,
                Clean = clean,
                Quality = options.Quality,
                PaletteColors = options.PaletteColors,
                MaxPixels = options.MaxPixels,
                Timeout = options.Timeout,
                CancellationToken = options.CancellationToken
            };
        }

        private static void ValidateQuality(DjVuEncodeOptions options) {
            if (options.Quality < 0 || options.Quality > 100) {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    "Quality must be in the range 0 to 100.");
            }
        }

        private static DjVuBitmap ToPhotoBitmap(DjVuBitmap bitmap) {
            if (!IsBitonal(bitmap.PixelFormat)) {
                return bitmap;
            }

            int stride = bitmap.Width;
            var data = new byte[checked(stride * bitmap.Height)];
            bool lsb = bitmap.PixelFormat == DjVuPixelFormat.BilevelLsb;

            for (int y = 0; y < bitmap.Height; y++) {
                int sourceRow = y * bitmap.Stride;
                int targetRow = y * stride;
                for (int x = 0; x < bitmap.Width; x++) {
                    byte mask = lsb
                        ? (byte)(1 << (x & 7))
                        : (byte)(0x80 >> (x & 7));
                    bool black = (bitmap.Data[sourceRow + (x >> 3)] & mask) != 0;
                    data[targetRow + x] = black ? (byte)0 : (byte)255;
                }
            }

            return new DjVuBitmap(bitmap.Width, bitmap.Height, stride, DjVuPixelFormat.Grey8, data, bitmap.Dpi);
        }

        private static KeyValuePair<string, byte[]> Chunk(string id, byte[] data) {
            return new KeyValuePair<string, byte[]>(id, data);
        }

        private static byte[] AssemblePage(
            int width,
            int height,
            int dpi,
            DjVuRotation rotation,
            IReadOnlyList<KeyValuePair<string, byte[]>> chunks) {

            byte[] info = DjVuPageInfo.Create(
                width,
                height,
                dpi,
                2.2,
                26,
                rotation).ToByteArray();

            using (var stream = new MemoryStream()) {
                using (DjVuWriter writer = DjVuWriter.Create(stream)) {
                    writer.WriteHeader(DjVuChunkIds.FormDjVu);
                    writer.WriteChunk(DjVuChunkIds.Info, info);
                    foreach (KeyValuePair<string, byte[]> chunk in chunks) {
                        writer.WriteChunk(chunk.Key, chunk.Value);
                    }
                    writer.Complete();
                }
                return stream.ToArray();
            }
        }

        private static string Trim(string value) {
            if (string.IsNullOrEmpty(value)) {
                return string.Empty;
            }
            value = value.Trim();
            return value.Length > 400 ? value.Substring(0, 400) : value;
        }
    }
}

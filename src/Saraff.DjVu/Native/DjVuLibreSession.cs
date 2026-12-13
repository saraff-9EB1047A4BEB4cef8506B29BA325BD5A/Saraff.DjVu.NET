// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Saraff.DjVu.Native {

    internal sealed class DjVuLibreSession : IDisposable {

        private const uint DefaultCacheSize = 64 * 1024 * 1024;

        private IntPtr _context;
        private IntPtr _document;
        private string? _lastError;
        private bool _disposed;

        private DjVuLibreSession(IntPtr context, IntPtr document) {
            this._context = context;
            this._document = document;
        }

        public int PageCount { get; private set; }

        public static DjVuLibreSession Open(
            string fileName,
            TimeSpan timeout = default(TimeSpan),
            CancellationToken cancellationToken = default(CancellationToken)) {

            lock (DjVuNativeGate.Sync) {
                return OpenCore(fileName, timeout, cancellationToken);
            }
        }

        private static DjVuLibreSession OpenCore(
            string fileName,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            if (fileName == null) {
                throw new ArgumentNullException(nameof(fileName));
            }
            if (!NativeLibraryLoader.IsDjVuLibreAvailable) {
                throw new DjVuBackendUnavailableException(
                    "DjVuLibre is not available. Install libdjvulibre or configure "
                    + "NativeLibraryLoader.ConfigureDirectory / SARAFF_DJVU_LIBRARY_DIR.");
            }

            IntPtr context = IntPtr.Zero;
            IntPtr document = IntPtr.Zero;
            try {
                context = DdjvuApi.ContextCreate("Saraff.DjVu");
                if (context == IntPtr.Zero) {
                    throw new DjVuBackendUnavailableException("DjVuLibre could not create a decoding context.");
                }
                DdjvuApi.CacheSetSize(context, DefaultCacheSize);

                document = CreateDocument(context, fileName);
                if (document == IntPtr.Zero) {
                    throw new DjVuFormatException("DjVuLibre could not open the document.");
                }

                var session = new DjVuLibreSession(context, document);
                session.Pump(
                    DdjvuApi.DocumentJob(document),
                    timeout,
                    cancellationToken,
                    "The DjVu document could not be decoded.");

                int pageCount = DdjvuApi.DocumentGetPageNum(document);
                if (pageCount < 0) {
                    throw new DjVuFormatException("DjVuLibre returned an invalid page count.");
                }

                session.PageCount = pageCount;
                context = IntPtr.Zero;
                document = IntPtr.Zero;
                return session;
            } catch (DllNotFoundException exception) {
                throw new DjVuBackendUnavailableException("DjVuLibre is not available.", exception);
            } catch (EntryPointNotFoundException exception) {
                throw new DjVuBackendUnavailableException("The installed DjVuLibre is incompatible.", exception);
            } catch (BadImageFormatException exception) {
                throw new DjVuBackendUnavailableException(
                    "The DjVuLibre binary does not match the process architecture.",
                    exception);
            } finally {
                try {
                    if (document != IntPtr.Zero) {
                        DdjvuApi.JobRelease(DdjvuApi.DocumentJob(document));
                    }
                } finally {
                    if (context != IntPtr.Zero) {
                        DdjvuApi.ContextRelease(context);
                    }
                }
            }
        }

        public DjVuPageInfo GetPageInfo(
            int pageIndex,
            TimeSpan timeout = default(TimeSpan),
            CancellationToken cancellationToken = default(CancellationToken)) {

            lock (DjVuNativeGate.Sync) {
                return this.GetPageInfoCore(pageIndex, timeout, cancellationToken);
            }
        }

        public DjVuPageType GetPageType(
            int pageIndex,
            TimeSpan timeout = default(TimeSpan),
            CancellationToken cancellationToken = default(CancellationToken)) {

            lock (DjVuNativeGate.Sync) {
                return this.GetPageTypeCore(pageIndex, timeout, cancellationToken);
            }
        }

        private DjVuPageInfo GetPageInfoCore(
            int pageIndex,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            this.ThrowIfDisposed();
            if (pageIndex < 0 || pageIndex >= this.PageCount) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }

            IntPtr page = DdjvuApi.PageCreateByPageNo(this._document, pageIndex);
            if (page == IntPtr.Zero) {
                throw new DjVuFormatException($"DjVuLibre could not open page {pageIndex}.");
            }

            try {
                this.Pump(
                    DdjvuApi.PageJob(page),
                    timeout,
                    cancellationToken,
                    $"The DjVu page {pageIndex} could not be decoded.");

                int width = DdjvuApi.PageGetWidth(page);
                int height = DdjvuApi.PageGetHeight(page);
                if (width <= 0 || height <= 0 || width > ushort.MaxValue || height > ushort.MaxValue) {
                    throw new DjVuFormatException(
                        $"DjVuLibre returned an invalid page size {width}x{height}.");
                }

                int dpi = DdjvuApi.PageGetResolution(page);
                if (dpi < 25 || dpi > 6000) {
                    dpi = 300;
                }

                double gamma = DdjvuApi.PageGetGamma(page);
                if (gamma < 0.3 || gamma > 5.0) {
                    gamma = 2.2;
                }

                int rotation = DdjvuApi.PageGetInitialRotation(page);
                if (rotation < 0 || rotation > 3) {
                    rotation = 0;
                }

                return DjVuPageInfo.Create(
                    width,
                    height,
                    dpi,
                    gamma,
                    0,
                    (DjVuRotation)rotation);
            } finally {
                DdjvuApi.JobRelease(DdjvuApi.PageJob(page));
            }
        }

        private DjVuPageType GetPageTypeCore(
            int pageIndex,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            this.ThrowIfDisposed();
            if (pageIndex < 0 || pageIndex >= this.PageCount) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }

            IntPtr page = DdjvuApi.PageCreateByPageNo(this._document, pageIndex);
            if (page == IntPtr.Zero) {
                throw new DjVuFormatException($"DjVuLibre could not open page {pageIndex}.");
            }

            try {
                this.Pump(
                    DdjvuApi.PageJob(page),
                    timeout,
                    cancellationToken,
                    $"The DjVu page {pageIndex} could not be decoded.");

                int type = DdjvuApi.PageGetType(page);
                return type >= 0 && type <= 3 ? (DjVuPageType)type : DjVuPageType.Unknown;
            } finally {
                DdjvuApi.JobRelease(DdjvuApi.PageJob(page));
            }
        }

        public string? GetPageText(
            int pageIndex,
            TimeSpan timeout = default(TimeSpan),
            CancellationToken cancellationToken = default(CancellationToken)) {

            lock (DjVuNativeGate.Sync) {
                this.ThrowIfDisposed();
                if (pageIndex < 0 || pageIndex >= this.PageCount) {
                    throw new ArgumentOutOfRangeException(nameof(pageIndex));
                }
                return this.GetMiniExpString(
                    () => DdjvuApi.DocumentGetPageText(this._document, pageIndex, IntPtr.Zero),
                    timeout,
                    cancellationToken,
                    "The DjVu page text could not be decoded.");
            }
        }

        public string? GetPageAnnotations(
            int pageIndex,
            TimeSpan timeout = default(TimeSpan),
            CancellationToken cancellationToken = default(CancellationToken)) {

            lock (DjVuNativeGate.Sync) {
                this.ThrowIfDisposed();
                if (pageIndex < 0 || pageIndex >= this.PageCount) {
                    throw new ArgumentOutOfRangeException(nameof(pageIndex));
                }
                return this.GetMiniExpString(
                    () => DdjvuApi.DocumentGetPageAnno(this._document, pageIndex),
                    timeout,
                    cancellationToken,
                    "The DjVu page annotations could not be decoded.");
            }
        }

        public IReadOnlyDictionary<string, string> GetPageMetadata(
            int pageIndex,
            TimeSpan timeout = default(TimeSpan),
            CancellationToken cancellationToken = default(CancellationToken)) {

            lock (DjVuNativeGate.Sync) {
                this.ThrowIfDisposed();
                if (pageIndex < 0 || pageIndex >= this.PageCount) {
                    throw new ArgumentOutOfRangeException(nameof(pageIndex));
                }
                return this.ReadMetadata(
                    () => DdjvuApi.DocumentGetPageAnno(this._document, pageIndex),
                    timeout,
                    cancellationToken,
                    "The DjVu page metadata could not be decoded.");
            }
        }

        public IReadOnlyDictionary<string, string> GetDocumentMetadata(
            TimeSpan timeout = default(TimeSpan),
            CancellationToken cancellationToken = default(CancellationToken)) {

            lock (DjVuNativeGate.Sync) {
                this.ThrowIfDisposed();
                return this.ReadMetadata(
                    () => DdjvuApi.DocumentGetAnno(this._document, 0),
                    timeout,
                    cancellationToken,
                    "The DjVu document metadata could not be decoded.");
            }
        }

        public string? GetOutline(
            TimeSpan timeout = default(TimeSpan),
            CancellationToken cancellationToken = default(CancellationToken)) {

            lock (DjVuNativeGate.Sync) {
                this.ThrowIfDisposed();
                return this.GetMiniExpString(
                    () => DdjvuApi.DocumentGetOutline(this._document),
                    timeout,
                    cancellationToken,
                    "The DjVu document outline could not be decoded.");
            }
        }

        private IReadOnlyDictionary<string, string> ReadMetadata(
            Func<IntPtr> getter,
            TimeSpan timeout,
            CancellationToken cancellationToken,
            string failureMessage) {

            return this.CopyMiniExp(getter, ReadMetadataExpression, timeout, cancellationToken, failureMessage);
        }

        private static IReadOnlyDictionary<string, string> ReadMetadataExpression(IntPtr annotations) {
            // Match DjVuLibre's metadata traversal without allocating a C-runtime key array.
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            for (IntPtr clauses = annotations; DdjvuApi.MiniExpIsPair(clauses); clauses = DdjvuApi.MiniExpCdr(clauses)) {
                IntPtr clause = DdjvuApi.MiniExpCar(clauses);
                string? tag = Utf8FromPointer(DdjvuApi.MiniExpToName(DdjvuApi.MiniExpCar(clause)));
                if (!string.Equals(tag, "metadata", StringComparison.Ordinal)) {
                    continue;
                }
                for (IntPtr entries = DdjvuApi.MiniExpCdr(clause); DdjvuApi.MiniExpIsPair(entries); entries = DdjvuApi.MiniExpCdr(entries)) {
                    IntPtr entry = DdjvuApi.MiniExpCar(entries);
                    string? name = Utf8FromPointer(DdjvuApi.MiniExpToName(DdjvuApi.MiniExpCar(entry)));
                    if (!string.IsNullOrEmpty(name)) {
                        IntPtr value = DdjvuApi.MiniExpCar(DdjvuApi.MiniExpCdr(entry));
                        string? text = Utf8FromPointer(DdjvuApi.MiniExpToStr(value));
                        if (text != null) {
                            result[name!] = text;
                        }
                    }
                }
            }

            return result;
        }

        private string? GetMiniExpString(
            Func<IntPtr> getter,
            TimeSpan timeout,
            CancellationToken cancellationToken,
            string failureMessage) {

            return this.CopyMiniExp(getter, MiniExpToString, timeout, cancellationToken, failureMessage);
        }

        private T CopyMiniExp<T>(
            Func<IntPtr> getter,
            Func<IntPtr, T> copy,
            TimeSpan timeout,
            CancellationToken cancellationToken,
            string failureMessage) {

            IntPtr expression = this.GetMiniExp(getter, timeout, cancellationToken, failureMessage);
            try {
                return copy(expression);
            } finally {
                if (expression != IntPtr.Zero) {
                    DdjvuApi.MiniExpRelease(this._document, expression);
                }
            }
        }

        private IntPtr GetMiniExp(
            Func<IntPtr> getter,
            TimeSpan timeout,
            CancellationToken cancellationToken,
            string failureMessage) {

            var stopwatch = Stopwatch.StartNew();
            while (true) {
                IntPtr expression = getter();
                if (expression != DdjvuApi.MiniExpDummy) {
                    return expression;
                }

                cancellationToken.ThrowIfCancellationRequested();
                this.DrainMessages();
                if (timeout > TimeSpan.Zero && stopwatch.Elapsed > timeout) {
                    throw new TimeoutException(
                        $"{failureMessage} It did not finish within {timeout}.");
                }
                Thread.Sleep(1);
            }
        }

        private static string? MiniExpToString(IntPtr expression) {
            if (expression == IntPtr.Zero) {
                return null;
            }

            // The string produced by pname is not protected by the document.
            DdjvuApi.MiniExpAcquireGcLock(IntPtr.Zero);
            try {
                IntPtr printed = DdjvuApi.MiniExpPName(expression, 0);
                return Utf8FromPointer(DdjvuApi.MiniExpToStr(printed));
            } finally {
                DdjvuApi.MiniExpReleaseGcLock(IntPtr.Zero);
            }
        }

        private static string? Utf8FromPointer(IntPtr pointer) {
            if (pointer == IntPtr.Zero) {
                return null;
            }

            int length = 0;
            while (Marshal.ReadByte(pointer, length) != 0) {
                length++;
            }
            if (length == 0) {
                return string.Empty;
            }

            var data = new byte[length];
            Marshal.Copy(pointer, data, 0, length);
            return Encoding.UTF8.GetString(data);
        }

        public DjVuBitmap RenderPage(int pageIndex, DjVuRenderOptions options) {
            lock (DjVuNativeGate.Sync) {
                return this.RenderPageCore(pageIndex, options);
            }
        }

        private DjVuBitmap RenderPageCore(int pageIndex, DjVuRenderOptions options) {
            this.ThrowIfDisposed();
            if (options == null) {
                throw new ArgumentNullException(nameof(options));
            }
            if (pageIndex < 0 || pageIndex >= this.PageCount) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }
            if (options.Scale <= 0 || double.IsNaN(options.Scale) || double.IsInfinity(options.Scale)) {
                throw new ArgumentOutOfRangeException(nameof(options), "Scale must be a positive finite number.");
            }

            IntPtr page = DdjvuApi.PageCreateByPageNo(this._document, pageIndex);
            if (page == IntPtr.Zero) {
                throw new DjVuFormatException($"DjVuLibre could not open page {pageIndex}.");
            }

            try {
                this.Pump(
                    DdjvuApi.PageJob(page),
                    options.Timeout,
                    options.CancellationToken,
                    $"The DjVu page {pageIndex} could not be decoded.");

                if (options.Rotation != DjVuRotation.None) {
                    DdjvuApi.PageSetRotation(page, (int)options.Rotation);
                } else if (!options.ApplyInitialRotation) {
                    DdjvuApi.PageSetRotation(page, 0);
                }

                int nativeWidth = DdjvuApi.PageGetWidth(page);
                int nativeHeight = DdjvuApi.PageGetHeight(page);
                int nativeDpi = DdjvuApi.PageGetResolution(page);
                if (nativeWidth <= 0 || nativeHeight <= 0) {
                    throw new DjVuFormatException($"DjVuLibre returned an invalid page size {nativeWidth}x{nativeHeight}.");
                }

                double scale = options.Scale;
                if (options.Dpi > 0 && nativeDpi > 0) {
                    scale = options.Dpi / (double)nativeDpi;
                }

                long widthLong = Math.Max(1L, (long)Math.Round(nativeWidth * scale));
                long heightLong = Math.Max(1L, (long)Math.Round(nativeHeight * scale));
                if (widthLong > int.MaxValue || heightLong > int.MaxValue) {
                    throw new DjVuLimitExceededException("The requested render size is too large.");
                }

                int width = (int)widthLong;
                int height = (int)heightLong;
                if (options.MaxPixels > 0 && (long)width * height > options.MaxPixels) {
                    throw new DjVuLimitExceededException(
                        $"The requested render has {(long)width * height} pixels, more than the configured limit of {options.MaxPixels}.");
                }

                int stride = DjVuBitmap.GetStride(width, options.PixelFormat);
                long bufferLength = (long)stride * height;
                if (bufferLength > int.MaxValue) {
                    throw new DjVuLimitExceededException("The requested render buffer is too large.");
                }

                byte[] data = new byte[(int)bufferLength];
                IntPtr format = DdjvuApi.FormatCreate(GetFormatStyle(options.PixelFormat), 0, IntPtr.Zero);
                if (format == IntPtr.Zero) {
                    throw new DjVuBackendUnavailableException("DjVuLibre could not create a pixel format.");
                }

                try {
                    DdjvuApi.FormatSetRowOrder(format, 1);
                    DdjvuApi.FormatSetGamma(format, 2.2);

                    var rect = new DdjvuApi.Rect {
                        X = 0,
                        Y = 0,
                        W = (uint)width,
                        H = (uint)height
                    };

                    GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
                    try {
                        int result = DdjvuApi.PageRender(
                            page,
                            GetRenderMode(options.Mode),
                            ref rect,
                            ref rect,
                            format,
                            (uint)stride,
                            handle.AddrOfPinnedObject());
                        if (result == 0) {
                            throw new DjVuException("DjVuLibre could not render the page.");
                        }
                    } finally {
                        handle.Free();
                    }
                } finally {
                    DdjvuApi.FormatRelease(format);
                }

                int dpi = options.Dpi > 0 ? options.Dpi : nativeDpi;
                return new DjVuBitmap(width, height, stride, options.PixelFormat, data, dpi);
            } catch (DllNotFoundException exception) {
                throw new DjVuBackendUnavailableException("DjVuLibre is not available.", exception);
            } catch (EntryPointNotFoundException exception) {
                throw new DjVuBackendUnavailableException("The installed DjVuLibre is incompatible.", exception);
            } catch (BadImageFormatException exception) {
                throw new DjVuBackendUnavailableException(
                    "The DjVuLibre binary does not match the process architecture.",
                    exception);
            } finally {
                DdjvuApi.JobRelease(DdjvuApi.PageJob(page));
            }
        }

        public DjVuBitmap? RenderThumbnail(int pageIndex, DjVuRenderOptions options) {
            lock (DjVuNativeGate.Sync) {
                return this.RenderThumbnailCore(pageIndex, options);
            }
        }

        private DjVuBitmap? RenderThumbnailCore(int pageIndex, DjVuRenderOptions options) {
            this.ThrowIfDisposed();
            if (options == null) {
                throw new ArgumentNullException(nameof(options));
            }
            if (pageIndex < 0 || pageIndex >= this.PageCount) {
                throw new ArgumentOutOfRangeException(nameof(pageIndex));
            }
            if (options.ThumbnailSize < 1 || options.ThumbnailSize > 4096) {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    "ThumbnailSize must be in the range 1 to 4096.");
            }

            var stopwatch = Stopwatch.StartNew();
            int status = DdjvuApi.ThumbnailStatus(this._document, pageIndex, 1);
            while (status == DdjvuApi.JobNotStarted || status == DdjvuApi.JobStarted) {
                if (options.CancellationToken.IsCancellationRequested) {
                    throw new OperationCanceledException(options.CancellationToken);
                }
                this.DrainMessages();
                if (options.Timeout > TimeSpan.Zero && stopwatch.Elapsed > options.Timeout) {
                    throw new TimeoutException(
                        $"The DjVu thumbnail did not finish within {options.Timeout}.");
                }
                Thread.Sleep(1);
                status = DdjvuApi.ThumbnailStatus(this._document, pageIndex, 0);
            }

            if (status == DdjvuApi.JobStopped) {
                throw new OperationCanceledException("The DjVu thumbnail job was stopped.");
            }
            if (status != DdjvuApi.JobOk) {
                return null;
            }

            IntPtr format = DdjvuApi.FormatCreate(GetFormatStyle(options.PixelFormat), 0, IntPtr.Zero);
            if (format == IntPtr.Zero) {
                throw new DjVuBackendUnavailableException("DjVuLibre could not create a pixel format.");
            }

            try {
                DdjvuApi.FormatSetRowOrder(format, 1);
                DdjvuApi.FormatSetGamma(format, 2.2);

                int width = options.ThumbnailSize;
                int height = options.ThumbnailSize;
                int available = DdjvuApi.ThumbnailRender(
                    this._document,
                    pageIndex,
                    ref width,
                    ref height,
                    format,
                    0,
                    IntPtr.Zero);
                if (available == 0 || width <= 0 || height <= 0) {
                    return null;
                }
                width = Math.Max(1, width);
                height = Math.Max(1, height);
                if (options.MaxPixels > 0 && (long)width * height > options.MaxPixels) {
                    throw new DjVuLimitExceededException(
                        $"The thumbnail has {(long)width * height} pixels, more than the configured limit of {options.MaxPixels}.");
                }

                int stride = DjVuBitmap.GetStride(width, options.PixelFormat);
                var data = new byte[checked(stride * height)];
                GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
                try {
                    int rendered = DdjvuApi.ThumbnailRender(
                        this._document,
                        pageIndex,
                        ref width,
                        ref height,
                        format,
                        (uint)stride,
                        handle.AddrOfPinnedObject());
                    if (rendered == 0) {
                        return null;
                    }
                } finally {
                    handle.Free();
                }

                return new DjVuBitmap(
                    width,
                    height,
                    stride,
                    options.PixelFormat,
                    data,
                    0);
            } finally {
                DdjvuApi.FormatRelease(format);
            }
        }

        private static IntPtr CreateDocument(IntPtr context, string fileName) {
            byte[] bytes = Encoding.UTF8.GetBytes(fileName);
            IntPtr pointer = Marshal.AllocHGlobal(bytes.Length + 1);
            try {
                Marshal.Copy(bytes, 0, pointer, bytes.Length);
                Marshal.WriteByte(pointer, bytes.Length, 0);
                return DdjvuApi.DocumentCreateByFileNameUtf8(context, pointer, 1);
            } finally {
                Marshal.FreeHGlobal(pointer);
            }
        }

        private static int GetFormatStyle(DjVuPixelFormat format) {
            switch (format) {
                case DjVuPixelFormat.Bgr24:
                    return 0;
                case DjVuPixelFormat.Rgb24:
                    return 1;
                case DjVuPixelFormat.Grey8:
                    return 4;
                case DjVuPixelFormat.BilevelMsb:
                    return 6;
                case DjVuPixelFormat.BilevelLsb:
                    return 7;
                default:
                    throw new ArgumentOutOfRangeException(nameof(format));
            }
        }

        private static int GetRenderMode(DjVuRenderMode mode) {
            switch (mode) {
                case DjVuRenderMode.Color:
                    return 0;
                case DjVuRenderMode.Black:
                    return 1;
                case DjVuRenderMode.ColorOnly:
                    return 2;
                case DjVuRenderMode.MaskOnly:
                    return 3;
                case DjVuRenderMode.Background:
                    return 4;
                case DjVuRenderMode.Foreground:
                    return 5;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        private void Pump(IntPtr job, TimeSpan timeout, CancellationToken cancellationToken, string failureMessage) {
            if (job == IntPtr.Zero) {
                throw new DjVuFormatException(failureMessage);
            }

            this._lastError = null;
            var stopwatch = Stopwatch.StartNew();
            while (true) {
                if (cancellationToken.IsCancellationRequested) {
                    DdjvuApi.JobStop(job);
                    cancellationToken.ThrowIfCancellationRequested();
                }

                int status = DdjvuApi.JobStatus(job);
                if (status >= DdjvuApi.JobOk) {
                    this.DrainMessages();
                    if (status == DdjvuApi.JobFailed) {
                        throw new DjVuFormatException(this._lastError ?? failureMessage);
                    }
                    if (status == DdjvuApi.JobStopped) {
                        throw new OperationCanceledException("The DjVuLibre job was stopped.");
                    }
                    return;
                }

                if (timeout > TimeSpan.Zero && stopwatch.Elapsed > timeout) {
                    DdjvuApi.JobStop(job);
                    throw new TimeoutException(
                        $"DjVuLibre did not finish within the configured timeout of {timeout}.");
                }

                this.DrainMessages();
                if (DdjvuApi.JobStatus(job) >= DdjvuApi.JobOk) {
                    continue;
                }
                Thread.Sleep(1);
            }
        }

        private void DrainMessages() {
            while (true) {
                IntPtr message = DdjvuApi.MessagePeek(this._context);
                if (message == IntPtr.Zero) {
                    return;
                }

                int tag = Marshal.ReadInt32(message);
                if (tag == DdjvuApi.MessageError) {
                    var error = Marshal.PtrToStructure<DdjvuApi.ErrorMessage>(message);
                    string? text = PointerToString(error.Message);
                    string? function = PointerToString(error.Function);
                    string? file = PointerToString(error.FileName);
                    if (string.IsNullOrEmpty(text)) {
                        text = "DjVuLibre reported an unspecified error.";
                    }
                    if (!string.IsNullOrEmpty(function) || !string.IsNullOrEmpty(file)) {
                        text += $" ({function} at {file}:{error.LineNumber})";
                    }
                    this._lastError = text;
                }

                DdjvuApi.MessagePop(this._context);
            }
        }

        private static string? PointerToString(IntPtr pointer) {
            return pointer == IntPtr.Zero ? null : Marshal.PtrToStringAnsi(pointer);
        }

        private void ThrowIfDisposed() {
            if (this._disposed) {
                throw new ObjectDisposedException(nameof(DjVuLibreSession));
            }
        }

        public void Dispose() {
            lock (DjVuNativeGate.Sync) {
                this.DisposeCore();
            }
        }

        private void DisposeCore() {
            if (this._disposed) {
                return;
            }
            this._disposed = true;

            if (this._document != IntPtr.Zero) {
                try {
                    DdjvuApi.JobRelease(DdjvuApi.DocumentJob(this._document));
                } catch (DllNotFoundException) {
                } catch (EntryPointNotFoundException) {
                } catch (BadImageFormatException) {
                }
                this._document = IntPtr.Zero;
            }

            if (this._context != IntPtr.Zero) {
                try {
                    DdjvuApi.ContextRelease(this._context);
                } catch (DllNotFoundException) {
                } catch (EntryPointNotFoundException) {
                } catch (BadImageFormatException) {
                }
                this._context = IntPtr.Zero;
            }
        }
    }
}



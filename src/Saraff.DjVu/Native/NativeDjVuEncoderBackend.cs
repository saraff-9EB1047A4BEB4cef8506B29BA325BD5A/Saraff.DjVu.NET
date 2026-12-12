// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Saraff.DjVu.Native {

    internal sealed class NativeDjVuEncoderBackend {

        public string Name => "saraff_djvu_shim";

        public bool IsAvailable => NativeLibraryLoader.IsShimAvailable;

        public byte[] EncodeJb2(DjVuBitmap bitmap, int dpi, DjVuEncodeOptions options) {
            lock (DjVuNativeGate.Sync) {
                return this.EncodeJb2Core(bitmap, dpi, options);
            }
        }

        public IReadOnlyList<byte[]> EncodeIw44(DjVuBitmap bitmap, int dpi, int quality) {
            lock (DjVuNativeGate.Sync) {
                return this.EncodeIw44Core(bitmap, dpi, quality);
            }
        }

        public IReadOnlyList<KeyValuePair<string, byte[]>> EncodePalette(
            DjVuBitmap bitmap,
            int dpi,
            int colors) {

            lock (DjVuNativeGate.Sync) {
                return this.EncodePaletteCore(bitmap, dpi, colors);
            }
        }

        public byte[] EncodeText(byte[] data) {
            lock (DjVuNativeGate.Sync) {
                return this.EncodeTextCore(data);
            }
        }

        public byte[] EncodeMetadata(byte[]? existing, bool existingBzz, byte[] metadata) {
            lock (DjVuNativeGate.Sync) {
                return this.EncodeMetadataCore(existing, existingBzz, metadata);
            }
        }

        public byte[] EncodeOutline(byte[] data) {
            lock (DjVuNativeGate.Sync) {
                return this.EncodeOutlineCore(data);
            }
        }

        public byte[]? StripMetadata(byte[]? existing, bool existingBzz) {
            lock (DjVuNativeGate.Sync) {
                if (!this.IsAvailable) {
                    throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
                }
                if (existing == null || existing.Length == 0) {
                    return null;
                }

                GCHandle handle = GCHandle.Alloc(existing, GCHandleType.Pinned);
                try {
                    var buffer = new NativeBuffer();
                    int result = ShimApi.StripMetadata(
                        handle.AddrOfPinnedObject(),
                        (UIntPtr)(ulong)existing.Length,
                        existingBzz ? 1 : 0,
                        ref buffer);
                    if (result != 0) {
                        throw new DjVuEncodingException(
                            GetLastError() ?? "The native DjVu shim failed to strip metadata.");
                    }

                    try {
                        if (buffer.Data == IntPtr.Zero || buffer.Size == UIntPtr.Zero) {
                            return null;
                        }
                        return CopyBuffer(buffer);
                    } finally {
                        ShimApi.BufferFree(ref buffer);
                    }
                } finally {
                    handle.Free();
                }
            }
        }

        public byte[] EncodeDirm(IReadOnlyList<int> sizes, bool bundled, string? prefix) {
            lock (DjVuNativeGate.Sync) {
                if (!this.IsAvailable) {
                    throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
                }
                if (sizes == null || sizes.Count == 0) {
                    throw new ArgumentException("At least one file size is required.", nameof(sizes));
                }

                var array = new int[sizes.Count];
                for (int i = 0; i < array.Length; i++) {
                    array[i] = sizes[i];
                }

                IntPtr sizesPointer = Marshal.AllocHGlobal(array.Length * sizeof(int));
                IntPtr prefixPointer = IntPtr.Zero;
                try {
                    Marshal.Copy(array, 0, sizesPointer, array.Length);
                    if (!string.IsNullOrEmpty(prefix)) {
                        byte[] prefixBytes = Encoding.UTF8.GetBytes(prefix!);
                        prefixPointer = Marshal.AllocHGlobal(prefixBytes.Length + 1);
                        Marshal.Copy(prefixBytes, 0, prefixPointer, prefixBytes.Length);
                        Marshal.WriteByte(prefixPointer, prefixBytes.Length, 0);
                    }

                    var buffer = new NativeBuffer();
                    int result = ShimApi.EncodeDirm(
                        sizesPointer,
                        array.Length,
                        bundled ? 1 : 0,
                        prefixPointer,
                        ref buffer);
                    if (result != 0) {
                        throw new DjVuEncodingException(
                            GetLastError() ?? "The native DjVu shim failed to encode the directory.");
                    }

                    try {
                        return CopyBuffer(buffer);
                    } finally {
                        ShimApi.BufferFree(ref buffer);
                    }
                } finally {
                    if (prefixPointer != IntPtr.Zero) {
                        Marshal.FreeHGlobal(prefixPointer);
                    }
                    Marshal.FreeHGlobal(sizesPointer);
                }
            }
        }

        public byte[] EncodeDirmShared(
            IReadOnlyList<int> pageSizes,
            int sharedSize,
            string sharedName) {

            lock (DjVuNativeGate.Sync) {
                if (!this.IsAvailable) {
                    throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
                }
                if (pageSizes == null || pageSizes.Count == 0) {
                    throw new ArgumentException("At least one page size is required.", nameof(pageSizes));
                }
                if (string.IsNullOrEmpty(sharedName)) {
                    throw new ArgumentException("A shared annotation name is required.", nameof(sharedName));
                }

                var array = new int[pageSizes.Count];
                for (int i = 0; i < array.Length; i++) {
                    array[i] = pageSizes[i];
                }

                IntPtr sizesPointer = Marshal.AllocHGlobal(array.Length * sizeof(int));
                IntPtr namePointer = IntPtr.Zero;
                try {
                    Marshal.Copy(array, 0, sizesPointer, array.Length);
                    byte[] nameBytes = Encoding.UTF8.GetBytes(sharedName);
                    namePointer = Marshal.AllocHGlobal(nameBytes.Length + 1);
                    Marshal.Copy(nameBytes, 0, namePointer, nameBytes.Length);
                    Marshal.WriteByte(namePointer, nameBytes.Length, 0);

                    var buffer = new NativeBuffer();
                    int result = ShimApi.EncodeDirmShared(
                        sizesPointer,
                        array.Length,
                        sharedSize,
                        namePointer,
                        ref buffer);
                    if (result != 0) {
                        throw new DjVuEncodingException(
                            GetLastError() ?? "The native DjVu shim failed to encode the shared directory.");
                    }

                    try {
                        return CopyBuffer(buffer);
                    } finally {
                        ShimApi.BufferFree(ref buffer);
                    }
                } finally {
                    if (namePointer != IntPtr.Zero) {
                        Marshal.FreeHGlobal(namePointer);
                    }
                    Marshal.FreeHGlobal(sizesPointer);
                }
            }
        }

        public IReadOnlyList<DjVuDirmFileInfo> DecodeDirmFiles(byte[] data) {
            lock (DjVuNativeGate.Sync) {
                if (!this.IsAvailable) {
                    throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
                }
                if (data == null) {
                    throw new ArgumentNullException(nameof(data));
                }

                GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
                try {
                    var buffer = new NativeBuffer();
                    int result = ShimApi.DecodeDirmFiles(
                        handle.AddrOfPinnedObject(),
                        (UIntPtr)(ulong)data.Length,
                        ref buffer);
                    if (result != 0) {
                        throw new DjVuEncodingException(
                            GetLastError() ?? "The native DjVu shim failed to decode the directory.");
                    }

                    try {
                        byte[] serialized = CopyBuffer(buffer);
                        int position = 0;
                        int count = ReadInt32(serialized, ref position);
                        var files = new List<DjVuDirmFileInfo>(count);
                        for (int i = 0; i < count; i++) {
                            int nameLength = ReadInt32(serialized, ref position);
                            string name = Encoding.UTF8.GetString(serialized, position, nameLength);
                            position += nameLength;
                            int type = ReadInt32(serialized, ref position);
                            int size = ReadInt32(serialized, ref position);
                            files.Add(new DjVuDirmFileInfo(name, (DjVuDirmFileType)type, size));
                        }
                        return files;
                    } finally {
                        ShimApi.BufferFree(ref buffer);
                    }
                } finally {
                    handle.Free();
                }
            }
        }

        public byte[] UpdateDirmSize(byte[] data, bool bundled, string name, int newSize) {
            lock (DjVuNativeGate.Sync) {
                if (!this.IsAvailable) {
                    throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
                }
                if (data == null) {
                    throw new ArgumentNullException(nameof(data));
                }
                if (string.IsNullOrEmpty(name)) {
                    throw new ArgumentException("A directory file name is required.", nameof(name));
                }

                GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
                IntPtr namePointer = IntPtr.Zero;
                try {
                    byte[] nameBytes = Encoding.UTF8.GetBytes(name);
                    namePointer = Marshal.AllocHGlobal(nameBytes.Length + 1);
                    Marshal.Copy(nameBytes, 0, namePointer, nameBytes.Length);
                    Marshal.WriteByte(namePointer, nameBytes.Length, 0);

                    var buffer = new NativeBuffer();
                    int result = ShimApi.UpdateDirmSize(
                        handle.AddrOfPinnedObject(),
                        (UIntPtr)(ulong)data.Length,
                        bundled ? 1 : 0,
                        namePointer,
                        newSize,
                        ref buffer);
                    if (result != 0) {
                        throw new DjVuEncodingException(
                            GetLastError() ?? "The native DjVu shim failed to update the directory.");
                    }

                    try {
                        return CopyBuffer(buffer);
                    } finally {
                        ShimApi.BufferFree(ref buffer);
                    }
                } finally {
                    if (namePointer != IntPtr.Zero) {
                        Marshal.FreeHGlobal(namePointer);
                    }
                    handle.Free();
                }
            }
        }

        public byte[] RemoveDirmThumbnails(byte[] data) {
            lock (DjVuNativeGate.Sync) {
                GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
                var buffer = new NativeBuffer();
                try {
                    if (ShimApi.RemoveDirmThumbnails(handle.AddrOfPinnedObject(), (UIntPtr)(ulong)data.Length, ref buffer) != 0) {
                        throw new DjVuEncodingException(GetLastError() ?? "The native DjVu shim failed to remove thumbnail records.");
                    }
                    return CopyBuffer(buffer);
                } catch (EntryPointNotFoundException) {
                    throw new DjVuBackendUnavailableException("The native DjVu shim must be updated to remove thumbnail records.");
                } finally {
                    if (buffer.Data != IntPtr.Zero) {
                        ShimApi.BufferFree(ref buffer);
                    }
                    handle.Free();
                }
            }
        }

        private static int ReadInt32(byte[] data, ref int position) {
            if (position + 4 > data.Length) {
                throw new DjVuFormatException("Truncated directory payload.");
            }
            int value = (data[position] << 24)
                | (data[position + 1] << 16)
                | (data[position + 2] << 8)
                | data[position + 3];
            position += 4;
            return value;
        }

        public byte[] EncodeAnnotationText(byte[] data) {
            lock (DjVuNativeGate.Sync) {
                if (!this.IsAvailable) {
                    throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
                }
                if (data == null) {
                    throw new ArgumentNullException(nameof(data));
                }

                GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
                try {
                    var buffer = new NativeBuffer();
                    int result = ShimApi.EncodeAnnotationText(
                        handle.AddrOfPinnedObject(),
                        (UIntPtr)(ulong)data.Length,
                        ref buffer);
                    if (result != 0) {
                        throw new DjVuEncodingException(
                            GetLastError() ?? "The native DjVu shim failed to encode annotations.");
                    }

                    try {
                        return CopyBuffer(buffer);
                    } finally {
                        ShimApi.BufferFree(ref buffer);
                    }
                } finally {
                    handle.Free();
                }
            }
        }

        private byte[] EncodeJb2Core(DjVuBitmap bitmap, int dpi, DjVuEncodeOptions options) {
            if (!this.IsAvailable) {
                throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
            }

            byte[] bits = ToMsb(bitmap);
            GCHandle handle = GCHandle.Alloc(bits, GCHandleType.Pinned);
            try {
                var buffer = new NativeBuffer();
                int result = ShimApi.EncodeJb2(
                    handle.AddrOfPinnedObject(),
                    bitmap.Width,
                    bitmap.Height,
                    bitmap.Stride,
                    dpi,
                    options.Lossless ? 0 : options.LossLevel,
                    options.Clean ? 1 : 0,
                    ref buffer);

                if (result != 0) {
                    throw new DjVuEncodingException(
                        GetLastError() ?? "The native DjVu shim failed to encode the page.");
                }

                try {
                    return CopyBuffer(buffer);
                } finally {
                    ShimApi.BufferFree(ref buffer);
                }
            } finally {
                handle.Free();
            }
        }

        private IReadOnlyList<byte[]> EncodeIw44Core(DjVuBitmap bitmap, int dpi, int quality) {            if (!this.IsAvailable) {
                throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
            }

            bool grayscale;
            byte[] pixels = ToRgb24(bitmap, out grayscale);
            int stride = checked(bitmap.Width * 3);
            GCHandle handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            try {
                var buffer = new NativeBuffer();
                int result = ShimApi.EncodeIw44(
                    handle.AddrOfPinnedObject(),
                    bitmap.Width,
                    bitmap.Height,
                    stride,
                    dpi,
                    grayscale ? 0 : 1,
                    quality,
                    ref buffer);

                if (result != 0) {
                    throw new DjVuEncodingException(
                        GetLastError() ?? "The native DjVu shim failed to encode the image.");
                }

                try {
                    return new[] { CopyBuffer(buffer) };
                } finally {
                    ShimApi.BufferFree(ref buffer);
                }
            } finally {
                handle.Free();
            }
        }

        private IReadOnlyList<KeyValuePair<string, byte[]>> EncodePaletteCore(            DjVuBitmap bitmap,
            int dpi,
            int colors) {

            if (!this.IsAvailable) {
                throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
            }

            byte[] pixels = ToRgb24(bitmap, out _);
            int stride = checked(bitmap.Width * 3);
            GCHandle handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            try {
                var sjbz = new NativeBuffer();                var fgbz = new NativeBuffer();
                var bg44 = new NativeBuffer();
                try {
                    int result = ShimApi.EncodePalette(
                        handle.AddrOfPinnedObject(),
                        bitmap.Width,
                        bitmap.Height,
                        stride,
                        dpi,
                        colors,
                        ref sjbz,
                        ref fgbz,
                        ref bg44);

                    if (result != 0) {
                        throw new DjVuEncodingException(
                            GetLastError() ?? "The native DjVu shim failed to encode the palette page.");
                    }

                    return new[] {
                        new KeyValuePair<string, byte[]>(DjVuChunkIds.Sjbz, CopyBuffer(sjbz)),
                        new KeyValuePair<string, byte[]>(DjVuChunkIds.Fgbz, CopyBuffer(fgbz)),
                        new KeyValuePair<string, byte[]>(DjVuChunkIds.Bg44, CopyBuffer(bg44))
                    };
                } finally {
                    ShimApi.BufferFree(ref sjbz);
                    ShimApi.BufferFree(ref fgbz);
                    ShimApi.BufferFree(ref bg44);
                }
            } finally {
                handle.Free();
            }
        }

        private byte[] EncodeTextCore(byte[] data) {
            if (!this.IsAvailable) {
                throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
            }
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
            try {
                var buffer = new NativeBuffer();
                int result = ShimApi.EncodeText(
                    handle.AddrOfPinnedObject(),
                    (UIntPtr)(ulong)data.Length,
                    ref buffer);

                if (result != 0) {
                    throw new DjVuEncodingException(
                        GetLastError() ?? "The native DjVu shim failed to encode the text.");
                }

                try {
                    return CopyBuffer(buffer);
                } finally {
                    ShimApi.BufferFree(ref buffer);
                }
            } finally {
                handle.Free();
            }
        }

        private byte[] EncodeMetadataCore(byte[]? existing, bool existingBzz, byte[] metadata) {
            if (!this.IsAvailable) {
                throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
            }
            if (metadata == null) {
                throw new ArgumentNullException(nameof(metadata));
            }

            bool hasExisting = existing != null && existing.Length > 0;
            GCHandle metadataHandle = GCHandle.Alloc(metadata, GCHandleType.Pinned);
            GCHandle existingHandle = default(GCHandle);
            try {
                IntPtr existingPointer = IntPtr.Zero;
                UIntPtr existingSize = UIntPtr.Zero;
                if (hasExisting) {
                    existingHandle = GCHandle.Alloc(existing, GCHandleType.Pinned);
                    existingPointer = existingHandle.AddrOfPinnedObject();
                    existingSize = (UIntPtr)(ulong)existing!.Length;
                }

                var buffer = new NativeBuffer();
                int result = ShimApi.EncodeMetadata(
                    existingPointer,
                    existingSize,
                    existingBzz ? 1 : 0,
                    metadataHandle.AddrOfPinnedObject(),
                    (UIntPtr)(ulong)metadata.Length,
                    ref buffer);

                if (result != 0) {
                    throw new DjVuEncodingException(
                        GetLastError() ?? "The native DjVu shim failed to encode the metadata.");
                }

                try {
                    return CopyBuffer(buffer);
                } finally {
                    ShimApi.BufferFree(ref buffer);
                }
            } finally {
                if (hasExisting) {
                    existingHandle.Free();
                }
                metadataHandle.Free();
            }
        }

        private byte[] EncodeOutlineCore(byte[] data) {
            if (!this.IsAvailable) {
                throw new DjVuBackendUnavailableException("The native DjVu shim is not available.");
            }
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
            try {
                var buffer = new NativeBuffer();
                int result = ShimApi.EncodeOutline(
                    handle.AddrOfPinnedObject(),
                    (UIntPtr)(ulong)data.Length,
                    ref buffer);

                if (result != 0) {
                    throw new DjVuEncodingException(
                        GetLastError() ?? "The native DjVu shim failed to encode the outline.");
                }

                try {
                    return CopyBuffer(buffer);
                } finally {
                    ShimApi.BufferFree(ref buffer);
                }
            } finally {
                handle.Free();
            }
        }

        private static byte[] CopyBuffer(NativeBuffer buffer) {
            ulong size = buffer.Size.ToUInt64();
            if (size > int.MaxValue) {
                throw new DjVuLimitExceededException("The native encoder returned an oversized buffer.");
            }
            if (size == 0 || buffer.Data == IntPtr.Zero) {
                throw new DjVuEncodingException("The native encoder returned an empty buffer.");
            }

            var data = new byte[(int)size];
            Marshal.Copy(buffer.Data, data, 0, data.Length);
            return data;
        }

        private static string? GetLastError() {
            IntPtr pointer = ShimApi.LastError();
            return pointer == IntPtr.Zero ? null : Marshal.PtrToStringAnsi(pointer);
        }

        private static byte[] ToMsb(DjVuBitmap bitmap) {
            if (bitmap.PixelFormat == DjVuPixelFormat.BilevelMsb) {
                return bitmap.Data;
            }

            var data = new byte[bitmap.Data.Length];
            for (int y = 0; y < bitmap.Height; y++) {
                int row = y * bitmap.Stride;
                for (int x = 0; x < bitmap.Stride; x++) {
                    data[row + x] = ReverseBits(bitmap.Data[row + x]);
                }
            }
            return data;
        }

        private static byte[] ToRgb24(DjVuBitmap bitmap, out bool grayscale) {
            grayscale = bitmap.PixelFormat == DjVuPixelFormat.Grey8;
            int stride = checked(bitmap.Width * 3);
            var data = new byte[checked(stride * bitmap.Height)];

            for (int y = 0; y < bitmap.Height; y++) {
                int sourceRow = y * bitmap.Stride;
                int targetRow = y * stride;
                for (int x = 0; x < bitmap.Width; x++) {
                    int target = targetRow + x * 3;
                    switch (bitmap.PixelFormat) {
                        case DjVuPixelFormat.Grey8:
                            byte grey = bitmap.Data[sourceRow + x];
                            data[target] = grey;
                            data[target + 1] = grey;
                            data[target + 2] = grey;
                            break;
                        case DjVuPixelFormat.Bgr24:
                            data[target] = bitmap.Data[sourceRow + x * 3 + 2];
                            data[target + 1] = bitmap.Data[sourceRow + x * 3 + 1];
                            data[target + 2] = bitmap.Data[sourceRow + x * 3];
                            break;
                        default:
                            data[target] = bitmap.Data[sourceRow + x * 3];
                            data[target + 1] = bitmap.Data[sourceRow + x * 3 + 1];
                            data[target + 2] = bitmap.Data[sourceRow + x * 3 + 2];
                            break;
                    }
                }
            }
            return data;
        }

        private static byte ReverseBits(byte value) {
            value = (byte)(((value & 0xF0) >> 4) | ((value & 0x0F) << 4));
            value = (byte)(((value & 0xCC) >> 2) | ((value & 0x33) << 2));
            return (byte)(((value & 0xAA) >> 1) | ((value & 0x55) << 1));
        }
    }
}


// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Runtime.InteropServices;

namespace Saraff.DjVu.Native {

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeBuffer {

        public IntPtr Data;

        public UIntPtr Size;
    }

    internal static class ShimApi {

        public const int SupportedAbiVersion = 1;

        private const string Library = "saraff_djvu_shim";

        [DllImport(Library, EntryPoint = "saraff_djvu_abi_version", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int AbiVersion();

        [DllImport(Library, EntryPoint = "saraff_djvu_last_error", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr LastError();

        [DllImport(Library, EntryPoint = "saraff_djvu_encode_jb2", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int EncodeJb2(
            IntPtr bits,
            int width,
            int height,
            int rowStride,
            int dpi,
            int lossLevel,
            int clean,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_encode_iw44", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int EncodeIw44(
            IntPtr pixels,
            int width,
            int height,
            int rowStride,
            int dpi,
            int chroma,
            int quality,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_encode_palette", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int EncodePalette(
            IntPtr pixels,
            int width,
            int height,
            int rowStride,
            int dpi,
            int colors,
            ref NativeBuffer sjbz,
            ref NativeBuffer fgbz,
            ref NativeBuffer bg44);

        [DllImport(Library, EntryPoint = "saraff_djvu_encode_text", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int EncodeText(
            IntPtr data,
            UIntPtr size,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_encode_metadata", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int EncodeMetadata(
            IntPtr existing,
            UIntPtr existingSize,
            int existingBzz,
            IntPtr metadata,
            UIntPtr metadataSize,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_strip_metadata", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int StripMetadata(
            IntPtr existing,
            UIntPtr existingSize,
            int existingBzz,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_encode_outline", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int EncodeOutline(
            IntPtr data,
            UIntPtr size,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_encode_dirm", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int EncodeDirm(
            IntPtr sizes,
            int count,
            int bundled,
            IntPtr prefix,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_encode_dirm_shared", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int EncodeDirmShared(
            IntPtr pageSizes,
            int pageCount,
            int sharedSize,
            IntPtr sharedName,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_decode_dirm_files", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int DecodeDirmFiles(
            IntPtr data,
            UIntPtr size,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_update_dirm_size", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int UpdateDirmSize(
            IntPtr data,
            UIntPtr size,
            int bundled,
            IntPtr name,
            int newSize,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_remove_dirm_thumbnails", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int RemoveDirmThumbnails(IntPtr data, UIntPtr size, ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_encode_annotation_text", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int EncodeAnnotationText(
            IntPtr data,
            UIntPtr size,
            ref NativeBuffer buffer);

        [DllImport(Library, EntryPoint = "saraff_djvu_buffer_free", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void BufferFree(ref NativeBuffer buffer);
    }
}

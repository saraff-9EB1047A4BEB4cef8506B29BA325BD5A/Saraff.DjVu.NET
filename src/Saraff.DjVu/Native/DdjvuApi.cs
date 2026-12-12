// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Runtime.InteropServices;

namespace Saraff.DjVu.Native {

    internal static class DdjvuApi {

        private const string Library = "libdjvulibre";

        internal const int JobNotStarted = 0;
        internal const int JobStarted = 1;
        internal const int JobOk = 2;
        internal const int JobFailed = 3;
        internal const int JobStopped = 4;

        internal const int MessageError = 0;

        internal static readonly IntPtr MiniExpDummy = new IntPtr(2);

        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect {

            public int X;

            public int Y;

            public uint W;

            public uint H;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MessageAny {

            public int Tag;

            public IntPtr Context;

            public IntPtr Document;

            public IntPtr Page;

            public IntPtr Job;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct ErrorMessage {

            public MessageAny Any;

            public IntPtr Message;

            public IntPtr Function;

            public IntPtr FileName;

            public int LineNumber;
        }

        [DllImport(Library, EntryPoint = "ddjvu_get_version_string", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr GetVersionString();

        [DllImport(Library, EntryPoint = "ddjvu_context_create", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr ContextCreate([MarshalAs(UnmanagedType.LPStr)] string programName);

        [DllImport(Library, EntryPoint = "ddjvu_context_release", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void ContextRelease(IntPtr context);

        [DllImport(Library, EntryPoint = "ddjvu_cache_set_size", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void CacheSetSize(IntPtr context, uint cacheSize);

        [DllImport(Library, EntryPoint = "ddjvu_cache_clear", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void CacheClear(IntPtr context);

        [DllImport(Library, EntryPoint = "ddjvu_message_peek", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr MessagePeek(IntPtr context);

        [DllImport(Library, EntryPoint = "ddjvu_message_pop", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void MessagePop(IntPtr context);

        [DllImport(Library, EntryPoint = "ddjvu_document_create_by_filename_utf8", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr DocumentCreateByFileNameUtf8(
            IntPtr context,
            IntPtr fileName,
            int cache);

        [DllImport(Library, EntryPoint = "ddjvu_document_get_pagenum", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int DocumentGetPageNum(IntPtr document);

        [DllImport(Library, EntryPoint = "ddjvu_document_get_pagetext", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr DocumentGetPageText(IntPtr document, int pageNumber, IntPtr maxDetail);

        [DllImport(Library, EntryPoint = "ddjvu_document_get_pageanno", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr DocumentGetPageAnno(IntPtr document, int pageNumber);

        [DllImport(Library, EntryPoint = "ddjvu_document_get_anno", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr DocumentGetAnno(IntPtr document, int compatibility);

        [DllImport(Library, EntryPoint = "ddjvu_miniexp_release", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void MiniExpRelease(IntPtr document, IntPtr expression);

        [DllImport(Library, EntryPoint = "ddjvu_document_get_outline", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr DocumentGetOutline(IntPtr document);

        [DllImport(Library, EntryPoint = "miniexp_to_name", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr MiniExpToName(IntPtr expression);

        [DllImport(Library, EntryPoint = "miniexp_pname", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr MiniExpPName(IntPtr expression, int width);

        [DllImport(Library, EntryPoint = "miniexp_to_str", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr MiniExpToStr(IntPtr expression);

        [DllImport(Library, EntryPoint = "minilisp_acquire_gc_lock", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr MiniExpAcquireGcLock(IntPtr expression);

        [DllImport(Library, EntryPoint = "minilisp_release_gc_lock", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr MiniExpReleaseGcLock(IntPtr expression);

        // These are inline in miniexp.h: a non-null expression with tag 0 is a pair.
        internal static bool MiniExpIsPair(IntPtr expression) {
            return expression != IntPtr.Zero && (expression.ToInt64() & 3) == 0;
        }

        internal static IntPtr MiniExpCar(IntPtr expression) {
            return MiniExpIsPair(expression) ? Marshal.ReadIntPtr(expression) : IntPtr.Zero;
        }

        internal static IntPtr MiniExpCdr(IntPtr expression) {
            return MiniExpIsPair(expression) ? Marshal.ReadIntPtr(expression, IntPtr.Size) : IntPtr.Zero;
        }

        [DllImport(Library, EntryPoint = "ddjvu_document_job", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr DocumentJob(IntPtr document);

        [DllImport(Library, EntryPoint = "ddjvu_page_create_by_pageno", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr PageCreateByPageNo(IntPtr document, int pageNumber);

        [DllImport(Library, EntryPoint = "ddjvu_page_job", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr PageJob(IntPtr page);

        [DllImport(Library, EntryPoint = "ddjvu_page_get_width", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int PageGetWidth(IntPtr page);

        [DllImport(Library, EntryPoint = "ddjvu_page_get_height", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int PageGetHeight(IntPtr page);

        [DllImport(Library, EntryPoint = "ddjvu_page_get_resolution", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int PageGetResolution(IntPtr page);

        [DllImport(Library, EntryPoint = "ddjvu_page_get_gamma", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern double PageGetGamma(IntPtr page);

        [DllImport(Library, EntryPoint = "ddjvu_page_get_initial_rotation", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int PageGetInitialRotation(IntPtr page);

        [DllImport(Library, EntryPoint = "ddjvu_page_get_type", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int PageGetType(IntPtr page);

        [DllImport(Library, EntryPoint = "ddjvu_page_set_rotation", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void PageSetRotation(IntPtr page, int rotation);

        [DllImport(Library, EntryPoint = "ddjvu_page_render", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int PageRender(
            IntPtr page,
            int mode,
            ref Rect pageRect,
            ref Rect renderRect,
            IntPtr pixelFormat,
            uint rowSize,
            IntPtr imageBuffer);

        [DllImport(Library, EntryPoint = "ddjvu_format_create", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern IntPtr FormatCreate(int style, int argumentCount, IntPtr arguments);

        [DllImport(Library, EntryPoint = "ddjvu_format_release", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void FormatRelease(IntPtr format);

        [DllImport(Library, EntryPoint = "ddjvu_format_set_row_order", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void FormatSetRowOrder(IntPtr format, int topToBottom);

        [DllImport(Library, EntryPoint = "ddjvu_format_set_y_direction", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void FormatSetYDirection(IntPtr format, int topToBottom);

        [DllImport(Library, EntryPoint = "ddjvu_format_set_gamma", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void FormatSetGamma(IntPtr format, double gamma);

        [DllImport(Library, EntryPoint = "ddjvu_job_status", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int JobStatus(IntPtr job);

        [DllImport(Library, EntryPoint = "ddjvu_thumbnail_status", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int ThumbnailStatus(IntPtr document, int pageNumber, int start);

        [DllImport(Library, EntryPoint = "ddjvu_thumbnail_render", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern int ThumbnailRender(
            IntPtr document,
            int pageNumber,
            ref int width,
            ref int height,
            IntPtr pixelFormat,
            uint rowSize,
            IntPtr imageBuffer);

        [DllImport(Library, EntryPoint = "ddjvu_job_stop", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void JobStop(IntPtr job);

        [DllImport(Library, EntryPoint = "ddjvu_job_release", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        internal static extern void JobRelease(IntPtr job);
    }
}

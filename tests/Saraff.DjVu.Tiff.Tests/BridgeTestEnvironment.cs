// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu.Native;

namespace Saraff.DjVu.Tiff.Tests {

    internal static class BridgeTestEnvironment {

        static BridgeTestEnvironment() {
            string local = Path.Combine(AppContext.BaseDirectory, "native");
            if (Directory.Exists(local)) {
                try {
                    NativeLibraryLoader.ConfigureDirectory(local);
                } catch (IOException) {
                } catch (ArgumentException) {
                } catch (NotSupportedException) {
                }
            }
        }

        internal static bool Available => NativeLibraryLoader.IsDjVuLibreAvailable;

        internal static bool ShimAvailable => NativeLibraryLoader.IsShimAvailable;

        internal static void Require() {
            if (Available) {
                return;
            }
            Skip.If(true, "DjVuLibre is not available on this machine.");
        }

        internal static void RequireShim() {
            if (ShimAvailable) {
                return;
            }
            Skip.If(true, "The native DjVu shim is not available on this machine.");
        }

        internal static string Asset(string name) {
            return Path.Combine(AppContext.BaseDirectory, "Assets", name);
        }
    }
}

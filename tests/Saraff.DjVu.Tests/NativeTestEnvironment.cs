// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu.Native;

namespace Saraff.DjVu.Tests {

    internal static class NativeTestEnvironment {

        static NativeTestEnvironment() {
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

        public static bool Available => NativeLibraryLoader.IsDjVuLibreAvailable;

        public static bool ShimAvailable => NativeLibraryLoader.IsShimAvailable;

        public static void Require() {
            if (Available) {
                return;
            }
            if (Environment.GetEnvironmentVariable("SARAFF_DJVU_REQUIRE_NATIVE") == "1") {
                throw new DjVuBackendUnavailableException(
                    "DjVuLibre is required by SARAFF_DJVU_REQUIRE_NATIVE but is not available.");
            }
            Skip.IfNot(Available, "DjVuLibre is not available on this machine.");
        }

        public static void RequireShim() {
            if (ShimAvailable) {
                return;
            }
            if (Environment.GetEnvironmentVariable("SARAFF_DJVU_REQUIRE_SHIM") == "1") {
                throw new DjVuBackendUnavailableException(
                    "The native DjVu shim is required by SARAFF_DJVU_REQUIRE_SHIM but is not available.");
            }
            Skip.IfNot(ShimAvailable, "The native DjVu shim is not available on this machine.");
        }

        public static string Asset(string fileName) {
            return Path.Combine(AppContext.BaseDirectory, "Assets", fileName);
        }
    }
}

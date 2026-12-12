// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using Saraff.DjVu;
using Saraff.DjVu.Cli;

namespace Saraff.DjVu.Tests {

    internal static class CliTestEnvironment {

        public static string? ToolDirectory { get; } = ResolveToolDirectory();

        public static bool IsCjb2Available {
            get {
                var options = new DjVuCliOptions { ToolDirectory = ToolDirectory };
                return options.ResolveCjb2() != null;
            }
        }

        public static bool IsC44Available {
            get {
                var options = new DjVuCliOptions { ToolDirectory = ToolDirectory };
                return options.ResolveC44() != null;
            }
        }

        public static bool IsDjvmAvailable {
            get {
                var options = new DjVuCliOptions { ToolDirectory = ToolDirectory };
                return options.ResolveDjvm() != null;
            }
        }

        public static bool IsCpaldjvuAvailable {
            get {
                var options = new DjVuCliOptions { ToolDirectory = ToolDirectory };
                return options.ResolveCpaldjvu() != null;
            }
        }

        public static bool IsDjvuUsedAvailable {
            get {
                var options = new DjVuCliOptions { ToolDirectory = ToolDirectory };
                return options.ResolveDjvuUsed() != null;
            }
        }

        public static void RequireCjb2() {
            Require(IsCjb2Available, "cjb2");
        }

        public static void RequireC44() {
            Require(IsC44Available, "c44");
        }

        public static void RequireDjvm() {
            Require(IsDjvmAvailable, "djvm");
        }

        public static void RequireCpaldjvu() {
            Require(IsCpaldjvuAvailable, "cpaldjvu");
        }

        public static void RequireDjvuUsed() {
            Require(IsDjvuUsedAvailable, "djvused");
        }

        private static void Require(bool available, string tool) {
            if (available) {
                return;
            }
            if (Environment.GetEnvironmentVariable("SARAFF_DJVU_REQUIRE_CLI") == "1") {
                throw new DjVuBackendUnavailableException(
                    $"{tool} is required by SARAFF_DJVU_REQUIRE_CLI but is not available.");
            }
            Skip.IfNot(false, $"{tool} is not available on this machine.");
        }

        public static DjVuEncoderOptions CreateEncoderOptions(
            DjVuBackendPreference preference = DjVuBackendPreference.Cli) {

            return new DjVuEncoderOptions {
                BackendPreference = preference,
                Cli = new DjVuCliOptions {
                    ToolDirectory = ToolDirectory
                }
            };
        }

        private static string? ResolveToolDirectory() {
            string? environment = Environment.GetEnvironmentVariable("SARAFF_DJVU_TOOL_DIR");
            if (!string.IsNullOrEmpty(environment) && Directory.Exists(environment)) {
                return environment;
            }

            if (Path.DirectorySeparatorChar == '\\') {
                string candidate = @"C:\Program Files (x86)\DjVuLibre";
                if (Directory.Exists(candidate)) {
                    return candidate;
                }
            }

            return null;
        }
    }
}

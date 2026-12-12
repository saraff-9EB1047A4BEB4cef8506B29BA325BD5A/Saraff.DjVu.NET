// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;
using System.Reflection;
using System.Threading;

namespace Saraff.DjVu.Tests {

    public sealed class CliProcessArgumentsTests {

        [SkippableFact]
        public void ForcedCliEncodesFromTemporaryPathWithSpacesAndApostrophe() {
            CliTestEnvironment.RequireCjb2();
            string directory = Path.Combine(Path.GetTempPath(), "DjVu's CLI arguments " + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try {
                DjVuEncoderOptions options = CliTestEnvironment.CreateEncoderOptions();
                options.Cli.TempDirectory = directory;
                var encoder = new DjVuEncoder(options);
                byte[] encoded = encoder.EncodePage(TestPattern.CreateBitmap(), new DjVuEncodeOptions { Lossless = true });
                using var document = DjVuDocument.Open(new MemoryStream(encoded));
                DjVuPageInfo page = document.ReadPageInfo(0);
                Assert.Equal(TestPattern.Width, page.Width);
                Assert.Equal(TestPattern.Height, page.Height);
                Assert.Single(document.FindChunks(DjVuChunkIds.Sjbz));
            } finally {
                Directory.Delete(directory, recursive: true);
            }
        }

        [SkippableFact]
        public void LinuxDirectLaunchPreservesExactArgumentBoundaries() {
            Skip.IfNot(File.Exists("/bin/sh"), "Requires a POSIX shell as the argument-reporting child process.");
            // The shell runs a fixed script and only reports separately passed positional arguments.
            string[] arguments = { "-c", "printf '<%s>\\n' \"$@\"", "argv-test", "-dpi", "", "has spaces",
                "O'Neil", "a\"b", "trailing\\", "\\\"", "$HOME;*" };
            Type runner = typeof(DjVuEncoder).Assembly.GetType("Saraff.DjVu.Cli.ProcessRunner", throwOnError: true)!;
            object result = runner.GetMethod("Run")!.Invoke(null,
                new object?[] { "/bin/sh", arguments, TimeSpan.FromSeconds(10), CancellationToken.None, null })!;

            Assert.Equal(0, (int)result.GetType().GetProperty("ExitCode")!.GetValue(result)!);
            Assert.Equal("<-dpi>\n<>\n<has spaces>\n<O'Neil>\n<a\"b>\n<trailing\\>\n<\\\">\n<$HOME;*>\n",
                (string)result.GetType().GetProperty("StandardOutput")!.GetValue(result)!);
        }
    }
}

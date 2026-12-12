// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Saraff.DjVu.Cli {

    internal sealed class ProcessResult {

        public ProcessResult(int exitCode, string standardOutput, string standardError) {
            this.ExitCode = exitCode;
            this.StandardOutput = standardOutput;
            this.StandardError = standardError;
        }

        public int ExitCode { get; }

        public string StandardOutput { get; }

        public string StandardError { get; }
    }

    internal static class ProcessRunner {

        public static ProcessResult Run(
            string fileName,
            IReadOnlyList<string> arguments,
            TimeSpan timeout,
            CancellationToken cancellationToken,
            string? workingDirectory = null) {

            if (fileName == null) {
                throw new ArgumentNullException(nameof(fileName));
            }
            if (arguments == null) {
                throw new ArgumentNullException(nameof(arguments));
            }
            cancellationToken.ThrowIfCancellationRequested();

            string? toolDirectory = Path.GetDirectoryName(fileName);
            var startInfo = new ProcessStartInfo {
                FileName = fileName,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = !string.IsNullOrEmpty(workingDirectory)
                    ? workingDirectory!
                    : (string.IsNullOrEmpty(toolDirectory)
                        ? Environment.CurrentDirectory
                        : toolDirectory!)
            };
#if NETCOREAPP3_0_OR_GREATER
            foreach (string argument in arguments) {
                startInfo.ArgumentList.Add(argument ?? string.Empty);
            }
#else
            startInfo.Arguments = BuildArguments(arguments);
#endif

            using (var process = new Process { StartInfo = startInfo }) {
                if (!process.Start()) {
                    throw new DjVuException($"Could not start the process '{fileName}'.");
                }

                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();

                using (cancellationToken.Register(() => {
                    try {
                        if (!process.HasExited) {
                            process.Kill();
                        }
                    } catch (InvalidOperationException) {
                    } catch (System.ComponentModel.Win32Exception) {
                    }
                })) {
                    int timeoutMilliseconds = timeout > TimeSpan.Zero
                        ? (int)Math.Min(int.MaxValue, timeout.TotalMilliseconds)
                        : Timeout.Infinite;

                    if (!process.WaitForExit(timeoutMilliseconds)) {
                        try {
                            process.Kill();
                        } catch (InvalidOperationException) {
                        } catch (System.ComponentModel.Win32Exception) {
                        }
                        throw new TimeoutException(
                            $"The process '{fileName}' did not finish within {timeout}.");
                    }
                }

                string output = outputTask.GetAwaiter().GetResult();
                string error = errorTask.GetAwaiter().GetResult();
                cancellationToken.ThrowIfCancellationRequested();
                return new ProcessResult(process.ExitCode, output, error);
            }
        }

#if !NETCOREAPP3_0_OR_GREATER
        private static string BuildArguments(IReadOnlyList<string> arguments) {
            var builder = new StringBuilder();
            for (int i = 0; i < arguments.Count; i++) {
                if (i != 0) {
                    builder.Append(' ');
                }
                builder.Append(QuoteArgument(arguments[i] ?? string.Empty));
            }
            return builder.ToString();
        }

        // ProcessStartInfo.Arguments is parsed using double quotes and backslash
        // counts by Windows and .NET on Unix; it does not go through a shell.
        private static string QuoteArgument(string value) {
            var builder = new StringBuilder(value.Length + 8);
            builder.Append('"');
            int backslashes = 0;
            foreach (char c in value) {
                if (c == '\\') {
                    backslashes++;
                } else if (c == '"') {
                    builder.Append('\\', backslashes * 2 + 1);
                    builder.Append('"');
                    backslashes = 0;
                } else {
                    builder.Append('\\', backslashes);
                    backslashes = 0;
                    builder.Append(c);
                }
            }
            builder.Append('\\', backslashes * 2);
            builder.Append('"');
            return builder.ToString();
        }
#endif
    }
}

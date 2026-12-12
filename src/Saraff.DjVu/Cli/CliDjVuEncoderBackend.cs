// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Saraff.DjVu.Cli {

    internal sealed class CliDjVuEncoderBackend {

        private readonly DjVuCliOptions _options;

        public CliDjVuEncoderBackend(DjVuCliOptions options) {
            this._options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public string Name => "cjb2";

        public bool CanEncodeJb2(DjVuBitmap bitmap) {
            return DjVuEncoder.IsBitonal(bitmap.PixelFormat)
                && this._options.ResolveCjb2() != null;
        }

        public bool CanEncodeIw44(DjVuBitmap bitmap) {
            return !DjVuEncoder.IsBitonal(bitmap.PixelFormat)
                && this._options.ResolveC44() != null;
        }

        public bool CanEncodePalette(DjVuBitmap bitmap) {
            return !DjVuEncoder.IsBitonal(bitmap.PixelFormat)
                && this._options.ResolveCpaldjvu() != null;
        }

        public byte[] EncodeJb2(DjVuBitmap bitmap, int dpi, DjVuEncodeOptions encodeOptions) {
            encodeOptions.CancellationToken.ThrowIfCancellationRequested();

            string? tool = this._options.ResolveCjb2();
            if (tool == null) {
                throw new DjVuBackendUnavailableException(
                    "The cjb2 tool is not available. Install DjVuLibre or configure its directory.");
            }

            string root = string.IsNullOrEmpty(this._options.TempDirectory)
                ? Path.GetTempPath()
                : this._options.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            string input = Path.Combine(directory, "page.pbm");
            string output = Path.Combine(directory, "page.djvu");

            Directory.CreateDirectory(directory);
            try {
                using (var stream = new FileStream(input, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    PnmCodec.Write(stream, bitmap);
                }

                var arguments = new List<string> {
                    "-dpi",
                    dpi.ToString(CultureInfo.InvariantCulture)
                };

                if (!encodeOptions.Lossless) {
                    if (encodeOptions.Clean && encodeOptions.LossLevel <= 1) {
                        arguments.Add("-clean");
                    } else {
                        arguments.Add("-losslevel");
                        arguments.Add(encodeOptions.LossLevel.ToString(CultureInfo.InvariantCulture));
                    }
                }

                arguments.Add(input);
                arguments.Add(output);

                ProcessResult result = ProcessRunner.Run(
                    tool,
                    arguments,
                    encodeOptions.Timeout,
                    encodeOptions.CancellationToken);

                if (result.ExitCode != 0) {
                    throw new DjVuEncodingException(
                        $"cjb2 failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
                }
                if (!File.Exists(output)) {
                    throw new DjVuEncodingException("cjb2 did not produce an output file.");
                }

                return ExtractSjbz(File.ReadAllBytes(output));
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        public IReadOnlyList<byte[]> EncodeIw44(DjVuBitmap bitmap, int dpi, DjVuEncodeOptions encodeOptions) {
            encodeOptions.CancellationToken.ThrowIfCancellationRequested();

            string? tool = this._options.ResolveC44();
            if (tool == null) {
                throw new DjVuBackendUnavailableException(
                    "The c44 tool is not available. Install DjVuLibre or configure its directory.");
            }

            string root = string.IsNullOrEmpty(this._options.TempDirectory)
                ? Path.GetTempPath()
                : this._options.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            string input = Path.Combine(directory, "page.pnm");
            string output = Path.Combine(directory, "page.djvu");

            Directory.CreateDirectory(directory);
            try {
                using (var stream = new FileStream(input, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    PnmCodec.Write(stream, bitmap);
                }

                int slices = encodeOptions.Quality <= 0
                    ? 99
                    : Math.Max(1, Math.Min(140, (encodeOptions.Quality * 140 + 50) / 100));

                var arguments = new List<string> {
                    "-dpi",
                    dpi.ToString(CultureInfo.InvariantCulture),
                    "-slice",
                    slices.ToString(CultureInfo.InvariantCulture),
                    input,
                    output
                };

                ProcessResult result = ProcessRunner.Run(
                    tool,
                    arguments,
                    encodeOptions.Timeout,
                    encodeOptions.CancellationToken);

                if (result.ExitCode != 0) {
                    throw new DjVuEncodingException(
                        $"c44 failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
                }
                if (!File.Exists(output)) {
                    throw new DjVuEncodingException("c44 did not produce an output file.");
                }

                return ExtractIw44(File.ReadAllBytes(output));
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        public IReadOnlyList<KeyValuePair<string, byte[]>> EncodePalette(
            DjVuBitmap bitmap,
            int dpi,
            int colors,
            DjVuEncodeOptions encodeOptions) {

            encodeOptions.CancellationToken.ThrowIfCancellationRequested();

            string? tool = this._options.ResolveCpaldjvu();
            if (tool == null) {
                throw new DjVuBackendUnavailableException(
                    "The cpaldjvu tool is not available. Install DjVuLibre or configure its directory.");
            }

            string root = string.IsNullOrEmpty(this._options.TempDirectory)
                ? Path.GetTempPath()
                : this._options.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            string input = Path.Combine(directory, "page.pnm");
            string output = Path.Combine(directory, "page.djvu");

            Directory.CreateDirectory(directory);
            try {
                using (var stream = new FileStream(input, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    PnmCodec.Write(stream, bitmap);
                }

                var arguments = new List<string> {
                    "-colors",
                    colors.ToString(CultureInfo.InvariantCulture),
                    "-dpi",
                    dpi.ToString(CultureInfo.InvariantCulture),
                    input,
                    output
                };

                ProcessResult result = ProcessRunner.Run(
                    tool,
                    arguments,
                    encodeOptions.Timeout,
                    encodeOptions.CancellationToken);

                if (result.ExitCode != 0) {
                    throw new DjVuEncodingException(
                        $"cpaldjvu failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
                }
                if (!File.Exists(output)) {
                    throw new DjVuEncodingException("cpaldjvu did not produce an output file.");
                }

                return ExtractPalette(File.ReadAllBytes(output));
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        private static IReadOnlyList<KeyValuePair<string, byte[]>> ExtractPalette(byte[] page) {
            var chunks = new List<KeyValuePair<string, byte[]>>();
            bool hasPalette = false;
            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                foreach (DjVuChunkNode chunk in document.Chunks) {
                    if (string.Equals(chunk.Id, DjVuChunkIds.Info, StringComparison.Ordinal)) {
                        continue;
                    }
                    chunks.Add(new KeyValuePair<string, byte[]>(
                        chunk.Id,
                        document.ReadChunkData(chunk)));
                    if (string.Equals(chunk.Id, DjVuChunkIds.Fgbz, StringComparison.Ordinal)) {
                        hasPalette = true;
                    }
                }
            }
            if (!hasPalette) {
                throw new DjVuEncodingException("cpaldjvu output does not contain an FGbz chunk.");
            }
            return chunks;
        }

        private static IReadOnlyList<byte[]> ExtractIw44(byte[] page) {
            var chunks = new List<byte[]>();
            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                foreach (DjVuChunkNode chunk in document.FindChunks(DjVuChunkIds.Bg44)) {
                    chunks.Add(document.ReadChunkData(chunk));
                }
            }
            if (chunks.Count == 0) {
                throw new DjVuEncodingException("c44 output does not contain a BG44 chunk.");
            }
            return chunks;
        }

        private static byte[] ExtractSjbz(byte[] page) {
            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                foreach (DjVuChunkNode chunk in document.FindChunks(DjVuChunkIds.Sjbz)) {
                    return document.ReadChunkData(chunk);
                }
            }
            throw new DjVuEncodingException("cjb2 output does not contain an Sjbz chunk.");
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

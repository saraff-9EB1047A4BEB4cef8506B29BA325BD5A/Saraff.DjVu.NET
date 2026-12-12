// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Saraff.DjVu.Cli {

    internal sealed class CliDjVuTextBackend {

        private readonly DjVuCliOptions _options;

        public CliDjVuTextBackend(DjVuCliOptions options) {
            this._options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public bool IsAvailable => this._options.ResolveDjvuUsed() != null;

        public byte[] Edit(
            byte[] page,
            string? text,
            string? annotations,
            bool removeText,
            bool removeAnnotations,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            cancellationToken.ThrowIfCancellationRequested();

            string? tool = this._options.ResolveDjvuUsed();
            if (tool == null) {
                throw new DjVuBackendUnavailableException(
                    "The djvused tool is not available. Install DjVuLibre or configure its directory.");
            }

            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                if (document.PageCount != 1) {
                    throw new ArgumentException(
                        "Text and annotations can only be written to a single-page FORM:DJVU document.",
                        nameof(page));
                }
            }

            var commands = new List<string> { "select 1" };
            if (removeText) {
                commands.Add("remove-txt");
            } else if (text != null) {
                commands.Add("set-txt text.txt");
            }
            if (removeAnnotations) {
                commands.Add("remove-ant");
            } else if (annotations != null) {
                commands.Add("set-ant ant.txt");
            }
            if (commands.Count == 1) {
                throw new ArgumentException("No text or annotation operation was requested.", nameof(text));
            }

            string root = string.IsNullOrEmpty(this._options.TempDirectory)
                ? Path.GetTempPath()
                : this._options.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            string pagePath = Path.Combine(directory, "page.djvu");
            string textPath = Path.Combine(directory, "text.txt");
            string annotationPath = Path.Combine(directory, "ant.txt");

            Directory.CreateDirectory(directory);
            try {
                File.WriteAllBytes(pagePath, page);
                if (text != null) {
                    File.WriteAllText(textPath, text);
                }
                if (annotations != null) {
                    File.WriteAllText(annotationPath, annotations);
                }

                ProcessResult result = ProcessRunner.Run(
                    tool,
                    new[] {
                        "page.djvu",
                        "-e",
                        string.Join("; ", commands),
                        "-s"
                    },
                    timeout,
                    cancellationToken,
                    directory);

                if (result.ExitCode != 0) {
                    throw new DjVuEncodingException(
                        $"djvused failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
                }

                return File.ReadAllBytes(pagePath);
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        public byte[] EditAnnotations(
            byte[] page,
            int pageIndex,
            string? replacement,
            Func<string, string>? edit,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            string select = "select " + (pageIndex + 1).ToString(CultureInfo.InvariantCulture);
            string? annotations = replacement;
            if (edit != null) {
                // print-ant deliberately excludes inherited annotations; print-merged-ant does not.
                string existing = this.RunCore(page, select + "; print-ant", null, false,
                    timeout, cancellationToken).Output;
                annotations = edit(existing);
                if (annotations == existing) {
                    return page;
                }
            }

            bool remove = string.IsNullOrWhiteSpace(annotations);
            return this.RunCore(page, select + (remove ? "; remove-ant" : "; set-ant ant.txt"),
                remove ? null : new Dictionary<string, string> { { "ant.txt", annotations! } },
                true, timeout, cancellationToken).Document!;
        }

        public byte[] SetOutline(
            byte[] page,
            string outline,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            if (outline == null) {
                throw new ArgumentNullException(nameof(outline));
            }

            return this.Run(
                page,
                "select 1; set-outline outline.txt",
                new Dictionary<string, string> { { "outline.txt", outline } },
                timeout,
                cancellationToken);
        }

        public byte[] RemoveOutline(
            byte[] page,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            return this.Run(page, "select 1; remove-outline", null, timeout, cancellationToken);
        }

        public byte[] SetThumbnails(
            byte[] page,
            int size,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            if (size < 16 || size > 1024) {
                throw new ArgumentOutOfRangeException(nameof(size), "Thumbnail size must be in the range 16 to 1024.");
            }

            return this.Run(
                page,
                "select 1; set-thumbnails " + size.ToString(CultureInfo.InvariantCulture),
                null,
                timeout,
                cancellationToken);
        }

        public byte[] RemoveThumbnails(
            byte[] page,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            return this.Run(page, "select 1; remove-thumbnails", null, timeout, cancellationToken);
        }

        private byte[] Run(
            byte[] page,
            string script,
            IReadOnlyDictionary<string, string>? files,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            ValidatePage(page);
            return this.RunCore(page, script, files, true, timeout, cancellationToken).Document!;
        }

        private (byte[]? Document, string Output) RunCore(
            byte[] page,
            string script,
            IReadOnlyDictionary<string, string>? files,
            bool save,
            TimeSpan timeout,
            CancellationToken cancellationToken) {

            cancellationToken.ThrowIfCancellationRequested();

            string? tool = this._options.ResolveDjvuUsed();
            if (tool == null) {
                throw new DjVuBackendUnavailableException(
                    "The djvused tool is not available. Install DjVuLibre or configure its directory.");
            }

            string root = string.IsNullOrEmpty(this._options.TempDirectory)
                ? Path.GetTempPath()
                : this._options.TempDirectory!;
            string directory = Path.Combine(
                root,
                "saraff-djvu-" + Guid.NewGuid().ToString("N"));
            string pagePath = Path.Combine(directory, "page.djvu");

            Directory.CreateDirectory(directory);
            try {
                File.WriteAllBytes(pagePath, page);
                if (files != null) {
                    foreach (KeyValuePair<string, string> file in files) {
                        File.WriteAllText(Path.Combine(directory, file.Key), file.Value);
                    }
                }

                ProcessResult result = ProcessRunner.Run(
                    tool,
                    new[] { "page.djvu", "-e", script, save ? "-s" : "-n" },
                    timeout,
                    cancellationToken,
                    directory);

                if (result.ExitCode != 0) {
                    throw new DjVuEncodingException(
                        $"djvused failed with exit code {result.ExitCode}: {Trim(result.StandardError)}");
                }

                cancellationToken.ThrowIfCancellationRequested();
                return (save ? File.ReadAllBytes(pagePath) : null, result.StandardOutput);
            } finally {
                try {
                    Directory.Delete(directory, true);
                } catch (IOException) {
                } catch (UnauthorizedAccessException) {
                }
            }
        }

        private static void ValidatePage(byte[] page) {
            if (page == null) {
                throw new ArgumentNullException(nameof(page));
            }
            using (var stream = new MemoryStream(page))
            using (DjVuDocument document = DjVuDocument.Open(stream)) {
                if (document.PageCount != 1) {
                    throw new ArgumentException(
                        "Text, annotations, metadata, outline, and thumbnails can only be written to "
                        + "a single-page FORM:DJVU document.",
                        nameof(page));
                }
            }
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

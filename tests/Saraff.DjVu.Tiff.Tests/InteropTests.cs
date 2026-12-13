// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Saraff.DjVu;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.DjVu.Tiff.Tests {

    public sealed class InteropTests {

        [SkippableFact]
        public void TiffInfoAcceptsDjVuToTiffOutput() {
            BridgeTestEnvironment.Require();

            string? tiffinfo = FindTool("tiffinfo");
            Skip.If(tiffinfo == null, "tiffinfo is not installed on this machine.");

            string directory = CreateTempDirectory();
            try {
                string tiffPath = Path.Combine(directory, "pattern.tif");
                new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = TiffCompression.LZW
                }).ConvertFile(BridgeTestEnvironment.Asset("pattern.djvu"), tiffPath);

                ToolResult result = RunTool(tiffinfo, tiffPath);
                Assert.True(result.ExitCode == 0, result.ToString());
                Assert.True(
                    ContainsIgnoreCase(result.Output, "Image Width")
                    || ContainsIgnoreCase(result.Output, "ImageWidth"),
                    result.ToString());
                Assert.True(
                    ContainsIgnoreCase(result.Output, "Image Length")
                    || ContainsIgnoreCase(result.Output, "ImageLength"),
                    result.ToString());
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [SkippableFact]
        public void TiffDumpAcceptsDjVuToTiffOutput() {
            BridgeTestEnvironment.Require();

            string? tiffdump = FindTool("tiffdump");
            Skip.If(tiffdump == null, "tiffdump is not installed on this machine.");

            string directory = CreateTempDirectory();
            try {
                string tiffPath = Path.Combine(directory, "pattern.tif");
                new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = TiffCompression.ADOBE_DEFLATE
                }).ConvertFile(BridgeTestEnvironment.Asset("pattern.djvu"), tiffPath);

                ToolResult result = RunTool(tiffdump, tiffPath);
                Assert.True(result.ExitCode == 0, result.ToString());
                Assert.True(
                    ContainsIgnoreCase(result.Output, "ImageWidth")
                    || ContainsIgnoreCase(result.Output, "Image Width"),
                    result.ToString());
                Assert.True(
                    ContainsIgnoreCase(result.Output, "ImageLength")
                    || ContainsIgnoreCase(result.Output, "Image Length"),
                    result.ToString());
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [SkippableFact]
        public void DjvudumpAcceptsTiffToDjVuOutput() {
            RequireDjVuEncoder();

            string? djvudump = FindTool("djvudump");
            Skip.If(djvudump == null, "djvudump is not installed on this machine.");

            string directory = CreateTempDirectory();
            try {
                byte[] djvu = ConvertBilevelTiffToDjVu();
                string djvuPath = Path.Combine(directory, "page.djvu");
                File.WriteAllBytes(djvuPath, djvu);

                ToolResult result = RunTool(djvudump, djvuPath);
                Assert.True(result.ExitCode == 0, result.ToString());
                Assert.True(
                    ContainsIgnoreCase(result.Output, "FORM:DJVU")
                    || ContainsIgnoreCase(result.Output, "FORM:DJVM"),
                    result.ToString());
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [SkippableFact]
        public void DdjvuAcceptsTiffToDjVuOutput() {
            RequireDjVuEncoder();

            string? ddjvu = FindTool("ddjvu");
            Skip.If(ddjvu == null, "ddjvu is not installed on this machine.");

            string directory = CreateTempDirectory();
            try {
                byte[] djvu = ConvertBilevelTiffToDjVu();
                string djvuPath = Path.Combine(directory, "page.djvu");
                string ppmPath = Path.Combine(directory, "page.ppm");
                File.WriteAllBytes(djvuPath, djvu);

                ToolResult result = RunTool(ddjvu, "-format=ppm", djvuPath, ppmPath);
                Assert.True(result.ExitCode == 0, result.ToString());
                Assert.True(File.Exists(ppmPath), result.ToString());
                byte[] ppm = File.ReadAllBytes(ppmPath);
                Assert.True(ppm.Length > 2, "ddjvu produced an empty PNM output.");
                Assert.Equal((byte)'P', ppm[0]);
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        [SkippableFact]
        public void IdentifyAcceptsDjVuToTiffOutput() {
            BridgeTestEnvironment.Require();

            string? identify = FindTool("identify");
            Skip.If(identify == null, "ImageMagick identify is not installed on this machine.");

            AssertImageMagickAcceptsTiff(identify);
        }

        [SkippableFact]
        public void MagickAcceptsDjVuToTiffOutput() {
            BridgeTestEnvironment.Require();

            string? magick = FindTool("magick");
            Skip.If(magick == null, "ImageMagick magick is not installed on this machine.");

            AssertImageMagickAcceptsTiff(magick, "identify");
        }

        private static void AssertImageMagickAcceptsTiff(string tool, params string[] leadingArguments) {
            string directory = CreateTempDirectory();
            try {
                string tiffPath = Path.Combine(directory, "pattern.tif");
                new DjVuToTiffConverter(new DjVuToTiffOptions {
                    Compression = TiffCompression.LZW
                }).ConvertFile(BridgeTestEnvironment.Asset("pattern.djvu"), tiffPath);

                var arguments = new List<string>(leadingArguments);
                arguments.Add(tiffPath);
                ToolResult result = RunTool(tool, arguments.ToArray());
                Assert.True(result.ExitCode == 0, result.ToString());
                Assert.True(
                    ContainsIgnoreCase(result.Output, "TIFF")
                    || ContainsIgnoreCase(result.Error, "TIFF"),
                    result.ToString());
            } finally {
                DeleteDirectoryWithRetry(directory);
            }
        }

        private static void RequireDjVuEncoder() {
            if (!BridgeTestEnvironment.ShimAvailable && FindTool("cjb2") == null) {
                Skip.If(true, "No DjVu encoder (native shim or cjb2) is available on this machine.");
            }
        }

        private static byte[] ConvertBilevelTiffToDjVu() {
            byte[] tiff = CreateBilevelTiff(32, 16);
            var converter = new TiffToDjVuConverter(new TiffToDjVuOptions {
                EncoderOptions = new DjVuEncoderOptions {
                    BackendPreference = DjVuBackendPreference.Auto,
                    AllowCliFallback = true
                }
            });
            using (var stream = new MemoryStream(tiff, false)) {
                return converter.ConvertPage(stream, 0, new DjVuEncodeOptions {
                    Dpi = 300,
                    Lossless = true
                });
            }
        }

        private static byte[] CreateBilevelTiff(int width, int height) {
            int stride = DjVuBitmap.GetStride(width, DjVuPixelFormat.BilevelMsb);
            var data = new byte[stride * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    if ((x / 4 + y / 3) % 2 == 0) {
                        data[y * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }

            var stream = new MemoryStream();
            using (TiffWriter writer = TiffWriter.Create(stream, new TiffWriterOptions { LeaveOpen = true })) {
                TiffHandle header = writer.WriteHeader();
                TiffHandle payload = writer.WriteData(data);
                var tags = new Collection<ITag> {
                    Tag<uint>.Create(TiffTags.ImageWidth, (uint)width),
                    Tag<uint>.Create(TiffTags.ImageLength, (uint)height),
                    Tag<ushort>.Create(TiffTags.BitsPerSample, 1),
                    Tag<TiffCompression>.Create(TiffTags.Compression, TiffCompression.NONE),
                    Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, TiffPhotoMetric.WhiteIsZero),
                    Tag<TiffHandle>.Create(TiffTags.StripOffsets, payload),
                    Tag<ushort>.Create(TiffTags.SamplesPerPixel, 1),
                    Tag<uint>.Create(TiffTags.RowsPerStrip, (uint)height),
                    Tag<uint>.Create(TiffTags.StripByteCounts, (uint)data.Length),
                    Tag<TiffRational>.Create(TiffTags.XResolution, new TiffRational(300, 1)),
                    Tag<TiffRational>.Create(TiffTags.YResolution, new TiffRational(300, 1)),
                    Tag<TiffResolutionUnit>.Create(TiffTags.ResolutionUnit, TiffResolutionUnit.INCH)
                };
                writer.WriteImageFileDirectory(header, tags);
                writer.Flush();
            }

            return stream.ToArray();
        }

        private static string? FindTool(string name) {
            var candidates = new List<string>();
            if (IsWindows) {
                candidates.Add(name + ".exe");
                candidates.Add(name + ".cmd");
                candidates.Add(name + ".bat");
            }
            candidates.Add(name);

            foreach (string directory in GetSearchDirectories()) {
                foreach (string candidate in candidates) {
                    string path = Path.Combine(directory, candidate);
                    if (File.Exists(path)) {
                        return path;
                    }
                }
            }
            return null;
        }

        private static IEnumerable<string> GetSearchDirectories() {
            var directories = new List<string>();
            AddDirectory(directories, Environment.GetEnvironmentVariable("SARAFF_DJVU_TOOL_DIR"));
            AddDirectory(directories, Environment.GetEnvironmentVariable("SARAFF_TIFF_TOOL_DIR"));

            string? path = Environment.GetEnvironmentVariable("PATH");
            if (path != null) {
                foreach (string entry in path.Split(Path.PathSeparator)) {
                    AddDirectory(directories, entry);
                }
            }
            return directories;
        }

        private static void AddDirectory(List<string> directories, string? directory) {
            if (string.IsNullOrWhiteSpace(directory)) {
                return;
            }
            string trimmed = directory!.Trim().Trim('"');
            if (trimmed.Length == 0 || directories.Contains(trimmed)) {
                return;
            }
            directories.Add(trimmed);
        }

        private static ToolResult RunTool(string fileName, params string[] arguments) {
            var info = new ProcessStartInfo {
                FileName = fileName,
                Arguments = BuildArguments(arguments),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            Process? process = Process.Start(info);
            if (process == null) {
                throw new InvalidOperationException($"Could not start '{fileName}'.");
            }

            using (process) {
                Task<string> output = process.StandardOutput.ReadToEndAsync();
                Task<string> error = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(30_000)) {
                    try {
                        process.Kill();
                    } catch (InvalidOperationException) {
                    } catch (NotSupportedException) {
                    }
                    throw new TimeoutException($"'{fileName}' did not exit within 30 seconds.");
                }
                return new ToolResult(
                    process.ExitCode,
                    output.GetAwaiter().GetResult(),
                    error.GetAwaiter().GetResult());
            }
        }

        private static string BuildArguments(string[] arguments) {
            var builder = new StringBuilder();
            foreach (string argument in arguments) {
                if (builder.Length != 0) {
                    builder.Append(' ');
                }
                builder.Append(QuoteArgument(argument));
            }
            return builder.ToString();
        }

        private static string QuoteArgument(string value) {
            if (value.Length != 0 && value.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) {
                return value;
            }
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static bool ContainsIgnoreCase(string value, string text) {
            return value.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsWindows {
            get { return Path.DirectorySeparatorChar == '\\'; }
        }

        private static string CreateTempDirectory() {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "saraff-djvu-interop-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void DeleteDirectoryWithRetry(string directory) {
            for (int attempt = 0; attempt < 20; attempt++) {
                try {
                    if (Directory.Exists(directory)) {
                        Directory.Delete(directory, true);
                    }
                    return;
                } catch (IOException) when (attempt < 19) {
                    System.Threading.Thread.Sleep(50);
                } catch (UnauthorizedAccessException) when (attempt < 19) {
                    System.Threading.Thread.Sleep(50);
                }
            }
        }

        private sealed class ToolResult {

            internal ToolResult(int exitCode, string output, string error) {
                this.ExitCode = exitCode;
                this.Output = output;
                this.Error = error;
            }

            internal int ExitCode { get; }

            internal string Output { get; }

            internal string Error { get; }

            public override string ToString() {
                return $"ExitCode={this.ExitCode}{Environment.NewLine}"
                    + $"stdout:{Environment.NewLine}{this.Output}{Environment.NewLine}"
                    + $"stderr:{Environment.NewLine}{this.Error}";
            }
        }
    }
}

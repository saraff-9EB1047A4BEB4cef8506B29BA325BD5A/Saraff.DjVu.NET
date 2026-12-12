// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Reflection;

namespace Saraff.DjVu.Native {

    /// <summary>
    /// <para>Locates and loads the native DjVuLibre and shim libraries.</para>
    /// <para>Находит и загружает встроенные библиотеки DjVuLibre и библиотеку-посредник.</para>
    /// </summary>
    public static class NativeLibraryLoader {

        private const string EnvironmentDirectory = "SARAFF_DJVU_LIBRARY_DIR";

        private static readonly object Sync = new object();
        private static bool _checked;
        private static bool _djVuLibreAvailable;
        private static string? _djVuLibreVersion;
        private static bool _shimAvailable;
        private static int _shimAbiVersion;
        private static string? _libraryDirectory;
#if NETCOREAPP3_0_OR_GREATER
        private static bool _resolverInstalled;
#else
        private delegate bool TryLoadLibrary(string path, out IntPtr handle);
        private delegate bool TryLoadForAssembly(string name, Assembly assembly, DllImportSearchPath? searchPath, out IntPtr handle);
        private static TryLoadLibrary? _tryLoadLibrary;
        private static TryLoadForAssembly? _tryLoadForAssembly;
#endif

        static NativeLibraryLoader() {
#if NETCOREAPP3_0_OR_GREATER
            InstallResolver();
#else
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) {
                InstallLinuxResolver();
            }
#endif
            string? directory = Environment.GetEnvironmentVariable(EnvironmentDirectory);
            if (!string.IsNullOrEmpty(directory)) {
                try {
                    ConfigureDirectory(directory);
                } catch (IOException) {
                } catch (ArgumentException) {
                } catch (NotSupportedException) {
                }
            }
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) {
                ConfigureWindowsSearchPath();
            }
        }

        private static void ConfigureWindowsSearchPath() {
            string baseDirectory = AppContext.BaseDirectory;
            string ridNative = Path.Combine(baseDirectory, "runtimes", GetCurrentRid(), "native");
            string native = Path.Combine(baseDirectory, "native");
            string? candidate = Directory.Exists(ridNative)
                ? ridNative
                : Directory.Exists(native) ? native : null;
            if (candidate != null) {
                SetDllDirectory(candidate);
            }
        }

        /// <summary>
        /// <para>Gets a value indicating whether the native DjVuLibre library is available.</para>
        /// <para>Возвращает значение, указывающее, доступна ли встроенная библиотека DjVuLibre.</para>
        /// </summary>
        public static bool IsDjVuLibreAvailable {
            get {
                EnsureChecked();
                return _djVuLibreAvailable;
            }
        }

        /// <summary>
        /// <para>Gets the version of the native DjVuLibre library, or <see langword="null"/> when it is unavailable.</para>
        /// <para>Возвращает версию встроенной библиотеки DjVuLibre или <see langword="null"/>, если она недоступна.</para>
        /// </summary>
        public static string? DjVuLibreVersion {
            get {
                EnsureChecked();
                return _djVuLibreVersion;
            }
        }

        /// <summary>
        /// <para>Gets a value indicating whether the native shim library is available and compatible.</para>
        /// <para>Возвращает значение, указывающее, доступна ли встроенная библиотека-посредник и совместима ли она.</para>
        /// </summary>
        public static bool IsShimAvailable {
            get {
                EnsureChecked();
                return _shimAvailable;
            }
        }

        /// <summary>
        /// <para>Gets the ABI version of the native shim library, or zero when it is unavailable.</para>
        /// <para>Возвращает версию ABI встроенной библиотеки-посредника или ноль, если она недоступна.</para>
        /// </summary>
        public static int ShimAbiVersion {
            get {
                EnsureChecked();
                return _shimAbiVersion;
            }
        }

        /// <summary>
        /// <para>Gets the configured directory that contains the native libraries, or <see langword="null"/> when it is not configured.</para>
        /// <para>Возвращает настроенный каталог, содержащий встроенные библиотеки, или <see langword="null"/>, если он не настроен.</para>
        /// </summary>
        public static string? LibraryDirectory {
            get {
                lock (Sync) {
                    return _libraryDirectory;
                }
            }
        }

        /// <summary>
        /// <para>Configures the directory used to search for native libraries and resets availability information.</para>
        /// <para>Настраивает каталог поиска встроенных библиотек и сбрасывает сведения о доступности.</para>
        /// </summary>
        /// <param name="directory">
        /// <para>The directory that contains the native libraries, or <see langword="null"/> or white space to clear the configured directory.</para>
        /// <para>Каталог, содержащий встроенные библиотеки, либо <see langword="null"/> или пробелы для очистки настроенного каталога.</para>
        /// </param>
        public static void ConfigureDirectory(string? directory) {
            lock (Sync) {
                if (string.IsNullOrWhiteSpace(directory)) {
                    _libraryDirectory = null;
                } else {
                    string fullPath = Path.GetFullPath(directory!);
                    if (!Directory.Exists(fullPath)) {
                        throw new DirectoryNotFoundException(
                            $"The DjVu native library directory '{fullPath}' does not exist.");
                    }
                    _libraryDirectory = fullPath;
                }

                ResetAvailability();

#if NETCOREAPP3_0_OR_GREATER
                InstallResolver();
#endif
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                    && _libraryDirectory != null) {
                    SetDllDirectory(_libraryDirectory);
                }
            }
        }

        /// <summary>
        /// <para>Resets cached availability information so that the native libraries are probed again.</para>
        /// <para>Сбрасывает кэшированные сведения о доступности, чтобы встроенные библиотеки были проверены заново.</para>
        /// </summary>
        public static void Reset() {
            lock (Sync) {
                ResetAvailability();
            }
        }

        private static void ResetAvailability() {
            _checked = false;
            _djVuLibreAvailable = false;
            _djVuLibreVersion = null;
            _shimAvailable = false;
            _shimAbiVersion = 0;
        }

        private static void EnsureChecked() {
            lock (Sync) {
                if (_checked) {
                    return;
                }

                try {
                    IntPtr version = DdjvuApi.GetVersionString();
                    _djVuLibreVersion = version == IntPtr.Zero
                        ? null
                        : Marshal.PtrToStringAnsi(version);
                    _djVuLibreAvailable = true;
                } catch (DllNotFoundException) {
                    _djVuLibreAvailable = false;
                } catch (EntryPointNotFoundException) {
                    _djVuLibreAvailable = false;
                } catch (BadImageFormatException) {
                    _djVuLibreAvailable = false;
                }

                try {
                    _shimAbiVersion = ShimApi.AbiVersion();
                    _shimAvailable = _shimAbiVersion == ShimApi.SupportedAbiVersion;
                } catch (DllNotFoundException) {
                    _shimAvailable = false;
                } catch (EntryPointNotFoundException) {
                    _shimAvailable = false;
                } catch (BadImageFormatException) {
                    _shimAvailable = false;
                }

                _checked = true;
            }
        }

#if NETCOREAPP3_0_OR_GREATER
        private static void InstallResolver() {
            if (_resolverInstalled) {
                return;
            }
            NativeLibrary.SetDllImportResolver(typeof(NativeLibraryLoader).Assembly, ResolveLibrary);
            _resolverInstalled = true;
        }
#else
        private static void InstallLinuxResolver() {
            // A netstandard2.0 asset can run on .NET even though it cannot reference
            // the .NET NativeLibrary API at compile time. Leave older runtimes alone.
            Type? nativeLibrary = typeof(object).Assembly.GetType("System.Runtime.InteropServices.NativeLibrary");
            Type? resolver = typeof(object).Assembly.GetType("System.Runtime.InteropServices.DllImportResolver");
            if (nativeLibrary == null || resolver == null) {
                return;
            }
            _tryLoadLibrary = (TryLoadLibrary)nativeLibrary.GetMethod("TryLoad",
                new[] { typeof(string), typeof(IntPtr).MakeByRefType() })!.CreateDelegate(typeof(TryLoadLibrary));
            _tryLoadForAssembly = (TryLoadForAssembly)nativeLibrary.GetMethod("TryLoad",
                new[] { typeof(string), typeof(Assembly), typeof(DllImportSearchPath?), typeof(IntPtr).MakeByRefType() })!
                .CreateDelegate(typeof(TryLoadForAssembly));
            Delegate callback = typeof(NativeLibraryLoader).GetMethod(nameof(ResolveLibrary),
                BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate(resolver);
            nativeLibrary.GetMethod("SetDllImportResolver")!.Invoke(null,
                new object[] { typeof(NativeLibraryLoader).Assembly, callback });
        }
#endif

        private static IntPtr ResolveLibrary(
            string libraryName,
            Assembly assembly,
            DllImportSearchPath? searchPath) {

            string? fileName = GetPlatformFileName(libraryName);
            if (fileName == null) {
                return IntPtr.Zero;
            }

            string? soname = RuntimeInformation.IsOSPlatform(OSPlatform.Linux) && libraryName == "libdjvulibre"
                ? "libdjvulibre.so.21"
                : null;
            foreach (string directory in GetSearchDirectories()) {
                string candidate = Path.Combine(directory, fileName);
                if (File.Exists(candidate) && TryLoad(candidate, out IntPtr handle)) {
                    return handle;
                }
                if (soname != null && TryLoad(Path.Combine(directory, soname), out handle)) {
                    return handle;
                }
            }

            if (soname != null && TryLoadForImporter(soname, assembly, searchPath, out IntPtr versionedHandle)) {
                return versionedHandle;
            }
            if (TryLoad(fileName, out IntPtr defaultHandle)) {
                return defaultHandle;
            }
            return IntPtr.Zero;
        }

        private static bool TryLoad(string candidate, out IntPtr handle) {
#if NETCOREAPP3_0_OR_GREATER
            return NativeLibrary.TryLoad(candidate, out handle);
#else
            return _tryLoadLibrary!(candidate, out handle);
#endif
        }

        private static bool TryLoadForImporter(string name, Assembly assembly, DllImportSearchPath? searchPath, out IntPtr handle) {
#if NETCOREAPP3_0_OR_GREATER
            return NativeLibrary.TryLoad(name, assembly, searchPath, out handle);
#else
            return _tryLoadForAssembly!(name, assembly, searchPath, out handle);
#endif
        }

        private static IEnumerable<string> GetSearchDirectories() {
            string? configured = _libraryDirectory;
            if (!string.IsNullOrEmpty(configured)) {
                yield return configured!;
            }

            string baseDirectory = AppContext.BaseDirectory;
            yield return baseDirectory;
            yield return Path.Combine(baseDirectory, "native");
            yield return Path.Combine(baseDirectory, "runtimes", GetCurrentRid(), "native");
            yield return Path.Combine(baseDirectory, "native", GetCurrentRid());
        }

        private static string GetCurrentRid() {
            string os = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? "win"
                : RuntimeInformation.IsOSPlatform(OSPlatform.OSX)
                    ? "osx"
                    : "linux";
            string architecture;
            switch (RuntimeInformation.ProcessArchitecture) {
                case Architecture.X64:
                    architecture = "x64";
                    break;
                case Architecture.X86:
                    architecture = "x86";
                    break;
                case Architecture.Arm64:
                    architecture = "arm64";
                    break;
                case Architecture.Arm:
                    architecture = "arm";
                    break;
                default:
                    architecture = "unknown";
                    break;
            }
            return os + "-" + architecture;
        }

        private static string? GetPlatformFileName(string libraryName) {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) {
                return libraryName + ".dll";
            }
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) {
                return "lib" + TrimLibPrefix(libraryName) + ".dylib";
            }
            return "lib" + TrimLibPrefix(libraryName) + ".so";
        }

        private static string TrimLibPrefix(string value) {
            return value.StartsWith("lib", StringComparison.Ordinal) ? value.Substring(3) : value;
        }

        [DllImport("kernel32.dll", EntryPoint = "SetDllDirectoryW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetDllDirectory(string lpPathName);
    }
}

# План: Saraff.DjVu.NET — отдельная библиотека для работы с DjVu

## Статус

Фазы 0–2 реализованы в отдельном решении `Saraff.DjVu.NET/`: managed IFF
контейнер, модель документа и `INFO`, PNM, каркас P/Invoke/CMake и нативный
рендеринг страниц через `ddjvuapi`.

Фаза 3 реализована: bitonal-кодирование `DjVuEncoder` с lossless/lossy/
clean-профилями, сборкой `INFO`+`Sjbz`, рабочим JB2-энкодером в C++ shim
(connected components) и CLI-fallback через `cjb2`. Тесты покрывают нативный и
CLI-пути, включая точный lossless round-trip.

Фаза 4 реализована: IW44-энкодер в C++ shim (`BG44`/`FG44`), photo и
compound-страницы (`Sjbz`+`BG44`+`FG44`), multipage `FORM:DJVM` через `djvm`
CLI, а также CLI-fallback `c44`/`djvm`.

Фаза 5 реализована: единый пакет `runtimes/<rid>/native`, `buildTransitive`
для `net48`, скрипты `eng/build-native.ps1`/`.sh`, end-to-end проверка пакета
`eng/verify-package.ps1`, CI-упаковка для Windows/Linux и документация.
Палитра `FGbz` поддержана нативно в C++ shim (DjVuPalette, color components,
`Sjbz`+`FGbz`+`BG44`) и через CLI `cpaldjvu`. Дополнительно реализованы
чтение и запись indirect/`INCL`-документов, чтение и запись скрытого
текста/аннотаций (`ddjvuapi`/`miniexp` и `djvused`), а также metadata,
outline и thumbnails (чтение через `ddjvuapi`, запись через shim/`djvused`).
Все запланированные функции реализованы; дополнительно добавлены объектная
модель закладок (`DjVuBookmark`), модель гиперссылок/аннотаций
(`DjVuPageAnnotations`, `DjVuLink`, `DjVuLinkArea`), структурированный
скрытый текст (`DjVuPageText`, `DjVuTextLine`, `DjVuTextWord`) и операции
извлечения/компоновки страниц (`ExtractPage`, `ReorderPages`, `RemovePages`,
`InsertPage`). Нативно (в C++ shim) реализованы запись `TXTz`/`ANTz`/`NAVM`
(включая single-page outline через `DIRM`), запись гиперссылок/аннотаций,
multipage-редактирование страниц с пересборкой `DIRM`, обновление встроенных
shared `FORM:DJVI`-аннотаций и внешних shared-файлов, нативная сборка
`FORM:DJVM`/indirect-документов, а также удаление outline/thumbnails/
metadata/annotations (включая multipage, встроенные и внешние shared-файлы).
Все запланированные функции реализованы.

## Цель

Создать самостоятельную библиотеку для чтения и записи DjVu:

- разбор и запись контейнера IFF (`FORM:DJVU`, `FORM:DJVM`, `FORM:THUM`);
- доступ к страницам, оглавлению, текстовому слою, аннотациям и метаданным;
- декодирование страниц в сырой растр (bitonal / greyscale / RGB);
- кодирование растров в DjVu-страницы и многостраничные документы;
- те же принципы, что в `Saraff.Tiff.NET`: низкоуровневый reader/writer,
  явные точки расширения, отсутствие внешних managed-зависимостей, лимиты
  для недоверенного ввода, multi-target пакеты.

## Зафиксированные требования

1. **Обязательные TFM и ОС:**
   - `netstandard2.0` — Windows и Linux (и другие ОС через совместимый runtime);
   - `net48` — только Windows (этот TFM существует только для Windows);
   - `net10.0` — Windows и Linux (дополнительно).
2. **Декодирование:** P/Invoke к `DjVuLibre` (`ddjvuapi` для документа/страницы,
   shim — для chunk-уровня и рендеринга слоёв).
3. **Кодирование:** C++ shim поверх C++-классов `DjVuLibre`
   (`JB2Image`, `IW44Image`, `DjVuFile`/`DjVuDocument`).
4. **Fallback кодирования:** CLI-инструменты (`cjb2`, `c44`, `cpaldjvu`,
   `djvumake`) без линковки — запуск отдельного процесса.
5. **Единая лицензия:** весь проект (managed-ядро, P/Invoke, C++ shim и
   упаковка) распространяется под GPL-2.0-or-later. Отдельный GPL-пакет не
   выделяется, чтобы не дробить проект.
6. **Без `System.Drawing`** и других платформенных графических зависимостей:
   публичный API работает с сырыми буферами (`byte[]` + stride).
7. **Без внешних managed-пакетов** в ядре; только BCL.

## Границы работ

### Входит

1. Managed-парсер/писатель IFF-контейнера DjVu:
   - big-endian длины, `FORM:`, `INFO`, `INCL`, `DIRM`, `THUM`, `ANTa/ANTz`,
     `METa/METz`, `TXTz`, `NAVM`;
   - bundled (`DJVM`), indirect и одиночные документы;
   - чтение/запись чанков как произвольных байтовых блоков.
2. Модель документа: страницы, оглавление, текстовый слой, аннотации, метаданные.
3. Рендеринг страницы в сырой растр через `ddjvuapi`:
   - режимы `COLOR`, `BLACK`, `MASKONLY`, `BACKGROUND`, `FOREGROUND`;
   - масштаб/область, поворот, `rowstride`, форматы RGB24/BGR24/GREY8/1bpp.
4. Chunk-кодеки через нативный backend:
   - `Sjbz` (JB2), `Djbz` (shared JB2 dictionary), `BG44`/`FG44`/`TH44` (IW44),
   - `FGbz` (palette), `Smmr` (G4/MMR), `BZZ` (`TXTz`/`ANTz`/`METz`).
5. Кодирование:
   - bitonal JB2 (lossless/lossy/clean),
   - IW44 для серого и цвета,
   - compound-страницы (background/foreground/mask/palette),
   - сборка `FORM:DJVU` и многостраничных `FORM:DJVM`/indirect.
6. Реестр кодеков и выбор backend (`Native` → `Cli`).
7. CLI-fallback для кодирования (и опционально для декодирования через `ddjvu`).
8. Тесты, golden-файлы, fuzz, бенчмарки, CI и упаковка.

### Не входит

- Управляемый порт DjVu (DjvuNet): он требует `net10.0`, поэтому не отвечает
  обязательным `netstandard2.0`/`net48`. Может быть добавлен позже как
  необязательный backend.
- «Secure DjVu» — спецификация не опубликована.
- Полный OCR и текстовый слой из изображения; библиотека только читает/пишет
  уже готовый `TXTz`.
- PDF/PS-экспорт и просмотрщик.
- Мост TIFF↔DjVu — отдельный опциональный проект, который может ссылаться и на
  `Saraff.Tiff`, и на `Saraff.DjVu`; из-за GPL-лицензии DjVu он сам должен быть
  GPL-2.0-or-later и жить вне LGPL-репозитория `Saraff.Tiff` (см. раздел
  «Смежные проекты»).
- Замена `Saraff.Tiff` или добавление DjVu в `TiffCodecRegistry`.

## Целевая структура

Отдельный репозиторий `Saraff.DjVu.NET`, целиком под GPL-2.0-or-later. Он
отделён от `Saraff.Tiff.NET` (LGPL), поскольку DjVu-библиотека линкуется с
`DjVuLibre`. Структура повторяет текущий проект:

```
Saraff.DjVu.sln
src/
    Saraff.DjVu/                     GPL-2.0-or-later, PackageId=Saraff.DjVu
        Core/
            DjVuReader.cs
            DjVuWriter.cs
            DjVuDocument.cs
            DjVuPage.cs
            DjVuChunk.cs
            DjVuOptions.cs
            DjVuExceptions.cs
            DjVuBitmap.cs
            DjVuCodecRegistry.cs
            IDjVuChunkCodec.cs
            IDjVuBackend.cs
        Container/
            IffReader.cs
            IffWriter.cs
            DirmParser.cs
        Text/
            DjVuText.cs
            DjVuAnnotations.cs
        Cli/
            DjVuCliEncoder.cs
            DjVuCliDecoder.cs
            PnmCodec.cs
        Native/
            DjVuLibreBackend.cs
            DdjvuApi.cs              (P/Invoke ddjvuapi)
            ShimApi.cs               (P/Invoke saraff_djvu_shim)
            NativeLibraryLoader.cs
        runtimes/<rid>/native/*      (собирается CI, в исходниках отсутствует)
native/
    Saraff.DjVu.Shim/                C++/CMake, часть того же GPL-проекта
        include/saraff_djvu_shim.h
        src/shim_decode.cpp
        src/shim_encode_jb2.cpp
        src/shim_encode_iw44.cpp
        src/shim_document.cpp
        CMakeLists.txt
        build.ps1 / build.sh
tests/
    Saraff.DjVu.Tests/               (net10.0; net48 на Windows)
    Saraff.DjVu.Interop.Tests/       (сверка с ddjvu/djvudump/c44/cjb2)
    Assets/                          (эталонные DjVu/PNM)
benchmarks/
    Saraff.DjVu.Benchmarks/          (net10.0)
eng/
    verify-version.ps1
docs/
    implementation-plan.md
    licensing.md
```

Проект не дробится: managed-код, P/Invoke, C++ shim и нативные ассеты
поставляются вместе, в одном пакете `Saraff.DjVu` под GPL-2.0-or-later.
`runtimes/<rid>/native/` содержит бинарники для Windows и Linux (macOS —
опционально, если добавим его в матрицу сборки). CLI-fallback остаётся в том
же проекте; запуск инструментов отдельным процессом сохраняется по
техническим причинам (изоляция сбоев, отсутствие линковки), а не из-за
лицензионных ограничений.

## Архитектура

### Слои

1. **Container (managed).** IFF-чанки, `INFO`, `DIRM`, сборка/разбор
   `FORM`. Не знает о сжатии; работает с `byte[]`.
2. **Codec (backend).** `IDjVuChunkCodec` для семейств чанков; реализации —
   native shim, CLI или пользовательские. Реестр по умолчанию регистрирует
   нативные кодеки, если нативная библиотека доступна.
3. **Document/page (managed).** Связывает чанки в страницы, разрешает `INCL`,
   читает текст/аннотации; рендеринг делегирует backend'у.
4. **Raster (managed).** `DjVuBitmap` — сырой буфер, формат, stride, размеры,
   DPI. Никакого `System.Drawing`.
5. **Encoder (managed orchestration + backend).** Готовит PNM/растр, вызывает
   shim или CLI, собирает чанки в корректный документ.

### Точки расширения (аналог TIFF)

```csharp
public interface IDjVuChunkCodec {
    string ChunkId { get; }                 // "Sjbz", "BG44", "TXTz", ...
    bool CanDecode { get; }
    bool CanEncode { get; }
    DjVuImage Decode(byte[] data, DjVuCodecContext context);
    IReadOnlyList<byte[]> Encode(DjVuImage image, DjVuCodecContext context);
}

public sealed class DjVuCodecRegistry {
    public static DjVuCodecRegistry Default { get; }
    public static DjVuCodecRegistry CreateEmpty();
    public void RegisterOrReplace(IDjVuChunkCodec codec);
    public bool TryGet(string chunkId, out IDjVuChunkCodec codec);
}
```

```csharp
public sealed class DjVuCodecContext {
    public int Width { get; }
    public int Height { get; }
    public int Dpi { get; }
    public DjVuPageType PageType { get; }
    public DjVuRotation Rotation { get; }
    public int ChunkSerial { get; }
    public int ChunkSlices { get; }
    public IReadOnlyDictionary<string, object> Tags { get; }
}
```

`DjVuReaderOptions` / `DjVuWriterOptions`:

- `Codecs` (`DjVuCodecRegistry`), `LeaveOpen`, `MaxDecodedBytes` (по умолчанию
  256 MiB), `MaxChunkBytes`, `MaxPages`, `MaxTotalPixels`, `BackendPreference`
  (`Native`, `Cli`, `Auto`), `CliTools` (пути, таймаут, temp dir),
  `AllowCliFallback`, `MaxIndirectFiles`.

Ошибки:

- повреждённый/усечённый ввод — `DjVuFormatException`;
- неподдерживаемая комбинация — `ArgumentException` с понятным сообщением;
- отсутствует backend/инструмент — `DjVuBackendUnavailableException`.

### Публичный API (эскиз)

```csharp
var reader = DjVuReader.Create(stream, new DjVuReaderOptions {
    MaxDecodedBytes = 128 * 1024 * 1024
});
var document = reader.ReadDocument();

for (int i = 0; i < document.PageCount; i++) {
    using var page = document.OpenPage(i);
    Console.WriteLine($"{page.Width}x{page.Height} @ {page.Dpi}dpi {page.Type}");
    DjVuBitmap bitmap = page.Render(new DjVuRenderOptions {
        Mode = DjVuRenderMode.Color,
        PixelFormat = DjVuPixelFormat.Rgb24
    });
    // bitmap.Data, bitmap.Stride, bitmap.Width, bitmap.Height
    string? text = document.GetPageText(i);
}
```

```csharp
var encoder = DjVuEncoder.Create(new DjVuEncoderOptions {
    BackendPreference = DjVuBackendPreference.Auto,
    AllowCliFallback = true
});

DjVuBitmap page = DjVuBitmap.LoadFrom(...); // сырой растр
byte[] djVuPage = encoder.EncodePage(page, new DjVuEncodeOptions {
    Dpi = 300,
    Bitonal = new DjVuBitonalOptions { LossLevel = 0 }
});

// или сразу документ
encoder.EncodeDocument(output, pages, new DjVuDocumentOptions {
    Bundled = true,
    Title = "...",
    SharedDictionary = true
});
```

## Нативный слой

### Декодирование

1. **Документ/страница/рендер** — `ddjvuapi`:
   - `ddjvu_context_create/release`, очередь сообщений, `ddjvu_job_*`;
   - `ddjvu_document_create_by_filename_utf8` и потоковый вариант
     `ddjvu_document_create` + `ddjvu_stream_write/close` для `Stream`;
   - `ddjvu_document_get_pagenum`, `ddjvu_document_get_pageinfo`,
     `ddjvu_page_create_by_pageno`, `ddjvu_page_render`;
   - `ddjvu_document_get_pagetext`, `ddjvu_document_get_anno`,
     `ddjvu_document_get_outline`, `ddjvu_document_get_filedump`;
   - `ddjvu_document_save` для пересборки многостраничного документа.
2. **Chunk-уровень** — C++ shim: декодирование `Sjbz`/`Djbz`/`BG44`/`FG44`/
   `BZZ` в `DjVuBitmap` или исходные байты. Нужен для случая, когда данные
   приходят не файлом, а блоками, и для тестов паритета.
3. Асинхронные job'ы `ddjvuapi` оборачиваются в синхронный фасад с
   таймаутом/отменой; очередь сообщений обрабатывается в одном месте, без
   колбэков в пользовательский код.

### Кодирование (C++ shim)

`ddjvuapi` не содержит энкодеров, поэтому shim обязателен. Он использует
C++-классы `DjVuLibre` и отдаёт стабильный C ABI:

```c
/* include/saraff_djvu_shim.h */
#define SARAFF_DJVU_ABI_VERSION 1

typedef struct saraff_djvu_buffer { unsigned char* data; size_t size; } saraff_djvu_buffer;

int  saraff_djvu_abi_version(void);
const char* saraff_djvu_last_error(void);

int saraff_djvu_encode_jb2(
        const unsigned char* bits, int width, int height,
        int rowstride, int dpi, int losslevel, int clean,
        saraff_djvu_buffer* out);

int saraff_djvu_encode_iw44(
        const unsigned char* pixels, int width, int height,
        int rowstride, int dpi, int chroma, int quality,
        saraff_djvu_buffer* out);

int saraff_djvu_encode_compound(
        const unsigned char* bg, const unsigned char* fg,
        const unsigned char* mask, int width, int height,
        int dpi, int quality, saraff_djvu_buffer* out);

int saraff_djvu_decode_chunk(
        const char* chunk_id,
        const unsigned char* data, size_t size,
        int width, int height,
        saraff_djvu_buffer* out);

int saraff_djvu_compose_page(
        const unsigned char* bg, const unsigned char* fg,
        const unsigned char* mask, int width, int height,
        unsigned char* out, int out_stride);

void saraff_djvu_buffer_free(saraff_djvu_buffer* buffer);
```

Правила ABI:

- `extern "C"`, `__cdecl`, только POD-типы, никаких исключений через границу;
- ошибка — целочисленный код + thread-local строка, освобождаемая shim;
- владение буфером: shim выделяет, вызывающий освобождает через
  `saraff_djvu_buffer_free`;
- опциональный callback прогресса/отмены без обратных вызовов в managed во
  время удержания внутренних блокировок;
- версия ABI и размеры структур — для совместимости вперёд.

### Сборка нативных бинарников

- CMake-проект `native/Saraff.DjVu.Shim`, `DjVuLibre` — запиненная версия
  (3.5.x) через submodule/FetchContent/vcpkg.
- Минимальная конфигурация без `libtiff`/`libpng`; `libjpeg-turbo` — только если
  нужна поддержка JPEG-слоёв (`BGjp`/`FGjp`), иначе отключается.
- Обязательная матрица CI: `win-x64`, `win-x86`, `win-arm64`, `linux-x64`,
  `linux-arm64`; `osx-*` — опционально. Артефакты кладутся в
  `Saraff.DjVu/runtimes/<rid>/native/`.
- Два артефакта: `libdjvulibre` (для `ddjvuapi`) и `saraff_djvu_shim`.
  Допустима статическая линковка shim с DjVuLibre, если это упрощает поставку
  на Windows; тогда экспортируются и нужные `ddjvuapi`-функции.

### Загрузка нативной библиотеки

- Имена: `djvulibre` (`libdjvulibre.so` / `libdjvulibre.dylib` /
  `djvulibre.dll`) и `saraff_djvu_shim`.
- `net10.0` (Windows и Linux): `NativeLibrary.SetDllImportResolver`, поиск в
  `runtimes/<rid>/native`, затем базовый каталог, затем система.
- `netstandard2.0` (Windows и Linux): тот же контракт `DllImport`; на Windows —
  `SetDllDirectory`/`LoadLibrary`, на Linux — стандартный поиск,
  `LD_LIBRARY_PATH` и `runtimes/<rid>/native`; при необходимости явный путь
  через `NativeLibraryLoader.OverridePath`.
- `net48` (только Windows): `DllImport` + `SetDllDirectory`/`LoadLibrary`;
  x86/x64/arm64 выбираются по битности процесса.
- Для `net48` NuGet-ассеты `runtimes/` не всегда копируются в output
  packages.config-проектов: добавить `buildTransitive` targets, копирующие
  нужный RID в каталог сборки, либо задокументировать `PackageReference`.
- Linux: проверить зависимости `libdjvulibre.so` (`ldd`), не тянуть
  `libtiff`/`libpng` в минимальной сборке; при статической линковке shim
  внешних зависимостей меньше.

## CLI-fallback

Используется, если нативный backend отключён, не найден или не поддерживает
операцию:

- кодирование: `cjb2` (bitonal), `c44` (photo/grey), `cpaldjvu` (palette),
  `djvumake`/`djvused` (сборка и правка документа);
- декодирование (опционально): `ddjvu -format=pnm` для страницы.

Требования к реализации:

- поиск инструментов: явные пути в `DjVuCliOptions`, затем `PATH`, затем
  переменные окружения;
- только `ProcessStartInfo.ArgumentList`, без `cmd.exe`/shell и склейки строк;
- временные файлы в настраиваемом каталоге, гарантированная очистка;
- таймаут, отмена, захват `stderr`, понятное исключение с кодом возврата;
- обмен растрами через PNM (`P4`/`P5`/`P6`), managed-кодек PNM в том же проекте;
- результат CLI (готовый `FORM:DJVU`) разбирается managed-контейнером и при
  необходимости пересобирается для multipage/indirect;
- весь проект под GPL-2.0-or-later, поэтому инструменты можно опционально
  поставлять вместе с пакетом (с исходниками или предложением исходников);
  по умолчанию они ищутся в `PATH`, чтобы не раздувать пакет.

## Особенности netstandard2.0 / net48

- Публичный API без `Span<T>`, `Memory<T>`, `ValueTask`; только `byte[]`,
  `Stream`, `Task`/`CancellationToken`.
- Big-endian IFF: ручные сдвиги (`(uint)b[0] << 24 | ...`), без
  `BinaryPrimitives` (нет в `netstandard2.0` без `System.Memory`).
- `Nullable` включён; `LangVersion latest`; `TreatWarningsAsErrors`.
- Строгая подпись (`sign.snk`), как в текущем проекте.
- Маршаллинг: `[In] byte[]`, `GCHandle`/`Marshal.AllocHGlobal` для буферов;
  строки — UTF-8 через `Encoding.UTF8` на `byte[]`, не `PtrToStringAnsi`.
- Поддержка ОС: `netstandard2.0` — Windows и Linux (через net48/Mono или
  net10-потребителя), `net48` — только Windows, `net10.0` — Windows и Linux.
- `net48` (только Windows): x86/x64/arm64 выбираются по битности процесса.
- Linux: те же managed-пути, нативные `.so`, без `System.Drawing` и без
  Windows-only API; проверить работу в CI на `ubuntu-latest`.
- Никаких `System.Drawing.Common`, `System.Memory`, `Microsoft.Win32.Registry`
  и прочих платформенных зависимостей в ядре.

## Безопасность

- Лимиты: `MaxChunkBytes`, `MaxDecodedBytes`, `MaxPages`, `MaxTotalPixels`,
  `MaxIndirectFiles`, таймауты job'ов.
- Проверка длин чанков и `FORM` до аллокаций; защита от переполнений 32-битных
  длин и вложенных `FORM`.
- `INCL` и indirect-документы: запрет выхода за пределы базового каталога
  (path traversal), ограничение числа и размера файлов.
- Отмена длительных операций (рендер, encode, CLI) через
  `ddjvu_job_stop`/kill процесса.
- Fuzz: мутированные/усечённые чанки не должны давать ничего, кроме
  `DjVuFormatException`, зависаний или OOM.
- Потокобезопасность: один документ/страница — один поток; реестр и backend
  допускают параллельные вызовы или явно помечены как не потокобезопасные.

## Лицензирование и патентная оговорка

- Весь проект — **GPL-2.0-or-later**: managed-ядро, P/Invoke, C++ shim,
  нативные ассеты и упаковка. `PackageLicenseExpression=GPL-2.0-or-later`.
- Один пакет `Saraff.DjVu`, без разделения на LGPL- и GPL-части.
- В репозитории — `COPYING` с текстом GPL-2.0, `docs/licensing.md` и
  уведомление LizardTech о патентной лицензии для GPL-совместимого
  использования (текст из заголовков DjVuLibre).
- GPL означает, что приложение, распространяющее библиотеку, обязано соблюдать
  GPL-2.0-or-later (доступность исходников и предложение исходников). README
  пакета обязан явно это указать.
- CI-проверка: пакет содержит `COPYING`, корректный
  `PackageLicenseExpression`, а лицензионная информация и SBOM не
  противоречат GPL.
- CLI-путь не линкует GPL-код; это техническое решение (изоляция сбоев), а не
  способ обойти GPL.

## Фазы

### Фаза 0. Каркас

1. Создать репозиторий/решение с единым проектом `Saraff.DjVu`,
   `Directory.Build.props`, подписью и GPL-заголовками.
2. Настроить TFMs `netstandard2.0;net10.0` и `net48` на Windows; зафиксировать
   поддержку Windows и Linux для `netstandard2.0`/`net10.0`.
3. Добавить CI (Windows + Ubuntu), проверку наличия `COPYING` и корректной
   лицензионной метаинформации, заготовку `runtimes/`.
4. Подготовить каталог тестовых данных и лицензионные файлы.

Критерий: решение собирается на всех TFM; сборка `netstandard2.0` потребляется
на Windows и Linux, `net48` — на Windows; пакет GPL-корректен; CI зелёный.

### Фаза 1. Managed-контейнер

1. IFF-reader/writer: `FORM`, длина, вложенность, `INFO`, `INCL`, `DIRM`,
   `THUM`, произвольные чанки.
2. Модель `DjVuDocument`/`DjVuPage` без декодирования изображения.
3. Текст/аннотации/метаданные как срезы байтов (`TXTz`, `ANTa/ANTz`,
   `METa/METz`, `NAVM`) с `BZZ`-кодеком через backend.
4. Лимиты и `DjVuFormatException`.
5. Golden-тесты: `djvudump`-подобный разбор, round-trip контейнера.

Критерий: эталонные bundled/indirect/single-page файлы разбираются; запись
контейнера побайтово стабильна; fuzz не падает.

### Фаза 2. Нативный декодер

1. C++ shim: ABI, сборка, декодирование chunk-уровня.
2. P/Invoke `ddjvuapi`: контекст, очередь сообщений, документ, страница,
   рендер в RGB/GREY/1bpp, `rowstride`.
3. Загрузчик нативных библиотек для `net10.0`/`netstandard2.0`/`net48`.
4. Синхронный фасад с таймаутом и отменой; лимиты.
5. Interop-тесты: растр совпадает с `ddjvu` (хэш/попиксельно).

Критерий: bitonal/photo/compound страницы рендерятся идентично `ddjvu`;
работают bundled и indirect; утечек памяти нет (повторные прогоны).

### Фаза 3. Кодирование bitonal

1. Shim: JB2 encode (lossless, clean, lossy/level).
2. Managed: сборка `FORM:DJVU` с `INFO` + `Sjbz`, DPI, инверсия.
3. CLI-fallback `cjb2` + PNM-кодек.
4. Interop: файлы читаются `ddjvu`; round-trip lossless побитово.

Критерий: lossless round-trip идентичен; lossy-профили открываются DjVuLibre.

### Фаза 4. Photo/compound и multipage

1. Shim: IW44 encode (grey/color), compound (BG44/FG44/FGbz/Sjbz).
2. CLI-fallback `c44`/`cpaldjvu`/`djvumake`.
3. Сборка `FORM:DJVM` (bundled) и indirect, `DIRM`, общий `Djbz`.
4. Оглавление, заголовки страниц, метаданные.
5. Метрики качества (PSNR/SSIM) и бенчмарки.

Критерий: многотомный документ открывается DjVuLibre; паритет по размеру
файла с `c44`/`cjb2` в пределах согласованного допуска.

### Фаза 5. Документация и упаковка

1. README, CHANGELOG, `docs/licensing.md`, примеры.
2. Единый пакет `Saraff.DjVu` с RID-ассетами для Windows/Linux и
   `buildTransitive`; без второго GPL-пакета.
3. CI-матрица сборки нативных бинарников и тестов на всех TFM.
4. Проверка `dotnet pack`, `dotnet test`, потребления из net48/net10-приложения
   на Windows и Linux.

Критерий: единый GPL-пакет устанавливается в чистое приложение на
Windows/Linux; требования GPL-2.0-or-later соблюдены.

## Тестовая стратегия

- **Unit:** IFF-разбор/запись, `INFO`/`DIRM`, лимиты, ошибки.
- **Golden:** эталонные DjVu-файлы и вывод `djvudump`; рендеры `ddjvu`.
- **Interop:** наш encoder → `ddjvu`/`djvudump`; `cjb2`/`c44` → наш decoder.
- **Round-trip:** растр → encode → decode; lossless bitonal — побитово;
  photo — метрики качества.
- **Multipage/indirect:** bundled, indirect, `INCL`, path traversal.
- **Fuzz:** мутированные чанки, гигантские длины, вложенность, усечение.
- **Память/потоки:** повторные открытия, отмена, конкурентный доступ.
- **TFM/OS:** `net10.0` на Windows и Linux; `net48` на Windows; сборка
  `netstandard2.0` проверяется через net48 (Windows) и net10 (Windows/Linux).
- **Лицензии:** проверка наличия GPL-текста и соответствия лицензионных
  метаданных пакета.

## CI и упаковка

- CI: `windows-latest` + `ubuntu-latest`, `dotnet restore/build/test`.
- Отдельный job: сборка нативных бинарников (CMake) по RID Windows/Linux,
  кэширование.
- Отдельный job: упаковка единого пакета `Saraff.DjVu`
  (GPL-2.0-or-later), проверка версий (аналог `eng/verify-version.ps1`).
- RID-ассеты входят в тот же пакет; отдельного managed-only пакета нет.
- Публикация: один пакет с полным набором лицензионных файлов, `COPYING` и
  предложением исходников (source offer).

## Риски

1. **GPL-обязательства потребителей.** Единая GPL-2.0-or-later упрощает
   структуру, но требует от распространяемых приложений соблюдать GPL.
   Смягчение: README, `docs/licensing.md`, source offer и CI-проверка
   лицензионных метаданных.
2. **Сложность нативной сборки (Windows/Linux).** DjVuLibre и его зависимости;
   нужен запиненный тулчейн и матрица RID. На Linux — контроль `ldd`/RPATH и
   отсутствие лишних `.so`. Смягчение: минимальная конфигурация,
   vcpkg/CMake, статическая линковка shim, кэш CI.
3. **Асинхронность `ddjvuapi`.** Очередь сообщений, потоки, отмена; ошибки
   легко превращаются в зависания. Смягчение: единый фасад, таймауты, тесты
   на отмену.
4. **`net48` и нативные ассеты.** NuGet `runtimes/` + packages.config.
   Смягчение: `buildTransitive`, документация, тест потребления.
5. **Качество энкодеров.** Паритет с CLI ожидаем, так как используется тот же
   C++-код; отклонения фиксируются метриками и golden-тестами.
6. **Память.** `byte[]`-контракт не потоковый; большие страницы требуют
   лимитов и документирования.
7. **Патентные/лицензионные требования.** GPL + уведомление LizardTech;
   юридическая проверка перед публикацией.
8. **Indirect-документы.** Много файлов, доступ к ФС, path traversal; строгие
   лимиты и запрет выхода за базовый каталог.

## Порядок поставки

1. PR 1: каркас решения, CI, GPL-оформление и проверка лицензионных файлов.
2. PR 2: managed-контейнер (Фаза 1).
3. PR 3: shim ABI + нативный декодер (Фаза 2).
4. PR 4: bitonal-кодирование + CLI fallback (Фаза 3).
5. PR 5: IW44/compound/multipage (Фаза 4).
6. PR 6: документация, пакеты, финальная проверка (Фаза 5).

Каждый PR содержит тесты и обновление `CHANGELOG.md`.

## Смежные проекты

- `Saraff.DjVu.Tiff` (опционально, отдельный **GPL-2.0-or-later** пакет):
  мост TIFF↔DjVu, ссылается на `Saraff.Tiff` (LGPL) и `Saraff.DjVu` (GPL).
  Детальный план: [tiff-djvu-bridge-plan.md](tiff-djvu-bridge-plan.md).
  Позволяет:
  - читать TIFF (bilevel/8-bit/RGB) и кодировать в DjVu;
  - рендерить DjVu-страницу и писать TIFF (uncompressed/LZW/Deflate/CCITT G4
    через `Saraff.Tiff.Compression.Ccitt`);
  - сопоставлять многостраничность TIFF IFD ↔ DjVu `DJVM`.
  Не входит в обязательный объём. Из-за GPL-зависимости не может находиться
  в LGPL-репозитории `Saraff.Tiff` и должен жить в отдельном GPL-проекте.

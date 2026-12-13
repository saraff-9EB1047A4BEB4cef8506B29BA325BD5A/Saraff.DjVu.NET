# План: мост TIFF ↔ DjVu (`Saraff.DjVu.Tiff`)

## Статус

Реализация начата. В решение добавлены `src/Saraff.DjVu.Tiff` и
`tests/Saraff.DjVu.Tiff.Tests`.

Реализовано:

- каркас GPL-пакета `Saraff.DjVu.Tiff` с зависимостями `Saraff.Tiff` 2.3.0
  и `Saraff.Tiff.Compression.Ccitt` 2.2.0;
- DjVu → TIFF для одной и нескольких страниц: bilevel/gray/RGB,
  `NONE`/`PACKBITS`/`LZW`/`ADOBE_DEFLATE`/`DEFLATE`, DPI, нормализация
  ориентации, TIFF-теги `PhotometricInterpretation`/`FillOrder`/`PageNumber`;
- TIFF → DjVu: strip-сборка, `FillOrder`, горизонтальный предиктор,
  инверсия `WhiteIsZero`/`BlackIsZero`, ориентация 1/3/6/8 и зеркала при
  явном разрешении, JB2/IW44, bundled `FORM:DJVM`;
- CCITT G4 для bilevel в обоих направлениях через пакет
  `Saraff.Tiff.Compression.Ccitt`, включая многополосные изображения и
  `TiffCodecBlockInfo` для каждого strip'а;
- CCITT RLE/RLEW/G3 для bilevel, включая G3 2D и fill bits;
- сохранение ориентации (`OrientationHandling.Preserve`) в обоих
  направлениях через флаг рендера `ApplyInitialRotation` и
  `DjVuEncodeOptions.Rotation`;
- 16-bit gray/RGB (UINT, downconvert в 8 бит) и palette TIFF
  (1/2/4/8 бит, `ColorMap`);
- tile-based TIFF для чтения и записи (NONE/PackBits/LZW/Deflate,
  bilevel/gray/RGB/palette), включая краевые tile'ы и лимиты;
- `PlanarConfiguration = 2` для чтения и записи RGB; planar tiles и
  planar CMYK/YCbCr пока отклоняются;
- CMYK, YCbCr и RGBA (alpha отбрасывается) для strip-изображений;
- multipage TIFF IFD ↔ bundled `FORM:DJVM`; opt-in indirect-вывод;
- проверка безопасных имён indirect-файлов, лимиты и предварительная
  проверка `INCL` перед открытием indirect-документа;
- streaming-вывод bundled DJVM: `TiffToDjVuConverter.ConvertDocument(Stream,
  Stream)`, `ConvertDocumentToFile`, временные файлы и `MaxTotalBytes`;
  ядро получило `DjVuEncoder.EncodeDocumentToStream`;
- общая политика indirect-путей в ядре: `DjVuReaderOptions.IndirectRoot`,
  `MaxIndirectFiles`, `MaxIndirectBytes`, `AllowReparsePoints` и
  `DjVuIndirectPathPolicy`;
- метаданные и versioned sidecar (`DjVuTiffSidecar`): TIFF-теги
  `DocumentName`/`ImageDescription`/`Artist`/`Software`/`DateTime`,
  DjVu metadata/text/annotations/outline, `WriteSidecar`/`ReadSidecar`,
  `SidecarPath` и `IgnoreInvalidSidecar`;
- тесты round-trip, endianness, геометрии, DPI, инверсии, multipage,
  indirect, path traversal, streaming, sidecar и G4.

Ещё не реализовано: tiles с CCITT/CMYK/YCbCr/RGBA, planar tiles и planar
CMYK/YCbCr/RGBA, alpha composite (сейчас alpha только отбрасывается),
`SampleFormat = INT/IEEEFP`, 16-bit planar запись, JPEG/JPEG2000/JBIG/BigTIFF
(нет соответствующих пакетов/поддержки в `Saraff.Tiff` 2.3.0).
Инфраструктура interop/fuzz/benchmarks и net48-тесты моста
добавлена; остаются непрерывный fuzz, исполненные benchmark-baselines и
interop-прогоны в окружении с внешними инструментами.
Пошаговый план по этим пунктам — в разделе «План по оставшимся работам»
ниже.

Мост использует существующие низкоуровневые API `Saraff.DjVu` и
`Saraff.Tiff`, не дублирует кодеки и не добавляет DjVu-сжатие в
`Saraff.Tiff`.

Связанные документы:

- `docs/djvu-implementation-plan.md` — базовый план `Saraff.DjVu`;
- `Saraff.Tiff.NET/docs/codec-implementation-plan.md` — фазы кодеков TIFF;
- пакет `Saraff.Tiff.Compression.Ccitt` 2.2.0 — CCITT RLE/RLEW, Group 3 и
  Group 4 кодеки для `Saraff.Tiff`.

## Цель

Добавить отдельный GPL-пакет `Saraff.DjVu.Tiff`, который умеет:

1. **DjVu → TIFF:** открыть страницу или документ DjVu, отрендерить страницу
   в сырой растр и записать TIFF через `TiffWriter`.
2. **TIFF → DjVu:** прочитать TIFF через `TiffReader`, собрать из strip'ов
   минимальный растр (bilevel / 8-bit gray / RGB) и закодировать через
   `DjVuEncoder` в JB2 или IW44.
3. **Мультистраничность:** сопоставить TIFF IFD ↔ DjVu `FORM:DJVM` (bundled)
   и indirect-документ; определить правила для `INCL`, общих файлов и защиты
   от path traversal.
4. **Метаданные геометрии:** перенести DPI, ориентацию и инверсию между
   `INFO`/рендером DjVu и тегами TIFF.

## Границы работ

### Входит

- Отдельный проект `src/Saraff.DjVu.Tiff` и пакет `Saraff.DjVu.Tiff`
  (GPL-2.0-or-later), ссылающийся на `Saraff.DjVu` (GPL), `Saraff.Tiff`
  (LGPL-3.0-or-later) и `Saraff.Tiff.Compression.Ccitt` (LGPL-3.0-or-later).
- DjVu → TIFF:
  - bilevel (JB2/mask), 8-bit gray, RGB24;
  - сжатие `NONE`, `PACKBITS`, `LZW`, `ADOBE_DEFLATE`/`DEFLATE` сразу;
  - `CCITTFAX4` через `Saraff.Tiff.Compression.Ccitt` для bilevel;
  - один TIFF IFD на страницу, многстраничный TIFF;
  - теги `ImageWidth`, `ImageLength`, `BitsPerSample`, `Compression`,
    `PhotometricInterpretation`, `StripOffsets`, `Orientation`,
    `SamplesPerPixel`, `RowsPerStrip`, `StripByteCounts`, `XResolution`,
    `YResolution`, `ResolutionUnit`, `FillOrder`, `PlanarConfiguration`,
    `PageNumber`, `NewSubfileType`, `Software`.
- TIFF → DjVu:
  - strip-based TIFF; сборка растра из `StripOffsets`/`StripByteCounts`;
  - `Compression`: `NONE`, `PACKBITS`, `LZW`, `ADOBE_DEFLATE`/`DEFLATE`;
  - `CCITTFAX4` через реестр кодеков `Saraff.Tiff.Compression.Ccitt`;
  - `PhotometricInterpretation`: `WhiteIsZero`, `BlackIsZero`, `RGB`;
  - `BitsPerSample`: 1 и 8; `SamplesPerPixel`: 1 и 3;
  - `FillOrder`, `Predictor = 2`, несколько strip'ов;
  - JB2 для bilevel, IW44 (`EncodePhotoPage`) для gray/RGB;
  - bundled `FORM:DJVM` по умолчанию, indirect — явной опцией.
- Мультистраничность в обоих направлениях.
- Ограничения памяти, страниц, strip'ов, файлов indirect-документа.
- Тесты, golden-файлы, interop-проверки, fuzz, бенчмарки.

### Не входит в первую реализацию

- Tile-based TIFF (`TileOffsets`/`TileByteCounts`) — отдельная фаза после
  strip-пути.
- `PlanarConfiguration = 2` (separate planes) — отдельная фаза; сначала
  поддерживается только `CONTIG`.
- 16/32-bit integer, floating-point, CMYK, YCbCr, alpha/ExtraSamples,
  JPEG/OJPEG/JPEG2000/JBIG, palette (кроме явно оговорённой фазы).
- BigTIFF, EXIF/GPS/ICC как объектные модели; метаданные переносятся только
  выборочно.
- Текст, аннотации, ссылки и outline DjVu в TIFF не переносятся; при
  необходимости позже — sidecar-файл, не теги TIFF.
- Потоковый API для TIFF→DjVu bundled-документа реализован в волне 3.2;
  полный растр одной страницы по-прежнему находится в памяти и
  ограничивается лимитами.
- Управляемый порт DjVu или собственная реализация CCITT; G4 предоставляется
  пакетом `Saraff.Tiff.Compression.Ccitt`.

## Размещение и лицензия

```
Saraff.DjVu.sln
src/
    Saraff.DjVu/                 GPL-2.0-or-later (существует)
    Saraff.DjVu.Tiff/            GPL-2.0-or-later (новый пакет)
        DjVuToTiffConverter.cs
        TiffToDjVuConverter.cs
        DjVuToTiffOptions.cs
        TiffToDjVuOptions.cs
        DjVuTiffEnums.cs
        TiffDjVuCodecs.cs
        TiffDirectoryReader.cs
        TiffPageInfo.cs
        TiffRasterBuilder.cs
        TiffPageWriter.cs
        OrientationTransform.cs
        IndirectPathPolicy.cs
tests/
    Saraff.DjVu.Tiff.Tests/
        Assets/
```

Почему отдельный проект:

- `Saraff.Tiff` — LGPL, `Saraff.DjVu` — GPL; мост обязан быть GPL и не может
  находиться в LGPL-репозитории `Saraff.Tiff`, но может жить в этом
  GPL-репозитории рядом с `Saraff.DjVu`.
- Зависимость от `Saraff.Tiff` — через `PackageReference` на опубликованную
  версию. Для локальной разработки допускается `ProjectReference` на соседний
  репозиторий, но CI и пакет используют `PackageReference`.
- Минимальная версия `Saraff.Tiff` — 2.3.0, `Saraff.Tiff.Compression.Ccitt` —
  2.2.0. G4-кодеки регистрируются в реестре по умолчанию через
  `TiffDjVuCodecs.CreateRegistry()`; тесты G4 выполняются без skip.

## Архитектура

### Слои

1. **TIFF metadata reader** (`TiffDirectoryReader`) — читает теги IFD через
   `TiffReader`, сохраняет значения в `TiffPageInfo`, отдельно читает
   `StripOffsets` как `TiffHandle`.
2. **TIFF strip reader / raster builder** (`TiffRasterBuilder`) —
   вычисляет раскладку strip'ов, строит `TiffCodecContext` с
   `TiffCodecBlockInfo`, вызывает
   `TiffReader.ReadData(handle, count, compression, context)` и собирает
   строки в `DjVuBitmap` одного из форматов `BilevelMsb`, `Grey8`, `Rgb24`;
   нормализует `FillOrder`, `PhotometricInterpretation`, `Orientation`,
   инверсию.
4. **TIFF page writer** (`TiffPageWriter`) — режет `DjVuBitmap` на strip'ы,
   кодирует через `TiffWriter.WriteData`, формирует `ITag` и пишет IFD.
5. **DjVu page encoder** — использует `DjVuEncoder.EncodePage` (JB2) и
   `DjVuEncoder.EncodePhotoPage` (IW44); multipage — `EncodeDocument` или
   `EncodeIndirectDocument`.
6. **Path policy** (`IndirectPathPolicy`) — проверка `INCL`/`DIRM` имён и
   путей, общая для чтения и записи indirect-документов.
7. **Codec registry** (`TiffDjVuCodecs`) — создаёт
   `TiffCodecRegistry` со встроенными кодеками TIFF и регистрирует
   `Saraff.Tiff.Compression.Ccitt` (RLE/RLEW, G3, G4).

Никакого `System.Drawing`; только сырые буферы и `byte[]`/`Stream`.

### Канонический растр моста

Внутри моста используется один набор соглашений, чтобы не путать полярность
и ориентацию:

- строки — сверху вниз;
- bilevel — `DjVuPixelFormat.BilevelMsb`, бит `1` = чёрный (совместимо с
  JB2/`GBitmap` DjVuLibre);
- gray — `Grey8`, `0` = чёрный, `255` = белый;
- color — `Rgb24`, порядок байтов R, G, B;
- `IsInverted` — свойство модели моста, а не поле DjVu `INFO`: в DjVu нет
  отдельного флага инверсии. Инверсия материализуется в TIFF через
  `PhotometricInterpretation`, а при чтении TIFF нормализуется в канонический
  растр до вызова `DjVuEncoder`.

## Публичный API (эскиз)

```csharp
namespace Saraff.DjVu.Tiff;

public sealed class DjVuToTiffConverter {

    public DjVuToTiffConverter(DjVuToTiffOptions? options = null);

    public void ConvertPage(
        DjVuDocument document,
        int pageIndex,
        Stream output,
        DjVuToTiffOptions? options = null);

    public void ConvertDocument(
        DjVuDocument document,
        Stream output,
        DjVuToTiffOptions? options = null);

    public void ConvertFile(
        string djvuPath,
        Stream output,
        DjVuToTiffOptions? options = null);
}

public sealed class TiffToDjVuConverter {

    public TiffToDjVuConverter(TiffToDjVuOptions? options = null);

    public byte[] ConvertPage(
        Stream tiff,
        int pageIndex,
        DjVuEncodeOptions? encodeOptions = null);

    public byte[] ConvertDocument(
        Stream tiff,
        DjVuEncodeOptions? encodeOptions = null);

    public DjVuIndirectDocumentResult ConvertDocument(
        string outputDirectory,
        string documentName,
        Stream tiff,
        DjVuEncodeOptions? encodeOptions = null);
}
```

`ConvertPage`/`ConvertDocument` для TIFF→DjVu читают поток с текущей позиции;
`BaseOffset` пробрасывается через `TiffReaderOptions`. Входной поток TIFF
должен быть readable и seekable (`TiffReader`), целевой поток TIFF —
writable и seekable (`TiffWriter`). Для
indirect-документа нужен путь к индексному файлу: `DjVuDocument.Open(Stream)`
не разрешает `INCL`, поэтому `DjVuToTiffConverter.ConvertFile` — основной
путь для indirect; потоковый вариант должен явно отклонять indirect с
понятным исключением.

### Опции

```csharp
public sealed class DjVuToTiffOptions {
    public TiffCompression Compression { get; set; } = TiffCompression.ADOBE_DEFLATE;
    public DjVuTiffPixelFormat PixelFormat { get; set; } = DjVuTiffPixelFormat.Auto;
    public DjVuRenderMode RenderMode { get; set; } = DjVuRenderMode.Color;
    public int Dpi { get; set; }                 // 0 = из страницы DjVu
    public DjVuOrientationHandling OrientationHandling { get; set; }
        = DjVuOrientationHandling.Normalize;
    public bool Predictor { get; set; } = true;  // только LZW/Deflate, 8-bit
    public uint RowsPerStrip { get; set; }       // 0 = авто
    public TiffOutputLayout Layout { get; set; } = TiffOutputLayout.Strips;
    public uint TileWidth { get; set; } = 256;
    public uint TileLength { get; set; } = 256;
    public TiffPlanarConfig PlanarConfiguration { get; set; } = TiffPlanarConfig.CONTIG;
    public long MaxStripBytes { get; set; } = 64L * 1024 * 1024;
    public long MaxPixels { get; set; } = 100_000_000;
    public bool BigEndian { get; set; }
    public bool WritePageNumber { get; set; } = true;
    public int MaxPages { get; set; } = 1_000_000;
    public int MaxIndirectFiles { get; set; } = 10_000;
    public long MaxIndirectBytes { get; set; } = 1L << 30;
    public string? IndirectRoot { get; set; }
    public bool AllowReparsePoints { get; set; }
    public bool WriteSidecar { get; set; }
    public string? SidecarPath { get; set; }
    public bool SidecarIndented { get; set; } = true;
    public long MaxPageBytes { get; set; } = 256L * 1024 * 1024;
    public TiffCodecRegistry Codecs { get; set; } = TiffDjVuCodecs.CreateRegistry();
}

public sealed class TiffToDjVuOptions {
    public int DpiFallback { get; set; } = 300;
    public TiffDpiSelection DpiSelection { get; set; } = TiffDpiSelection.Max;
    public int DpiOverride { get; set; }         // 0 = из TIFF
    public BilevelInversionMode InvertBilevel { get; set; } = BilevelInversionMode.Auto;
    public DjVuOrientationHandling OrientationHandling { get; set; } = DjVuOrientationHandling.Normalize;
    public bool AllowSeparatePlanes { get; set; }
    public bool AllowTiles { get; set; } = true;
    public bool AllowMirror { get; set; }
    public bool IncludeReducedImages { get; set; }
    public int MaxSubIfdDepth { get; set; } = 8;
    public int MaxPages { get; set; } = 1_000_000;
    public int MaxStripsPerPage { get; set; } = 1_000_000;
    public int MaxTilesPerPage { get; set; } = 1_000_000;
    public string? TempDirectory { get; set; }
    public long MaxTotalBytes { get; set; }
    public bool ReadSidecar { get; set; }
    public string? SidecarPath { get; set; }
    public bool IgnoreInvalidSidecar { get; set; }
    public int MaxTagsPerPage { get; set; } = 4096;
    public long MaxPixels { get; set; } = 100_000_000;
    public long MaxPageBytes { get; set; } = 256L * 1024 * 1024;
    public TiffCodecRegistry Codecs { get; set; } = TiffDjVuCodecs.CreateRegistry();
}
```

Перечисления `DjVuTiffPixelFormat` (`Auto`, `Bilevel`, `Grey8`, `Rgb24`),
`TiffDpiSelection` (`X`, `Y`, `Average`, `Max`, `Min`),
`BilevelInversionMode` (`Auto`, `Force`, `Never`) и
`DjVuOrientationHandling` (`Normalize`, `Preserve`) добавляются в проект
моста.

## DjVu → TIFF

### Конвейер

1. Открыть `DjVuDocument` (для indirect — только по пути).
2. Для каждой страницы получить `DjVuPageInfo` и `DjVuPageType`.
3. Определить режим рендера и формат:
   - `Bitonal` → `MaskOnly`/`Black`, `BilevelMsb`;
   - `Photo`/`Compound` → `Color`, `Rgb24` (или `Grey8`, если задано);
   - явный `DjVuRenderMode`/`PixelFormat` имеет приоритет.
4. Вызвать `document.RenderPage(index, renderOptions)`.
5. Нормализовать растр:
   - bilevel: проверить полярность (1 = чёрный), при необходимости
     инвертировать;
   - gray/RGB: ничего не инвертировать;
   - ориентация: по умолчанию `OrientationHandling = Normalize`, рендер
     уже учитывает начальный поворот DjVu; на выходе `Orientation = TOPLEFT`.
6. Записать TIFF через `TiffPageWriter`.

### DPI

- `DjVuPageInfo.Dpi` (25..6000, иначе 300) → `XResolution` и `YResolution`
  как `TiffRational(dpi, 1)`, `ResolutionUnit = INCH`.
- При `DjVuToTiffOptions.Dpi > 0` — рендер с этим DPI и запись этого DPI.
- `XResolution`/`YResolution` всегда одинаковые: у DjVu одно значение DPI.
- `DjVuBitmap.Dpi`, возвращённый `RenderPage`, — источник истины для
  записанных тегов.

### Ориентация

`DjVuPageInfo.Rotation` — это начальная ориентация страницы. Важно:
`ddjvu_page_get_initial_rotation`/`PageSetRotation` используют **поворот
против часовой стрелки** (`DDJVU_ROTATE_90` = 90° CCW), а флаги `INFO`
`6`/`2`/`5` соответствуют 90° CCW / 180° / 270° CCW (см. `DjVuInfo.h`).

Режимы:

- **Normalize (по умолчанию).** Рендер `Rotation = None` использует
  начальный поворот страницы, пиксели уже ориентированы для просмотра;
  TIFF пишется с `Orientation = TOPLEFT (1)`. Это рекомендуемый режим,
  он не требует обратных преобразований и лучше всего проверяется
  побайтовым сравнением.
- **Preserve.** Чтобы сохранить поворот метаданными, нужно отключить
  начальный поворот при рендере (новый флаг рендеринга, например
  `UseInitialRotation = false`, который выставляет `PageSetRotation(0)`) и
  записать `Orientation` по таблице:

| DjVu `INFO` orientation | Визуальный поворот | TIFF `Orientation` |
|---|---|---|
| 0 | 0° | 1 (`TOPLEFT`) |
| 1 (флаги `6`) | 90° CCW | 8 (`LEFTBOT`) |
| 2 (флаги `2`) | 180° | 3 (`BOTRIGHT`) |
| 3 (флаги `5`) | 270° CCW (= 90° CW) | 6 (`RIGHTTOP`) |

`Preserve` вводится отдельной фазой; до этого допускается только
`OrientationHandling = Normalize`, а `Preserve` отвергается
`NotSupportedException`.

### Инверсия

- DjVu хранит bilevel без отдельного флага инверсии; канонический JB2/GBitmap
  использует `1` = чёрный.
- После рендера `MaskOnly` проверить полярность на известных тестовых
  страницах; при необходимости инвертировать биты, чтобы `1` = чёрный.
- В TIFF bilevel писать `PhotometricInterpretation = WhiteIsZero (0)`:
  `0` = белый, `1` = чёрный. Это делает `IsInverted = false` в выходном
  TIFF и не требует нестандартных тегов.
- Для gray по умолчанию писать `BlackIsZero (1)` (`0` = чёрный), для RGB —
  `RGB (2)`.

### Сводка тегов геометрии

| Параметр | Источник при DjVu → TIFF | Тег TIFF | Правило |
|---|---|---|---|
| DPI | `DjVuPageInfo.Dpi` или `DjVuToTiffOptions.Dpi` | `XResolution`, `YResolution`, `ResolutionUnit` | `TiffRational(dpi, 1)`, `INCH`; clamp 25..6000 |
| Поворот | `DjVuPageInfo.Rotation` | `Orientation` | по умолчанию нормализовать пиксели и писать `1`; `Preserve` — таблица выше |
| Инверсия bilevel | канонический JB2 (1 = чёрный) | `PhotometricInterpretation` | `WhiteIsZero` (0 = белый, 1 = чёрный), `IsInverted = false` |
| Инверсия gray | канонический `Grey8` (0 = чёрный) | `PhotometricInterpretation` | `BlackIsZero`; `WhiteIsZero` при чтении инвертируется |
| Битовая упаковка | `DjVuBitmap.BilevelMsb` | `FillOrder` | `MSB2LSB` (1) |
| Прозрачность/alpha | нет | `ExtraSamples` | не пишется; RGB без alpha |

Обратное направление (TIFF → DjVu) использует те же правила в обратную
сторону: `XResolution`/`YResolution`/`ResolutionUnit` → DPI; `Orientation` →
нормализация пикселей (или отказ для зеркал); `PhotometricInterpretation` →
`IsInverted` и канонический растр.

### Запись strip'ов

- `RowsPerStrip = 0` — один strip на страницу, если размер не превышает
  `MaxStripBytes`; иначе `ceil(MaxStripBytes / rowBytes)` строк.
- Для каждого strip'а:
  - `NONE` — `writer.WriteData(bytes)`;
  - `LZW`/`DEFLATE` — `writer.WriteData(bytes, compression, context)`, где
    `context` содержит `Predictor`, `ImageWidth`, `BitsPerSample`,
    `SamplesPerPixel`, `PlanarConfiguration`;
  - `CCITTFAX4` — только bilevel, через `Saraff.Tiff.Compression.Ccitt`
    (см. ниже).
- `StripOffsets` — `Tag<TiffHandle>` с handles, `StripByteCounts` —
  `Tag<uint>`; handles должны оставаться открытыми до вызова
  `WriteImageFileDirectory`.
- `FillOrder = MSB2LSB` (1); неиспользуемые биты последнего байта строки
  заполняются `0` (белый при `WhiteIsZero`).
- `PlanarConfiguration = CONTIG`; `SamplesPerPixel = 1` для bilevel/gray,
  `3` для RGB.

### CCITT G4

- Источник кодека — пакет `Saraff.Tiff.Compression.Ccitt` 2.2.0. Мост
  ссылается на `Saraff.Tiff` 2.3.0 и на пакет Ccitt.
- По умолчанию `DjVuToTiffOptions.Codecs` и `TiffToDjVuOptions.Codecs`
  создаются через `TiffDjVuCodecs.CreateRegistry()`, который добавляет
  встроенные кодеки TIFF и вызывает `CcittCodecs.Register`. Если вызывающий
  код передаёт собственный `TiffCodecRegistry`, он должен зарегистрировать
  Ccitt-кодеки самостоятельно.
- **Чтение G4:** `TiffReader.ReadData(..., TiffCompression.CCITTFAX4,
  context)`. Контекст каждого strip'а содержит
  `TiffCodecBlockInfo(rowsInStrip, stripIndex)`; это обязательно для
  многополосных изображений. `RowsInStrip` последнего strip'а может быть
  меньше `RowsPerStrip`.
- **Запись G4:** `TiffWriter.WriteData(data, TiffCompression.CCITTFAX4,
  context)`. Контекст также создаётся на каждый strip с актуальным
  `TiffCodecBlockInfo`.
- Параметры G4: `BitsPerSample = 1`, `SamplesPerPixel = 1`,
  `FillOrder = MSB2LSB`, `T6Options = 0`,
  `PhotometricInterpretation = WhiteIsZero`, без `Predictor`.
- Ccitt-кодек возвращает декодированные строки, упакованные по `FillOrder`,
  с выравниванием каждой строки на байт. Мост нормализует `LSB2MSB` в
  канонический `BilevelMsb` и учитывает только `ImageWidth` бит строки.
- G4 поддерживается только для bilevel. Ширина ограничена кодеком
  (`1 048 576` пикселей); для DjVu-страниц действует более строгий лимит
  `65535`.
- G4 не становится значением по умолчанию: по умолчанию для bilevel
  остаётся `LZW`/`ADOBE_DEFLATE`, а G4 выбирается явно через
  `DjVuToTiffOptions.Compression = TiffCompression.CCITTFAX4`.

## TIFF → DjVu

### Чтение IFD и strip'ов

`TiffReader` — forward-only и требует строгого порядка вызовов. Для каждого
IFD:

1. `ReadImageFileDirectory()` — получить число тегов; проверить
   `MaxTagsPerPage`.
2. Цикл `ReadTag()`; для каждого тега прочитать **все** значения
   `ReadValue()` (или `ReadHandle()` для offset-тегов). Для `StripOffsets`
   вызывать `ReadHandle()` столько раз, сколько значений, и сохранить
   handles.
3. Построить `TiffPageInfo`:
   - `ImageWidth`, `ImageLength`, `BitsPerSample[]`, `SamplesPerPixel`,
     `Compression`, `PhotometricInterpretation`, `FillOrder`,
     `PlanarConfiguration`, `Predictor`, `RowsPerStrip`,
     `StripOffsets`, `StripByteCounts`, `Orientation`,
     `XResolution`, `YResolution`, `ResolutionUnit`, `NewSubfileType`,
     `SubfileType`, `PageNumber`.
4. Проверить поддерживаемую комбинацию; иначе `NotSupportedException` с
   перечислением неподдерживаемых тегов/значений.
5. Собрать `TiffCodecContext` из тегов (включая `Predictor`, `ImageWidth`,
   `BitsPerSample`, `SamplesPerPixel`, `PlanarConfiguration`,
   `MaxDecodedBytes` из `TiffReaderOptions` и
   `TiffCodecBlockInfo(rowsInStrip, stripIndex)`); вызвать
   `ReadData(handle, byteCount, compression, context)` для каждого strip'а.
6. Собрать растр и нормализовать его.

`StripOffsets`/`StripByteCounts` должны иметь одинаковое число элементов.
`RowsPerStrip` по умолчанию — вся высота изображения. Число strip'ов:
`ceil(ImageLength / RowsPerStrip)`; проверить `MaxStripsPerPage` и
переполнения.

Для `PlanarConfiguration = SEPARATE` сначала требуется отдельная фаза:
- число strip'ов = `stripsPerPlane * samplesPerPixel`;
- каждый plane собирается отдельно, затем объединяется в RGB/gray;
- до реализации — явный отказ.

Для tile-based TIFF — явный отказ до отдельной фазы.

### Сборка растра

- Bilevel:
  - строка занимает `(width + 7) / 8` байт;
  - `FillOrder = MSB2LSB` — как есть; `LSB2MSB` — reverse bits в каждом
    байте;
  - копировать только `width` бит, не затягивая padding последнего байта;
  - `WhiteIsZero` → `IsInverted = false`; `BlackIsZero` → `IsInverted = true`
    и инвертировать биты (XOR с маской ширины) перед JB2;
  - `IsInverted` — свойство `TiffPageInfo`/`DjVuTiffMetadata`; в DjVu не
    пишется.
- 8-bit gray:
  - `WhiteIsZero` → инвертировать значения (`255 - v`), `BlackIsZero` — как
    есть; на выходе `Grey8` с `0` = чёрный;
  - `BitsPerSample` должно быть `8`; 4-bit/16-bit — отдельная фаза.
- RGB:
  - `PlanarConfiguration = CONTIG`, `BitsPerSample = [8,8,8]`,
    `SamplesPerPixel = 3`; копировать строки как `Rgb24`;
  - `PhotometricInterpretation = RGB`; alpha/4-й сэмпл — отказ.
- Последний strip может быть короче `RowsPerStrip`; ожидаемый размер
  последнего strip'а считается по оставшимся строкам.
- Проверять точный размер декодированных данных; лишние/недостающие байты —
  `TiffFormatException` (опция `LenientStripPadding` не вводится в первой
  версии).

### DPI

- `XResolution`/`YResolution` — `TiffRational`; `ResolutionUnit`:
  - `INCH` (2) — как есть;
  - `CENTIMETER` (3) — умножить на 2.54;
  - `NONE` (1) — использовать `DpiFallback`.
- `DpiSelection` (по умолчанию `Max`) выбирает значение из X/Y; результат
  округляется; исходный диапазон DjVu `INFO` — 25..6000, окончательный
  clamp выполняется по выбранному кодировщику (см. ниже).
- `DpiOverride > 0` имеет приоритет.
- Если тегов нет — `DpiFallback` (300).
- Учитывать ограничения кодировщиков `Saraff.DjVu`: JB2 принимает DPI
  25..1200, IW44 — 25..6000. Мост зажимает DPI в допустимый диапазон
  выбранного кодировщика; при `DpiOverride` вне диапазона — ошибка, а не
  тихое изменение, если пользователь задал значение явно.

### Ориентация

- По умолчанию `NormalizeOrientation = true`: применить преобразование
  TIFF `Orientation` к пикселям, чтобы получить top-left, и кодировать DjVu
  с `DjVuRotation.None`.
- Поддерживаемые значения:
  - 1 — без изменений;
  - 3 — поворот 180°;
  - 6 — поворот 90° CW;
  - 8 — поворот 90° CCW;
  - 2, 4, 5, 7 — требуют зеркалирования; в первой версии либо применить
    зеркало к пикселям (если включено `AllowMirror`), либо
    `NotSupportedException`.
- `PreserveOrientation` для TIFF→DjVu не вводится: DjVu `INFO` умеет только
  поворот, но не зеркало; надёжнее нормализовать пиксели.
- Bilevel-преобразование выполнять по битам, а не по байтам, иначе
  теряются границы пикселей.

### Кодирование

- Перед кодированием проверить, что `ImageWidth` и `ImageLength` не
  превышают 65535 (`INFO` DjVu хранит размеры в 16 бит), а число пикселей
  не превышает `MaxPixels`. Уменьшение/масштабирование больших страниц не
  входит в первую версию: это явная ошибка с понятным сообщением.
- Bilevel → `encoder.EncodePage(bitmap, encodeOptions)` (JB2).
  `DjVuEncodeOptions.Dpi` = вычисленный DPI; `Lossless = true` по умолчанию.
- Gray/RGB → `encoder.EncodePhotoPage(bitmap, encodeOptions)` (IW44,
  `BG44`). `Quality`/`LossLevel` — из `DjVuEncodeOptions`.
- Palette TIFF (`PhotometricInterpretation = Palette`) — отдельная фаза:
  прочитать `ColorMap`, развернуть в RGB и кодировать как photo/palette;
  в первой версии — `NotSupportedException`.
- Compound-страницы из TIFF не синтезируются: у TIFF нет готовых слоёв
  mask/background/foreground. Опция `EncodeCompoundPage` остаётся API
  `Saraff.DjVu`, но мост её не использует.

## Мультистраничность

### TIFF → DjVu

- По умолчанию перебираются только top-level IFD; `IncludeReducedImages`
  обходит `SubIFD` через `TiffReader.ReadImageFileDirectoryAt`.
- По умолчанию пропускаются IFD с `NewSubfileType & (REDUCEDIMAGE | MASK)`
  и `SubfileType = REDUCEDIMAGE`; `IncludeReducedImages` включает их явно.
- Одна страница → одиночный `FORM:DJVU` (`EncodeDocument` возвращает
  исходную страницу при count = 1).
- Несколько страниц → bundled `FORM:DJVM` (`EncodeDocument`).
- Indirect — только явный вызов `ConvertDocument(directory, documentName,
  ...)`, который использует `EncodeIndirectDocument`. Это создаёт
  sidecar-файлы страниц; никакого автоматического indirect по умолчанию.
- Порядок страниц = порядок IFD; `PageNumber` TIFF не влияет на порядок,
  но может переноситься в метаданные/будущий outline.
- Пустые/битые страницы: по умолчанию ошибка; `SkipBrokenPages` — только
  для диагностического режима (не входит в первую версию).

### DjVu → TIFF

- `SinglePage` → один IFD.
- `Bundled`/`Indirect` → по одному IFD на страницу в порядке
  `DjVuDocument.OpenPage`.
- Для каждой страницы писать `NewSubfileType = PAGE` и, если включено,
  `PageNumber = (index + 1, pageCount)`.
- `ImageDescription`/`DocumentName`/`Software` — по возможности из
  метаданных DjVu; текст, аннотации и outline не переносятся.
- Indirect-страницы разрешаются через `DjVuDocument`/DjVuLibre; `INCL`
  «разворачивается» в обычные пиксели TIFF. Сам `INCL` в TIFF не
  переносится.
- Ошибка одной страницы по умолчанию прерывает весь документ; частичный
  TIFF не публикуется (писать во временный поток/файл и заменять только
  после успеха).

## INCL, indirect и path traversal

### Правила

- `INCL` и indirect-документы разрешены только при открытии по файловому
  пути; `DjVuDocument.Open(Stream)` для indirect уже отклоняется.
- Базовая директория — каталог индексного файла. Все компоненты
  (`DIRM`, страницы, shared annotation/dictionary) обязаны находиться
  внутри неё.
- Имена компонентов из `DIRM`/`INCL` проверяются до открытия:
  - запрещены пустые имена, `.`/`..`;
  - запрещены абсолютные пути, корневые и UNC-пути;
  - запрещены разделители каталогов (`/`, `\`) внутри имени;
  - запрещены `:` (ADS/диск) и зарезервированные имена Windows
    (`CON`, `PRN`, `AUX`, `NUL`, `COM1`..`COM9`, `LPT1`..`LPT9`);
  - запрещены имена, начинающиеся с пробела/точки в недопустимых позициях;
  - канонический `Path.GetFullPath(Path.Combine(baseDir, name))` должен
    начинаться с `baseDir + separator` (сравнение
    `OrdinalIgnoreCase` на Windows, `Ordinal` на Unix).
- Символические ссылки/reparse points: по умолчанию отвергать, если
  целевой путь выходит за базовую директорию; проверять атрибуты файла
  перед открытием. Для Windows при доступности использовать
  `GetFinalPathNameByHandle`; для `netstandard2.0` — консервативная
  проверка канонического пути и `FileAttributes.ReparsePoint`.
- Лимиты:
  - `MaxIndirectFiles` (число компонентов);
  - `MaxIndirectBytes` (суммарный размер);
  - `MaxPages`;
  - `MaxDocumentBytes`/`MaxChunkBytes` (уже есть в `DjVuReaderOptions`);
  - таймаут нативного открытия/рендера (`NativeTimeout`).
- В `Saraff.DjVu` добавить `DjVuReaderOptions.MaxIndirectFiles`,
  `MaxIndirectBytes` и `IndirectRoot` (или эквивалент), чтобы политика
  была общей, а не только в мосту. Мост использует эти опции и не
  дублирует нативную логику `INCL`.
- Для записи indirect (`EncodeIndirectDocument`) явно проверять
  `documentName` (уже есть `IsIndirectFileName`) и выходной каталог;
  не перезаписывать существующие файлы без опции; использовать staging
  и атомарную публикацию, уже реализованную в `Saraff.DjVu`.

### Потери при конвертации

- `INCL`, `Djbz` (shared dictionary), внешние shared `FORM:DJVI`,
  аннотации и метаданные DjVu не имеют прямого аналога в TIFF.
  При DjVu→TIFF они либо разворачиваются в пиксели (страницы), либо
  теряются (shared/annotation/outline/text).
- При TIFF→DjVu не генерировать `INCL` и shared-файлы, если это не
  запрошенный indirect-режим; входной TIFF не может ссылаться на внешние
  файлы, поэтому path traversal для TIFF→DjVu касается только выходного
  каталога indirect.

## Ошибки и лимиты

- Повреждённый TIFF — `TiffFormatException` (из `Saraff.Tiff`).
- Повреждённый DjVu — `DjVuFormatException`.
- Неподдерживаемая комбинация (tile, planar separate, 16-bit, CMYK,
  JPEG, palette) — `NotSupportedException` с перечнем неподдерживаемых
  тегов/значений.
- Отсутствует backend/кодек (включая G4 в пользовательском
  `TiffCodecRegistry`) — `DjVuBackendUnavailableException` или
  `NotSupportedException` с инструкцией зарегистрировать
  `Saraff.Tiff.Compression.Ccitt`.
- Лимиты:
  - `TiffReaderOptions.MaxValueBytes`, `MaxDecodedBytes`, `MaxPages`;
  - `MaxTagsPerPage`, `MaxStripsPerPage`, `MaxPixels`;
  - `MaxStripBytes`, `MaxPageBytes`;
  - `DjVuReaderOptions.MaxDocumentBytes`, `MaxChunkBytes`, `MaxPages`,
    `NativeTimeout`, новые `MaxIndirectFiles`/`MaxIndirectBytes`;
  - `DjVuRenderOptions.MaxPixels`, `DjVuEncodeOptions.MaxPixels`.
- Все произведения `width * height * bytesPerPixel` и `stripCount *
  rowBytes` считать в `long` с проверкой переполнения до аллокаций.
- Отмена: `CancellationToken` из `DjVuEncodeOptions`/`DjVuRenderOptions`
  и `TiffToDjVuOptions`; при записи во временный поток/файл удалять
  частичный результат.

## Тестовая стратегия

### Unit

- Разбор тегов и построение `TiffPageInfo`.
- `StripOffsets`/`StripByteCounts` с несколькими strip'ами.
- `FillOrder` MSB/LSB, padding последнего байта.
- `PhotometricInterpretation` bilevel/gray и `IsInverted`.
- TIFF `Orientation` 1/3/6/8 и зеркальные значения.
- DPI: INCH/CENTIMETER/NONE, X≠Y, округление и clamp.
- `RowsPerStrip`, последний неполный strip, переполнения.
- G4: round-trip одного strip'а и нескольких strip'ов, последний неполный
  strip, `TiffCodecBlockInfo`, `FillOrder` MSB/LSB, отсутствие
  зарегистрированного кодека → понятная ошибка.

### Golden / interop

- TIFF, созданные LibTIFF/ImageMagick:
  - bilevel `WhiteIsZero` и `BlackIsZero`;
  - 8-bit gray, RGB, несколько strip'ов;
  - `NONE`, `PACKBITS`, `LZW`, `ADOBE_DEFLATE`, `DEFLATE`, `CCITTFAX4`;
  - `Predictor = 2`;
  - `ResolutionUnit` INCH/CENTIMETER, XResolution/YResolution;
  - `Orientation` 1/3/6/8;
  - multipage TIFF.
- DjVu, созданные `cjb2`/`c44`/`cpaldjvu`/`djvm`/DjVuLibre:
  - bitonal, photo, compound;
  - bundled, indirect, `INCL`;
  - страницы с разным DPI и `INFO` orientation.
- DjVu→TIFF: прочитать результат через LibTIFF/GDI+/ImageMagick,
  сравнить пиксели и теги; для bilevel — побитово.
- TIFF→DjVu: открыть результат через `ddjvu`/`djvudump`; lossless
  bilevel — побитовый round-trip; photo — PSNR/SSIM.

### Round-trip

- TIFF bilevel (NONE/LZW/Deflate/G4) → DjVu JB2 → TIFF: побитовое
  совпадение (с учётом нормализации orientation/inversion).
- TIFF gray/RGB → DjVu IW44 → TIFF: метрики качества и проверка DPI.
- Multi-IFD TIFF → bundled DJVM → multi-IFD TIFF: число страниц, порядок,
  размеры, DPI.
- Bundled/indirect DjVu → TIFF → bundled DjVu: число страниц и порядок;
  содержимое — с потерями для photo.

### Security / fuzz

- Мутированные TIFF: огромные `ImageWidth`/`ImageLength`, число strip'ов,
  несоответствие `StripByteCounts`, переполнения, вложенные/циклические IFD
  (последнее уже контролирует `Saraff.Tiff`).
- Мутированные DjVu/`DIRM`/`INCL`: path traversal (`../`, абсолютные пути,
  UNC, `:`), symlink/reparse, слишком много файлов, слишком большие файлы.
- Fuzz не должен давать ничего, кроме `TiffFormatException`,
  `DjVuFormatException`, `NotSupportedException` или лимитных исключений;
  без зависаний и OOM.

### TFM/OS

- `netstandard2.0` через net48 (Windows) и net10 (Windows/Linux);
  `net48` — только Windows; `net10.0` — Windows/Linux.
- Без `System.Drawing`; тесты с GDI+ — только опциональный interop на
  Windows, вне основного пакета.
- Linux: регистрозависимые пути, `Path.DirectorySeparatorChar`, отсутствие
  Windows-зарезервированных имён (но проверка должна быть
  кроссплатформенной для переносимых документов).

## Фазы

### Фаза 0. Каркас и общая модель

1. Создать `src/Saraff.DjVu.Tiff`, тестовый проект, `PackageReference` на
   `Saraff.Tiff`, GPL-заголовки и `PackageLicenseExpression`.
2. Добавить `TiffPageInfo`, `DjVuTiffMetadata`, перечисления опций,
   `IndirectPathPolicy` (пока без изменения ядра DjVu).
3. Подготовить `tests/Assets` с маленькими TIFF/DjVu разных типов.
4. Настроить CI: сборка и тесты на Windows/Linux, проверка отсутствия
   `System.Drawing`.

Критерий: решение собирается, пакет ставится в чистое приложение,
лицензионные метаданные корректны.

### Фаза 1. DjVu → TIFF, одна страница

1. Рендер `DjVuPage` в `DjVuBitmap`.
2. `TiffPageWriter`: NONE/LZW/Deflate, bilevel/gray/RGB, один или несколько
   strip'ов.
3. DPI: `XResolution`/`YResolution`/`ResolutionUnit`.
4. Orientation: нормализованный режим, `Orientation = 1`.
5. Инверсия bilevel: канонизация и `WhiteIsZero`.
6. Тесты: пиксели и теги читаются LibTIFF/GDI+; bitonal round-trip
   побитово.

Критерий: одна страница любого поддерживаемого типа конвертируется,
TIFF открывается независимым инструментом, DPI/размеры совпадают.

### Фаза 2. TIFF → DjVu, одна страница

1. `TiffDirectoryReader` + `TiffStripReader`: NONE/PackBits/LZW/Deflate.
2. `TiffRasterBuilder`: bilevel/gray/RGB, FillOrder, Predictor, несколько
   strip'ов.
3. DPI и Orientation (1/3/6/8), `IsInverted`.
4. Кодирование: `EncodePage` (JB2) и `EncodePhotoPage` (IW44).
5. Тесты: golden TIFF → DjVu → `ddjvu`; lossless bilevel.

Критерий: одна страница TIFF конвертируется в корректный DjVu; lossless
bilevel round-trip побитовый; DPI/ориентация сохраняются.

### Фаза 3. Мультистраничность TIFF ↔ bundled DJVM

1. Перебор top-level IFD, пропуск reduced/mask.
2. TIFF → `EncodeDocument` (bundled).
3. DjVu bundled → multi-IFD TIFF, `PageNumber`, `NewSubfileType = PAGE`.
4. Порядок страниц, частичная ошибка, staging.
5. Тесты: 1/2/N страниц в обоих направлениях.

Критерий: число и порядок страниц совпадают; TIFF и DJVM открываются
независимыми инструментами.

### Фаза 4. Indirect, INCL и path traversal

1. Добавить в `Saraff.DjVu` лимиты `MaxIndirectFiles`/`MaxIndirectBytes`
   и общую политику `IndirectRoot`, если их ещё нет.
2. `IndirectPathPolicy`: проверки имён, канонических путей, reparse points,
   лимитов.
3. DjVu indirect/`INCL` → TIFF: разворачивание страниц, отказ при
   небезопасных путях.
4. TIFF → indirect DJVM: явный `ConvertDocument(directory, ...)`,
   безопасные имена, staging, отказ от перезаписи.
5. Тесты path traversal и лимитов.

Критерий: indirect-документ читается и конвертируется только в пределах
базовой директории; небезопасные `INCL`/`DIRM` отвергаются до открытия
файлов; число и размеры компонентов ограничены.

### Фаза 5. CCITT G4 и расширения

1. Подключить `Saraff.Tiff` 2.3.0 и `Saraff.Tiff.Compression.Ccitt` 2.2.0;
   зарегистрировать кодеки в `TiffDjVuCodecs.CreateRegistry()`.
2. Включить `TiffCompression.CCITTFAX4` для чтения и записи bilevel;
   передавать `TiffCodecBlockInfo` для каждого strip'а.
3. Проверить `FillOrder`/bit order, последний неполный strip и многополосные
   изображения.
4. Опционально: tile-based TIFF, `PlanarConfiguration = 2`, 16-bit gray,
   palette, `AllowMirror`.
5. Тесты G4: round-trip, многополосные изображения, повреждённые потоки.

Критерий: G4-файлы декодируются и кодируются в обоих направлениях; все
остальные режимы не регрессируют.

### Фаза 6. Документация, бенчмарки, упаковка

1. README/CHANGELOG, примеры, описание потерь (текст/аннотации/outline).
2. Бенчмарки: 1 MP/8 MP, bilevel/gray/RGB, NONE/LZW/Deflate, multipage.
3. CI-матрица, `dotnet pack`, проверка потребления из net48/net10.
4. Финальная проверка лицензий GPL/LGPL и source offer.

Критерий: пакет ставится и работает на Windows/Linux; документация
соответствует фактическому набору функций; CI зелёный.

## Риски

1. **Полярность bilevel.** DjVu/GBitmap и TIFF используют разные
   photometric-соглашения; ошибка даёт инвертированное изображение.
   Смягчение: канонический `1 = black`, golden-тесты WhiteIsZero/
   BlackIsZero, побитовый round-trip.
2. **Ориентация.** DjVu использует CCW, имена `DjVuRotation` могут
   вводить в заблуждение, а `ddjvu` автоматически применяет начальный
   поворот. Смягчение: таблица соответствий, тесты 1/3/6/8, явный
   `OrientationHandling.Normalize` по умолчанию.
3. **G4 и многополосность.** Кодеку нужен `TiffCodecBlockInfo` с числом
   строк текущего strip'а; без него многополосные изображения
   отклоняются. Смягчение: контекст создаётся на каждый strip, тесты
   последнего неполного strip'а и `RowsPerStrip = 0`/`3`.
4. **Низкоуровневый TIFF.** `TiffReader` не собирает растр; ошибки в
   strip/predictor/FillOrder легко пропустить. Смягчение: отдельный
   `TiffStripReader`, много golden-файлов, fuzz.
5. **Память.** Multi-page и большие страницы держатся в `byte[]`.
   Смягчение: лимиты, один strip за раз, отказ от гигантских страниц;
   потоковый API — позже.
6. **Path traversal.** `INCL`/`DIRM` — недоверенный ввод с доступом к ФС.
   Смягчение: общая политика, канонические пути, лимиты, тесты с
   `../`, абсолютными путями и symlink.
7. **Потери метаданных.** Текст, аннотации, outline, shared-компоненты
   DjVu не имеют аналога в TIFF. Смягчение: явно документировать,
   sidecar — отдельной фазой.
8. **Лицензии.** `Saraff.Tiff` и `Saraff.Tiff.Compression.Ccitt` (LGPL)
   совместимы с GPL-пакетом моста и `Saraff.DjVu` (GPL), но пакет моста
   обязан быть GPL; нельзя размещать его в LGPL-репозитории
   `Saraff.Tiff.NET`.

## Открытые решения

1. **Orientation по умолчанию** — нормализовать пиксели и писать
   `Orientation = 1` (рекомендуется). `OrientationHandling.Preserve` —
   только после добавления флага `UseInitialRotation` в рендер.
2. **DPI по умолчанию** — `Max(XResolution, YResolution)` с fallback 300;
   альтернатива — `X`. Решение фиксируется в `TiffDpiSelection`.
3. **G4 по умолчанию** — опция доступна, но не является автоматической
   заменой LZW/Deflate: пользователь выбирает
   `TiffCompression.CCITTFAX4` явно.
4. **Indirect по умолчанию** — bundled DJVM; indirect только явным
   вызовом. Для TIFF→DjVu indirect — отдельный метод, а не флаг
   `Bundled = false`.
5. **`IsInverted`** — свойство моста, не поле DjVu `INFO`; на выходе
   выражается через `PhotometricInterpretation`. Если в `Saraff.DjVu`
   появится публичное свойство страницы, мост будет использовать его,
   но не добавляет нестандартный флаг в `INFO`.
6. **Пользовательский реестр кодеков** — если вызывающий код заменяет
   `Codecs`, он должен зарегистрировать Ccitt-кодеки через
   `CcittCodecs.Register`; иначе G4 даёт понятный `NotSupportedException`.

## Порядок поставки

1. PR 1: каркас `Saraff.DjVu.Tiff`, модель метаданных, path policy,
   тестовые ассеты (фаза 0).
2. PR 2: DjVu → TIFF single page, NONE/LZW/Deflate (фаза 1).
3. PR 3: TIFF → DjVu single page, JB2/IW44 (фаза 2).
4. PR 4: multipage TIFF ↔ bundled DJVM (фаза 3).
5. PR 5: indirect/`INCL` и path traversal (фаза 4).
6. PR 6: G4 через `Saraff.Tiff.Compression.Ccitt` — реализовано;
   tiles/planar/palette и остальные пункты — в разделе «План по
   оставшимся работам».
7. PR 7: документация и упаковка — частично; benchmarks и остальная
   инфраструктура — в волне 5 нового раздела.

Каждый PR содержит тесты, обновление `CHANGELOG.md` и проверку
`dotnet build`/`dotnet test` на всех доступных TFM.

## План по оставшимся работам

Ниже — продолжение плана после уже реализованного моста. Порядок волн
выбран так, чтобы сначала закрыть дешёвые и часто встречающиеся форматы,
затем расширить TIFF-геометрию, потом — память/метаданные/инфраструктуру.
Новые возможности включаются опциями и не меняют поведение по умолчанию.

Текущий статус: волна 1 реализована полностью; волна 2 реализована для
strip-пути и tile-пути с ограничениями (tiles только NONE/PackBits/LZW/
Deflate и bilevel/gray/RGB/palette; planar только RGB strips; CMYK/YCbCr/
RGBA только strips, alpha отбрасывается); волна 3.1 (SubIFD), 3.2 (streaming) и 3.3
(INDIRECT/INCL policy) реализованы; волна 4.1 (metadata/sidecar) реализована,
4.2 (JPEG/BigTIFF) заблокирована; волна 5 (quality infrastructure)
реализована.

### Приоритеты и зависимости

| Волна | Работа | Зависимость | Риск |
|---|---|---|---|
| 1 | CCITT RLE/RLEW/G3 | `Saraff.Tiff.Compression.Ccitt` | низкий |
| 1 | `OrientationHandling.Preserve` для TIFF ↔ DjVu | `DjVuRenderOptions`/`DjVuEncodeOptions` | средний |
| 1 | 16-bit gray/RGB и palette | расширение `TiffRasterBuilder` | средний |
| 2 | Tile-based TIFF | API `TileOffsets`/`TileByteCounts` | средний |
| 2 | `PlanarConfiguration = 2` | раскладка strip'ов | средний |
| 2 | CMYK/YCbCr/alpha | цветовые преобразования | средний |
| 3 | SubIFD/reduced images (реализовано) | обход IFD по offset | средний |
| 3 | Streaming/memory limits | API `DjVuEncoder` | высокий |
| 3 | INCL/DIRM hardening в ядре | `DjVuReaderOptions` | средний |
| 4 | Метаданные и sidecar | модель метаданных | средний |
| 4 | JPEG/BigTIFF и прочие кодеки | пакеты/ядро `Saraff.Tiff` | высокий |
| 5 | Interop, fuzz, benchmarks, net48-тесты | CI-инфраструктура | низкий |

### Волна 1. Дешёвые расширения

Статус: реализовано (CCITT RLE/RLEW/G3, `Preserve`, 16-bit/palette).

#### 1.1. CCITT RLE/RLEW/G3

- Расширить `TiffPageWriter.IsSupportedCompression`:
  - `CCITTRLE`, `CCITTRLEW`, `CCITTFAX3` только для bilevel;
  - G3 — с `T4Options` (1D/2D, fill bits), G4 уже поддержан.
- В `TiffPageInfo` читать `T4Options` и передавать в `TiffCodecContext`.
- В `DjVuToTiffOptions` добавить `TiffGroup3Options`/`TiffGroup4Options`
  (или отдельный `CcittOptions`) только если нужен явный выбор; по
  умолчанию — 1D/стандартные параметры кодека.
- В `TiffToDjVuConverter` разрешить чтение RLE/G3, контекст уже строится
  на каждый strip.
- Тесты: G3 1D/2D, fill bits, RLE/RLEW, несколько strip'ов, последний
  неполный strip, отсутствие регрессий G4.
- Критерий: round-trip bilevel через все CCITT-схемы пакета Ccitt.

#### 1.2. Сохранение ориентации (`Preserve`)

- В `Saraff.DjVu` добавить в `DjVuRenderOptions` флаг
  `ApplyInitialRotation` (по умолчанию `true` для совместимости). При
  `false` рендерер вызывает `PageSetRotation(0)` и возвращает
  неориентированный растр.
- В `DjVuToTiffOptions.OrientationHandling.Preserve`:
  - рендерить с `ApplyInitialRotation = false`;
  - не трансформировать пиксели;
  - писать `Orientation` по таблице `DjVuRotation` → TIFF
    (`None` → 1, `Rotate90` → 8, `Rotate180` → 3, `Rotate270` → 6);
  - размеры TIFF оставлять в исходной ориентации.
- В `TiffPageWriter` добавить параметр `TiffOrientation orientation`;
  в Normalize-режиме передавать `TOPLEFT`, в Preserve — вычисленное
  значение.
- Обратное направление:
  - в `TiffToDjVuOptions` добавить `OrientationHandling`
    (`Normalize`/`Preserve`);
  - в `DjVuEncodeOptions` или `DjVuEncoderOptions` добавить `Rotation`;
    в `DjVuEncoder` передавать его в `DjVuPageInfo.Create` вместо
    жёсткого `DjVuRotation.None`;
  - при Preserve применять только поворот TIFF 1/3/6/8; зеркала 2/4/5/7
    по-прежнему нормализовать пикселями или отклонять.
- Тесты: 0/90/180/270 в обоих направлениях, сравнение пикселей и
  `INFO`/`Orientation`; отдельно проверить семантику CCW у
  `DjVuRotation`.
- Критерий: TIFF → DjVu → TIFF сохраняет ориентацию без поворота
  пикселей для 1/3/6/8.

#### 1.3. 16-bit gray/RGB и palette

- В `TiffPageInfo` добавить `SampleFormat` (`UINT`, `INT`, `IEEEFP`).
- В `TiffRasterBuilder`:
  - поддержать `BitsPerSample = 16`, `SampleFormat = UINT` для gray/RGB;
  - преобразование 16 → 8 бит:
    - по умолчанию `value >> 8` (быстро, сохраняет старшие биты);
    - опционально `round(value * 255 / 65535)`.
  - `Predictor = 2` для 16-bit уже поддерживается контекстом; проверить
    длину строки и порядок байтов.
  - `SampleFormat = INT` и `IEEEFP` — `NotSupportedException` до
    отдельной волны.
- Palette:
  - читать `ColorMap` (3 × 2^BitsPerSample `ushort`);
  - поддержать `BitsPerSample` 1/2/4/8 и `Photometric = Palette`;
  - по умолчанию разворачивать в `Rgb24` и кодировать IW44;
  - опционально `PaletteMode = DjVuPalette` через
    `DjVuEncoder.EncodePalettePage`, если нужен `FGbz`/`SBDjVu`;
  - проверить, что `ColorMap` имеет корректный размер и значения
    `0..65535`.
- Тесты: 16-bit gray/RGB с LZW/Deflate/PackBits, palette 1/2/4/8 бит,
  палитра с прозрачным индексом (если появится) — позже; сравнение
  цветов после downconvert.
- Критерий: 16-bit и palette TIFF конвертируются без исключений и с
  предсказуемым качеством.

### Волна 2. Геометрия TIFF

Статус: реализовано для strips и tiles с ограничениями из сводки выше.

#### 2.1. Tile-based TIFF

Чтение:

- В `TiffPageInfo` заменить `HasTiles` на полноценную модель:
  `TileWidth`, `TileLength`, `TileOffsets` (`TiffHandle[]`),
  `TileByteCounts`, `TilesAcross`, `TilesDown`.
- В `TiffRasterBuilder`:
  - определить число tile'ов:
    `ceil(width / TileWidth) * ceil(height / TileLength)`;
  - каждый tile декодировать через `ReadData` с `TiffCodecBlockInfo`
    (`RowsInStrip = TileLength` для внутренних tile'ов, для краевых —
    фактическая высота);
  - собирать tile в общий растр с обрезкой правого/нижнего края;
  - для bilevel учитывать padding бит, для gray/RGB — только полезные
    пиксели.
- Ограничения: `MaxTilesPerPage`, `MaxTileBytes`; проверка
  `TileWidth/TileLength` (положительные, разумные).
- G4-плитки: до подтверждения поддержки `CcittGroup4Codec` отклонять
  `TileWidth/TileLength` + `CCITTFAX4` с понятным сообщением.

Запись:

- В `DjVuToTiffOptions` добавить `TiffOutputLayout`
  (`Strips`/`Tiles`), `TileWidth`, `TileLength`.
- `TiffPageWriter`:
  - писать `TileWidth`, `TileLength`, `TileOffsets`, `TileByteCounts`;
  - не писать `RowsPerStrip`/`StripOffsets`/`StripByteCounts`;
  - добивать краевые tile'ы до полного размера:
    - bilevel `WhiteIsZero` — 0;
    - gray `BlackIsZero` — 255;
    - RGB — 255;
  - для LZW/Deflate predictor передавать `TileWidth` в контекст;
  - для G4 — явный отказ до отдельной поддержки.
- Тесты: tiles с шириной/высотой, не кратными tile size,
  LZW/Deflate/PackBits/NONE, несколько tile'ов, граничные 1×1.
- Критерий: tiled TIFF читается и пишется побитово/попиксельно
  корректно; tiled G4 даёт понятную ошибку.

#### 2.2. `PlanarConfiguration = 2`

- Чтение:
  - ожидаемое число strip'ов = `stripsPerPlane * samplesPerPixel`;
  - для RGB читать три плоскости, для gray — одну;
  - каждый plane декодировать отдельно с тем же `TiffCodecBlockInfo`;
  - interleave в `Rgb24`/`Grey8`.
- Запись:
  - `DjVuToTiffOptions.PlanarConfiguration` (`CONTIG`/`SEPARATE`);
  - для `SEPARATE` писать plane-major strips/tiles;
  - `SamplesPerPixel` и `BitsPerSample` не меняются;
  - predictor контекст получает `PlanarConfiguration = 2`;
  - G4 для planar RGB не применим (G4 только bilevel); для gray
    `SEPARATE` эквивалентен одной плоскости.
- Ограничения: `MaxStripsPerPage` считать по всем плоскостям;
  `AllowSeparatePlanes` перестаёт быть заглушкой.
- Тесты: RGB planar с LZW/Deflate/NONE, несколько strip'ов, последний
  неполный strip, сравнение с contiguous.
- Критерий: planar TIFF конвертируется без потери каналов.

#### 2.3. CMYK, YCbCr, alpha

- `PhotometricInterpretation`:
  - `CMYK` (5) и `YCbCr` (6) → RGB для 8-bit;
  - `CMYK`: `R = 255 - min(255, C + K)` и аналогично; либо
    `(255-C)*(255-K)/255` — выбрать формулу и зафиксировать в тестах;
  - `YCbCr`: BT.601 full-range/limited-range — определить по
    `YCbCrCoefficients`, `ReferenceBlackWhite`; по умолчанию BT.601.
- `ExtraSamples`/alpha:
  - по умолчанию отбрасывать alpha с предупреждением;
  - опция `AlphaHandling` (`Ignore`, `CompositeOnWhite`,
    `CompositeOnBlack`) — минимум `Ignore` в первой итерации;
  - `SamplesPerPixel = 4` с `ExtraSamples = UNASSOCIATED` поддержать
    после CMYK/YCbCr.
- Тесты: CMYK/YCbCr с известными цветами, alpha (ignore/composite),
  PlanarConfiguration для CMYK (если поддерживается).
- Критерий: цветовые пространства дают визуально корректный RGB без
  падений.

### Волна 3. Документы и память

Статус: 3.1, 3.2 и 3.3 реализованы.

#### 3.1. SubIFD и reduced images

Статус: реализовано через `Saraff.Tiff` 2.3.0
(`TiffReader.ReadImageFileDirectoryAt(long)`). `TiffDirectoryReader.ReadAt`
читает IFD по offset; `SubIFD` offsets сохраняются в `TiffPageInfo`;
`TiffToDjVuConverter.ReadPages` обходит их только при
`IncludeReducedImages = true`, с `MaxSubIfdDepth` и защитой от циклов.
Тесты: `SubIfdTests` (parent/reduced, default inclusion, cycle).

- В `Saraff.Tiff` добавить безопасный API чтения IFD по offset
  (`ReadImageFileDirectoryAt(long)`) или traversal `SubIFD` с лимитами.
- В `TiffDirectoryReader`:
  - читать `SubIFD` handles;
  - по опции `IncludeReducedImages` обходить SubIFD;
  - помечать дочерние IFD как `ReducedImage`/`Mask`.
- В `TiffToDjVuConverter`:
  - по умолчанию только top-level IFD (как сейчас);
  - `IncludeReducedImages` добавляет reduced как отдельные страницы
    или пропускает с предупреждением; правило должно быть явным;
  - не создавать циклы/повторные IFD; ограничить глубину и число.
- Тесты: TIFF с SubIFD (LibTIFF), reduced/mask, цикл, отсутствие
  SubIFD, лимит.
- Критерий: SubIFD не ломает обычный путь; включаются только явно.

#### 3.2. Streaming и память

Статус: реализовано. Добавлены `TiffToDjVuConverter.ConvertDocument(Stream,
Stream)`, `ConvertDocumentToFile`, `TempDirectory`/`MaxTotalBytes` и
`DjVuEncoder.EncodeDocumentToStream`; страницы кодируются по одной во
временные файлы. Bundling использует native DIRM-энкодер или `djvm` CLI.

- `TiffToDjVuConverter.ConvertDocument` сейчас держит `List<byte[]>`
  всех страниц. Варианты:
  - добавить в `Saraff.DjVu` `EncodeDocument` с
    `IEnumerable<byte[]>`/путями/временными файлами;
  - либо bridge пишет страницы во временные файлы и передаёт их
    `EncodeDocument`/`EncodeIndirectDocument` (после появления API).
- Добавить `MaxTotalBytes`, `TempDirectory`, `DeleteTempFiles`;
  очистка при исключении/отмене.
- `DjVuToTiff` уже пишет постранично; проверить, что растр одной
  страницы освобождается до следующей.
- Для TIFF→DjVu indirect можно стримить страницы в файлы без
  удержания всех `byte[]`.
- Тесты: 100+ маленьких страниц, ограничение памяти, отмена,
  удаление временных файлов.
- Критерий: multi-page конвертация не требует памяти,
  пропорциональной всему документу.

#### 3.3. INCL/DIRM hardening в ядре

Статус: реализовано с ограничениями. `DjVuReaderOptions` получил
`IndirectRoot`/`MaxIndirectFiles`/`MaxIndirectBytes`/`AllowReparsePoints`;
`DjVuIndirectPathPolicy` проверяет root, имена, INCL, лимиты и reparse
points. DIRM читается без BZZ-декодера, поэтому используется консервативный
скан компонентов; parent junctions/hardlinks полностью не разрешаются.

- Добавить в `DjVuReaderOptions`:
  - `IndirectRoot` (базовая директория);
  - `MaxIndirectFiles`;
  - `MaxIndirectBytes`;
  - `AllowReparsePoints` (по умолчанию `false`).
- В ядре разбирать `DIRM` indirect-документа и проверять каждое имя
  до открытия компонентов; не полагаться только на скан всех `.djvu`
  в каталоге.
- Проверять:
  - `..`, абсолютные/UNC-пути, `:`, зарезервированные имена;
  - канонический путь внутри `IndirectRoot`;
  - reparse points/symlink/hardlink;
  - число и суммарный размер файлов;
  - циклы `INCL` и повторные ссылки.
- Bridge использует эти опции; `IndirectPathPolicy` остаётся
  дополнительной проверкой для `INCL` в страницах.
- Тесты: malicious DIRM/INCL, symlink, огромные counts, циклы.
- Критерий: indirect-документ не может прочитать файл вне
  разрешённого корня.

### Волна 4. Метаданные и дополнительные кодеки

Статус: 4.1 реализовано; 4.2 заблокировано отсутствием пакетов
`Saraff.Tiff.Compression.*` и BigTIFF-поддержки в `Saraff.Tiff` 2.3.0.

#### 4.1. Метаданные и sidecar

Реализовано: `DjVuTiffSidecar` (schema `saraff.djvu.tiff.metadata`, version 1),
`DjVuTiffSidecarSerializer`, `DjVuTiffTags`, `WriteSidecar`/`ReadSidecar`,
`SidecarPath`, `IgnoreInvalidSidecar`, `ConvertFile` overloads и маппинг
`DocumentName`/`ImageDescription`/`Artist`/`Software`/`DateTime`. Sidecar
хранит документные/постраничные metadata, text, annotations и outline без
бинарных payload; shared/INCL references только информационные.

- Определить `DjVuTiffMetadata`:
  - документ: title, author, subject, keywords, creator, producer,
    creation/modification date;
  - страница: label, rotation, dpi, text/annotations/outline reference.
- DjVu → TIFF:
  - `DocumentName`, `ImageDescription`, `Artist`, `Software`,
    `DateTime` — из DjVu metadata, где есть прямой аналог;
  - текст, аннотации, outline, shared-компоненты и `INCL` — в
    sidecar JSON (`<name>.tiff.metadata.json`), опция `WriteSidecar`;
  - sidecar содержит исходные `ANTa`/`TXTz`/`NAVM`/`INCL` ссылки или
    извлечённые данные; фиксировать схему и версию.
- TIFF → DjVu:
  - базовые TIFF-теги в `METz`/`ANTz`-метаданные через
    `DjVuEncoder.SetMetadata` (постранично);
  - sidecar читается опцией `ReadSidecar` и восстанавливает текст/
    аннотации/outline, если применимо.
- Не пытаться упаковывать произвольные бинарные данные в
  `ImageDescription`; для этого только sidecar.
- Тесты: metadata round-trip, sidecar schema, отсутствие sidecar,
  повреждённый sidecar (игнорировать/ошибка по опции).
- Критерий: документные метаданные переносятся; данные без аналога
  сохраняются в sidecar без потери.

#### 4.2. JPEG/BigTIFF и прочие кодеки

Статус: заблокировано. В NuGet/репозитории нет пакетов
`Saraff.Tiff.Compression.Jpeg/Jpeg2000/Jbig`, а `Saraff.Tiff` 2.3.0 не
поддерживает BigTIFF. Bridge уже принимает пользовательский
`TiffCodecRegistry`, поэтому будущие кодеки подключаются без изменения
основного кода.

- Добавить опциональные пакеты `Saraff.Tiff.Compression.*` (JPEG,
  JPEG2000, JBIG и т.п.), если они появятся.
- `TiffDjVuCodecs` расширить регистрацией доступных кодеков; bridge
  проверяет `Codecs.Contains` и даёт понятную ошибку.
- BigTIFF:
  - зависит от поддержки в `Saraff.Tiff`;
  - bridge получает опцию `BigTiff`/использует настройки writer;
  - до появления core-поддержки — явный `NotSupportedException`.
- Для JPEG-in-TIFF: декодировать в RGB через кодек и кодировать IW44;
  не пытаться сохранять JPEG-поток в DjVu.
- Тесты: чтение JPEG/JPEG2000 TIFF, отсутствие кодека, BigTIFF
  (после поддержки).
- Критерий: новые кодеки подключаются без изменения bridge-кода,
  кроме регистрации.

### Волна 5. Инфраструктура и качество

Статус: инфраструктура реализована. Добавлены net48-тесты моста,
детерминированный fuzz-smoke, optional interop-тесты (skip без внешних
инструментов) и BenchmarkDotNet-бенчмарки TIFF↔DjVu. Непрерывный fuzz,
исполненные benchmark-baselines и interop-прогоны в CI остаются
эксплуатационной задачей.

#### 5.1. Interop/golden

- Генерировать TIFF через LibTIFF (`tiffcp`, ImageMagick, Pillow) для:
  tiles, planar, 16-bit, palette, CMYK/YCbCr, alpha, JPEG, BigTIFF.
- DjVu через DjVuLibre (`cjb2`, `c44`, `cpaldjvu`, `djvm`,
  `djvused`) для bitonal/photo/compound/bundled/indirect.
- Проверять TIFF через `tiffinfo`/`tiffdump`, GDI+ (Windows),
  ImageMagick; DjVu — через `djvudump`/`ddjvu`.
- Сравнение:
  - bilevel — побитово;
  - gray/RGB без потерь — побитово/попиксельно;
  - IW44 — PSNR/SSIM и визуальная проверка.
- Добавить внешние тестовые ассеты в `tests/Assets/external` с
  лицензионно чистыми файлами.

#### 5.2. Fuzz и негативные тесты

Статус: реализован bounded fuzz-smoke (`FuzzSmokeTests`) с лимитами и
контролируемыми исключениями; непрерывный fuzzer не подключён.

- Fuzz-проект для TIFF/ DjVu (`SharpFuzz`/`LibFuzzer` или
  property-based тесты):
  - вход: произвольный TIFF/DjVu;
  - допустимые исходы: `TiffFormatException`, `DjVuFormatException`,
    `NotSupportedException`, лимитные исключения;
  - без зависаний, OOM, чтения за пределами, path traversal.
- Негативные тесты:
  - огромные dimensions/strip/tile counts;
  - переполнения `width*height`, `rows*stride`;
  - некорректные `StripByteCounts`/`TileByteCounts`;
  - циклы IFD/SubIFD/INCL;
  - reparse points.
- Критерий: fuzz-корпус проходит без падений; все исключения
  контролируемые.

#### 5.3. Benchmarks

Статус: добавлены BenchmarkDotNet-бенчмарки `TiffDjVuBenchmarks`; baseline
ещё не зафиксирован в CI.

- BenchmarkDotNet:
  - 1 MP/8 MP/32 MP;
  - bilevel/gray/RGB;
  - NONE/LZW/Deflate/G4;
  - strips/tiles/planar;
  - one-page/multi-page;
  - memory allocations.
- Отдельно измерить:
  - TIFF→DjVu (JB2/IW44) и DjVu→TIFF (render + write);
  - indirect output.
- Критерий: известные baseline и отсутствие регрессий >10% на
  основных путях.

#### 5.4. CI/упаковка

Статус: тесты моста собираются/запускаются для net10.0 и net48 на Windows;
CI использует `dotnet test Saraff.DjVu.sln`. Отдельная публикация bridge
пакета в workflow пока не добавлена.

- Добавить `net48`-тесты моста на Windows (сейчас тесты только
  `net10.0`).
- Матрица Windows/Linux, native DjVuLibre и без native (CLI fallback).
- `dotnet pack` и проверка nuspec:
  - `Saraff.Tiff`/Ccitt версии;
  - README/COPYING;
  - отсутствие лишних зависимостей.
- Публикация `Saraff.DjVu.Tiff` в workflow, если пакет должен
  поставляться отдельно.
- Потребительские smoke-проекты для `net48`, `netstandard2.0`,
  `net10.0`.

### Порядок PR

1. `ccitt-rle-g3`: RLE/RLEW/G3 + тесты.
2. `orientation-preserve`: core-флаг рендера, `Rotation` в энкодере,
   Preserve в bridge.
3. `16bit-palette`: 16-bit gray/RGB, ColorMap, downconvert.
4. `tiled-tiff`: чтение/запись tiles, лимиты, G4-запрет для tiles.
5. `planar-separate`: planar strips/tiles, interleave.
6. `cmyk-ycbcr-alpha`: цветовые преобразования и alpha policy.
7. `subifd-reduced`: traversal и политика включения.
8. `streaming-memory`: временные файлы/стриминговый API.
9. `indirect-core`: DIRM-парсер и лимиты в ядре.
10. `metadata-sidecar`: схема, маппинг, sidecar.
11. `optional-codecs-bigtiff`: регистрация JPEG/BigTIFF.
12. `quality-infra`: interop, fuzz, benchmarks, net48 CI.

### Общие критерии завершения

- Новые форматы не меняют поведение по умолчанию; всё включается
  опциями.
- Каждый путь имеет тесты на успех, отказ и лимиты.
- Публичные API документированы в README/плане и не ломают
  существующие вызовы.
- Пакет собирается для `netstandard2.0`, `net48`, `net10.0`;
  тесты проходят на Windows и Linux.
- Для каждого нового кодека/формата обновлены `CHANGELOG.md`,
  `README.md` и раздел «Оставшиеся работы» этого плана.

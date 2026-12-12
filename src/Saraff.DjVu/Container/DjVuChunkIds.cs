// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Defines the identifiers and form types used by the DjVu container format.</para>
    /// <para>Определяет идентификаторы и типы форм, используемые форматом контейнера DjVu.</para>
    /// </summary>
    public static class DjVuChunkIds {

        /// <summary>
        /// <para>The DjVu file magic signature.</para>
        /// <para>Сигнатура файла DjVu.</para>
        /// </summary>
        public const string Magic = "AT&T";

        /// <summary>
        /// <para>The FORM chunk identifier.</para>
        /// <para>Идентификатор чанка FORM.</para>
        /// </summary>
        public const string Form = "FORM";
        /// <summary>
        /// <para>The INFO chunk identifier.</para>
        /// <para>Идентификатор чанка INFO.</para>
        /// </summary>
        public const string Info = "INFO";
        /// <summary>
        /// <para>The DIRM chunk identifier.</para>
        /// <para>Идентификатор чанка DIRM.</para>
        /// </summary>
        public const string Dirm = "DIRM";
        /// <summary>
        /// <para>The INCL chunk identifier.</para>
        /// <para>Идентификатор чанка INCL.</para>
        /// </summary>
        public const string Incl = "INCL";
        /// <summary>
        /// <para>The Sjbz chunk identifier for JB2 bilevel data.</para>
        /// <para>Идентификатор чанка Sjbz для двухуровневых данных JB2.</para>
        /// </summary>
        public const string Sjbz = "Sjbz";
        /// <summary>
        /// <para>The Djbz chunk identifier for a JB2 shared shape dictionary.</para>
        /// <para>Идентификатор чанка Djbz для общего словаря форм JB2.</para>
        /// </summary>
        public const string Djbz = "Djbz";
        /// <summary>
        /// <para>The BG44 chunk identifier for IW44 background data.</para>
        /// <para>Идентификатор чанка BG44 для данных заднего плана IW44.</para>
        /// </summary>
        public const string Bg44 = "BG44";
        /// <summary>
        /// <para>The FG44 chunk identifier for IW44 foreground data.</para>
        /// <para>Идентификатор чанка FG44 для данных переднего плана IW44.</para>
        /// </summary>
        public const string Fg44 = "FG44";
        /// <summary>
        /// <para>The TH44 chunk identifier for IW44 thumbnail data.</para>
        /// <para>Идентификатор чанка TH44 для данных эскиза IW44.</para>
        /// </summary>
        public const string Th44 = "TH44";
        /// <summary>
        /// <para>The FGbz chunk identifier for a JB2 foreground palette.</para>
        /// <para>Идентификатор чанка FGbz для палитры переднего плана JB2.</para>
        /// </summary>
        public const string Fgbz = "FGbz";
        /// <summary>
        /// <para>The Smmr chunk identifier for JB2 mask data.</para>
        /// <para>Идентификатор чанка Smmr для данных маски JB2.</para>
        /// </summary>
        public const string Smmr = "Smmr";
        /// <summary>
        /// <para>The BGjp chunk identifier for JPEG background data.</para>
        /// <para>Идентификатор чанка BGjp для данных заднего плана JPEG.</para>
        /// </summary>
        public const string Bgjp = "BGjp";
        /// <summary>
        /// <para>The FGjp chunk identifier for JPEG foreground data.</para>
        /// <para>Идентификатор чанка FGjp для данных переднего плана JPEG.</para>
        /// </summary>
        public const string Fgjp = "FGjp";
        /// <summary>
        /// <para>The TXTz chunk identifier for compressed text data.</para>
        /// <para>Идентификатор чанка TXTz для сжатых текстовых данных.</para>
        /// </summary>
        public const string Txtz = "TXTz";
        /// <summary>
        /// <para>The TXTa chunk identifier for uncompressed text data.</para>
        /// <para>Идентификатор чанка TXTa для несжатых текстовых данных.</para>
        /// </summary>
        public const string Txta = "TXTa";
        /// <summary>
        /// <para>The ANTa chunk identifier for uncompressed annotations.</para>
        /// <para>Идентификатор чанка ANTa для несжатых аннотаций.</para>
        /// </summary>
        public const string Anta = "ANTa";
        /// <summary>
        /// <para>The ANTz chunk identifier for compressed annotations.</para>
        /// <para>Идентификатор чанка ANTz для сжатых аннотаций.</para>
        /// </summary>
        public const string Antz = "ANTz";
        /// <summary>
        /// <para>The METa chunk identifier for uncompressed metadata.</para>
        /// <para>Идентификатор чанка METa для несжатых метаданных.</para>
        /// </summary>
        public const string Meta = "METa";
        /// <summary>
        /// <para>The METz chunk identifier for compressed metadata.</para>
        /// <para>Идентификатор чанка METz для сжатых метаданных.</para>
        /// </summary>
        public const string Metz = "METz";
        /// <summary>
        /// <para>The NAVM chunk identifier for navigation (outline) data.</para>
        /// <para>Идентификатор чанка NAVM для данных навигации (структуры).</para>
        /// </summary>
        public const string Navm = "NAVM";

        /// <summary>
        /// <para>The FORM type of a single-page DjVu document.</para>
        /// <para>Тип формы одностраничного документа DjVu.</para>
        /// </summary>
        public const string FormDjVu = "DJVU";
        /// <summary>
        /// <para>The FORM type of a bundled multi-page DjVu document.</para>
        /// <para>Тип формы объединенного многостраничного документа DjVu.</para>
        /// </summary>
        public const string FormDjVm = "DJVM";
        /// <summary>
        /// <para>The FORM type of an indirect document component.</para>
        /// <para>Тип формы компонента косвенного документа.</para>
        /// </summary>
        public const string FormDjVi = "DJVI";
        /// <summary>
        /// <para>The FORM type of a thumbnail document.</para>
        /// <para>Тип формы документа эскиза.</para>
        /// </summary>
        public const string FormThum = "THUM";
    }
}

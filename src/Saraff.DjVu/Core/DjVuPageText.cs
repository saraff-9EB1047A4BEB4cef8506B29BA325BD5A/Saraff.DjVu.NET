// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Represents a word recognized on a DjVu text layer.</para>
    /// <para>Представляет слово, распознанное в текстовом слое DjVu.</para>
    /// </summary>
    public sealed class DjVuTextWord {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuTextWord"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuTextWord"/>.</para>
        /// </summary>
        /// <param name="text">
        /// <para>The recognized word text.</para>
        /// <para>Распознанный текст слова.</para>
        /// </param>
        /// <param name="x">
        /// <para>The horizontal coordinate of the word bounds.</para>
        /// <para>Горизонтальная координата границ слова.</para>
        /// </param>
        /// <param name="y">
        /// <para>The vertical coordinate of the word bounds.</para>
        /// <para>Вертикальная координата границ слова.</para>
        /// </param>
        /// <param name="width">
        /// <para>The word width in pixels.</para>
        /// <para>Ширина слова в пикселях.</para>
        /// </param>
        /// <param name="height">
        /// <para>The word height in pixels.</para>
        /// <para>Высота слова в пикселях.</para>
        /// </param>
        public DjVuTextWord(string text, int x, int y, int width, int height) {
            this.Text = text ?? throw new ArgumentNullException(nameof(text));
            this.X = x;
            this.Y = y;
            this.Width = width;
            this.Height = height;
        }

        /// <summary>
        /// <para>Gets the recognized word text.</para>
        /// <para>Возвращает распознанный текст слова.</para>
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// <para>Gets the horizontal coordinate of the word bounds.</para>
        /// <para>Возвращает горизонтальную координату границ слова.</para>
        /// </summary>
        public int X { get; }

        /// <summary>
        /// <para>Gets the vertical coordinate of the word bounds.</para>
        /// <para>Возвращает вертикальную координату границ слова.</para>
        /// </summary>
        public int Y { get; }

        /// <summary>
        /// <para>Gets the word width in pixels.</para>
        /// <para>Возвращает ширину слова в пикселях.</para>
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// <para>Gets the word height in pixels.</para>
        /// <para>Возвращает высоту слова в пикселях.</para>
        /// </summary>
        public int Height { get; }

        internal DjVuSList ToExpression() {
            var list = new DjVuSList();
            list.Items.Add(new DjVuSSymbol("word"));
            AddNumber(list, this.X);
            AddNumber(list, this.Y);
            AddNumber(list, this.X + this.Width);
            AddNumber(list, this.Y + this.Height);
            list.Items.Add(new DjVuSString(this.Text));
            return list;
        }

        internal static void AddNumber(DjVuSList list, int value) {
            list.Items.Add(new DjVuSSymbol(value.ToString(CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>
    /// <para>Represents a line of recognized text on a DjVu page.</para>
    /// <para>Представляет строку распознанного текста на странице DjVu.</para>
    /// </summary>
    public sealed class DjVuTextLine {

        private readonly List<DjVuTextWord> _words;

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuTextLine"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuTextLine"/>.</para>
        /// </summary>
        /// <param name="x">
        /// <para>The horizontal coordinate of the line bounds.</para>
        /// <para>Горизонтальная координата границ строки.</para>
        /// </param>
        /// <param name="y">
        /// <para>The vertical coordinate of the line bounds.</para>
        /// <para>Вертикальная координата границ строки.</para>
        /// </param>
        /// <param name="width">
        /// <para>The line width in pixels.</para>
        /// <para>Ширина строки в пикселях.</para>
        /// </param>
        /// <param name="height">
        /// <para>The line height in pixels.</para>
        /// <para>Высота строки в пикселях.</para>
        /// </param>
        /// <param name="words">
        /// <para>The words in the line, or <see langword="null"/> to create an empty line.</para>
        /// <para>Слова строки или <see langword="null"/> для создания пустой строки.</para>
        /// </param>
        public DjVuTextLine(
            int x,
            int y,
            int width,
            int height,
            IEnumerable<DjVuTextWord>? words = null) {

            this.X = x;
            this.Y = y;
            this.Width = width;
            this.Height = height;
            this._words = words == null
                ? new List<DjVuTextWord>()
                : new List<DjVuTextWord>(words);
        }

        /// <summary>
        /// <para>Gets the horizontal coordinate of the line bounds.</para>
        /// <para>Возвращает горизонтальную координату границ строки.</para>
        /// </summary>
        public int X { get; }

        /// <summary>
        /// <para>Gets the vertical coordinate of the line bounds.</para>
        /// <para>Возвращает вертикальную координату границ строки.</para>
        /// </summary>
        public int Y { get; }

        /// <summary>
        /// <para>Gets the line width in pixels.</para>
        /// <para>Возвращает ширину строки в пикселях.</para>
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// <para>Gets the line height in pixels.</para>
        /// <para>Возвращает высоту строки в пикселях.</para>
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// <para>Gets the words in the line.</para>
        /// <para>Возвращает слова строки.</para>
        /// </summary>
        public IReadOnlyList<DjVuTextWord> Words => this._words;

        internal DjVuSList ToExpression() {
            var list = new DjVuSList();
            list.Items.Add(new DjVuSSymbol("line"));
            DjVuTextWord.AddNumber(list, this.X);
            DjVuTextWord.AddNumber(list, this.Y);
            DjVuTextWord.AddNumber(list, this.X + this.Width);
            DjVuTextWord.AddNumber(list, this.Y + this.Height);
            foreach (DjVuTextWord word in this._words) {
                list.Items.Add(word.ToExpression());
            }
            return list;
        }
    }

    /// <summary>
    /// <para>Represents the recognized text layer of a DjVu page.</para>
    /// <para>Представляет текстовый слой распознанного текста страницы DjVu.</para>
    /// </summary>
    public sealed class DjVuPageText {

        private readonly List<DjVuTextLine> _lines;

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuPageText"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuPageText"/>.</para>
        /// </summary>
        /// <param name="x">
        /// <para>The horizontal coordinate of the page text bounds.</para>
        /// <para>Горизонтальная координата границ текста страницы.</para>
        /// </param>
        /// <param name="y">
        /// <para>The vertical coordinate of the page text bounds.</para>
        /// <para>Вертикальная координата границ текста страницы.</para>
        /// </param>
        /// <param name="width">
        /// <para>The text bounds width in pixels.</para>
        /// <para>Ширина границ текста в пикселях.</para>
        /// </param>
        /// <param name="height">
        /// <para>The text bounds height in pixels.</para>
        /// <para>Высота границ текста в пикселях.</para>
        /// </param>
        /// <param name="lines">
        /// <para>The text lines, or <see langword="null"/> to create an empty text layer.</para>
        /// <para>Строки текста или <see langword="null"/> для создания пустого текстового слоя.</para>
        /// </param>
        public DjVuPageText(
            int x,
            int y,
            int width,
            int height,
            IEnumerable<DjVuTextLine>? lines = null) {

            this.X = x;
            this.Y = y;
            this.Width = width;
            this.Height = height;
            this._lines = lines == null
                ? new List<DjVuTextLine>()
                : new List<DjVuTextLine>(lines);
        }

        /// <summary>
        /// <para>Gets the horizontal coordinate of the page text bounds.</para>
        /// <para>Возвращает горизонтальную координату границ текста страницы.</para>
        /// </summary>
        public int X { get; }

        /// <summary>
        /// <para>Gets the vertical coordinate of the page text bounds.</para>
        /// <para>Возвращает вертикальную координату границ текста страницы.</para>
        /// </summary>
        public int Y { get; }

        /// <summary>
        /// <para>Gets the text bounds width in pixels.</para>
        /// <para>Возвращает ширину границ текста в пикселях.</para>
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// <para>Gets the text bounds height in pixels.</para>
        /// <para>Возвращает высоту границ текста в пикселях.</para>
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// <para>Gets the text lines of the page.</para>
        /// <para>Возвращает строки текста страницы.</para>
        /// </summary>
        public IReadOnlyList<DjVuTextLine> Lines => this._lines;

        /// <summary>
        /// <para>Gets the plain text of the page with lines separated by newline characters and words by spaces.</para>
        /// <para>Возвращает простой текст страницы со строками, разделенными символами новой строки, и словами, разделенными пробелами.</para>
        /// </summary>
        public string Text {
            get {
                var builder = new StringBuilder();
                for (int lineIndex = 0; lineIndex < this._lines.Count; lineIndex++) {
                    if (lineIndex != 0) {
                        builder.Append('\n');
                    }
                    DjVuTextLine line = this._lines[lineIndex];
                    for (int wordIndex = 0; wordIndex < line.Words.Count; wordIndex++) {
                        if (wordIndex != 0) {
                            builder.Append(' ');
                        }
                        builder.Append(line.Words[wordIndex].Text);
                    }
                }
                return builder.ToString();
            }
        }

        /// <summary>
        /// <para>Parses a DjVu text layer from its s-expression representation.</para>
        /// <para>Разбирает текстовый слой DjVu из его представления в виде s-выражения.</para>
        /// </summary>
        /// <param name="text">
        /// <para>The serialized page text, or <see langword="null"/> or white space to return <see langword="null"/>.</para>
        /// <para>Сериализованный текст страницы, либо <see langword="null"/> или пробелы для возврата <see langword="null"/>.</para>
        /// </param>
        /// <returns>
        /// <para>The parsed text layer, or <see langword="null"/> when the input is empty.</para>
        /// <para>Разобранный текстовый слой или <see langword="null"/>, если входные данные пусты.</para>
        /// </returns>
        public static DjVuPageText? Parse(string? text) {
            if (string.IsNullOrWhiteSpace(text)) {
                return null;
            }

            if (!(DjVuSExpressionParser.Parse(text!) is DjVuSList page)
                || ReadZoneKind(page) != ZoneKind.Page) {
                throw new DjVuFormatException("The DjVu text must be a (page ...) expression.");
            }

            var bounds = new ZoneBounds(page);
            var lines = new List<DjVuTextLine>();
            AppendLines(page, ZoneKind.Page, bounds, lines);
            return new DjVuPageText(bounds.X, bounds.Y, bounds.Width, bounds.Height, lines);
        }

        private static void AppendLines(
            DjVuSList zone, ZoneKind kind, ZoneBounds bounds, List<DjVuTextLine> lines) {

            string? text = ReadLeafText(zone);
            var words = new List<DjVuTextWord>();
            if (text != null) {
                if (text.Length != 0) {
                    words.Add(bounds.MakeWord(text));
                }
                if (words.Count != 0 || kind == ZoneKind.Line) {
                    lines.Add(bounds.MakeLine(words));
                }
                return;
            }

            ZoneBounds runBounds = default;
            for (int i = 5; i < zone.Items.Count;) {
                DjVuSList child = ReadChild(zone.Items[i], kind, out ZoneKind childKind);
                if (childKind >= ZoneKind.Word) {
                    DjVuTextWord word = ReadWord(zone, child, childKind, ref i, out ZoneBounds wordBounds);
                    runBounds = words.Count == 0 ? wordBounds : runBounds.Union(wordBounds);
                    words.Add(word);
                } else {
                    FlushSyntheticLine();
                    AppendLines(child, childKind, new ZoneBounds(child), lines);
                    i++;
                }
            }

            if (kind == ZoneKind.Line) {
                lines.Add(bounds.MakeLine(words));
            } else {
                FlushSyntheticLine();
            }

            // Consecutive lower-level zones with no enclosing line share a synthetic line.
            void FlushSyntheticLine() {
                if (words.Count != 0) {
                    lines.Add(runBounds.MakeLine(words));
                    words.Clear();
                }
            }
        }

        private static DjVuTextWord ReadWord(
            DjVuSList parent, DjVuSList zone, ZoneKind kind, ref int index, out ZoneBounds bounds) {

            if (kind == ZoneKind.Char) {
                // With no word zone, there is no geometry-independent way to infer word breaks.
                string chars = ReadCharacters(parent, ref index, out bounds);
                return bounds.MakeWord(chars);
            }

            index++;
            bounds = new ZoneBounds(zone);
            string? text = ReadLeafText(zone);
            if (text == null) {
                int firstChar = 5;
                text = ReadCharacters(zone, ref firstChar, out _);
                if (firstChar == 5 || firstChar != zone.Items.Count) {
                    throw new DjVuFormatException("A DjVu word must contain text or character zones.");
                }
            }
            return bounds.MakeWord(text);
        }

        private static string ReadCharacters(DjVuSList parent, ref int index, out ZoneBounds bounds) {
            var text = new StringBuilder();
            bounds = default;
            int start = index;
            while (index < parent.Items.Count && parent.Items[index] is DjVuSList child
                && ReadZoneKind(child) == ZoneKind.Char) {
                text.Append(ReadLeafText(child)
                    ?? throw new DjVuFormatException("A DjVu character zone must contain text."));
                var charBounds = new ZoneBounds(child);
                bounds = index == start ? charBounds : bounds.Union(charBounds);
                index++;
            }
            return text.ToString();
        }

        private static string? ReadLeafText(DjVuSList zone) {
            if (zone.Items.Count == 6) {
                if (zone.Items[5] is DjVuSString text) {
                    return text.Value;
                }
                // Keep accepting bare word text as in the original public parser.
                if (zone.Items[5] is DjVuSSymbol symbol && ReadZoneKind(zone) == ZoneKind.Word) {
                    return symbol.Value;
                }
            }
            return null;
        }

        private static DjVuSList ReadChild(DjVuSExpression expression, ZoneKind parent, out ZoneKind kind) {
            if (expression is DjVuSList child && (kind = ReadZoneKind(child)) > parent) {
                return child;
            }
            throw new DjVuFormatException("Invalid DjVu text subzone.");
        }

        private static ZoneKind ReadZoneKind(DjVuSList zone) {
            if (zone.Items.Count >= 5 && zone.Items[0] is DjVuSSymbol symbol) {
                switch (symbol.Value) {
                    case "page": return ZoneKind.Page;
                    case "column": return ZoneKind.Column;
                    case "region": return ZoneKind.Region;
                    case "para": return ZoneKind.Paragraph;
                    case "line": return ZoneKind.Line;
                    case "word": return ZoneKind.Word;
                    case "char": return ZoneKind.Char;
                }
            }
            throw new DjVuFormatException("Invalid DjVu text zone.");
        }

        /// <summary>
        /// <para>Serializes the text layer to its DjVu s-expression representation.</para>
        /// <para>Сериализует текстовый слой в представление DjVu в виде s-выражения.</para>
        /// </summary>
        /// <returns>
        /// <para>The serialized page text.</para>
        /// <para>Сериализованный текст страницы.</para>
        /// </returns>
        public string Serialize() {
            var page = new DjVuSList();
            page.Items.Add(new DjVuSSymbol("page"));
            DjVuTextWord.AddNumber(page, this.X);
            DjVuTextWord.AddNumber(page, this.Y);
            DjVuTextWord.AddNumber(page, this.X + this.Width);
            DjVuTextWord.AddNumber(page, this.Y + this.Height);
            foreach (DjVuTextLine line in this._lines) {
                page.Items.Add(line.ToExpression());
            }

            var builder = new StringBuilder();
            page.Write(builder);
            return builder.ToString();
        }

        internal byte[] ToNative() {
            using (var stream = new MemoryStream()) {
                using (var writer = new BinaryWriter(stream, Encoding.UTF8, true)) {
                    writer.Write(this.X);
                    writer.Write(this.Y);
                    writer.Write(this.X + this.Width);
                    writer.Write(this.Y + this.Height);
                    writer.Write(this._lines.Count);

                    foreach (DjVuTextLine line in this._lines) {
                        writer.Write(line.X);
                        writer.Write(line.Y);
                        writer.Write(line.X + line.Width);
                        writer.Write(line.Y + line.Height);
                        writer.Write(line.Words.Count);

                        foreach (DjVuTextWord word in line.Words) {
                            writer.Write(word.X);
                            writer.Write(word.Y);
                            writer.Write(word.X + word.Width);
                            writer.Write(word.Y + word.Height);
                            byte[] text = Encoding.UTF8.GetBytes(word.Text);
                            writer.Write(text.Length);
                            writer.Write(text);
                        }
                    }
                }
                return stream.ToArray();
            }
        }

        private enum ZoneKind { Page, Column, Region, Paragraph, Line, Word, Char }

        private readonly struct ZoneBounds {

            private readonly int _xmax;
            private readonly int _ymax;

            public ZoneBounds(DjVuSList zone) : this(
                DjVuLinkArea.ReadInt(zone.Items[1]), DjVuLinkArea.ReadInt(zone.Items[2]),
                DjVuLinkArea.ReadInt(zone.Items[3]), DjVuLinkArea.ReadInt(zone.Items[4])) {
            }

            private ZoneBounds(int x, int y, int xmax, int ymax) {
                this.X = x;
                this.Y = y;
                this._xmax = xmax;
                this._ymax = ymax;
            }

            public int X { get; }
            public int Y { get; }
            public int Width => this._xmax - this.X;
            public int Height => this._ymax - this.Y;

            public ZoneBounds Union(ZoneBounds other) => new ZoneBounds(
                Math.Min(this.X, other.X), Math.Min(this.Y, other.Y),
                Math.Max(this._xmax, other._xmax), Math.Max(this._ymax, other._ymax));

            public DjVuTextLine MakeLine(List<DjVuTextWord> words) =>
                new DjVuTextLine(this.X, this.Y, this.Width, this.Height, words);

            public DjVuTextWord MakeWord(string text) =>
                new DjVuTextWord(text, this.X, this.Y, this.Width, this.Height);
        }
    }
}

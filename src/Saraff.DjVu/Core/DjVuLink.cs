// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Specifies the shape of a DjVu link area.</para>
    /// <para>Определяет форму области ссылки DjVu.</para>
    /// </summary>
    public enum DjVuLinkAreaType {
        /// <summary>
        /// <para>A rectangular area.</para>
        /// <para>Прямоугольная область.</para>
        /// </summary>
        Rect = 0,
        /// <summary>
        /// <para>An elliptical area.</para>
        /// <para>Эллиптическая область.</para>
        /// </summary>
        Oval = 1,
        /// <summary>
        /// <para>A polygonal area.</para>
        /// <para>Многоугольная область.</para>
        /// </summary>
        Poly = 2,
        /// <summary>
        /// <para>A text area.</para>
        /// <para>Текстовая область.</para>
        /// </summary>
        Text = 3,
        /// <summary>
        /// <para>A line area.</para>
        /// <para>Линейная область.</para>
        /// </summary>
        Line = 4
    }

    /// <summary>
    /// <para>Represents the clickable area of a DjVu link.</para>
    /// <para>Представляет область ссылки DjVu, доступную для нажатия.</para>
    /// </summary>
    public sealed class DjVuLinkArea {

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuLinkArea"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuLinkArea"/>.</para>
        /// </summary>
        /// <param name="type">
        /// <para>The shape of the area.</para>
        /// <para>Форма области.</para>
        /// </param>
        /// <param name="points">
        /// <para>The area coordinates. Rectangles, ovals, and text areas require four values; polygons require an even number of at least four values; lines require four values.</para>
        /// <para>Координаты области. Для прямоугольников, эллипсов и текстовых областей требуется четыре значения; для многоугольников — четное число не менее четырех; для линий — четыре значения.</para>
        /// </param>
        public DjVuLinkArea(DjVuLinkAreaType type, IEnumerable<int> points) {
            if (points == null) {
                throw new ArgumentNullException(nameof(points));
            }

            var values = new List<int>(points);
            if (type == DjVuLinkAreaType.Poly) {
                if (values.Count < 4 || (values.Count & 1) != 0) {
                    throw new ArgumentException("A polygon requires an even number of at least four coordinates.", nameof(points));
                }
            } else if (values.Count != 4) {
                throw new ArgumentException("This link area requires four coordinates.", nameof(points));
            }

            this.Type = type;
            this.Points = values.AsReadOnly();
        }

        /// <summary>
        /// <para>Gets the shape of the area.</para>
        /// <para>Возвращает форму области.</para>
        /// </summary>
        public DjVuLinkAreaType Type { get; }

        /// <summary>
        /// <para>Gets the area coordinates.</para>
        /// <para>Возвращает координаты области.</para>
        /// </summary>
        public IReadOnlyList<int> Points { get; }

        /// <summary>
        /// <para>Creates a rectangular link area.</para>
        /// <para>Создает прямоугольную область ссылки.</para>
        /// </summary>
        /// <param name="x">
        /// <para>The horizontal coordinate of the rectangle.</para>
        /// <para>Горизонтальная координата прямоугольника.</para>
        /// </param>
        /// <param name="y">
        /// <para>The vertical coordinate of the rectangle.</para>
        /// <para>Вертикальная координата прямоугольника.</para>
        /// </param>
        /// <param name="width">
        /// <para>The rectangle width.</para>
        /// <para>Ширина прямоугольника.</para>
        /// </param>
        /// <param name="height">
        /// <para>The rectangle height.</para>
        /// <para>Высота прямоугольника.</para>
        /// </param>
        /// <returns>
        /// <para>The created link area.</para>
        /// <para>Созданная область ссылки.</para>
        /// </returns>
        public static DjVuLinkArea Rect(int x, int y, int width, int height) {
            return new DjVuLinkArea(DjVuLinkAreaType.Rect, new[] { x, y, width, height });
        }

        /// <summary>
        /// <para>Creates an elliptical link area.</para>
        /// <para>Создает эллиптическую область ссылки.</para>
        /// </summary>
        /// <param name="x">
        /// <para>The horizontal coordinate of the ellipse bounds.</para>
        /// <para>Горизонтальная координата границ эллипса.</para>
        /// </param>
        /// <param name="y">
        /// <para>The vertical coordinate of the ellipse bounds.</para>
        /// <para>Вертикальная координата границ эллипса.</para>
        /// </param>
        /// <param name="width">
        /// <para>The ellipse bounds width.</para>
        /// <para>Ширина границ эллипса.</para>
        /// </param>
        /// <param name="height">
        /// <para>The ellipse bounds height.</para>
        /// <para>Высота границ эллипса.</para>
        /// </param>
        /// <returns>
        /// <para>The created link area.</para>
        /// <para>Созданная область ссылки.</para>
        /// </returns>
        public static DjVuLinkArea Oval(int x, int y, int width, int height) {
            return new DjVuLinkArea(DjVuLinkAreaType.Oval, new[] { x, y, width, height });
        }

        /// <summary>
        /// <para>Creates a text link area.</para>
        /// <para>Создает текстовую область ссылки.</para>
        /// </summary>
        /// <param name="x">
        /// <para>The horizontal coordinate of the text bounds.</para>
        /// <para>Горизонтальная координата границ текста.</para>
        /// </param>
        /// <param name="y">
        /// <para>The vertical coordinate of the text bounds.</para>
        /// <para>Вертикальная координата границ текста.</para>
        /// </param>
        /// <param name="width">
        /// <para>The text bounds width.</para>
        /// <para>Ширина границ текста.</para>
        /// </param>
        /// <param name="height">
        /// <para>The text bounds height.</para>
        /// <para>Высота границ текста.</para>
        /// </param>
        /// <returns>
        /// <para>The created link area.</para>
        /// <para>Созданная область ссылки.</para>
        /// </returns>
        public static DjVuLinkArea Text(int x, int y, int width, int height) {
            return new DjVuLinkArea(DjVuLinkAreaType.Text, new[] { x, y, width, height });
        }

        /// <summary>
        /// <para>Creates a line link area.</para>
        /// <para>Создает линейную область ссылки.</para>
        /// </summary>
        /// <param name="x0">
        /// <para>The horizontal coordinate of the start point.</para>
        /// <para>Горизонтальная координата начальной точки.</para>
        /// </param>
        /// <param name="y0">
        /// <para>The vertical coordinate of the start point.</para>
        /// <para>Вертикальная координата начальной точки.</para>
        /// </param>
        /// <param name="x1">
        /// <para>The horizontal coordinate of the end point.</para>
        /// <para>Горизонтальная координата конечной точки.</para>
        /// </param>
        /// <param name="y1">
        /// <para>The vertical coordinate of the end point.</para>
        /// <para>Вертикальная координата конечной точки.</para>
        /// </param>
        /// <returns>
        /// <para>The created link area.</para>
        /// <para>Созданная область ссылки.</para>
        /// </returns>
        public static DjVuLinkArea Line(int x0, int y0, int x1, int y1) {
            return new DjVuLinkArea(DjVuLinkAreaType.Line, new[] { x0, y0, x1, y1 });
        }

        /// <summary>
        /// <para>Creates a polygonal link area.</para>
        /// <para>Создает многоугольную область ссылки.</para>
        /// </summary>
        /// <param name="points">
        /// <para>The polygon coordinates as alternating horizontal and vertical values.</para>
        /// <para>Координаты многоугольника в виде чередующихся горизонтальных и вертикальных значений.</para>
        /// </param>
        /// <returns>
        /// <para>The created link area.</para>
        /// <para>Созданная область ссылки.</para>
        /// </returns>
        public static DjVuLinkArea Poly(params int[] points) {
            return new DjVuLinkArea(DjVuLinkAreaType.Poly, points);
        }

        internal DjVuSList ToExpression() {
            var list = new DjVuSList();
            list.Items.Add(new DjVuSSymbol(TypeName(this.Type)));
            foreach (int point in this.Points) {
                list.Items.Add(new DjVuSSymbol(point.ToString(CultureInfo.InvariantCulture)));
            }
            return list;
        }

        internal static DjVuLinkArea Parse(DjVuSList list) {
            if (list.Items.Count < 2) {
                throw new DjVuFormatException("A DjVu link area is too short.");
            }

            string name = ReadSymbol(list.Items[0]);
            DjVuLinkAreaType type;
            switch (name) {
                case "rect":
                    type = DjVuLinkAreaType.Rect;
                    break;
                case "oval":
                    type = DjVuLinkAreaType.Oval;
                    break;
                case "poly":
                    type = DjVuLinkAreaType.Poly;
                    break;
                case "text":
                    type = DjVuLinkAreaType.Text;
                    break;
                case "line":
                    type = DjVuLinkAreaType.Line;
                    break;
                default:
                    throw new DjVuFormatException($"Unsupported DjVu link area '{name}'.");
            }

            var points = new List<int>();
            for (int i = 1; i < list.Items.Count; i++) {
                points.Add(ReadInt(list.Items[i]));
            }
            return new DjVuLinkArea(type, points);
        }

        internal static string TypeName(DjVuLinkAreaType type) {
            switch (type) {
                case DjVuLinkAreaType.Rect:
                    return "rect";
                case DjVuLinkAreaType.Oval:
                    return "oval";
                case DjVuLinkAreaType.Poly:
                    return "poly";
                case DjVuLinkAreaType.Text:
                    return "text";
                case DjVuLinkAreaType.Line:
                    return "line";
                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        internal static string ReadSymbol(DjVuSExpression expression) {
            var symbol = expression as DjVuSSymbol;
            if (symbol == null) {
                throw new DjVuFormatException("Expected a symbol in a DjVu s-expression.");
            }
            return symbol.Value;
        }

        internal static int ReadInt(DjVuSExpression expression) {
            var symbol = expression as DjVuSSymbol;
            if (symbol != null) {
                int value;
                if (int.TryParse(symbol.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)) {
                    return value;
                }
            }
            var text = expression as DjVuSString;
            if (text != null) {
                int value;
                if (int.TryParse(text.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)) {
                    return value;
                }
            }
            throw new DjVuFormatException("Expected an integer in a DjVu link area.");
        }

        internal static string ReadText(DjVuSExpression expression) {
            var text = expression as DjVuSString;
            if (text != null) {
                return text.Value;
            }
            var symbol = expression as DjVuSSymbol;
            if (symbol != null) {
                return symbol.Value;
            }
            throw new DjVuFormatException("Expected a string or symbol in a DjVu s-expression.");
        }
    }

    /// <summary>
    /// <para>Represents a hyperlink in a DjVu page.</para>
    /// <para>Представляет гиперссылку на странице DjVu.</para>
    /// </summary>
    public sealed class DjVuLink {

        private readonly List<DjVuLinkArea> _areas;

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuLink"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuLink"/>.</para>
        /// </summary>
        /// <param name="url">
        /// <para>The link target URL.</para>
        /// <para>URL назначения ссылки.</para>
        /// </param>
        /// <param name="comment">
        /// <para>The link comment or tooltip.</para>
        /// <para>Комментарий или подсказка ссылки.</para>
        /// </param>
        /// <param name="areas">
        /// <para>The clickable areas of the link.</para>
        /// <para>Области ссылки, доступные для нажатия.</para>
        /// </param>
        /// <param name="target">
        /// <para>The optional target frame or window name.</para>
        /// <para>Необязательное имя целевого фрейма или окна.</para>
        /// </param>
        public DjVuLink(
            string url,
            string comment,
            IEnumerable<DjVuLinkArea> areas,
            string? target = null) {

            this.Url = url ?? throw new ArgumentNullException(nameof(url));
            this.Comment = comment ?? throw new ArgumentNullException(nameof(comment));
            this.Target = target;
            this._areas = areas == null
                ? new List<DjVuLinkArea>()
                : new List<DjVuLinkArea>(areas);
            if (this._areas.Count == 0) {
                throw new ArgumentException("At least one link area is required.", nameof(areas));
            }
        }

        /// <summary>
        /// <para>Gets the link target URL.</para>
        /// <para>Возвращает URL назначения ссылки.</para>
        /// </summary>
        public string Url { get; }

        /// <summary>
        /// <para>Gets the link comment or tooltip.</para>
        /// <para>Возвращает комментарий или подсказку ссылки.</para>
        /// </summary>
        public string Comment { get; }

        /// <summary>
        /// <para>Gets the optional target frame or window name.</para>
        /// <para>Возвращает необязательное имя целевого фрейма или окна.</para>
        /// </summary>
        public string? Target { get; }

        /// <summary>
        /// <para>Gets the clickable areas of the link.</para>
        /// <para>Возвращает области ссылки, доступные для нажатия.</para>
        /// </summary>
        public IReadOnlyList<DjVuLinkArea> Areas => this._areas;

        internal DjVuSList ToExpression() {
            var list = new DjVuSList();
            list.Items.Add(new DjVuSSymbol("maparea"));

            if (this.Target == null) {
                list.Items.Add(new DjVuSString(this.Url));
            } else {
                var url = new DjVuSList();
                url.Items.Add(new DjVuSSymbol("url"));
                url.Items.Add(new DjVuSString(this.Url));
                url.Items.Add(new DjVuSString(this.Target));
                list.Items.Add(url);
            }

            list.Items.Add(new DjVuSString(this.Comment));
            foreach (DjVuLinkArea area in this._areas) {
                list.Items.Add(area.ToExpression());
            }
            return list;
        }

        internal static DjVuLink Parse(DjVuSList list) {
            if (list.Items.Count < 4) {
                throw new DjVuFormatException("A DjVu maparea must contain a URL, a comment, and an area.");
            }

            string url;
            string? target = null;
            var urlString = list.Items[1] as DjVuSString;
            if (urlString != null) {
                url = urlString.Value;
            } else {
                var urlList = list.Items[1] as DjVuSList;
                if (urlList == null || urlList.Items.Count < 2
                    || !string.Equals(DjVuLinkArea.ReadSymbol(urlList.Items[0]), "url", StringComparison.Ordinal)) {
                    throw new DjVuFormatException("Invalid DjVu maparea URL.");
                }
                url = DjVuLinkArea.ReadText(urlList.Items[1]);
                if (urlList.Items.Count >= 3) {
                    target = DjVuLinkArea.ReadText(urlList.Items[2]);
                }
            }

            string comment;
            var commentList = list.Items[2] as DjVuSList;
            if (commentList != null && commentList.Items.Count == 0) {
                comment = string.Empty;
            } else {
                comment = DjVuLinkArea.ReadText(list.Items[2]);
            }
            var areas = new List<DjVuLinkArea>();
            for (int i = 3; i < list.Items.Count; i++) {
                var area = list.Items[i] as DjVuSList;
                if (area == null) {
                    continue;
                }
                string name = DjVuLinkArea.ReadSymbol(area.Items[0]);
                if (name == "rect" || name == "oval" || name == "poly" || name == "text" || name == "line") {
                    areas.Add(DjVuLinkArea.Parse(area));
                }
            }

            if (areas.Count == 0) {
                throw new DjVuFormatException("A DjVu maparea must contain at least one area.");
            }

            return new DjVuLink(url, comment, areas, target);
        }
    }

    /// <summary>
    /// <para>Represents the annotations of a DjVu page, including links and the background color.</para>
    /// <para>Представляет аннотации страницы DjVu, включая ссылки и цвет фона.</para>
    /// </summary>
    public sealed class DjVuPageAnnotations {

        private readonly List<DjVuLink> _links;

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuPageAnnotations"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuPageAnnotations"/>.</para>
        /// </summary>
        /// <param name="backgroundColor">
        /// <para>The page background color, or <see langword="null"/> when not specified.</para>
        /// <para>Цвет фона страницы или <see langword="null"/>, если он не задан.</para>
        /// </param>
        /// <param name="links">
        /// <para>The page links, or <see langword="null"/> to create an empty annotation set.</para>
        /// <para>Ссылки страницы или <see langword="null"/> для создания пустого набора аннотаций.</para>
        /// </param>
        public DjVuPageAnnotations(string? backgroundColor, IEnumerable<DjVuLink>? links = null) {
            this.BackgroundColor = backgroundColor;
            this._links = links == null
                ? new List<DjVuLink>()
                : new List<DjVuLink>(links);
        }

        /// <summary>
        /// <para>Gets the page background color, or <see langword="null"/> when not specified.</para>
        /// <para>Возвращает цвет фона страницы или <see langword="null"/>, если он не задан.</para>
        /// </summary>
        public string? BackgroundColor { get; }

        /// <summary>
        /// <para>Gets the page links.</para>
        /// <para>Возвращает ссылки страницы.</para>
        /// </summary>
        public IReadOnlyList<DjVuLink> Links => this._links;

        internal static DjVuPageAnnotations Parse(string? annotations) {
            string? background = null;
            var links = new List<DjVuLink>();
            if (!string.IsNullOrWhiteSpace(annotations)) {
                foreach (DjVuSExpression expression in DjVuSExpressionParser.ParseMany(annotations!)) {
                    ParseExpression(expression, ref background, links);
                }
            }
            return new DjVuPageAnnotations(background, links);
        }

        private static void ParseExpression(
            DjVuSExpression expression,
            ref string? background,
            List<DjVuLink> links) {

            var list = expression as DjVuSList;
            if (list == null || list.Items.Count == 0) {
                return;
            }

            var marker = list.Items[0] as DjVuSSymbol;
            if (marker == null) {
                foreach (DjVuSExpression item in list.Items) {
                    ParseExpression(item, ref background, links);
                }
                return;
            }

            if (string.Equals(marker.Value, "background", StringComparison.Ordinal)
                && list.Items.Count >= 2) {
                background = DjVuLinkArea.ReadText(list.Items[1]);
            } else if (string.Equals(marker.Value, "maparea", StringComparison.Ordinal)) {
                links.Add(DjVuLink.Parse(list));
            }
        }

        // Keep the original text of retained expressions, including escapes and unknown directives.
        internal static string Filter(string text, Func<string, bool> keep, string replacement = "") {
            var result = new StringBuilder();
            bool removed = false;
            int position = 0;
            while (true) {
                SkipTrivia(text, ref position);
                if (position == text.Length) {
                    break;
                }
                int start = position++;
                if (text[start] != '(') {
                    throw new DjVuFormatException("Expected a list in DjVu annotations.");
                }
                SkipTrivia(text, ref position);
                int symbolStart = position;
                while (position < text.Length && !char.IsWhiteSpace(text[position])
                    && text[position] != '(' && text[position] != ')' && text[position] != ';'
                    && text[position] != '"') {
                    position++;
                }
                string name = text.Substring(symbolStart, position - symbolStart);
                int depth = 1;
                bool quoted = false;
                while (depth > 0) {
                    if (position >= text.Length) {
                        throw new DjVuFormatException("Unterminated list in DjVu annotations.");
                    }
                    char c = text[position++];
                    if (quoted) {
                        if (c == '\\') {
                            position++;
                        } else if (c == '"') {
                            quoted = false;
                        }
                    } else if (c == '"') {
                        quoted = true;
                    } else if (c == ';') {
                        position--;
                        SkipTrivia(text, ref position);
                    } else if (c == '(') {
                        depth++;
                    } else if (c == ')') {
                        depth--;
                    }
                }
                if (keep(name)) {
                    result.Append(text, start, position - start).Append('\n');
                } else {
                    removed = true;
                }
            }
            return !removed && replacement.Length == 0 ? text : result.Append(replacement).ToString();
        }

        private static void SkipTrivia(string text, ref int position) {
            while (position < text.Length) {
                if (char.IsWhiteSpace(text[position])) {
                    position++;
                } else if (text[position] == ';') {
                    while (position < text.Length && text[position] != '\n' && text[position] != '\r') {
                        position++;
                    }
                } else {
                    return;
                }
            }
        }

        internal string Serialize() {
            var builder = new StringBuilder();
            if (this.BackgroundColor != null) {
                builder.Append("(background ");
                builder.Append(this.BackgroundColor);
                builder.Append(')');
                builder.Append('\n');
            }
            foreach (DjVuLink link in this._links) {
                link.ToExpression().Write(builder);
                builder.Append('\n');
            }
            return builder.ToString();
        }
    }
}

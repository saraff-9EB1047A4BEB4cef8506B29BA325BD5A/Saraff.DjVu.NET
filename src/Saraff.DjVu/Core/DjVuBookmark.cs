// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Saraff.DjVu {

    /// <summary>
    /// <para>Represents an entry in the outline (bookmarks) of a DjVu document.</para>
    /// <para>Представляет элемент структуры (закладок) документа DjVu.</para>
    /// </summary>
    public sealed class DjVuBookmark {

        private readonly List<DjVuBookmark> _children;

        /// <summary>
        /// <para>Initializes a new instance of the <see cref="DjVuBookmark"/> class.</para>
        /// <para>Инициализирует новый экземпляр класса <see cref="DjVuBookmark"/>.</para>
        /// </summary>
        /// <param name="title">
        /// <para>The bookmark title.</para>
        /// <para>Заголовок закладки.</para>
        /// </param>
        /// <param name="target">
        /// <para>The bookmark target, for example <c>#3</c> for the third page.</para>
        /// <para>Назначение закладки, например <c>#3</c> для третьей страницы.</para>
        /// </param>
        /// <param name="children">
        /// <para>The child bookmarks, or <see langword="null"/> when there are none.</para>
        /// <para>Дочерние закладки или <see langword="null"/>, если их нет.</para>
        /// </param>
        public DjVuBookmark(
            string title,
            string target,
            IEnumerable<DjVuBookmark>? children = null) {

            this.Title = title ?? throw new ArgumentNullException(nameof(title));
            this.Target = target ?? throw new ArgumentNullException(nameof(target));
            this._children = children == null
                ? new List<DjVuBookmark>()
                : new List<DjVuBookmark>(children);
        }

        /// <summary>
        /// <para>Gets the bookmark title.</para>
        /// <para>Возвращает заголовок закладки.</para>
        /// </summary>
        public string Title { get; }

        /// <summary>
        /// <para>Gets the bookmark target.</para>
        /// <para>Возвращает назначение закладки.</para>
        /// </summary>
        public string Target { get; }

        /// <summary>
        /// <para>Gets the child bookmarks.</para>
        /// <para>Возвращает дочерние закладки.</para>
        /// </summary>
        public IReadOnlyList<DjVuBookmark> Children => this._children;

        /// <summary>
        /// <para>Gets the page number referenced by the target, or <see langword="null"/> when the target is not a page reference.</para>
        /// <para>Возвращает номер страницы, на которую указывает назначение, или <see langword="null"/>, если назначение не является ссылкой на страницу.</para>
        /// </summary>
        public int? PageNumber {
            get {
                if (this.Target.Length > 1 && this.Target[0] == '#') {
                    int number;
                    if (int.TryParse(
                        this.Target.Substring(1),
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out number)) {
                        return number;
                    }
                }
                return null;
            }
        }

        internal DjVuSList ToExpression() {
            var list = new DjVuSList();
            list.Items.Add(new DjVuSString(this.Title));
            list.Items.Add(new DjVuSString(this.Target));
            foreach (DjVuBookmark child in this._children) {
                list.Items.Add(child.ToExpression());
            }
            return list;
        }
    }

    /// <summary>
    /// <para>Parses and serializes DjVu document outlines (bookmarks).</para>
    /// <para>Разбирает и сериализует структуру (закладки) документа DjVu.</para>
    /// </summary>
    public static class DjVuBookmarks {

        /// <summary>
        /// <para>Parses a serialized DjVu outline into bookmark entries.</para>
        /// <para>Разбирает сериализованную структуру DjVu в список закладок.</para>
        /// </summary>
        /// <param name="outline">
        /// <para>The serialized outline, or <see langword="null"/> or empty when there are no bookmarks.</para>
        /// <para>Сериализованная структура или <see langword="null"/>/пустая строка, если закладок нет.</para>
        /// </param>
        /// <returns>
        /// <para>The parsed bookmarks.</para>
        /// <para>Разобранные закладки.</para>
        /// </returns>
        public static IReadOnlyList<DjVuBookmark> Parse(string? outline) {
            if (string.IsNullOrWhiteSpace(outline)) {
                return Array.Empty<DjVuBookmark>();
            }

            DjVuSExpression expression = DjVuSExpressionParser.Parse(outline!);
            var root = expression as DjVuSList;
            if (root == null || root.Items.Count == 0) {
                throw new DjVuFormatException("The DjVu outline must be a (bookmarks ...) list.");
            }

            var marker = root.Items[0] as DjVuSSymbol;
            if (marker == null || !string.Equals(marker.Value, "bookmarks", StringComparison.Ordinal)) {
                throw new DjVuFormatException("The DjVu outline must start with the 'bookmarks' symbol.");
            }

            var result = new List<DjVuBookmark>();
            for (int i = 1; i < root.Items.Count; i++) {
                result.Add(ParseEntry(root.Items[i]));
            }
            return result;
        }

        /// <summary>
        /// <para>Serializes bookmark entries into a DjVu outline.</para>
        /// <para>Сериализует закладки в структуру DjVu.</para>
        /// </summary>
        /// <param name="bookmarks">
        /// <para>The bookmarks to serialize.</para>
        /// <para>Сериализуемые закладки.</para>
        /// </param>
        /// <returns>
        /// <para>The serialized outline.</para>
        /// <para>Сериализованная структура.</para>
        /// </returns>
        public static string Serialize(IEnumerable<DjVuBookmark> bookmarks) {
            if (bookmarks == null) {
                throw new ArgumentNullException(nameof(bookmarks));
            }

            var root = new DjVuSList();
            root.Items.Add(new DjVuSSymbol("bookmarks"));
            foreach (DjVuBookmark bookmark in bookmarks) {
                if (bookmark == null) {
                    throw new ArgumentException("A bookmark cannot be null.", nameof(bookmarks));
                }
                root.Items.Add(bookmark.ToExpression());
            }

            var builder = new StringBuilder();
            root.Write(builder);
            return builder.ToString();
        }

        private static DjVuBookmark ParseEntry(DjVuSExpression expression) {
            var list = expression as DjVuSList;
            if (list == null || list.Items.Count < 2) {
                throw new DjVuFormatException(
                    "Each DjVu outline entry must contain a title, a target, and optional children.");
            }

            string title = ReadText(list.Items[0]);
            string target = ReadText(list.Items[1]);
            var children = new List<DjVuBookmark>();
            for (int i = 2; i < list.Items.Count; i++) {
                children.Add(ParseEntry(list.Items[i]));
            }
            return new DjVuBookmark(title, target, children);
        }

        private static string ReadText(DjVuSExpression expression) {
            var text = expression as DjVuSString;
            if (text != null) {
                return text.Value;
            }
            var symbol = expression as DjVuSSymbol;
            if (symbol != null) {
                return symbol.Value;
            }
            throw new DjVuFormatException("Expected a string or symbol in a DjVu outline entry.");
        }
    }
}

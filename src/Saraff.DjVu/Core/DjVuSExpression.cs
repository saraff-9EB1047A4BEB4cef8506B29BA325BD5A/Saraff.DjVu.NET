// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.Collections.Generic;
using System.Text;

namespace Saraff.DjVu {

    internal abstract class DjVuSExpression {

        public abstract void Write(StringBuilder builder);

        public override string ToString() {
            var builder = new StringBuilder();
            this.Write(builder);
            return builder.ToString();
        }
    }

    internal sealed class DjVuSList : DjVuSExpression {

        public DjVuSList() {
            this.Items = new List<DjVuSExpression>();
        }

        public DjVuSList(IEnumerable<DjVuSExpression> items) {
            this.Items = new List<DjVuSExpression>(items);
        }

        public List<DjVuSExpression> Items { get; }

        public override void Write(StringBuilder builder) {
            builder.Append('(');
            for (int i = 0; i < this.Items.Count; i++) {
                if (i != 0) {
                    builder.Append(' ');
                }
                this.Items[i].Write(builder);
            }
            builder.Append(')');
        }
    }

    internal sealed class DjVuSString : DjVuSExpression {

        public DjVuSString(string value) {
            this.Value = value ?? throw new ArgumentNullException(nameof(value));
        }

        public string Value { get; }

        public override void Write(StringBuilder builder) {
            builder.Append('"');
            foreach (char c in this.Value) {
                switch (c) {
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < ' ' || c == '\u007f') {
                            builder.Append('\\');
                            builder.Append((char)('0' + (c >> 6)));
                            builder.Append((char)('0' + ((c >> 3) & 7)));
                            builder.Append((char)('0' + (c & 7)));
                        } else {
                            builder.Append(c);
                        }
                        break;
                }
            }
            builder.Append('"');
        }
    }

    internal sealed class DjVuSSymbol : DjVuSExpression {

        public DjVuSSymbol(string value) {
            this.Value = value ?? throw new ArgumentNullException(nameof(value));
        }

        public string Value { get; }

        public override void Write(StringBuilder builder) {
            builder.Append(this.Value);
        }
    }

    internal static class DjVuSExpressionParser {

        public static DjVuSExpression Parse(string text) {
            if (text == null) {
                throw new ArgumentNullException(nameof(text));
            }

            var parser = new Parser(text);
            DjVuSExpression expression = parser.ReadExpression();
            parser.SkipTrivia();
            if (!parser.End) {
                throw new DjVuFormatException("Unexpected trailing data in a DjVu s-expression.");
            }
            return expression;
        }

        public static IReadOnlyList<DjVuSExpression> ParseMany(string text) {
            if (text == null) {
                throw new ArgumentNullException(nameof(text));
            }

            var parser = new Parser(text);
            var result = new List<DjVuSExpression>();
            while (true) {
                parser.SkipTrivia();
                if (parser.End) {
                    break;
                }
                result.Add(parser.ReadExpression());
            }
            return result;
        }

        private sealed class Parser {

            private readonly string _text;
            private int _index;

            public Parser(string text) {
                this._text = text;
            }

            public bool End => this._index >= this._text.Length;

            public DjVuSExpression ReadExpression() {
                this.SkipTrivia();
                if (this.End) {
                    throw new DjVuFormatException("Unexpected end of a DjVu s-expression.");
                }

                char c = this._text[this._index];
                if (c == '(') {
                    this._index++;
                    var list = new DjVuSList();
                    while (true) {
                        this.SkipTrivia();
                        if (this.End) {
                            throw new DjVuFormatException("Unterminated list in a DjVu s-expression.");
                        }
                        if (this._text[this._index] == ')') {
                            this._index++;
                            return list;
                        }
                        list.Items.Add(this.ReadExpression());
                    }
                }
                if (c == ')') {
                    throw new DjVuFormatException("Unexpected ')' in a DjVu s-expression.");
                }
                if (c == '"') {
                    return new DjVuSString(this.ReadString());
                }
                return new DjVuSSymbol(this.ReadSymbol());
            }

            public void SkipTrivia() {
                while (!this.End) {
                    char c = this._text[this._index];
                    if (char.IsWhiteSpace(c)) {
                        this._index++;
                        continue;
                    }
                    if (c == ';') {
                        while (!this.End && this._text[this._index] != '\n') {
                            this._index++;
                        }
                        continue;
                    }
                    break;
                }
            }

            private string ReadString() {
                this._index++;
                var builder = new StringBuilder();
                while (!this.End) {
                    char c = this._text[this._index++];
                    if (c == '"') {
                        return builder.ToString();
                    }
                    if (c != '\\') {
                        builder.Append(c);
                        continue;
                    }
                    if (this.End) {
                        throw new DjVuFormatException("Unterminated escape in a DjVu s-expression.");
                    }
                    char escape = this._text[this._index++];
                    if (IsOctalDigit(escape)) {
                        this.ReadOctalRun(builder, escape);
                        continue;
                    }
                    switch (escape) {
                        case 'a':
                            builder.Append('\a');
                            break;
                        case 'b':
                            builder.Append('\b');
                            break;
                        case 'f':
                            builder.Append('\f');
                            break;
                        case 'v':
                            builder.Append('\v');
                            break;
                        case 'n':
                            builder.Append('\n');
                            break;
                        case 'r':
                            builder.Append('\r');
                            break;
                        case 't':
                            builder.Append('\t');
                            break;
                        case '\\':
                            builder.Append('\\');
                            break;
                        case '"':
                            builder.Append('"');
                            break;
                        default:
                            builder.Append(escape);
                            break;
                    }
                }
                throw new DjVuFormatException("Unterminated string in a DjVu s-expression.");
            }

            private void ReadOctalRun(StringBuilder builder, char digit) {
                // DjVuLibre escapes UTF-8 bytes, not Unicode code points.
                var bytes = new List<byte>();
                while (true) {
                    int value = digit - '0';
                    for (int i = 1; i < 3 && !this.End && IsOctalDigit(this._text[this._index]); i++) {
                        value = (value << 3) + this._text[this._index++] - '0';
                    }
                    bytes.Add(unchecked((byte)value));
                    if (this._text.Length - this._index < 2 || this._text[this._index] != '\\'
                        || !IsOctalDigit(this._text[this._index + 1])) {
                        break;
                    }
                    digit = this._text[this._index + 1];
                    this._index += 2;
                }
                builder.Append(Encoding.UTF8.GetString(bytes.ToArray()));
            }

            private static bool IsOctalDigit(char c) => c >= '0' && c <= '7';

            private string ReadSymbol() {
                int start = this._index;
                while (!this.End) {
                    char c = this._text[this._index];
                    if (char.IsWhiteSpace(c) || c == '(' || c == ')' || c == ';') {
                        break;
                    }
                    this._index++;
                }
                if (this._index == start) {
                    throw new DjVuFormatException("Invalid symbol in a DjVu s-expression.");
                }
                return this._text.Substring(start, this._index - start);
            }
        }
    }
}

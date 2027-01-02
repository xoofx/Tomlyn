// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Tomlyn.Helpers;
using Tomlyn.Model;
using Tomlyn.Syntax;

namespace Tomlyn.Serialization.Internal;

internal static class TomlModelTextWriter
{
    public static void WriteDocument(TextWriter writer, TomlTable root, TomlSerializerOptions options, TomlPropertiesMetadata? documentMetadata = null)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(root, nameof(root));
        ArgumentGuard.ThrowIfNull(options, nameof(options));

        var state = new State(writer, options);
        var path = new List<string>();
        state.WriteTableBody(root, path, headerKind: HeaderKind.None, headerMetadata: null, depth: 1);
        state.WriteDocumentTrailingTrivia(documentMetadata);
    }

    private enum HeaderKind
    {
        None = 0,
        Table = 1,
        TableArrayElement = 2,
    }

    private sealed class State
    {
        private readonly TextWriter _writer;
        private readonly TomlSerializerOptions _options;
        private readonly int _effectiveMaxDepth;
        private readonly string _newLine;
        private readonly string _arrayElementIndent;
        private bool _hasWrittenLine;
        private bool _wrotePendingBlankLine;

        public State(TextWriter writer, TomlSerializerOptions options)
        {
            _writer = writer;
            _options = options;
            _effectiveMaxDepth = TomlDepthHelper.GetEffectiveMaxDepth(options.MaxDepth);
            _newLine = options.NewLine == TomlNewLineKind.CrLf ? "\r\n" : "\n";
            _arrayElementIndent = options.WriteIndented ? new string(' ', options.IndentSize) : string.Empty;
        }

        public void WriteTableBody(TomlTable table, List<string> path, HeaderKind headerKind, TomlPropertiesMetadata? headerMetadata, int depth)
        {
            ValidateDepth(depth);
            var skipDirectKeyValues = false;
            if (headerKind != HeaderKind.None)
            {
                if (ShouldWriteHeader(table, path, headerKind, headerMetadata, depth))
                {
                    // The trivia of a header is stored with the key in the parent table metadata, not in the table itself.
                    WriteHeader(path, headerKind, headerMetadata);
                }
                else
                {
                    // Preserve any blank-line trivia captured before an omitted super-table header
                    // without letting BlankLineBeforeTableHeaders emit an extra blank line before the child header.
                    if (WriteNewLineTrivia(headerMetadata, path[path.Count - 1]))
                    {
                        _wrotePendingBlankLine = true;
                    }

                    // Omitted super-tables have no direct key-value pairs by definition.
                    skipDirectKeyValues = true;
                }
            }

            // 1) scalar/array/inline-table key-values
            if (!skipDirectKeyValues)
            {
                foreach (var pair in table)
                {
                    var propertyMetadata = GetPropertyMetadata(table.PropertiesMetadata, pair.Key);
                    if (pair.Value is TomlTableArray tableArray)
                    {
                        if (IsInlineTableArray(tableArray, propertyMetadata, depth + 1))
                        {
                            WriteTableArrayInline(pair.Key, tableArray, table.PropertiesMetadata, depth);
                        }

                        continue;
                    }

                    if (pair.Value is TomlTable subTable && !ShouldInlineTable(subTable, depth + 1, propertyMetadata?.InlineTablePolicy))
                    {
                        continue;
                    }

                    WriteKeyValuePair(table, pair.Key, pair.Value, depth);
                }
            }

            // 2) named tables
            foreach (var pair in table)
            {
                var propertyMetadata = GetPropertyMetadata(table.PropertiesMetadata, pair.Key);
                if (pair.Value is TomlTable subTable && !ShouldInlineTable(subTable, depth + 1, propertyMetadata?.InlineTablePolicy))
                {
                    path.Add(pair.Key);
                    WriteTableBody(subTable, path, HeaderKind.Table, table.PropertiesMetadata, depth + 1);
                    path.RemoveAt(path.Count - 1);
                }
            }

            // 3) table arrays
            foreach (var pair in table)
            {
                if (pair.Value is not TomlTableArray tableArray)
                {
                    continue;
                }

                var propertyMetadata = GetPropertyMetadata(table.PropertiesMetadata, pair.Key);
                if (IsInlineTableArray(tableArray, propertyMetadata, depth + 1))
                {
                    continue;
                }

                path.Add(pair.Key);
                WriteTableArray(tableArray, path, table.PropertiesMetadata, depth + 1);
                path.RemoveAt(path.Count - 1);
            }
        }

        private bool ShouldWriteHeader(TomlTable table, List<string> path, HeaderKind headerKind, TomlPropertiesMetadata? headerMetadata, int depth)
        {
            // Array-of-tables elements ([[...]]) always define a new element and must never be omitted.
            if (headerKind != HeaderKind.Table)
            {
                return true;
            }

            // Keep explicit super-table headers that carry comments so metadata trivia is not lost.
            if (HasCommentTrivia(headerMetadata, path[path.Count - 1]))
            {
                return true;
            }

            var hasEmittedChildHeader = false;
            foreach (var pair in table)
            {
                var propertyMetadata = GetPropertyMetadata(table.PropertiesMetadata, pair.Key);
                if (pair.Value is TomlTableArray tableArray)
                {
                    if (IsInlineTableArray(tableArray, propertyMetadata, depth + 1))
                    {
                        return true;
                    }

                    if (tableArray.Count > 0)
                    {
                        hasEmittedChildHeader = true;
                    }

                    continue;
                }

                if (pair.Value is TomlTable subTable && !ShouldInlineTable(subTable, depth + 1, propertyMetadata?.InlineTablePolicy))
                {
                    hasEmittedChildHeader = true;
                    continue;
                }

                // Any direct key-value pair (scalar, array, or inline table) requires this table header.
                return true;
            }

            // Emit empty leaf tables (including tables with only empty header-style table arrays)
            // so the table itself is preserved in the output.
            return !hasEmittedChildHeader;
        }

        private bool IsInlineTableArray(TomlTableArray tableArray, TomlPropertyMetadata? propertyMetadata, int depth)
        {
            var tableArrayStyle = propertyMetadata?.TableArrayStyle ?? _options.TableArrayStyle;
            return tableArrayStyle == TomlTableArrayStyle.InlineArrayOfTables &&
                   IsInlineableTableArray(tableArray, depth);
        }

        private void WriteTableArray(TomlTableArray tableArray, List<string> path, TomlPropertiesMetadata? parentMetadata, int depth)
        {
            ValidateDepth(depth);
            for (var index = 0; index < tableArray.Count; index++)
            {
                // Elements are separated by a blank line; with BlankLineBeforeTableHeaders the header writes it.
                if (index > 0 && !_options.BlankLineBeforeTableHeaders)
                {
                    WriteNewLine();
                }

                // The array key trivia only exists once, so it is written with the first element header.
                WriteTableBody(tableArray[index], path, HeaderKind.TableArrayElement, index == 0 ? parentMetadata : null, depth + 1);
            }
        }

        private void WriteKeyValuePair(TomlTable table, string key, object value, int depth)
        {
            _wrotePendingBlankLine = false;
            WriteLeadingTrivia(table.PropertiesMetadata, key);

            WriteKey(key);
            _writer.Write(" = ");

            var displayKind = TomlPropertyDisplayKind.Default;
            var propertyMetadata = GetPropertyMetadata(table.PropertiesMetadata, key);
            if (propertyMetadata is not null)
            {
                displayKind = propertyMetadata.DisplayKind;
            }

            // Only the array value of a key is written across lines: nested arrays and arrays within
            // inline tables stay inline, as TOML 1.0 inline tables must fit on a single line.
            if (value is TomlArray array && UseMultilineArray(array.Count))
            {
                WriteMultilineArray(array, depth + 1);
            }
            else
            {
                WriteValue(value, displayKind, depth, propertyMetadata);
            }

            WriteTrailingTrivia(table.PropertiesMetadata, key);
            WriteNewLine();
            WriteTrailingTriviaAfterEndOfLine(table.PropertiesMetadata, key);
        }

        private bool UseMultilineArray(int count) => count > 0 && _options.ArrayLayout == TomlArrayLayout.Multiline;

        private static TomlPropertyMetadata? GetPropertyMetadata(TomlPropertiesMetadata? metadata, string key)
        {
            if (metadata is not null && metadata.TryGetProperty(key, out var propertyMetadata))
            {
                return propertyMetadata;
            }

            return null;
        }

        private bool ShouldInlineTable(TomlTable table, int depth, TomlInlineTablePolicy? policyOverride = null)
        {
            ValidateDepth(depth);
            if (table.Kind == ObjectKind.InlineTable)
            {
                return true;
            }

            return (policyOverride ?? _options.InlineTablePolicy) switch
            {
                TomlInlineTablePolicy.Always => IsInlineableTable(table, maxMemberCount: int.MaxValue, depth),
                TomlInlineTablePolicy.WhenSmall => IsInlineableTable(table, maxMemberCount: 4, depth),
                _ => false,
            };
        }

        private bool IsInlineableTable(TomlTable table, int maxMemberCount, int depth)
        {
            ValidateDepth(depth);
            if (table.Count > maxMemberCount)
            {
                return false;
            }

            foreach (var pair in table)
            {
                if (pair.Value is TomlTableArray)
                {
                    return false;
                }

                if (pair.Value is TomlTable child && !IsInlineableTable(child, maxMemberCount: int.MaxValue, depth + 1))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsInlineableTableArray(TomlTableArray tableArray, int depth)
        {
            ValidateDepth(depth);
            for (var i = 0; i < tableArray.Count; i++)
            {
                if (!IsInlineableTable(tableArray[i], maxMemberCount: int.MaxValue, depth + 1))
                {
                    return false;
                }
            }

            return true;
        }

        private void WriteTableArrayInline(string key, TomlTableArray tableArray, TomlPropertiesMetadata? metadata, int depth)
        {
            _wrotePendingBlankLine = false;
            WriteLeadingTrivia(metadata, key);
            WriteKey(key);
            _writer.Write(" = ");

            if (UseMultilineArray(tableArray.Count))
            {
                _writer.Write("[");
                WriteNewLine();
                for (var i = 0; i < tableArray.Count; i++)
                {
                    _writer.Write(_arrayElementIndent);
                    WriteInlineTable(tableArray[i], depth + 2);
                    _writer.Write(",");
                    WriteNewLine();
                }

                _writer.Write("]");
            }
            else
            {
                _writer.Write("[");
                for (var i = 0; i < tableArray.Count; i++)
                {
                    if (i > 0)
                    {
                        _writer.Write(", ");
                    }

                    WriteInlineTable(tableArray[i], depth + 2);
                }

                _writer.Write("]");
            }

            WriteTrailingTrivia(metadata, key);
            WriteNewLine();
            WriteTrailingTriviaAfterEndOfLine(metadata, key);
        }

        private void WriteHeader(List<string> path, HeaderKind kind, TomlPropertiesMetadata? metadata)
        {
            var name = path[path.Count - 1];
            var wrotePendingBlankLine = _wrotePendingBlankLine;
            _wrotePendingBlankLine = false;
            if (_options.BlankLineBeforeTableHeaders && _hasWrittenLine && !wrotePendingBlankLine && !LeadingTriviaStartsWithNewLine(metadata, name))
            {
                // Separate the header (and the comments above it) from the preceding content.
                // Trivia captured from a parsed document (or carried over from an omitted super-table)
                // may already carry a blank line: do not double it.
                WriteNewLine();
            }

            WriteLeadingTrivia(metadata, name);

            if (kind == HeaderKind.TableArrayElement)
            {
                _writer.Write("[[");
            }
            else
            {
                _writer.Write("[");
            }

            for (var i = 0; i < path.Count; i++)
            {
                if (i > 0)
                {
                    _writer.Write(".");
                }

                WriteKey(path[i]);
            }

            if (kind == HeaderKind.TableArrayElement)
            {
                _writer.Write("]]");
            }
            else
            {
                _writer.Write("]");
            }

            WriteTrailingTrivia(metadata, name);
            WriteNewLine();
            WriteTrailingTriviaAfterEndOfLine(metadata, name);
        }

        private void WriteInlineTable(TomlTable table, int depth)
        {
            ValidateDepth(depth);
            _writer.Write("{");

            var first = true;
            foreach (var pair in table)
            {
                if (!first)
                {
                    _writer.Write(", ");
                }

                first = false;
                WriteKey(pair.Key);
                _writer.Write(" = ");

                if (pair.Value is TomlTable nestedTable)
                {
                    if (!IsInlineableTable(nestedTable, maxMemberCount: int.MaxValue, depth + 1))
                    {
                        throw new TomlException("Inline tables cannot contain non-inline tables or table arrays.");
                    }

                    WriteInlineTable(nestedTable, depth + 1);
                    continue;
                }

                WriteValue(pair.Value, TomlPropertyDisplayKind.Default, depth);
            }

            _writer.Write("}");
        }

        private void WriteValue(object value, TomlPropertyDisplayKind displayKind, int depth, TomlPropertyMetadata? propertyMetadata = null)
        {
            if (value is null)
            {
                throw new TomlException("TOML does not support null values.");
            }

            switch (value)
            {
                case string s:
                    WriteString(s, displayKind, propertyMetadata);
                    return;
                case bool b:
                    _writer.Write(b ? "true" : "false");
                    return;
                case sbyte i8:
                    if (displayKind == TomlPropertyDisplayKind.Default)
                    {
                        WriteInteger(i8);
                    }
                    else
                    {
                        _writer.Write(TomlFormatHelper.ToString(i8, displayKind));
                    }
                    return;
                case byte u8:
                    if (displayKind == TomlPropertyDisplayKind.Default)
                    {
                        WriteInteger(u8);
                    }
                    else
                    {
                        _writer.Write(TomlFormatHelper.ToString(u8, displayKind));
                    }
                    return;
                case short i16:
                    if (displayKind == TomlPropertyDisplayKind.Default)
                    {
                        WriteInteger(i16);
                    }
                    else
                    {
                        _writer.Write(TomlFormatHelper.ToString(i16, displayKind));
                    }
                    return;
                case ushort u16:
                    if (displayKind == TomlPropertyDisplayKind.Default)
                    {
                        WriteInteger(u16);
                    }
                    else
                    {
                        _writer.Write(TomlFormatHelper.ToString(u16, displayKind));
                    }
                    return;
                case int i32:
                    if (displayKind == TomlPropertyDisplayKind.Default)
                    {
                        WriteInteger(i32);
                    }
                    else
                    {
                        _writer.Write(TomlFormatHelper.ToString(i32, displayKind));
                    }
                    return;
                case uint u32:
                    if (displayKind == TomlPropertyDisplayKind.Default)
                    {
                        WriteInteger(u32);
                    }
                    else
                    {
                        _writer.Write(TomlFormatHelper.ToString(u32, displayKind));
                    }
                    return;
                case long i64:
                    if (displayKind == TomlPropertyDisplayKind.Default)
                    {
                        WriteInteger(i64);
                    }
                    else
                    {
                        _writer.Write(TomlFormatHelper.ToString(i64, displayKind));
                    }
                    return;
                case ulong u64:
                    if (u64 > long.MaxValue)
                    {
                        throw new TomlException($"TOML integers are limited to signed 64-bit. Value {u64} cannot be written.");
                    }

                    if (displayKind == TomlPropertyDisplayKind.Default)
                    {
                        WriteInteger(unchecked((long)u64));
                    }
                    else
                    {
                        _writer.Write(TomlFormatHelper.ToString(u64, displayKind));
                    }
                    return;
                case float f32:
                    WriteFloat(f32);
                    return;
                case double f64:
                    WriteFloat(f64);
                    return;
                case decimal dec:
                    _writer.Write(ToTomlFloatString(dec));
                    return;
                case TomlDateTime dt:
                    _writer.Write(TomlFormatHelper.ToString(dt));
                    return;
                case DateTime dateTime:
                    _writer.Write(TomlFormatHelper.ToString(dateTime, displayKind));
                    return;
                case DateTimeOffset dateTimeOffset:
                    _writer.Write(TomlFormatHelper.ToString(dateTimeOffset, displayKind));
                    return;
#if NET6_0_OR_GREATER
                case DateOnly dateOnly:
                    _writer.Write(TomlFormatHelper.ToString(dateOnly, displayKind));
                    return;
                case TimeOnly timeOnly:
                    _writer.Write(TomlFormatHelper.ToString(timeOnly, displayKind));
                    return;
#endif
                case TomlArray array:
                    WriteArray(array, depth + 1);
                    return;
                case TomlTable inlineTable when ShouldInlineTable(inlineTable, depth + 1, propertyMetadata?.InlineTablePolicy):
                    WriteInlineTable(inlineTable, depth + 1);
                    return;
                case TomlTable:
                    throw new TomlException("Non-inline tables must be emitted as table headers.");
                case TomlTableArray:
                    throw new TomlException("Table arrays must be emitted as table headers or inline array of tables.");
                default:
                    if (value is Enum enumValue)
                    {
                        WriteString(enumValue.ToString(), displayKind, propertyMetadata);
                        return;
                    }

                    throw new TomlException($"Unsupported TOML value `{value.GetType().FullName}`.");
            }
        }

        private void WriteInteger(long value)
        {
#if NET8_0_OR_GREATER
            Span<char> buffer = stackalloc char[32];
            if (value.TryFormat(buffer, out var written, provider: CultureInfo.InvariantCulture))
            {
                _writer.Write(buffer.Slice(0, written));
                return;
            }
#endif

            _writer.Write(value.ToString(CultureInfo.InvariantCulture));
        }

        private void WriteFloat(float value)
        {
            if (float.IsNaN(value))
            {
                _writer.Write("nan");
                return;
            }

            if (float.IsPositiveInfinity(value))
            {
                _writer.Write("+inf");
                return;
            }

            if (float.IsNegativeInfinity(value))
            {
                _writer.Write("-inf");
                return;
            }

#if NET8_0_OR_GREATER
            Span<char> buffer = stackalloc char[64];
            if (value.TryFormat(buffer, out var written, "g9", CultureInfo.InvariantCulture))
            {
                WriteFloatWithDecimalPoint(buffer.Slice(0, written));
                return;
            }
#endif

            _writer.Write(TomlFormatHelper.ToString(value));
        }

        private void WriteFloat(double value)
        {
            if (double.IsNaN(value))
            {
                _writer.Write("nan");
                return;
            }

            if (double.IsPositiveInfinity(value))
            {
                _writer.Write("+inf");
                return;
            }

            if (double.IsNegativeInfinity(value))
            {
                _writer.Write("-inf");
                return;
            }

#if NET8_0_OR_GREATER
            Span<char> buffer = stackalloc char[64];
            if (value.TryFormat(buffer, out var written, "R", CultureInfo.InvariantCulture))
            {
                WriteFloatWithDecimalPoint(buffer.Slice(0, written));
                return;
            }
#endif

            _writer.Write(TomlFormatHelper.ToString(value));
        }

#if NET8_0_OR_GREATER
        private void WriteFloatWithDecimalPoint(ReadOnlySpan<char> text)
        {
            if (text.Length == 1 && text[0] == '0')
            {
                _writer.Write("0.0");
                return;
            }

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c == '.' || c == 'e' || c == 'E')
                {
                    _writer.Write(text);
                    return;
                }
            }

            _writer.Write(text);
            _writer.Write(".0");
        }
#endif

        private void WriteArray(TomlArray array, int depth)
        {
            ValidateDepth(depth);
            _writer.Write("[");
            for (var i = 0; i < array.Count; i++)
            {
                if (i > 0)
                {
                    _writer.Write(", ");
                }

                WriteArrayElement(array[i]!, depth);
            }
            _writer.Write("]");
        }

        private void WriteMultilineArray(TomlArray array, int depth)
        {
            ValidateDepth(depth);
            _writer.Write("[");
            WriteNewLine();
            for (var i = 0; i < array.Count; i++)
            {
                _writer.Write(_arrayElementIndent);
                WriteArrayElement(array[i]!, depth);
                // A trailing comma keeps diffs to one line when an element is added or removed.
                _writer.Write(",");
                WriteNewLine();
            }

            _writer.Write("]");
        }

        private void WriteArrayElement(object value, int depth)
        {
            if (value is TomlTable nestedTable)
            {
                if (!IsInlineableTable(nestedTable, maxMemberCount: int.MaxValue, depth + 1))
                {
                    throw new TomlException("Arrays cannot contain non-inline tables or table arrays.");
                }

                WriteInlineTable(nestedTable, depth + 1);
                return;
            }

            WriteValue(value, TomlPropertyDisplayKind.Default, depth);
        }

        private void ValidateDepth(int depth)
        {
            if (depth > _effectiveMaxDepth)
            {
                TomlDepthHelper.ThrowDepthExceeded(_effectiveMaxDepth);
            }
        }

        private void WriteKey(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                _writer.Write('\"');
                WriteEscapedBasicStringContent(name, allowNewLinesAndTabs: false);
                _writer.Write('\"');
                return;
            }

            // A-Za-z0-9_-
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (!(c >= 'a' && c <= 'z' ||
                      c >= 'A' && c <= 'Z' ||
                      c >= '0' && c <= '9' ||
                      c == '_' ||
                      c == '-') ||
                    c == '.')
                {
                    _writer.Write('\"');
                    WriteEscapedBasicStringContent(name, allowNewLinesAndTabs: false);
                    _writer.Write('\"');
                    return;
                }
            }

            _writer.Write(name);
        }

        private void WriteString(string value, TomlPropertyDisplayKind displayKind, TomlPropertyMetadata? propertyMetadata)
        {
            var preferences = _options.StringStylePreferences;
            var allowHexEscapes = propertyMetadata?.AllowHexEscapes ?? preferences.AllowHexEscapes;
            if (displayKind == TomlPropertyDisplayKind.Default)
            {
                var style = propertyMetadata?.StringStyle ?? preferences.DefaultStyle;
                var preferLiteralWhenNoEscapes = propertyMetadata?.PreferLiteralWhenNoEscapes ?? preferences.PreferLiteralWhenNoEscapes;
                if (preferLiteralWhenNoEscapes && style == TomlStringStyle.Basic && IsSafeStringLiteral(value))
                {
                    style = TomlStringStyle.Literal;
                }

                displayKind = style switch
                {
                    TomlStringStyle.Literal => TomlPropertyDisplayKind.StringLiteral,
                    TomlStringStyle.MultilineBasic => TomlPropertyDisplayKind.StringMulti,
                    TomlStringStyle.MultilineLiteral => TomlPropertyDisplayKind.StringLiteralMulti,
                    _ => TomlPropertyDisplayKind.Default,
                };
            }

            switch (displayKind)
            {
                case TomlPropertyDisplayKind.StringMulti:
                {
                    _writer.Write("\"\"\"");
                    WriteLeadingNewLineForMultilineString(value);
                    WriteEscapedBasicStringContent(value, allowNewLinesAndTabs: true, allowHexEscapes);
                    _writer.Write("\"\"\"");
                    return;
                }
                case TomlPropertyDisplayKind.StringLiteral:
                    if (IsSafeStringLiteral(value))
                    {
                        _writer.Write('\'');
                        _writer.Write(value);
                        _writer.Write('\'');
                        return;
                    }
                    break;
                case TomlPropertyDisplayKind.StringLiteralMulti:
                    if (IsSafeStringLiteralMulti(value))
                    {
                        _writer.Write("'''");
                        WriteLeadingNewLineForMultilineString(value);
                        _writer.Write(value);
                        _writer.Write("'''");
                        return;
                    }
                    break;
            }

            _writer.Write('\"');
            WriteEscapedBasicStringContent(value, allowNewLinesAndTabs: false, allowHexEscapes);
            _writer.Write('\"');
        }

        private void WriteLeadingNewLineForMultilineString(string value)
        {
            // A newline immediately following the opening delimiter of a multi-line string is trimmed
            // by TOML parsers, so emit an extra one to preserve a leading newline in the value.
            if (value.Length > 0 && (value[0] == '\n' || (value[0] == '\r' && value.Length > 1 && value[1] == '\n')))
            {
                WriteNewLine();
            }
        }

        private void WriteEscapedBasicStringContent(string value, bool allowNewLinesAndTabs, bool allowHexEscapes = true)
        {
            if (!RequiresEscaping(value, allowNewLinesAndTabs))
            {
                _writer.Write(value);
                return;
            }

            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];

                if (allowNewLinesAndTabs)
                {
                    if (c == '\r' && i + 1 < value.Length && value[i + 1] == '\n')
                    {
                        _writer.Write("\r\n");
                        i++;
                        continue;
                    }

                    if (c == '\n')
                    {
                        _writer.Write('\n');
                        continue;
                    }

                    if (c == '\t')
                    {
                        _writer.Write('\t');
                        continue;
                    }
                }

                if (c < ' ' || c == '"' || c == '\\' || char.IsControl(c))
                {
                    switch (c)
                    {
                        case '\b':
                            _writer.Write("\\b");
                            continue;
                        case '\t':
                            _writer.Write("\\t");
                            continue;
                        case '\n':
                            _writer.Write("\\n");
                            continue;
                        case '\f':
                            _writer.Write("\\f");
                            continue;
                        case '\r':
                            _writer.Write("\\r");
                            continue;
                        case '"':
                            _writer.Write("\\\"");
                            continue;
                        case '\\':
                            _writer.Write("\\\\");
                            continue;
                        default:
                            if (!allowHexEscapes)
                            {
                                throw new TomlException("The string contains a control character that requires a hexadecimal escape, but hexadecimal escapes are disabled.");
                            }

                            _writer.Write("\\u");
                            WriteHex4((ushort)c);
                            continue;
                    }
                }

                _writer.Write(c);
            }
        }

        private static bool RequiresEscaping(string value, bool allowNewLinesAndTabs)
        {
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];

                if (allowNewLinesAndTabs)
                {
                    if (c == '\r' && i + 1 < value.Length && value[i + 1] == '\n')
                    {
                        i++;
                        continue;
                    }

                    if (c == '\n' || c == '\t')
                    {
                        continue;
                    }
                }

                if (c < ' ' || c == '"' || c == '\\' || char.IsControl(c))
                {
                    return true;
                }
            }

            return false;
        }

        private void WriteHex4(ushort value)
        {
            WriteHexDigit((value >> 12) & 0xF);
            WriteHexDigit((value >> 8) & 0xF);
            WriteHexDigit((value >> 4) & 0xF);
            WriteHexDigit(value & 0xF);
        }

        private void WriteHexDigit(int value)
        {
            _writer.Write((char)(value < 10 ? '0' + value : 'A' + (value - 10)));
        }

        private static bool IsSafeStringLiteral(string text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (char.IsControl(c) || c == '\'')
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsSafeStringLiteralMulti(string text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                // Newlines are permitted.
                if ((c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') || c == '\n')
                {
                    continue;
                }

                if (char.IsControl(c))
                {
                    return false;
                }

                // Sequence of 3 or more ' are not permitted.
                if (c == '\'')
                {
                    if (i + 2 < text.Length && text[i + 1] == '\'' && text[i + 2] == '\'')
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static string ToTomlFloatString(decimal value)
        {
            // TOML has no decimal type; represent `decimal` as a float.
            var text = value.ToString("G", CultureInfo.InvariantCulture);
            if (text.IndexOf('.') >= 0 || text.IndexOf('e') >= 0 || text.IndexOf('E') >= 0)
            {
                return text;
            }

            return text + ".0";
        }

        private void WriteNewLine()
        {
            _writer.Write(_newLine);
            _hasWrittenLine = true;
        }

        private bool WriteNewLineTrivia(TomlPropertiesMetadata? metadata, string key)
        {
            var propertyMetadata = GetPropertyMetadata(metadata, key);
            if (propertyMetadata is null)
            {
                return false;
            }

            var wroteAny = WriteNewLinesFromTrivia(propertyMetadata.LeadingTrivia);
            wroteAny |= WriteNewLinesFromTrivia(propertyMetadata.TrailingTriviaAfterEndOfLine);
            return wroteAny;
        }

        private bool WriteNewLinesFromTrivia(List<TomlSyntaxTriviaMetadata>? trivias)
        {
            if (trivias is null)
            {
                return false;
            }

            var wroteAny = false;
            for (var i = 0; i < trivias.Count; i++)
            {
                if (trivias[i].Kind == TokenKind.NewLine)
                {
                    WriteNewLine();
                    wroteAny = true;
                }
            }

            return wroteAny;
        }

        private static bool HasCommentTrivia(TomlPropertiesMetadata? metadata, string key)
        {
            var propertyMetadata = GetPropertyMetadata(metadata, key);
            if (propertyMetadata is null)
            {
                return false;
            }

            return ContainsComment(propertyMetadata.LeadingTrivia) ||
                   ContainsComment(propertyMetadata.TrailingTrivia) ||
                   ContainsComment(propertyMetadata.TrailingTriviaAfterEndOfLine);
        }

        private static bool ContainsComment(List<TomlSyntaxTriviaMetadata>? trivias)
        {
            if (trivias is null)
            {
                return false;
            }

            for (var i = 0; i < trivias.Count; i++)
            {
                if (trivias[i].Kind == TokenKind.Comment)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool LeadingTriviaStartsWithNewLine(TomlPropertiesMetadata? metadata, string key)
        {
            if (metadata is null || !metadata.TryGetProperty(key, out var propertyMetadata) || propertyMetadata?.LeadingTrivia is null)
            {
                return false;
            }

            foreach (var trivia in propertyMetadata.LeadingTrivia)
            {
                if (trivia.Kind == TokenKind.Whitespaces)
                {
                    continue;
                }

                return trivia.Kind == TokenKind.NewLine;
            }

            return false;
        }

        private void WriteLeadingTrivia(TomlPropertiesMetadata? metadata, string key)
        {
            if (metadata is null || !metadata.TryGetProperty(key, out var propertyMetadata) || propertyMetadata?.LeadingTrivia is null)
            {
                return;
            }

            WriteTrivia(propertyMetadata.LeadingTrivia);
        }

        private void WriteTrailingTrivia(TomlPropertiesMetadata? metadata, string key)
        {
            if (metadata is null || !metadata.TryGetProperty(key, out var propertyMetadata) || propertyMetadata?.TrailingTrivia is null)
            {
                return;
            }

            WriteTrivia(propertyMetadata.TrailingTrivia);
        }

        private void WriteTrailingTriviaAfterEndOfLine(TomlPropertiesMetadata? metadata, string key)
        {
            if (metadata is null || !metadata.TryGetProperty(key, out var propertyMetadata) || propertyMetadata?.TrailingTriviaAfterEndOfLine is null)
            {
                return;
            }

            WriteTrivia(propertyMetadata.TrailingTriviaAfterEndOfLine);
        }

        public void WriteDocumentTrailingTrivia(TomlPropertiesMetadata? metadata)
        {
            if (metadata?.TrailingTrivia is not { Count: > 0 } trivias)
            {
                return;
            }

            WriteTrivia(trivias);
            if (trivias[trivias.Count - 1].Kind != TokenKind.NewLine)
            {
                // The parsed document ended without a newline: end the last line like any other line.
                WriteNewLine();
            }
        }

        private void WriteTrivia(List<TomlSyntaxTriviaMetadata> trivias)
        {
            foreach (var trivia in trivias)
            {
                if (trivia.Kind == TokenKind.NewLine)
                {
                    // The captured newline keeps the line ending of the parsed document: write the configured
                    // one instead, so that a document does not mix line endings.
                    WriteNewLine();
                    continue;
                }

                if (trivia.Text is not null)
                {
                    _writer.Write(trivia.Text);
                }
            }
        }
    }
}

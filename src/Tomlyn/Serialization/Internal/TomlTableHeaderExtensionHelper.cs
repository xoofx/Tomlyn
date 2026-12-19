// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System;
using Tomlyn.Helpers;
using Tomlyn.Model;
using Tomlyn.Serialization.Converters;

namespace Tomlyn.Serialization.Internal;

internal static class TomlTableHeaderExtensionHelper
{
    public static bool IsTableHeaderExtension(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        // Only a header produces a container without a span: `[name]` a table, and `[[name]]` the array of an array of
        // tables. Inline tables and arrays are values and always have one.
        return reader.TokenType is TomlTokenType.StartTable or TomlTokenType.StartArray && reader.CurrentSpan is null;
    }

    public static bool TryReadIntoExisting(TomlReader reader, object? existingValue, TomlTypeInfo typeInfo, out object? populatedValue)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        ArgumentGuard.ThrowIfNull(typeInfo, nameof(typeInfo));

        populatedValue = existingValue;
        if (!IsTableHeaderExtension(reader) || existingValue is null)
        {
            return false;
        }

        if (reader.TokenType == TomlTokenType.StartArray)
        {
            // A `[[name]]` header after another header reopens the array of tables: TOML appends each new element in
            // the order encountered, so the elements read before must be kept.
            if (existingValue is TomlTableArray existingTableArray)
            {
                TomlUntypedObjectConverter.ReadTableArrayInto(reader, existingTableArray);
                return true;
            }

            populatedValue = typeInfo.ReadInto(reader, existingValue);
            if (!ReferenceEquals(existingValue, populatedValue))
            {
                // Replacing the collection would silently drop the elements read before.
                throw reader.CreateException($"An array of tables reopened by a later header cannot be appended to '{existingValue.GetType().FullName}' because it does not support in-place population.");
            }

            return true;
        }

        if (existingValue is TomlTable existingTable)
        {
            TomlUntypedObjectConverter.ReadTableInto(reader, existingTable);
            populatedValue = existingTable;
            return true;
        }

        populatedValue = typeInfo.ReadInto(reader, existingValue);
        return true;
    }
}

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
    /// <summary>
    /// Gets whether the reader is on a table or an array opened by a table header or a dotted key, which has no span,
    /// and not on a value written after `=`.
    /// </summary>
    public static bool IsTableHeaderExtension(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        return reader.CurrentSpan is null && reader.TokenType is TomlTokenType.StartTable or TomlTokenType.StartArray;
    }

    public static bool TryReadIntoExisting(TomlReader reader, object? existingValue, TomlTypeInfo typeInfo, out object? populatedValue)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        ArgumentGuard.ThrowIfNull(typeInfo, nameof(typeInfo));

        populatedValue = existingValue;
        if (existingValue is null)
        {
            return false;
        }

        if (TomlUntypedObjectConverter.TryReadHeaderExtensionInto(reader, existingValue))
        {
            return true;
        }

        // Only a table can be populated in place. Any other untyped value (a scalar, an array) is complete: reading the
        // table would replace it silently.
        if (reader.TokenType != TomlTokenType.StartTable || reader.CurrentSpan is not null || typeInfo.Type == typeof(object))
        {
            return false;
        }

        populatedValue = typeInfo.ReadInto(reader, existingValue);
        return true;
    }
}

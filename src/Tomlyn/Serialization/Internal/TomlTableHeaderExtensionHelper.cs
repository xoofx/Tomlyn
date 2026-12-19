// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Tomlyn.Helpers;
using Tomlyn.Model;
using Tomlyn.Serialization.Converters;

namespace Tomlyn.Serialization.Internal;

/// <summary>
/// Continues a value already read for a key when a table header or a dotted key reopens it: a table that gets more
/// keys (<c>[a]</c>, <c>[b]</c>, <c>[a.c]</c>), or an array of tables that gets more elements (<c>[[a]]</c>,
/// <c>[b]</c>, <c>[[a]]</c>) or a table inside its last element (<c>[[a]]</c>, <c>[b]</c>, <c>[a.c]</c>).
/// </summary>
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

    /// <summary>
    /// Reads the table or the array of tables that the reader is on into the value already read for the same key.
    /// </summary>
    /// <param name="reader">The TOML reader, on the value of the repeated key.</param>
    /// <param name="existingValue">The value already read for the key.</param>
    /// <param name="typeInfo">The metadata of the value.</param>
    /// <param name="populatedValue">The value to keep for the key: it differs from <paramref name="existingValue"/> for a type that cannot be changed in place.</param>
    /// <returns><c>false</c> when the reader is not on a continuation of <paramref name="existingValue"/>: nothing was read and the key is a duplicate.</returns>
    public static bool TryReadIntoExisting(TomlReader reader, object? existingValue, TomlTypeInfo typeInfo, out object? populatedValue)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        ArgumentGuard.ThrowIfNull(typeInfo, nameof(typeInfo));

        populatedValue = existingValue;
        if (existingValue is null || !IsTableHeaderExtension(reader))
        {
            return false;
        }

        // No earlier header or dotted key defined the table: the value was not read from one, so it is not continued.
        if (reader.IsFirstTableDefinition)
        {
            return false;
        }

        if (TomlUntypedObjectConverter.TryReadHeaderExtensionInto(reader, existingValue))
        {
            return true;
        }

        // Any other untyped value (a scalar, an array) is complete: reading the table would replace it silently.
        if (typeInfo.Type == typeof(object))
        {
            return false;
        }

        return typeInfo.TryReadHeaderExtension(reader, existingValue, out populatedValue);
    }

    /// <summary>
    /// Reads the value of a key that no member maps, to keep in the extension data of an object.
    /// </summary>
    /// <param name="reader">The TOML reader, on the value of the key.</param>
    /// <param name="key">The key.</param>
    /// <param name="existingValue">The value that the extension data already holds for the key, if any.</param>
    /// <param name="valueTypeInfo">The metadata of the values of the extension data.</param>
    /// <param name="readKeys">The keys read so far for the object, created on demand.</param>
    /// <returns>The value to keep for the key: <paramref name="existingValue"/> or its replacement when a table header or a dotted key continues it.</returns>
    public static object? ReadExtensionDataValue(TomlReader reader, string key, object? existingValue, TomlTypeInfo valueTypeInfo, ref HashSet<string>? readKeys)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));

        // The extension data may hold entries from before the read, so only a key read twice is a duplicate.
        var isRepeated = reader.Options.DuplicateKeyHandling == TomlDuplicateKeyHandling.Error
                         && !(readKeys ??= new HashSet<string>(StringComparer.Ordinal)).Add(key);

        if (TryReadIntoExisting(reader, existingValue, valueTypeInfo, out var continuedValue))
        {
            return continuedValue;
        }

        if (isRepeated)
        {
            throw reader.CreateException($"Duplicate key '{key}' was encountered.");
        }

        return valueTypeInfo.ReadAsObject(reader);
    }

    /// <summary>
    /// Continues a collection that elements can be added to.
    /// </summary>
    public static bool TryReadIntoCollection<TElement>(TomlReader reader, object existingValue, TomlTypeInfo elementTypeInfo, out object? value)
    {
        value = existingValue;
        if (reader.TokenType == TomlTokenType.StartArray)
        {
            if (existingValue is not ICollection<TElement> { IsReadOnly: false } collection)
            {
                return false;
            }

            reader.Read();
            while (reader.TokenType != TomlTokenType.EndArray)
            {
                collection.Add(ReadElement<TElement>(reader, elementTypeInfo));
            }

            reader.Read();
            return true;
        }

        if (existingValue is not IList<TElement> { IsReadOnly: false, Count: > 0 } list)
        {
            throw CreateNoLastElementException(reader, existingValue);
        }

        var lastIndex = list.Count - 1;
        list[lastIndex] = ReadIntoElement(reader, list[lastIndex], elementTypeInfo);
        return true;
    }

    /// <summary>
    /// Continues an array, which is replaced by a longer one when elements are added.
    /// </summary>
    public static bool TryReadIntoArray<TElement>(TomlReader reader, object existingValue, TomlTypeInfo elementTypeInfo, out object? value)
    {
        value = existingValue;
        if (existingValue is not TElement[] array)
        {
            return false;
        }

        if (reader.TokenType == TomlTokenType.StartArray)
        {
            var addedElements = ReadAddedElements<TElement>(reader, elementTypeInfo);
            var combined = new TElement[array.Length + addedElements.Count];
            array.CopyTo(combined, 0);
            addedElements.CopyTo(combined, array.Length);
            value = combined;
            return true;
        }

        if (array.Length == 0)
        {
            throw CreateNoLastElementException(reader, existingValue);
        }

        array[array.Length - 1] = ReadIntoElement(reader, array[array.Length - 1], elementTypeInfo);
        return true;
    }

    /// <summary>
    /// Continues an immutable array, which is replaced by a new one.
    /// </summary>
    public static bool TryReadIntoImmutableArray<TElement>(TomlReader reader, object existingValue, TomlTypeInfo elementTypeInfo, out object? value)
    {
        value = existingValue;

        // A member that no key assigned yet holds the default array, which is not a value to continue.
        if (existingValue is not ImmutableArray<TElement> { IsDefault: false } array)
        {
            return false;
        }

        if (reader.TokenType == TomlTokenType.StartArray)
        {
            value = array.AddRange(ReadAddedElements<TElement>(reader, elementTypeInfo));
            return true;
        }

        if (array.IsEmpty)
        {
            throw CreateNoLastElementException(reader, existingValue);
        }

        value = array.SetItem(array.Length - 1, ReadIntoElement(reader, array[array.Length - 1], elementTypeInfo));
        return true;
    }

    /// <summary>
    /// Continues an immutable list, which is replaced by a new one.
    /// </summary>
    public static bool TryReadIntoImmutableList<TElement>(TomlReader reader, object existingValue, TomlTypeInfo elementTypeInfo, out object? value)
    {
        value = existingValue;
        if (existingValue is not ImmutableList<TElement> list)
        {
            return false;
        }

        if (reader.TokenType == TomlTokenType.StartArray)
        {
            value = list.AddRange(ReadAddedElements<TElement>(reader, elementTypeInfo));
            return true;
        }

        if (list.IsEmpty)
        {
            throw CreateNoLastElementException(reader, existingValue);
        }

        value = list.SetItem(list.Count - 1, ReadIntoElement(reader, list[list.Count - 1], elementTypeInfo));
        return true;
    }

    /// <summary>
    /// Continues an immutable set, which is replaced by a new one.
    /// </summary>
    public static bool TryReadIntoImmutableHashSet<TElement>(TomlReader reader, object existingValue, TomlTypeInfo elementTypeInfo, out object? value)
    {
        value = existingValue;
        if (existingValue is not ImmutableHashSet<TElement> set)
        {
            return false;
        }

        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw CreateNoLastElementException(reader, existingValue);
        }

        value = set.Union(ReadAddedElements<TElement>(reader, elementTypeInfo));
        return true;
    }

    private static List<TElement> ReadAddedElements<TElement>(TomlReader reader, TomlTypeInfo elementTypeInfo)
    {
        var elements = new List<TElement>();
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            elements.Add(ReadElement<TElement>(reader, elementTypeInfo));
        }

        reader.Read();
        return elements;
    }

    private static TElement ReadElement<TElement>(TomlReader reader, TomlTypeInfo elementTypeInfo)
        => elementTypeInfo is TomlTypeInfo<TElement> typedElementTypeInfo
            ? typedElementTypeInfo.Read(reader)!
            : (TElement)elementTypeInfo.ReadAsObject(reader)!;

    /// <summary>
    /// Reads the table that a header adds to the last element of an array of tables, and returns the element to store
    /// back: an element of a value type is a copy.
    /// </summary>
    private static TElement ReadIntoElement<TElement>(TomlReader reader, TElement element, TomlTypeInfo elementTypeInfo)
    {
        if (!TryReadIntoExisting(reader, element, elementTypeInfo, out var populatedElement))
        {
            throw reader.CreateException("The last element of the array of tables cannot be extended by a table header.");
        }

        return (TElement)populatedElement!;
    }

    private static TomlException CreateNoLastElementException(TomlReader reader, object collection)
        => reader.CreateException($"A table header cannot add a table to the last element of the array of tables because '{collection.GetType().FullName}' does not give access to its last element.");
}

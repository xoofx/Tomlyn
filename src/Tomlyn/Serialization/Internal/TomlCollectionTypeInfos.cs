// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using Tomlyn.Helpers;

namespace Tomlyn.Serialization.Internal;

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlArrayTypeInfo<TElement> : TomlTypeInfo<TElement[]>
{
    private TomlTypeInfo? _elementTypeInfo;
    private TomlTypeInfo<TElement>? _typedElementTypeInfo;

    public TomlArrayTypeInfo(TomlSerializerOptions options)
        : base(options)
    {
    }

    public override void Write(TomlWriter writer, TElement[] value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(value, nameof(value));

        var writeTableArray = ShouldWriteTableArray(writer, value.Length);
        if (writeTableArray)
        {
            writer.WriteStartTableArray();
        }
        else
        {
            writer.WriteStartArray();
        }

        for (var i = 0; i < value.Length; i++)
        {
            WriteElement(writer, value[i]);
        }

        if (writeTableArray)
        {
            writer.WriteEndTableArray();
        }
        else
        {
            writer.WriteEndArray();
        }
    }

    public override TElement[]? Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        var items = new PooledArrayBuilder<TElement>(initialCapacity: 16);
        try
        {
            reader.Read();
            while (reader.TokenType != TomlTokenType.EndArray)
            {
                items.Add(ReadElement(reader));
            }

            reader.Read();
            return items.ToArrayAndReturn();
        }
        finally
        {
            items.Dispose();
        }
    }

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        EnsureElementTypeInfo();
        return TomlTableHeaderExtensionHelper.TryReadIntoArray<TElement>(reader, existingValue, _elementTypeInfo!, out value);
    }

    private void EnsureElementTypeInfo()
    {
        if (_elementTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TElement));
        _elementTypeInfo = resolved;
        _typedElementTypeInfo = resolved as TomlTypeInfo<TElement>;
    }

    private bool ShouldWriteTableArray(TomlWriter writer, int count)
    {
        if (count == 0 || !writer.CanWriteTableArrayValue)
        {
            return false;
        }

        EnsureElementTypeInfo();
        return _elementTypeInfo!.WritesTable;
    }

    private void WriteElement(TomlWriter writer, TElement element)
    {
        EnsureElementTypeInfo();

        if (element is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedElementTypeInfo is not null)
        {
            _typedElementTypeInfo.Write(writer, element);
            return;
        }

        _elementTypeInfo!.Write(writer, element);
    }

    private TElement ReadElement(TomlReader reader)
    {
        EnsureElementTypeInfo();

        if (_typedElementTypeInfo is not null)
        {
            return _typedElementTypeInfo.Read(reader)!;
        }

        return (TElement)_elementTypeInfo!.ReadAsObject(reader)!;
    }
}

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlListTypeInfo<TElement> : TomlTypeInfo<List<TElement>>
{
    private TomlTypeInfo? _elementTypeInfo;
    private TomlTypeInfo<TElement>? _typedElementTypeInfo;

    public TomlListTypeInfo(TomlSerializerOptions options)
        : base(options)
    {
    }

    public override void Write(TomlWriter writer, List<TElement> value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(value, nameof(value));

        var writeTableArray = ShouldWriteTableArray(writer, value.Count);
        if (writeTableArray)
        {
            writer.WriteStartTableArray();
        }
        else
        {
            writer.WriteStartArray();
        }

        for (var i = 0; i < value.Count; i++)
        {
            WriteElement(writer, value[i]);
        }

        if (writeTableArray)
        {
            writer.WriteEndTableArray();
        }
        else
        {
            writer.WriteEndArray();
        }
    }

    public override List<TElement>? Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        var list = new List<TElement>();
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            list.Add(ReadElement(reader));
        }

        reader.Read();
        return list;
    }

    public override object? ReadInto(TomlReader reader, object? existingValue)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (existingValue is not List<TElement> list)
        {
            return Read(reader);
        }

        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            list.Add(ReadElement(reader));
        }

        reader.Read();
        return list;
    }

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        EnsureElementTypeInfo();
        return TomlTableHeaderExtensionHelper.TryReadIntoCollection<TElement>(reader, existingValue, _elementTypeInfo!, out value);
    }

    private void EnsureElementTypeInfo()
    {
        if (_elementTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TElement));
        _elementTypeInfo = resolved;
        _typedElementTypeInfo = resolved as TomlTypeInfo<TElement>;
    }

    private bool ShouldWriteTableArray(TomlWriter writer, int count)
    {
        if (count == 0 || !writer.CanWriteTableArrayValue)
        {
            return false;
        }

        EnsureElementTypeInfo();
        return _elementTypeInfo!.WritesTable;
    }

    private void WriteElement(TomlWriter writer, TElement element)
    {
        EnsureElementTypeInfo();

        if (element is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedElementTypeInfo is not null)
        {
            _typedElementTypeInfo.Write(writer, element);
            return;
        }

        _elementTypeInfo!.Write(writer, element);
    }

    private TElement ReadElement(TomlReader reader)
    {
        EnsureElementTypeInfo();

        if (_typedElementTypeInfo is not null)
        {
            return _typedElementTypeInfo.Read(reader)!;
        }

        return (TElement)_elementTypeInfo!.ReadAsObject(reader)!;
    }
}

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlListBackedEnumerableTypeInfo<TEnumerable, TElement> : TomlTypeInfo<TEnumerable>
    where TEnumerable : IEnumerable<TElement>
{
    private TomlTypeInfo? _elementTypeInfo;
    private TomlTypeInfo<TElement>? _typedElementTypeInfo;

    public TomlListBackedEnumerableTypeInfo(TomlSerializerOptions options)
        : base(options)
    {
    }

    public override void Write(TomlWriter writer, TEnumerable value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(value, nameof(value));

        var items = (IEnumerable<TElement>)value;
        var count = GetCollectionCount(value, ref items);
        var writeTableArray = ShouldWriteTableArray(writer, count);
        if (writeTableArray)
        {
            writer.WriteStartTableArray();
        }
        else
        {
            writer.WriteStartArray();
        }

        foreach (var element in items)
        {
            WriteElement(writer, element);
        }

        if (writeTableArray)
        {
            writer.WriteEndTableArray();
        }
        else
        {
            writer.WriteEndArray();
        }
    }

    public override TEnumerable? Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        var list = new List<TElement>();
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            list.Add(ReadElement(reader));
        }

        reader.Read();
        return (TEnumerable)(object)list;
    }

    public override object? ReadInto(TomlReader reader, object? existingValue)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (existingValue is not ICollection<TElement> collection)
        {
            return Read(reader);
        }

        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            collection.Add(ReadElement(reader));
        }

        reader.Read();
        return existingValue;
    }

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        EnsureElementTypeInfo();
        return TomlTableHeaderExtensionHelper.TryReadIntoCollection<TElement>(reader, existingValue, _elementTypeInfo!, out value);
    }

    private void EnsureElementTypeInfo()
    {
        if (_elementTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TElement));
        _elementTypeInfo = resolved;
        _typedElementTypeInfo = resolved as TomlTypeInfo<TElement>;
    }

    private bool ShouldWriteTableArray(TomlWriter writer, int count)
    {
        if (count == 0 || !writer.CanWriteTableArrayValue)
        {
            return false;
        }

        EnsureElementTypeInfo();
        return _elementTypeInfo!.WritesTable;
    }

    private static int GetCollectionCount(TEnumerable value, ref IEnumerable<TElement> items)
    {
        if (value is ICollection<TElement> collection)
        {
            return collection.Count;
        }

        if (value is IReadOnlyCollection<TElement> readOnlyCollection)
        {
            return readOnlyCollection.Count;
        }

        var list = new List<TElement>(items);
        items = list;
        return list.Count;
    }

    private void WriteElement(TomlWriter writer, TElement element)
    {
        EnsureElementTypeInfo();

        if (element is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedElementTypeInfo is not null)
        {
            _typedElementTypeInfo.Write(writer, element);
            return;
        }

        _elementTypeInfo!.Write(writer, element);
    }

    private TElement ReadElement(TomlReader reader)
    {
        EnsureElementTypeInfo();

        if (_typedElementTypeInfo is not null)
        {
            return _typedElementTypeInfo.Read(reader)!;
        }

        return (TElement)_elementTypeInfo!.ReadAsObject(reader)!;
    }
}

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlMutableCollectionTypeInfo<TCollection, TElement> : TomlTypeInfo<TCollection>
    where TCollection : ICollection<TElement>, new()
{
    private TomlTypeInfo? _elementTypeInfo;
    private TomlTypeInfo<TElement>? _typedElementTypeInfo;

    public TomlMutableCollectionTypeInfo(TomlSerializerOptions options)
        : base(options)
    {
    }

    public override void Write(TomlWriter writer, TCollection value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(value, nameof(value));

        var writeTableArray = ShouldWriteTableArray(writer, value.Count);
        if (writeTableArray)
        {
            writer.WriteStartTableArray();
        }
        else
        {
            writer.WriteStartArray();
        }

        foreach (var element in value)
        {
            WriteElement(writer, element);
        }

        if (writeTableArray)
        {
            writer.WriteEndTableArray();
        }
        else
        {
            writer.WriteEndArray();
        }
    }

    public override TCollection? Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        var collection = new TCollection();
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            collection.Add(ReadElement(reader));
        }

        reader.Read();
        return collection;
    }

    public override object? ReadInto(TomlReader reader, object? existingValue)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (existingValue is not ICollection<TElement> collection)
        {
            return Read(reader);
        }

        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            collection.Add(ReadElement(reader));
        }

        reader.Read();
        return existingValue;
    }

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        EnsureElementTypeInfo();
        return TomlTableHeaderExtensionHelper.TryReadIntoCollection<TElement>(reader, existingValue, _elementTypeInfo!, out value);
    }

    private void EnsureElementTypeInfo()
    {
        if (_elementTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TElement));
        _elementTypeInfo = resolved;
        _typedElementTypeInfo = resolved as TomlTypeInfo<TElement>;
    }

    private bool ShouldWriteTableArray(TomlWriter writer, int count)
    {
        if (count == 0 || !writer.CanWriteTableArrayValue)
        {
            return false;
        }

        EnsureElementTypeInfo();
        return _elementTypeInfo!.WritesTable;
    }

    private void WriteElement(TomlWriter writer, TElement element)
    {
        EnsureElementTypeInfo();

        if (element is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedElementTypeInfo is not null)
        {
            _typedElementTypeInfo.Write(writer, element);
            return;
        }

        _elementTypeInfo!.Write(writer, element);
    }

    private TElement ReadElement(TomlReader reader)
    {
        EnsureElementTypeInfo();

        if (_typedElementTypeInfo is not null)
        {
            return _typedElementTypeInfo.Read(reader)!;
        }

        return (TElement)_elementTypeInfo!.ReadAsObject(reader)!;
    }
}

/// <summary>
/// Maps a collection that elements cannot be added to through <see cref="ICollection{T}"/> to a TOML array, by way of a list.
/// </summary>
internal sealed class TomlListConvertedTypeInfo<TCollection, TElement> : TomlTypeInfo<TCollection>
    where TCollection : IEnumerable<TElement>
{
    private readonly TomlTypeInfo<List<TElement>> _listTypeInfo;
    private readonly Func<List<TElement>, TCollection> _createCollection;

    public TomlListConvertedTypeInfo(TomlTypeInfo<List<TElement>> listTypeInfo, Func<List<TElement>, TCollection> createCollection)
        : base(listTypeInfo.Options)
    {
        _listTypeInfo = listTypeInfo;
        _createCollection = createCollection;
    }

    public override void Write(TomlWriter writer, TCollection value)
    {
        ArgumentGuard.ThrowIfNull(value, nameof(value));
        _listTypeInfo.Write(writer, new List<TElement>(value));
    }

    public override TCollection? Read(TomlReader reader) => _createCollection(_listTypeInfo.Read(reader)!);

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        value = existingValue;
        if (existingValue is not TCollection collection)
        {
            return false;
        }

        var list = new List<TElement>(collection);
        if (!_listTypeInfo.TryReadHeaderExtension(reader, list, out _))
        {
            return false;
        }

        value = _createCollection(list);
        return true;
    }
}

/// <summary>
/// Creates the collections that <see cref="TomlListConvertedTypeInfo{TCollection, TElement}"/> reads.
/// </summary>
internal static class TomlListConversions
{
    // The first element of the array is the top of the stack, which is the order a stack is written in.
    public static Stack<TElement> ToStack<TElement>(List<TElement> list)
    {
        list.Reverse();
        return new Stack<TElement>(list);
    }

    public static Queue<TElement> ToQueue<TElement>(List<TElement> list) => new(list);

    public static ReadOnlyCollection<TElement> ToReadOnlyCollection<TElement>(List<TElement> list) => new(list);
}

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlHashSetTypeInfo<TElement> : TomlTypeInfo<HashSet<TElement>>
{
    private TomlTypeInfo? _elementTypeInfo;
    private TomlTypeInfo<TElement>? _typedElementTypeInfo;

    public TomlHashSetTypeInfo(TomlSerializerOptions options)
        : base(options)
    {
    }

    public override void Write(TomlWriter writer, HashSet<TElement> value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(value, nameof(value));

        var writeTableArray = ShouldWriteTableArray(writer, value.Count);
        if (writeTableArray)
        {
            writer.WriteStartTableArray();
        }
        else
        {
            writer.WriteStartArray();
        }

        foreach (var element in value)
        {
            WriteElement(writer, element);
        }

        if (writeTableArray)
        {
            writer.WriteEndTableArray();
        }
        else
        {
            writer.WriteEndArray();
        }
    }

    public override HashSet<TElement>? Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        var set = new HashSet<TElement>();
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            set.Add(ReadElement(reader));
        }

        reader.Read();
        return set;
    }

    public override object? ReadInto(TomlReader reader, object? existingValue)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (existingValue is not HashSet<TElement> set)
        {
            return Read(reader);
        }

        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            set.Add(ReadElement(reader));
        }

        reader.Read();
        return set;
    }

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        EnsureElementTypeInfo();
        return TomlTableHeaderExtensionHelper.TryReadIntoCollection<TElement>(reader, existingValue, _elementTypeInfo!, out value);
    }

    private void EnsureElementTypeInfo()
    {
        if (_elementTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TElement));
        _elementTypeInfo = resolved;
        _typedElementTypeInfo = resolved as TomlTypeInfo<TElement>;
    }

    private bool ShouldWriteTableArray(TomlWriter writer, int count)
    {
        if (count == 0 || !writer.CanWriteTableArrayValue)
        {
            return false;
        }

        EnsureElementTypeInfo();
        return _elementTypeInfo!.WritesTable;
    }

    private void WriteElement(TomlWriter writer, TElement element)
    {
        EnsureElementTypeInfo();

        if (element is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedElementTypeInfo is not null)
        {
            _typedElementTypeInfo.Write(writer, element);
            return;
        }

        _elementTypeInfo!.Write(writer, element);
    }

    private TElement ReadElement(TomlReader reader)
    {
        EnsureElementTypeInfo();

        if (_typedElementTypeInfo is not null)
        {
            return _typedElementTypeInfo.Read(reader)!;
        }

        return (TElement)_elementTypeInfo!.ReadAsObject(reader)!;
    }
}

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlHashSetBackedEnumerableTypeInfo<TEnumerable, TElement> : TomlTypeInfo<TEnumerable>
    where TEnumerable : IEnumerable<TElement>
{
    private TomlTypeInfo? _elementTypeInfo;
    private TomlTypeInfo<TElement>? _typedElementTypeInfo;

    public TomlHashSetBackedEnumerableTypeInfo(TomlSerializerOptions options)
        : base(options)
    {
    }

    public override void Write(TomlWriter writer, TEnumerable value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(value, nameof(value));

        var items = (IEnumerable<TElement>)value;
        var count = GetCollectionCount(value, ref items);
        var writeTableArray = ShouldWriteTableArray(writer, count);
        if (writeTableArray)
        {
            writer.WriteStartTableArray();
        }
        else
        {
            writer.WriteStartArray();
        }

        foreach (var element in items)
        {
            WriteElement(writer, element);
        }

        if (writeTableArray)
        {
            writer.WriteEndTableArray();
        }
        else
        {
            writer.WriteEndArray();
        }
    }

    public override TEnumerable? Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        var set = new HashSet<TElement>();
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            set.Add(ReadElement(reader));
        }

        reader.Read();
        return (TEnumerable)(object)set;
    }

    public override object? ReadInto(TomlReader reader, object? existingValue)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (existingValue is not ICollection<TElement> collection)
        {
            return Read(reader);
        }

        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            collection.Add(ReadElement(reader));
        }

        reader.Read();
        return existingValue;
    }

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        EnsureElementTypeInfo();
        return TomlTableHeaderExtensionHelper.TryReadIntoCollection<TElement>(reader, existingValue, _elementTypeInfo!, out value);
    }

    private void EnsureElementTypeInfo()
    {
        if (_elementTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TElement));
        _elementTypeInfo = resolved;
        _typedElementTypeInfo = resolved as TomlTypeInfo<TElement>;
    }

    private bool ShouldWriteTableArray(TomlWriter writer, int count)
    {
        if (count == 0 || !writer.CanWriteTableArrayValue)
        {
            return false;
        }

        EnsureElementTypeInfo();
        return _elementTypeInfo!.WritesTable;
    }

    private static int GetCollectionCount(TEnumerable value, ref IEnumerable<TElement> items)
    {
        if (value is ICollection<TElement> collection)
        {
            return collection.Count;
        }

        if (value is IReadOnlyCollection<TElement> readOnlyCollection)
        {
            return readOnlyCollection.Count;
        }

        var list = new List<TElement>(items);
        items = list;
        return list.Count;
    }

    private void WriteElement(TomlWriter writer, TElement element)
    {
        EnsureElementTypeInfo();

        if (element is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedElementTypeInfo is not null)
        {
            _typedElementTypeInfo.Write(writer, element);
            return;
        }

        _elementTypeInfo!.Write(writer, element);
    }

    private TElement ReadElement(TomlReader reader)
    {
        EnsureElementTypeInfo();

        if (_typedElementTypeInfo is not null)
        {
            return _typedElementTypeInfo.Read(reader)!;
        }

        return (TElement)_elementTypeInfo!.ReadAsObject(reader)!;
    }
}

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlImmutableArrayTypeInfo<TElement> : TomlTypeInfo<ImmutableArray<TElement>>
{
    private TomlTypeInfo? _elementTypeInfo;
    private TomlTypeInfo<TElement>? _typedElementTypeInfo;

    public TomlImmutableArrayTypeInfo(TomlSerializerOptions options)
        : base(options)
    {
    }

    public override void Write(TomlWriter writer, ImmutableArray<TElement> value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));

        if (value.IsDefault)
        {
            value = ImmutableArray<TElement>.Empty;
        }

        var writeTableArray = ShouldWriteTableArray(writer, value.Length);
        if (writeTableArray)
        {
            writer.WriteStartTableArray();
        }
        else
        {
            writer.WriteStartArray();
        }

        for (var i = 0; i < value.Length; i++)
        {
            WriteElement(writer, value[i]);
        }

        if (writeTableArray)
        {
            writer.WriteEndTableArray();
        }
        else
        {
            writer.WriteEndArray();
        }
    }

    public override ImmutableArray<TElement> Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        var builder = ImmutableArray.CreateBuilder<TElement>();
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            builder.Add(ReadElement(reader));
        }

        reader.Read();
        return builder.ToImmutable();
    }

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        EnsureElementTypeInfo();
        return TomlTableHeaderExtensionHelper.TryReadIntoImmutableArray<TElement>(reader, existingValue, _elementTypeInfo!, out value);
    }

    private void EnsureElementTypeInfo()
    {
        if (_elementTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TElement));
        _elementTypeInfo = resolved;
        _typedElementTypeInfo = resolved as TomlTypeInfo<TElement>;
    }

    private bool ShouldWriteTableArray(TomlWriter writer, int count)
    {
        if (count == 0 || !writer.CanWriteTableArrayValue)
        {
            return false;
        }

        EnsureElementTypeInfo();
        return _elementTypeInfo!.WritesTable;
    }

    private void WriteElement(TomlWriter writer, TElement element)
    {
        EnsureElementTypeInfo();

        if (element is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedElementTypeInfo is not null)
        {
            _typedElementTypeInfo.Write(writer, element);
            return;
        }

        _elementTypeInfo!.Write(writer, element);
    }

    private TElement ReadElement(TomlReader reader)
    {
        EnsureElementTypeInfo();

        if (_typedElementTypeInfo is not null)
        {
            return _typedElementTypeInfo.Read(reader)!;
        }

        return (TElement)_elementTypeInfo!.ReadAsObject(reader)!;
    }
}

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlImmutableListTypeInfo<TElement> : TomlTypeInfo<ImmutableList<TElement>>
{
    private TomlTypeInfo? _elementTypeInfo;
    private TomlTypeInfo<TElement>? _typedElementTypeInfo;

    public TomlImmutableListTypeInfo(TomlSerializerOptions options)
        : base(options)
    {
    }

    public override void Write(TomlWriter writer, ImmutableList<TElement> value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(value, nameof(value));

        var writeTableArray = ShouldWriteTableArray(writer, value.Count);
        if (writeTableArray)
        {
            writer.WriteStartTableArray();
        }
        else
        {
            writer.WriteStartArray();
        }

        for (var i = 0; i < value.Count; i++)
        {
            WriteElement(writer, value[i]);
        }

        if (writeTableArray)
        {
            writer.WriteEndTableArray();
        }
        else
        {
            writer.WriteEndArray();
        }
    }

    public override ImmutableList<TElement>? Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        var builder = ImmutableList.CreateBuilder<TElement>();
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            builder.Add(ReadElement(reader));
        }

        reader.Read();
        return builder.ToImmutable();
    }

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        EnsureElementTypeInfo();
        return TomlTableHeaderExtensionHelper.TryReadIntoImmutableList<TElement>(reader, existingValue, _elementTypeInfo!, out value);
    }

    private void EnsureElementTypeInfo()
    {
        if (_elementTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TElement));
        _elementTypeInfo = resolved;
        _typedElementTypeInfo = resolved as TomlTypeInfo<TElement>;
    }

    private bool ShouldWriteTableArray(TomlWriter writer, int count)
    {
        if (count == 0 || !writer.CanWriteTableArrayValue)
        {
            return false;
        }

        EnsureElementTypeInfo();
        return _elementTypeInfo!.WritesTable;
    }

    private void WriteElement(TomlWriter writer, TElement element)
    {
        EnsureElementTypeInfo();

        if (element is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedElementTypeInfo is not null)
        {
            _typedElementTypeInfo.Write(writer, element);
            return;
        }

        _elementTypeInfo!.Write(writer, element);
    }

    private TElement ReadElement(TomlReader reader)
    {
        EnsureElementTypeInfo();

        if (_typedElementTypeInfo is not null)
        {
            return _typedElementTypeInfo.Read(reader)!;
        }

        return (TElement)_elementTypeInfo!.ReadAsObject(reader)!;
    }
}

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlImmutableHashSetTypeInfo<TElement> : TomlTypeInfo<ImmutableHashSet<TElement>>
{
    private TomlTypeInfo? _elementTypeInfo;
    private TomlTypeInfo<TElement>? _typedElementTypeInfo;

    public TomlImmutableHashSetTypeInfo(TomlSerializerOptions options)
        : base(options)
    {
    }

    public override void Write(TomlWriter writer, ImmutableHashSet<TElement> value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(value, nameof(value));

        var writeTableArray = ShouldWriteTableArray(writer, value.Count);
        if (writeTableArray)
        {
            writer.WriteStartTableArray();
        }
        else
        {
            writer.WriteStartArray();
        }

        foreach (var element in value)
        {
            WriteElement(writer, element);
        }

        if (writeTableArray)
        {
            writer.WriteEndTableArray();
        }
        else
        {
            writer.WriteEndArray();
        }
    }

    public override ImmutableHashSet<TElement>? Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartArray)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartArray} token but was {reader.TokenType}.");
        }

        var builder = ImmutableHashSet.CreateBuilder<TElement>();
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndArray)
        {
            builder.Add(ReadElement(reader));
        }

        reader.Read();
        return builder.ToImmutable();
    }

    internal override bool TryReadHeaderExtension(TomlReader reader, object existingValue, out object? value)
    {
        EnsureElementTypeInfo();
        return TomlTableHeaderExtensionHelper.TryReadIntoImmutableHashSet<TElement>(reader, existingValue, _elementTypeInfo!, out value);
    }

    private void EnsureElementTypeInfo()
    {
        if (_elementTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TElement));
        _elementTypeInfo = resolved;
        _typedElementTypeInfo = resolved as TomlTypeInfo<TElement>;
    }

    private bool ShouldWriteTableArray(TomlWriter writer, int count)
    {
        if (count == 0 || !writer.CanWriteTableArrayValue)
        {
            return false;
        }

        EnsureElementTypeInfo();
        return _elementTypeInfo!.WritesTable;
    }

    private void WriteElement(TomlWriter writer, TElement element)
    {
        EnsureElementTypeInfo();

        if (element is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedElementTypeInfo is not null)
        {
            _typedElementTypeInfo.Write(writer, element);
            return;
        }

        _elementTypeInfo!.Write(writer, element);
    }

    private TElement ReadElement(TomlReader reader)
    {
        EnsureElementTypeInfo();

        if (_typedElementTypeInfo is not null)
        {
            return _typedElementTypeInfo.Read(reader)!;
        }

        return (TElement)_elementTypeInfo!.ReadAsObject(reader)!;
    }
}

[RequiresUnreferencedCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
[RequiresDynamicCode("Reflection-based TOML serialization is not compatible with trimming/NativeAOT. Use a source-generated TomlSerializerContext or pass a TomlTypeInfo instance.")]
internal sealed class TomlDictionaryTypeInfo<TDictionary, TValue> : TomlTypeInfo<TDictionary>
    where TDictionary : IEnumerable<KeyValuePair<string, TValue>>
{
    private readonly Func<IDictionary<string, TValue>>? _createDictionary;
    private TomlTypeInfo? _valueTypeInfo;
    private TomlTypeInfo<TValue>? _typedValueTypeInfo;

    public TomlDictionaryTypeInfo(TomlSerializerOptions options)
        : this(options, createDictionary: null)
    {
    }

    /// <param name="options">The serializer options.</param>
    /// <param name="createDictionary">
    /// Creates the instance to populate when <typeparamref name="TDictionary"/> is a concrete dictionary type;
    /// when null, a <see cref="Dictionary{TKey, TValue}"/> is created, which <typeparamref name="TDictionary"/> must accept.
    /// </param>
    public TomlDictionaryTypeInfo(TomlSerializerOptions options, Func<IDictionary<string, TValue>>? createDictionary)
        : base(options)
    {
        _createDictionary = createDictionary;
    }

    public override bool WritesTable => true;

    public override void Write(TomlWriter writer, TDictionary value)
    {
        ArgumentGuard.ThrowIfNull(writer, nameof(writer));
        ArgumentGuard.ThrowIfNull(value, nameof(value));

        writer.WriteStartTable();
        foreach (var pair in value)
        {
            var key = pair.Key;
            if (key is null)
            {
                throw new TomlException("Dictionary keys cannot be null.");
            }

            if (Options.DictionaryKeyPolicy is { } keyPolicy)
            {
                key = keyPolicy.ConvertName(key);
            }

            writer.WritePropertyName(key);
            WriteValue(writer, pair.Value);
        }

        writer.WriteEndTable();
    }

    public override TDictionary? Read(TomlReader reader)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (reader.TokenType != TomlTokenType.StartTable)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartTable} token but was {reader.TokenType}.");
        }

        // A concrete dictionary type is created through its own constructor so that its comparer is preserved.
        IDictionary<string, TValue> dict = _createDictionary?.Invoke() ?? new Dictionary<string, TValue>(StringComparer.Ordinal);
        reader.Read();
        while (reader.TokenType != TomlTokenType.EndTable)
        {
            if (reader.TokenType != TomlTokenType.PropertyName)
            {
                throw reader.CreateException($"Expected {TomlTokenType.PropertyName} token but was {reader.TokenType}.");
            }

            var key = reader.PropertyName!;
            reader.Read();
            if (Options.DuplicateKeyHandling == TomlDuplicateKeyHandling.Error &&
                dict.TryGetValue(key, out var existingValue))
            {
                if (TryReadTableHeaderExtension(reader, existingValue, out var mergedValue))
                {
                    dict[key] = mergedValue;
                    continue;
                }

                throw reader.CreateException($"Duplicate key '{key}' was encountered.");
            }

            if (TomlTableHeaderExtensionHelper.IsTableHeaderExtension(reader) && dict.TryGetValue(key, out existingValue))
            {
                if (TryReadTableHeaderExtension(reader, existingValue, out var mergedValue))
                {
                    dict[key] = mergedValue;
                    continue;
                }
            }

            dict[key] = ReadValue(reader);
        }

        reader.Read();
        return (TDictionary)(object)dict;
    }

    public override object? ReadInto(TomlReader reader, object? existingValue)
    {
        ArgumentGuard.ThrowIfNull(reader, nameof(reader));
        if (existingValue is not IDictionary<string, TValue> dict)
        {
            return Read(reader);
        }

        if (reader.TokenType != TomlTokenType.StartTable)
        {
            throw reader.CreateException($"Expected {TomlTokenType.StartTable} token but was {reader.TokenType}.");
        }

        HashSet<string>? seen = null;
        if (Options.DuplicateKeyHandling == TomlDuplicateKeyHandling.Error)
        {
            seen = new HashSet<string>(StringComparer.Ordinal);
        }

        reader.Read();
        while (reader.TokenType != TomlTokenType.EndTable)
        {
            if (reader.TokenType != TomlTokenType.PropertyName)
            {
                throw reader.CreateException($"Expected {TomlTokenType.PropertyName} token but was {reader.TokenType}.");
            }

            var key = reader.PropertyName!;
            reader.Read();
            if (seen is not null && !seen.Add(key))
            {
                if (dict.TryGetValue(key, out var duplicateExistingValue) && TryReadTableHeaderExtension(reader, duplicateExistingValue, out var mergedValue))
                {
                    dict[key] = mergedValue;
                    continue;
                }

                throw reader.CreateException($"Duplicate key '{key}' was encountered.");
            }

            if (TomlTableHeaderExtensionHelper.IsTableHeaderExtension(reader) && dict.TryGetValue(key, out var currentValue))
            {
                if (TryReadTableHeaderExtension(reader, currentValue, out var mergedValue))
                {
                    dict[key] = mergedValue;
                    continue;
                }
            }

            dict[key] = ReadValue(reader);
        }

        reader.Read();
        return existingValue;
    }

    private void EnsureValueTypeInfo()
    {
        if (_valueTypeInfo is not null)
        {
            return;
        }

        var resolved = TomlTypeInfoResolverPipeline.Resolve(Options, typeof(TValue));
        _valueTypeInfo = resolved;
        _typedValueTypeInfo = resolved as TomlTypeInfo<TValue>;
    }

    private void WriteValue(TomlWriter writer, TValue value)
    {
        EnsureValueTypeInfo();

        if (value is null)
        {
            throw new TomlException("TOML does not support null values.");
        }

        if (_typedValueTypeInfo is not null)
        {
            _typedValueTypeInfo.Write(writer, value);
            return;
        }

        _valueTypeInfo!.Write(writer, value);
    }

    private TValue ReadValue(TomlReader reader)
    {
        EnsureValueTypeInfo();

        if (_typedValueTypeInfo is not null)
        {
            return _typedValueTypeInfo.Read(reader)!;
        }

        return (TValue)_valueTypeInfo!.ReadAsObject(reader)!;
    }

    private bool TryReadTableHeaderExtension(TomlReader reader, TValue existingValue, out TValue mergedValue)
    {
        EnsureValueTypeInfo();

        if (!TomlTableHeaderExtensionHelper.TryReadIntoExisting(reader, existingValue, _valueTypeInfo!, out var merged))
        {
            mergedValue = existingValue;
            return false;
        }

        mergedValue = (TValue)merged!;
        return true;
    }
}

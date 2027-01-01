// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Tomlyn.Helpers;
using Tomlyn.Syntax;
using Tomlyn.Text;

namespace Tomlyn.Serialization.Internal;

internal sealed class TomlSerializationOperationState
{
    private readonly Dictionary<Type, TomlTypeInfo> _typeInfoCache = new();
    private object? _headerExtensionTarget;
    private Dictionary<object, object>? _headerElements;

    public TomlSerializationOperationState(TomlSerializerOptions options)
    {
        ArgumentGuard.ThrowIfNull(options, nameof(options));

        Options = options;
        SingleOrArrayCollections = new TomlSingleOrArrayCollectionHelper();
    }

    public TomlSerializerOptions Options { get; }

    public TomlSingleOrArrayCollectionHelper SingleOrArrayCollections { get; }

    // Lists backing read-only collections and the most recent batch enqueued for an array
    // of tables belong to a single read, never to the cached type metadata.
    public Dictionary<object, object> HeaderElements => _headerElements ??= new();

    public DiagnosticsBag? Diagnostics { get; private set; }

    public bool HasDiagnostics => Diagnostics is { Count: > 0 };

    /// <summary>
    /// Announces that the next <see cref="TomlTypeInfo.ReadInto"/> of <paramref name="value"/> continues a table that a
    /// header or a dotted key reopens, and does not populate a value for the first time.
    /// </summary>
    public void BeginHeaderExtension(object value) => _headerExtensionTarget = value;

    /// <summary>
    /// Gets whether <see cref="BeginHeaderExtension"/> announced the read of <paramref name="value"/>, and ends the
    /// announcement.
    /// </summary>
    /// <remarks>
    /// While a table is continued, each of its members that a header reopens was read by the earlier definition, even
    /// though this read sees its key for the first time.
    /// </remarks>
    public bool TakeHeaderExtension(object? value)
    {
        if (value is null || !ReferenceEquals(_headerExtensionTarget, value))
        {
            return false;
        }

        _headerExtensionTarget = null;
        return true;
    }

    public bool CanAddDiagnostics(TomlException exception)
    {
        ArgumentGuard.ThrowIfNull(exception, nameof(exception));

        return !ReferenceEquals(exception.Diagnostics, Diagnostics) &&
            (exception.Diagnostics.Count > 0 || exception.Span.HasValue);
    }

    public void AddDiagnostics(TomlException exception)
    {
        ArgumentGuard.ThrowIfNull(exception, nameof(exception));

        if (ReferenceEquals(exception.Diagnostics, Diagnostics))
        {
            return;
        }

        var diagnostics = Diagnostics ??= new DiagnosticsBag();
        if (exception.Diagnostics.Count > 0)
        {
            diagnostics.AddRange(exception.Diagnostics);
            return;
        }

        if (exception.Span is { } span)
        {
            diagnostics.Error(ToLegacySpan(span), exception.Message);
        }
    }

    [RequiresUnreferencedCode(TomlTypeInfoResolverPipeline.ReflectionBasedSerializationMessage)]
    [RequiresDynamicCode(TomlTypeInfoResolverPipeline.ReflectionBasedSerializationMessage)]
    public TomlTypeInfo ResolveTypeInfo(Type type)
    {
        ArgumentGuard.ThrowIfNull(type, nameof(type));

        return TomlTypeInfoResolverPipeline.Resolve(this, type);
    }

    public bool TryGetCachedTypeInfo(Type type, [NotNullWhen(true)] out TomlTypeInfo? typeInfo)
    {
        ArgumentGuard.ThrowIfNull(type, nameof(type));
        return _typeInfoCache.TryGetValue(type, out typeInfo);
    }

    public void CacheTypeInfo(Type type, TomlTypeInfo typeInfo)
    {
        ArgumentGuard.ThrowIfNull(type, nameof(type));
        ArgumentGuard.ThrowIfNull(typeInfo, nameof(typeInfo));
        _typeInfoCache[type] = typeInfo;
    }

    private static SourceSpan ToLegacySpan(TomlSourceSpan span)
        => new(span.SourceName, new TextPosition(span.Start.Offset, span.Start.Line, span.Start.Column), new TextPosition(span.End.Offset, span.End.Line, span.End.Column));
}

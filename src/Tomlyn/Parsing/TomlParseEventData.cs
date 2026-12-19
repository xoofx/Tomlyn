// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using Tomlyn.Syntax;

namespace Tomlyn.Parsing;

internal static class TomlParseEventData
{
    private const int PropertyNameTokenKindBits = 8;
    private const ulong PropertyNameTokenKindMask = (1UL << PropertyNameTokenKindBits) - 1;
    private const ulong PropertyNameHashMask = 0x00FF_FFFF_FFFF_FFFFUL;

    public static ulong PackPropertyName(TokenKind tokenKind, ulong hash)
        => ((hash & PropertyNameHashMask) << PropertyNameTokenKindBits) | (ulong)(byte)tokenKind;

    public static TokenKind UnpackPropertyNameTokenKind(ulong data)
        => (TokenKind)(data & PropertyNameTokenKindMask);

    public static ulong UnpackPropertyNameHash(ulong data)
        => data >> PropertyNameTokenKindBits;

    /// <summary>
    /// Packs the payload of a table or an array of tables that a header or a dotted key opens.
    /// </summary>
    /// <param name="isFirstDefinition">
    /// <c>true</c> when the parser, which tracks them to reject a table defined more than once, saw no earlier header
    /// or dotted key for it: a value already read for the same key then comes from a key/value entry.
    /// </param>
    public static ulong PackTableDefinition(bool isFirstDefinition) => isFirstDefinition ? 1UL : 0UL;

    public static bool UnpackIsFirstTableDefinition(ulong data) => data != 0;
}

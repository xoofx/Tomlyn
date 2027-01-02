// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Tomlyn.Helpers;
using Tomlyn.Model;
using Tomlyn.Serialization;
using Tomlyn.Syntax;
using Tomlyn.Text;

namespace Tomlyn.Parsing;

/// <summary>
/// Parses TOML into an incremental event stream.
/// </summary>
public sealed class TomlParser
{
    private readonly TomlSerializerOptions _options;
    private readonly TomlParserOptions _parserOptions;
    private readonly IParserCore _core;
    private readonly int _effectiveMaxDepth;
    private DiagnosticsBag? _diagnostics;
    private TomlParseEvent _current;
    private int _depth;

    private TomlParser(IParserCore core, TomlSerializerOptions options, TomlParserOptions parserOptions, DiagnosticsBag? diagnostics)
    {
        _core = core;
        _options = options ?? TomlSerializerOptions.Default;
        _parserOptions = parserOptions ?? throw new ArgumentNullException(nameof(parserOptions));
        _effectiveMaxDepth = TomlDepthHelper.GetEffectiveMaxDepth(_options.MaxDepth);
        _diagnostics = diagnostics;
        _current = default;
        _depth = 0;
    }

    internal static TomlParser Create(ReadOnlyMemory<char> toml, TomlParserOptions parserOptions, TomlSerializerOptions? options = null)
    {
        if (parserOptions is null)
        {
            throw new ArgumentNullException(nameof(parserOptions));
        }

        var effectiveOptions = options ?? TomlSerializerOptions.Default;
        var sourcePath = effectiveOptions.SourceName ?? string.Empty;
        DiagnosticsBag? diagnostics = null;
        if (parserOptions.Mode == TomlParserMode.Tolerant)
        {
            diagnostics = new DiagnosticsBag();
        }

        var rejectTableRedefinitions = effectiveOptions.DuplicateKeyHandling == TomlDuplicateKeyHandling.Error;
        var core = new ParserCore(toml, sourcePath, parserOptions, diagnostics, rejectTableRedefinitions);
        return new TomlParser(core, effectiveOptions, parserOptions, diagnostics);
    }

    /// <summary>
    /// Creates a parser over a TOML string.
    /// </summary>
    /// <param name="toml">The TOML payload.</param>
    /// <param name="options">Optional parser/serializer options.</param>
    /// <returns>A parser instance positioned before the first event.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toml"/> is <c>null</c>.</exception>
    /// <exception cref="TomlException">The TOML payload is invalid.</exception>
    public static TomlParser Create(string toml, TomlSerializerOptions? options = null)
    {
        if (toml is null)
        {
            throw new ArgumentNullException(nameof(toml));
        }

        var memory = toml.AsMemory();
        if (!memory.IsEmpty && memory.Span[0] == '\uFEFF')
        {
            memory = memory.Slice(1);
        }

        var parserOptions = new TomlParserOptions();
        return Create(memory, parserOptions, options);
    }

    /// <summary>
    /// Creates a parser over a TOML string.
    /// </summary>
    /// <param name="toml">The TOML payload.</param>
    /// <param name="parserOptions">Parser options controlling error handling.</param>
    /// <param name="options">Optional parser/serializer options.</param>
    /// <returns>A parser instance positioned before the first event.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="toml"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="parserOptions"/> is <c>null</c>.</exception>
    /// <exception cref="TomlException">The TOML payload is invalid.</exception>
    public static TomlParser Create(string toml, TomlParserOptions parserOptions, TomlSerializerOptions? options = null)
    {
        if (toml is null)
        {
            throw new ArgumentNullException(nameof(toml));
        }

        var memory = toml.AsMemory();
        if (!memory.IsEmpty && memory.Span[0] == '\uFEFF')
        {
            memory = memory.Slice(1);
        }

        return Create(memory, parserOptions, options);
    }

    /// <summary>
    /// Creates a parser over TOML text from a <see cref="TextReader"/>.
    /// </summary>
    /// <param name="reader">The text reader.</param>
    /// <param name="options">Optional parser/serializer options.</param>
    /// <returns>A parser instance positioned before the first event.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <c>null</c>.</exception>
    /// <exception cref="TomlException">The TOML payload is invalid.</exception>
    public static TomlParser Create(TextReader reader, TomlSerializerOptions? options = null)
    {
        if (reader is null)
        {
            throw new ArgumentNullException(nameof(reader));
        }

        return Create(reader.ReadToEnd(), options);
    }

    /// <summary>
    /// Creates a parser over TOML text from a <see cref="TextReader"/>.
    /// </summary>
    /// <param name="reader">The text reader.</param>
    /// <param name="parserOptions">Parser options controlling error handling.</param>
    /// <param name="options">Optional parser/serializer options.</param>
    /// <returns>A parser instance positioned before the first event.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="parserOptions"/> is <c>null</c>.</exception>
    /// <exception cref="TomlException">The TOML payload is invalid.</exception>
    public static TomlParser Create(TextReader reader, TomlParserOptions parserOptions, TomlSerializerOptions? options = null)
    {
        if (reader is null)
        {
            throw new ArgumentNullException(nameof(reader));
        }

        if (parserOptions is null)
        {
            throw new ArgumentNullException(nameof(parserOptions));
        }
        return Create(reader.ReadToEnd(), parserOptions, options);
    }

    /// <summary>
    /// Gets the current parse event.
    /// </summary>
    public ref readonly TomlParseEvent Current => ref _current;

    /// <summary>
    /// Gets the current string scalar value by decoding it from the original TOML input.
    /// </summary>
    /// <returns>The decoded string value.</returns>
    /// <exception cref="InvalidOperationException">The current event is not a string scalar.</exception>
    public string GetString()
    {
        if (_current.Kind != TomlParseEventKind.String)
        {
            throw new InvalidOperationException($"Expected {TomlParseEventKind.String} but was {_current.Kind}.");
        }

        if (_current.Span is not { } span)
        {
            return string.Empty;
        }

        var raw = GetSpan(span);
        if (raw.IsEmpty)
        {
            return string.Empty;
        }

        try
        {
            return TomlStringDecoder.Decode(raw, (TokenKind)_current.Data);
        }
        catch (FormatException ex)
        {
            throw new TomlException(span, ex.Message, ex);
        }
    }

    /// <summary>
    /// Gets the current property name by decoding it from the original TOML input.
    /// </summary>
    /// <returns>The decoded property name.</returns>
    /// <exception cref="InvalidOperationException">The current event is not a property name.</exception>
    public string GetPropertyName()
    {
        if (_current.Kind != TomlParseEventKind.PropertyName)
        {
            throw new InvalidOperationException($"Expected {TomlParseEventKind.PropertyName} but was {_current.Kind}.");
        }

        if (_current.PropertyName is not null)
        {
            return _current.PropertyName;
        }

        if (_current.Span is not { } span)
        {
            return string.Empty;
        }

        var raw = GetSpan(span);
        if (raw.IsEmpty)
        {
            return string.Empty;
        }

        var tokenKind = TomlParseEventData.UnpackPropertyNameTokenKind(_current.Data);
        if (tokenKind == TokenKind.BasicKey)
        {
            return raw.ToString();
        }

        try
        {
            return TomlStringDecoder.Decode(raw, tokenKind);
        }
        catch (FormatException ex)
        {
            throw new TomlException(span, ex.Message, ex);
        }
    }

    /// <summary>
    /// Gets the parser options.
    /// </summary>
    public TomlParserOptions ParserOptions => _parserOptions;

    /// <summary>
    /// Gets diagnostics produced by the parser.
    /// </summary>
    public DiagnosticsBag Diagnostics => _diagnostics ??= new DiagnosticsBag();

    /// <summary>
    /// Gets a value indicating whether diagnostics include errors.
    /// </summary>
    public bool HasErrors => _diagnostics?.HasErrors ?? false;

    /// <summary>
    /// Gets the optional source name associated with the parsed payload.
    /// </summary>
    public string? SourceName => _options.SourceName;

    /// <summary>
    /// Gets the current event depth.
    /// </summary>
    public int Depth => _depth;

    /// <summary>
    /// Advances to the next parse event.
    /// </summary>
    /// <returns><c>true</c> when a parse event is available; otherwise <c>false</c>.</returns>
    public bool MoveNext()
    {
        if (!_core.MoveNext(out _current))
        {
            return false;
        }

        switch (_current.Kind)
        {
            case TomlParseEventKind.StartTable:
            case TomlParseEventKind.StartArray:
                _depth++;
                if (_depth > _effectiveMaxDepth)
                {
                    TomlDepthHelper.ThrowDepthExceeded(_effectiveMaxDepth, _current.Span);
                }
                break;
            case TomlParseEventKind.EndTable:
            case TomlParseEventKind.EndArray:
                _depth = Math.Max(0, _depth - 1);
                break;
        }

        return true;
    }

    internal string? GetText(TomlSourceSpan span) => _core.GetText(span);

    internal ReadOnlySpan<char> GetSpan(TomlSourceSpan span) => _core.GetSpan(span);

    internal TomlSyntaxTriviaMetadata[]? CurrentLeadingTrivia => _core.LeadingTrivia;

    internal TomlSyntaxTriviaMetadata[]? CurrentTrailingTrivia => _core.TrailingTrivia;

    private interface IParserCore
    {
        bool MoveNext(out TomlParseEvent parseEvent);

        ReadOnlySpan<char> GetSpan(TomlSourceSpan span);

        string? GetText(TomlSourceSpan span);

        TomlSyntaxTriviaMetadata[]? LeadingTrivia { get; }

        TomlSyntaxTriviaMetadata[]? TrailingTrivia { get; }
    }

    private sealed class ParserCore : IParserCore
    {
        private readonly TomlParserMode _mode;
        private readonly bool _decodeScalars;
        private readonly bool _eagerStringValues;
        private readonly bool _captureTrivia;
        private readonly DiagnosticsBag? _diagnostics;
        private readonly Lexer _lexer;
        private SyntaxTokenValue _token;
        private bool _initialized;
        // True until a token other than a newline is consumed on the current line: a newline consumed while it is
        // set ends a blank line.
        private bool _atLineStart;
        private bool _terminatedDueToError;

        private readonly List<TomlSyntaxTriviaMetadata>? _pendingTrivia;
        private string? _pendingWhitespace;
        private TomlSyntaxTriviaMetadata[]? _leadingTrivia;
        private TomlSyntaxTriviaMetadata[]? _trailingTrivia;

        private TomlParseEvent _pendingEvent;
        private bool _hasPendingEvent;
        private TomlSyntaxTriviaMetadata[]? _pendingLeadingTrivia;
        private TomlSyntaxTriviaMetadata[]? _pendingTrailingTrivia;

        private PendingOperationKind _pendingOperation;

        // Pending key/value entry emission (EnsureImplicitPrefix + leaf PropertyName + consume `=`).
        private int _pendingKeyValueImplicitBaseIndex;
        private int _pendingKeyValuePrefixLength;
        private int _pendingKeyValueCommonPrefixLength;
        private int _pendingKeyValueOpenIndex;
        private bool _pendingKeyValueOpenEmitPropertyName;
        private bool _pendingKeyValueLeafEmitted;
        private bool _pendingKeyValueClosingsCompleted;
        private KeySegment _pendingKeyValueLeafSegment;
        private bool _pendingKeyValueHasLeafSegment;

        // Pending table-header emission (Close implicit frames, transition explicit frames).
        private int _pendingTableHeaderExplicitPrefixLength;
        private int _pendingTableHeaderOpenIndex;
        private bool _pendingTableHeaderOpenEmitPropertyName;
        private ExplicitFrame _pendingTableHeaderOpenFrame;
        private bool _pendingTableHeaderHasOpenFrame;
        private bool _pendingTableHeaderClosingsCompleted;
        private int _pendingTableHeaderTriviaFrameIndex;
        private TomlSyntaxTriviaMetadata[]? _pendingTableHeaderLeadingTrivia;
        private TomlSyntaxTriviaMetadata[]? _pendingTableHeaderTrailingTrivia;

        // Pending document termination.
        private DocumentEndStage _pendingDocumentEndStage;
        private bool _pendingDocumentEndRootTableClosed;
        private bool _pendingDocumentEndDocumentClosed;
        private int _pendingDocumentStartStage;

        private readonly List<KeySegment> _implicitFrames;
        private readonly List<ExplicitFrame> _explicitFrames;
        private readonly List<KeySegment> _pathSegments;
        private readonly List<ExplicitFrame> _targetExplicitFrames;
        private readonly List<ContainerFrame> _containers;

        // The tables defined so far by headers and dotted keys, to reject a table that is defined more than once.
        // Created by the first header or dotted key, so that a document without them allocates nothing.
        private readonly bool _rejectTableRedefinitions;
        private Dictionary<TableDefinitionKey, TableDefinition>? _tableDefinitions;
        private int _lastTableId;
        // The table that the key/values of the current statement belong to: the root, or the table of the last header.
        private int _currentTableId;
        // The tables opened by the dotted key of the last key/value entry, parallel to its implicit frames.
        private int[] _dottedKeyTableIds;
        // The segments of the last header, then of the last dotted key, that no earlier header or dotted key defined:
        // one bit per segment. A deeper segment is not tracked.
        private ulong _headerFirstDefinitions;
        private ulong _dottedKeyFirstDefinitions;

        private DocumentState _state;

        public ParserCore(ReadOnlyMemory<char> text, string sourcePath, TomlParserOptions parserOptions, DiagnosticsBag? diagnostics, bool rejectTableRedefinitions)
        {
            _mode = parserOptions.Mode;
            _decodeScalars = parserOptions.DecodeScalars;
            _eagerStringValues = parserOptions.EagerStringValues;
            _captureTrivia = parserOptions.CaptureTrivia;
            _diagnostics = diagnostics;
            _lexer = new Lexer(text, sourcePath)
            {
                State = LexerState.Key,
                DecodeScalars = _decodeScalars,
                EmitHiddenTokens = _captureTrivia,
                EagerStringValues = _eagerStringValues,
            };
            _token = default;
            _initialized = false;
            _atLineStart = true;
            _terminatedDueToError = false;
            _pendingTrivia = _captureTrivia ? new List<TomlSyntaxTriviaMetadata>(capacity: 8) : null;
            _pendingWhitespace = null;
            _leadingTrivia = null;
            _trailingTrivia = null;
            _pendingEvent = default;
            _hasPendingEvent = false;
            _pendingLeadingTrivia = null;
            _pendingTrailingTrivia = null;
            _pendingOperation = PendingOperationKind.None;
            _pendingKeyValueImplicitBaseIndex = 0;
            _pendingKeyValuePrefixLength = 0;
            _pendingKeyValueCommonPrefixLength = 0;
            _pendingKeyValueOpenIndex = 0;
            _pendingKeyValueOpenEmitPropertyName = true;
            _pendingKeyValueLeafEmitted = false;
            _pendingKeyValueClosingsCompleted = false;
            _pendingKeyValueLeafSegment = default;
            _pendingKeyValueHasLeafSegment = false;
            _pendingTableHeaderExplicitPrefixLength = 0;
            _pendingTableHeaderOpenIndex = 0;
            _pendingTableHeaderOpenEmitPropertyName = true;
            _pendingTableHeaderOpenFrame = default;
            _pendingTableHeaderHasOpenFrame = false;
            _pendingTableHeaderClosingsCompleted = false;
            _pendingTableHeaderTriviaFrameIndex = -1;
            _pendingTableHeaderLeadingTrivia = null;
            _pendingTableHeaderTrailingTrivia = null;
            _pendingDocumentEndStage = DocumentEndStage.Containers;
            _pendingDocumentEndRootTableClosed = false;
            _pendingDocumentEndDocumentClosed = false;
            _pendingDocumentStartStage = 0;

            _implicitFrames = new List<KeySegment>(capacity: 8);
            _explicitFrames = new List<ExplicitFrame>(capacity: 16);
            _pathSegments = new List<KeySegment>(capacity: 8);
            _targetExplicitFrames = new List<ExplicitFrame>(capacity: 16);
            _containers = new List<ContainerFrame>(capacity: 8);

            _rejectTableRedefinitions = rejectTableRedefinitions;
            _tableDefinitions = null;
            _lastTableId = RootTableId;
            _currentTableId = RootTableId;
            _dottedKeyTableIds = Array.Empty<int>();

            _state = DocumentState.NotStarted;
        }

        public string? GetText(TomlSourceSpan span) => _lexer.GetString(span.Offset, span.Length);

        public ReadOnlySpan<char> GetSpan(TomlSourceSpan span) => _lexer.GetSpanUnchecked(span.Offset, span.Length);

        public TomlSyntaxTriviaMetadata[]? LeadingTrivia => _leadingTrivia;

        public TomlSyntaxTriviaMetadata[]? TrailingTrivia => _trailingTrivia;

        public bool MoveNext(out TomlParseEvent parseEvent)
        {
            if (_hasPendingEvent)
            {
                parseEvent = _pendingEvent;
                _leadingTrivia = _pendingLeadingTrivia;
                _trailingTrivia = _pendingTrailingTrivia;
                _hasPendingEvent = false;
                _pendingLeadingTrivia = null;
                _pendingTrailingTrivia = null;
                return true;
            }

            while (true)
            {
                bool producedNext;
                try
                {
                    producedNext = ProduceNext();
                }
                catch (TomlException ex) when (_mode == TomlParserMode.Tolerant)
                {
                    if (!_terminatedDueToError)
                    {
                        _terminatedDueToError = true;
                        RecordDiagnostics(ex);
                        BeginDocumentEnd();
                    }

                    producedNext = true;
                }

                if (!producedNext)
                {
                    break;
                }

                if (_hasPendingEvent)
                {
                    parseEvent = _pendingEvent;
                    _leadingTrivia = _pendingLeadingTrivia;
                    _trailingTrivia = _pendingTrailingTrivia;
                    _hasPendingEvent = false;
                    _pendingLeadingTrivia = null;
                    _pendingTrailingTrivia = null;
                    return true;
                }
            }

            parseEvent = default;
            _leadingTrivia = null;
            _trailingTrivia = null;
            return false;
        }

        private bool ProduceNext()
        {
            if (_state == DocumentState.Ended)
            {
                return false;
            }

            if (_state == DocumentState.NotStarted)
            {
                _state = DocumentState.Statement;
                EnsureInitialized();
                _pendingOperation = PendingOperationKind.DocumentStart;
                _pendingDocumentStartStage = 1;
                SetPendingEvent(new TomlParseEvent(TomlParseEventKind.StartDocument, span: null, propertyName: null, stringValue: null, data: 0));
                return true;
            }

            EnsureInitialized();

            if (_pendingOperation != PendingOperationKind.None)
            {
                if (ProducePendingOperation())
                {
                    return true;
                }
            }

            if (_containers.Count > 0)
            {
                return ProduceContainer();
            }

            return _state switch
            {
                DocumentState.Statement => ProduceStatement(),
                DocumentState.ExpectValue => ProduceKeyValueValue(),
                DocumentState.AfterValue => ProduceAfterValue(),
                _ => throw new InvalidOperationException($"Unexpected parser state {_state}."),
            };
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            NextToken();
        }

        private void NextToken()
        {
            if (!_captureTrivia)
            {
                var hasToken = _lexer.MoveNext();
                _token = hasToken ? _lexer.Token : new SyntaxTokenValue(TokenKind.Eof, new TextPosition(), new TextPosition());

                if (_lexer.HasErrors)
                {
                    throw new TomlException(new DiagnosticsBag(_lexer.Errors));
                }

                return;
            }

            bool result;
            while (true)
            {
                result = _lexer.MoveNext();
                if (!result)
                {
                    break;
                }

                ref readonly var token = ref _lexer.Token;
                if (!token.Kind.IsHidden(hideNewLine: false))
                {
                    _token = token;
                    goto TokenReady;
                }

                if (!_captureTrivia || _pendingTrivia is null)
                {
                    continue;
                }

                if (token.Kind == TokenKind.Whitespaces)
                {
                    var text = _lexer.GetString(token.Start.Offset, token.End.Offset - token.Start.Offset + 1) ?? string.Empty;
                    _pendingWhitespace = _pendingWhitespace is null ? text : string.Concat(_pendingWhitespace, text);
                    continue;
                }

                if (token.Kind == TokenKind.Comment)
                {
                    if (_pendingWhitespace is not null)
                    {
                        _pendingTrivia.Add(new TomlSyntaxTriviaMetadata(TokenKind.Whitespaces, _pendingWhitespace));
                        _pendingWhitespace = null;
                    }

                    _pendingTrivia.Add(new TomlSyntaxTriviaMetadata(TokenKind.Comment, _lexer.GetString(token.Start.Offset, token.End.Offset - token.Start.Offset + 1) ?? string.Empty));
                    continue;
                }

                _pendingWhitespace = null;
            }

            _pendingWhitespace = null;
            _token = new SyntaxTokenValue(TokenKind.Eof, new TextPosition(), new TextPosition());

        TokenReady:
            _pendingWhitespace = null;

            if (_lexer.HasErrors)
            {
                throw new TomlException(new DiagnosticsBag(_lexer.Errors));
            }
        }

        private void Consume(TokenKind expected, LexerState nextState)
        {
            if (_token.Kind != expected)
            {
                throw CreateException(CurrentSpan(), $"Expected `{expected.ToText() ?? expected.ToString()}` but was `{ToPrintable(_token)}`.");
            }

            if (_captureTrivia && expected == TokenKind.NewLine && _pendingTrivia is not null)
            {
                // Capture the newline ending a comment line, and the newline of a blank line between statements
                // (blank lines inside a multi-line array are not trivia of a key or a header).
                var endsComment = _pendingTrivia.Count > 0 && _pendingTrivia[_pendingTrivia.Count - 1].Kind == TokenKind.Comment;
                if (endsComment || (_atLineStart && _containers.Count == 0))
                {
                    _pendingTrivia.Add(new TomlSyntaxTriviaMetadata(TokenKind.NewLine, _lexer.GetString(_token.Start.Offset, _token.End.Offset - _token.Start.Offset + 1) ?? "\n"));
                }
            }

            _atLineStart = expected == TokenKind.NewLine;
            _lexer.State = nextState;
            NextToken();
        }

        private void SetPendingEvent(in TomlParseEvent parseEvent, TomlSyntaxTriviaMetadata[]? leadingTrivia = null, TomlSyntaxTriviaMetadata[]? trailingTrivia = null)
        {
            if (_hasPendingEvent)
            {
                throw new InvalidOperationException("The parser already has a pending event to return.");
            }

            _pendingEvent = parseEvent;
            _pendingLeadingTrivia = leadingTrivia;
            _pendingTrailingTrivia = trailingTrivia;
            _hasPendingEvent = true;
        }

        private TomlSyntaxTriviaMetadata[]? ExtractPendingTrivia()
        {
            if (!_captureTrivia || _pendingTrivia is null || _pendingTrivia.Count == 0)
            {
                return null;
            }

            var array = _pendingTrivia.ToArray();
            _pendingTrivia.Clear();
            return array;
        }

        private bool ProducePendingOperation()
        {
            return _pendingOperation switch
            {
                PendingOperationKind.DocumentStart => ProducePendingDocumentStart(),
                PendingOperationKind.DocumentEnd => ProducePendingDocumentEnd(),
                PendingOperationKind.TableHeaderTransition => ProducePendingTableHeaderTransition(),
                PendingOperationKind.KeyValueEntry => ProducePendingKeyValueEntry(),
                PendingOperationKind.None => false,
                _ => throw new InvalidOperationException($"Unsupported pending operation kind {_pendingOperation}."),
            };
        }

        private bool ProducePendingDocumentStart()
        {
            if (_pendingDocumentStartStage == 1)
            {
                _pendingDocumentStartStage = 0;
                _pendingOperation = PendingOperationKind.None;
                SetPendingEvent(new TomlParseEvent(TomlParseEventKind.StartTable, span: null, propertyName: null, stringValue: null, data: 0));
                return true;
            }

            _pendingOperation = PendingOperationKind.None;
            return false;
        }

        private void BeginDocumentEnd()
        {
            if (_pendingOperation == PendingOperationKind.DocumentEnd || _state == DocumentState.Ended)
            {
                return;
            }

            _pendingOperation = PendingOperationKind.DocumentEnd;
            _pendingDocumentEndStage = DocumentEndStage.Containers;
            _pendingDocumentEndRootTableClosed = false;
            _pendingDocumentEndDocumentClosed = false;
            _state = DocumentState.Terminating;
        }

        private bool ProducePendingDocumentEnd()
        {
            while (true)
            {
                switch (_pendingDocumentEndStage)
                {
                    case DocumentEndStage.Containers:
                        if (_containers.Count > 0)
                        {
                            var frame = _containers[_containers.Count - 1];
                            if (frame.Kind == ContainerKind.InlineTable && _implicitFrames.Count > frame.InlineImplicitBase)
                            {
                                _implicitFrames.RemoveAt(_implicitFrames.Count - 1);
                                SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                                return true;
                            }

                            _containers.RemoveAt(_containers.Count - 1);
                            SetPendingEvent(frame.Kind == ContainerKind.Array
                                ? new TomlParseEvent(TomlParseEventKind.EndArray, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0)
                                : new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                            return true;
                        }

                        _pendingDocumentEndStage = DocumentEndStage.ImplicitFrames;
                        continue;

                    case DocumentEndStage.ImplicitFrames:
                        if (_implicitFrames.Count > 0)
                        {
                            _implicitFrames.RemoveAt(_implicitFrames.Count - 1);
                            SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                            return true;
                        }

                        _pendingDocumentEndStage = DocumentEndStage.ExplicitFrames;
                        continue;

                    case DocumentEndStage.ExplicitFrames:
                        if (_explicitFrames.Count > 0)
                        {
                            var frame = _explicitFrames[_explicitFrames.Count - 1];
                            _explicitFrames.RemoveAt(_explicitFrames.Count - 1);
                            SetPendingEvent(frame.Kind == ExplicitFrameKind.Array
                                ? new TomlParseEvent(TomlParseEventKind.EndArray, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0)
                                : new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                            return true;
                        }

                        _pendingDocumentEndStage = DocumentEndStage.RootTable;
                        continue;

                    case DocumentEndStage.RootTable:
                        if (!_pendingDocumentEndRootTableClosed)
                        {
                            _pendingDocumentEndRootTableClosed = true;

                            // No key or header follows to take the comments and blank lines at the end of the document:
                            // they go to the end of the root table.
                            var leadingTrivia = ExtractPendingTrivia();
                            SetPendingEvent(
                                new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0),
                                leadingTrivia: leadingTrivia);
                            return true;
                        }

                        _pendingDocumentEndStage = DocumentEndStage.Document;
                        continue;

                    case DocumentEndStage.Document:
                        if (!_pendingDocumentEndDocumentClosed)
                        {
                            _pendingDocumentEndDocumentClosed = true;
                            SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndDocument, span: null, propertyName: null, stringValue: null, data: 0));
                            _pendingOperation = PendingOperationKind.None;
                            _state = DocumentState.Ended;
                            return true;
                        }

                        _pendingOperation = PendingOperationKind.None;
                        _state = DocumentState.Ended;
                        return false;

                    default:
                        throw new InvalidOperationException($"Unsupported document end stage {_pendingDocumentEndStage}.");
                }
            }
        }

        private bool ProducePendingTableHeaderTransition()
        {
            if (!_pendingTableHeaderClosingsCompleted)
            {
                if (_implicitFrames.Count > 0)
                {
                    _implicitFrames.RemoveAt(_implicitFrames.Count - 1);
                    SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                    return true;
                }

                if (_explicitFrames.Count > _pendingTableHeaderExplicitPrefixLength)
                {
                    var frame = _explicitFrames[_explicitFrames.Count - 1];
                    _explicitFrames.RemoveAt(_explicitFrames.Count - 1);
                    SetPendingEvent(frame.Kind == ExplicitFrameKind.Array
                        ? new TomlParseEvent(TomlParseEventKind.EndArray, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0)
                        : new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                    return true;
                }

                _pendingTableHeaderClosingsCompleted = true;
            }

            if (_pendingTableHeaderOpenIndex < _targetExplicitFrames.Count)
            {
                if (_pendingTableHeaderHasOpenFrame)
                {
                    var openFrame = _pendingTableHeaderOpenFrame;
                    _pendingTableHeaderHasOpenFrame = false;
                    _pendingTableHeaderOpenEmitPropertyName = true;

                    // A comment on the header line is attached as trailing trivia of the header value (table or array).
                    TomlSyntaxTriviaMetadata[]? trailingTrivia = null;
                    if (_pendingTableHeaderOpenIndex == _pendingTableHeaderTriviaFrameIndex)
                    {
                        trailingTrivia = _pendingTableHeaderTrailingTrivia;
                        _pendingTableHeaderTrailingTrivia = null;
                    }

                    _pendingTableHeaderOpenIndex++;

                    var definitionData = TomlParseEventData.PackTableDefinition(openFrame.IsFirstDefinition);
                    SetPendingEvent(openFrame.Kind == ExplicitFrameKind.Array
                        ? new TomlParseEvent(TomlParseEventKind.StartArray, span: null, propertyName: null, stringValue: null, data: definitionData)
                        : new TomlParseEvent(TomlParseEventKind.StartTable, span: null, propertyName: null, stringValue: null, data: definitionData),
                        trailingTrivia: trailingTrivia);
                    _explicitFrames.Add(openFrame);
                    return true;
                }

                var frame = _targetExplicitFrames[_pendingTableHeaderOpenIndex];
                if (frame.Kind == ExplicitFrameKind.TableArrayElement)
                {
                    _pendingTableHeaderOpenIndex++;
                    SetPendingEvent(new TomlParseEvent(TomlParseEventKind.StartTable, span: null, propertyName: null, stringValue: null, data: 0));
                    _explicitFrames.Add(frame);
                    return true;
                }

                if (_pendingTableHeaderOpenEmitPropertyName)
                {
                    if (frame.Name is not { } name)
                    {
                        throw CreateException(CurrentSpan(), "Invalid explicit frame without a name.");
                    }

                    _pendingTableHeaderOpenFrame = frame;
                    _pendingTableHeaderHasOpenFrame = true;
                    _pendingTableHeaderOpenEmitPropertyName = false;

                    // Comments preceding the header belong to the key named by the header. They cannot be taken
                    // from the pending trivia here, because consuming the header line already read the trivia
                    // that precedes the first key/value of the table.
                    TomlSyntaxTriviaMetadata[]? leadingTrivia = null;
                    if (_pendingTableHeaderOpenIndex == _pendingTableHeaderTriviaFrameIndex)
                    {
                        leadingTrivia = _pendingTableHeaderLeadingTrivia;
                        _pendingTableHeaderLeadingTrivia = null;
                    }

                    SetPendingEvent(new TomlParseEvent(
                        TomlParseEventKind.PropertyName,
                        span: name.Span,
                        propertyName: _decodeScalars ? name.Value : null,
                        stringValue: null,
                        data: TomlParseEventData.PackPropertyName(name.TokenKind, name.Hash)),
                        leadingTrivia: leadingTrivia);
                    return true;
                }

                throw CreateException(CurrentSpan(), "Invalid table header open state.");
            }

            _pendingOperation = PendingOperationKind.None;
            return false;
        }

        private bool ProducePendingKeyValueEntry()
        {
            if (!_pendingKeyValueClosingsCompleted)
            {
                var targetCount = _pendingKeyValueImplicitBaseIndex + _pendingKeyValueCommonPrefixLength;
                if (_implicitFrames.Count > targetCount)
                {
                    _implicitFrames.RemoveAt(_implicitFrames.Count - 1);
                    SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                    return true;
                }

                _pendingKeyValueClosingsCompleted = true;
            }

            if (_pendingKeyValueOpenIndex < _pendingKeyValuePrefixLength)
            {
                var segment = _pathSegments[_pendingKeyValueOpenIndex];
                if (_pendingKeyValueOpenEmitPropertyName)
                {
                    _pendingKeyValueOpenEmitPropertyName = false;
                    SetPendingEvent(new TomlParseEvent(
                        TomlParseEventKind.PropertyName,
                        span: segment.Span,
                        propertyName: _decodeScalars ? segment.Value : null,
                        stringValue: null,
                        data: TomlParseEventData.PackPropertyName(segment.TokenKind, segment.Hash)));
                    return true;
                }

                _pendingKeyValueOpenEmitPropertyName = true;
                var isFirstDefinition = (_dottedKeyFirstDefinitions & GetFirstDefinitionBit(_pendingKeyValueOpenIndex)) != 0;
                _pendingKeyValueOpenIndex++;
                _implicitFrames.Add(segment);
                SetPendingEvent(new TomlParseEvent(TomlParseEventKind.StartTable, span: null, propertyName: null, stringValue: null, data: TomlParseEventData.PackTableDefinition(isFirstDefinition)));
                return true;
            }

            if (!_pendingKeyValueLeafEmitted)
            {
                _pendingKeyValueLeafEmitted = true;
                var leaf = _pendingKeyValueHasLeafSegment ? _pendingKeyValueLeafSegment : _pathSegments[_pathSegments.Count - 1];
                var leadingTrivia = ExtractPendingTrivia();
                SetPendingEvent(new TomlParseEvent(
                    TomlParseEventKind.PropertyName,
                    span: leaf.Span,
                    propertyName: _decodeScalars ? leaf.Value : null,
                    stringValue: null,
                    data: TomlParseEventData.PackPropertyName(leaf.TokenKind, leaf.Hash)),
                    leadingTrivia: leadingTrivia);
                return true;
            }

            Consume(TokenKind.Equal, LexerState.Value);
            _pendingOperation = PendingOperationKind.None;
            _pendingKeyValueHasLeafSegment = false;
            return false;
        }

        private void SkipNewLines(LexerState lexerState)
        {
            while (_token.Kind == TokenKind.NewLine)
            {
                Consume(TokenKind.NewLine, lexerState);
            }
        }

        private bool ProduceContainer()
        {
            var frame = _containers[_containers.Count - 1];
            return frame.Kind switch
            {
                ContainerKind.Array => ProduceArray(ref frame),
                ContainerKind.InlineTable => ProduceInlineTable(ref frame),
                _ => throw new InvalidOperationException($"Unsupported container kind {frame.Kind}."),
            };
        }

        private bool ProduceStatement()
        {
            while (true)
            {
                SkipNewLines(LexerState.Key);

                if (_token.Kind == TokenKind.Eof)
                {
                    BeginDocumentEnd();
                    return true;
                }

                if (_token.Kind == TokenKind.OpenBracket || _token.Kind == TokenKind.OpenBracketDouble)
                {
                    ParseTableHeader(isTableArray: _token.Kind == TokenKind.OpenBracketDouble);
                    return true;
                }

                if (_token.Kind == TokenKind.BasicKey || _token.Kind.IsString())
                {
                    BeginKeyValueEntry(implicitBaseIndex: 0);
                    _state = DocumentState.ExpectValue;
                    return true;
                }

                throw CreateException(CurrentSpan(), $"Unexpected token `{ToPrintable(_token)}` while parsing TOML document.");
            }
        }

        private bool ProduceKeyValueValue()
        {
            if (_token.Kind == TokenKind.NewLine || _token.Kind == TokenKind.Eof)
            {
                throw CreateException(CurrentSpan(), "Missing value after `=`.");
            }

            ProduceValueEvent(_token.Start, nextStateAfterScalar: LexerState.Key);
            _state = DocumentState.AfterValue;
            return true;
        }

        private bool ProduceAfterValue()
        {
            if (_token.Kind == TokenKind.NewLine)
            {
                Consume(TokenKind.NewLine, LexerState.Key);
                _state = DocumentState.Statement;
                return true;
            }

            if (_token.Kind == TokenKind.Eof)
            {
                _state = DocumentState.Statement;
                return true;
            }

            throw CreateException(CurrentSpan(), $"Expected end-of-line after value but was `{ToPrintable(_token)}`.");
        }

        private bool ProduceArray(ref ContainerFrame frame)
        {
            var frameIndex = _containers.Count - 1;
            while (true)
            {
                SkipNewLines(LexerState.Value);

                if (_token.Kind == TokenKind.Eof)
                {
                    throw CreateException(CurrentSpan(), "Unexpected end-of-file while parsing array.");
                }

                if (frame.ArrayState == ArrayState.ExpectValueOrEnd)
                {
                    if (_token.Kind == TokenKind.CloseBracket)
                    {
                        Consume(TokenKind.CloseBracket, DetermineLexerStateAfterContainerClose());
                        _containers.RemoveAt(_containers.Count - 1);
                        SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndArray, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                        return true;
                    }

                    if (_token.Kind == TokenKind.Comma)
                    {
                        throw CreateException(CurrentSpan(), "Missing value in array.");
                    }

                    ProduceValueEvent(_token.Start, nextStateAfterScalar: LexerState.Value);
                    frame.ArrayState = ArrayState.AfterValue;
                    _containers[frameIndex] = frame;
                    return true;
                }

                // AfterValue
                SkipNewLines(LexerState.Value);

                if (_token.Kind == TokenKind.Comma)
                {
                    Consume(TokenKind.Comma, LexerState.Value);
                    SkipNewLines(LexerState.Value);
                    if (_token.Kind == TokenKind.CloseBracket)
                    {
                        Consume(TokenKind.CloseBracket, DetermineLexerStateAfterContainerClose());
                        _containers.RemoveAt(_containers.Count - 1);
                        SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndArray, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                        return true;
                    }

                    frame.ArrayState = ArrayState.ExpectValueOrEnd;
                    _containers[frameIndex] = frame;
                    continue;
                }

                if (_token.Kind == TokenKind.CloseBracket)
                {
                    Consume(TokenKind.CloseBracket, DetermineLexerStateAfterContainerClose());
                    _containers.RemoveAt(_containers.Count - 1);
                    SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndArray, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                    return true;
                }

                throw CreateException(CurrentSpan(), $"Expected `,` or `]` while parsing array but was `{ToPrintable(_token)}`.");
            }
        }

        private bool ProduceInlineTable(ref ContainerFrame frame)
        {
            var frameIndex = _containers.Count - 1;
            while (true)
            {
                // Newlines are allowed around the entries of an inline table, but not between `=` and the value.
                if (frame.InlineTableState != InlineTableState.ExpectValue)
                {
                    SkipNewLines(LexerState.Key);
                }

                if (_token.Kind == TokenKind.Eof)
                {
                    throw CreateException(CurrentSpan(), "Unexpected end-of-file while parsing inline table.");
                }

                if (frame.InlineTableState == InlineTableState.ExpectKeyOrEnd)
                {
                    if (_token.Kind == TokenKind.CloseBrace)
                    {
                        if (_implicitFrames.Count > frame.InlineImplicitBase)
                        {
                            _implicitFrames.RemoveAt(_implicitFrames.Count - 1);
                            SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                            return true;
                        }

                        Consume(TokenKind.CloseBrace, DetermineLexerStateAfterContainerClose());
                        _containers.RemoveAt(_containers.Count - 1);
                        SetPendingEvent(new TomlParseEvent(TomlParseEventKind.EndTable, span: CurrentSpan(), propertyName: null, stringValue: null, data: 0));
                        return true;
                    }

                    if (_token.Kind != TokenKind.BasicKey && !_token.Kind.IsString())
                    {
                        throw CreateException(CurrentSpan(), $"Expected a key or `}}` while parsing inline table but was `{ToPrintable(_token)}`.");
                    }

                    BeginKeyValueEntry(implicitBaseIndex: frame.InlineImplicitBase);
                    frame.InlineTableState = InlineTableState.ExpectValue;
                    _containers[frameIndex] = frame;
                    return true;
                }

                if (frame.InlineTableState == InlineTableState.ExpectValue)
                {
                    if (_token.Kind == TokenKind.Comma || _token.Kind == TokenKind.CloseBrace || _token.Kind == TokenKind.NewLine || _token.Kind == TokenKind.Eof)
                    {
                        throw CreateException(CurrentSpan(), "Missing value after `=` in inline table.");
                    }

                    ProduceValueEvent(_token.Start, nextStateAfterScalar: LexerState.Key);
                    frame.InlineTableState = InlineTableState.AfterValue;
                    _containers[frameIndex] = frame;
                    return true;
                }

                // AfterValue
                SkipNewLines(LexerState.Key);
                if (_token.Kind == TokenKind.Comma)
                {
                    Consume(TokenKind.Comma, LexerState.Key);
                    frame.InlineTableState = InlineTableState.ExpectKeyOrEnd;
                    _containers[frameIndex] = frame;
                    continue;
                }

                if (_token.Kind == TokenKind.CloseBrace)
                {
                    frame.InlineTableState = InlineTableState.ExpectKeyOrEnd;
                    _containers[frameIndex] = frame;
                    continue;
                }

                throw CreateException(CurrentSpan(), $"Expected `,` or `}}` while parsing inline table but was `{ToPrintable(_token)}`.");
            }
        }

        private LexerState DetermineLexerStateAfterContainerClose()
        {
            if (_containers.Count < 2)
            {
                return LexerState.Key;
            }

            var parent = _containers[_containers.Count - 2];
            return parent.Kind == ContainerKind.Array ? LexerState.Value : LexerState.Key;
        }

        private void ParseTableHeader(bool isTableArray)
        {
            // Capture the trivia before the header now: consuming the header line also reads the trivia
            // that follows it, which belongs to the first key/value of the table.
            var headerLeadingTrivia = ExtractPendingTrivia();

            Consume(isTableArray ? TokenKind.OpenBracketDouble : TokenKind.OpenBracket, LexerState.Key);

            _pathSegments.Clear();
            ParseKeyPath(_pathSegments, out _);
            if (_pathSegments.Count == 0)
            {
                throw CreateException(CurrentSpan(), "Invalid table header.");
            }

            Consume(isTableArray ? TokenKind.CloseBracketDouble : TokenKind.CloseBracket, LexerState.Key);

            var headerTrailingTrivia = ExtractPendingTrivia();
            string? headerNewLine = null;

            if (_token.Kind == TokenKind.NewLine)
            {
                if (headerTrailingTrivia is not null)
                {
                    headerNewLine = _lexer.GetString(_token.Start.Offset, _token.End.Offset - _token.Start.Offset + 1) ?? "\n";
                }

                Consume(TokenKind.NewLine, LexerState.Key);
            }
            else if (_token.Kind != TokenKind.Eof)
            {
                throw CreateException(CurrentSpan(), $"Expected end-of-line after table header but was `{ToPrintable(_token)}`.");
            }

            _headerFirstDefinitions = 0;
            if (_rejectTableRedefinitions)
            {
                DefineTableFromHeader(isTableArray);
            }

            _targetExplicitFrames.Clear();
            BuildExplicitTargetFrames(_pathSegments, isTableArray, _explicitFrames, _targetExplicitFrames, _headerFirstDefinitions);
            var prefixLength = GetExplicitCommonPrefixLength(_targetExplicitFrames, isTableArray);

            _pendingTableHeaderExplicitPrefixLength = prefixLength;
            _pendingTableHeaderOpenIndex = prefixLength;
            _pendingTableHeaderOpenEmitPropertyName = true;
            _pendingTableHeaderHasOpenFrame = false;
            _pendingTableHeaderClosingsCompleted = false;
            _pendingOperation = PendingOperationKind.TableHeaderTransition;
            AssignTableHeaderTrivia(prefixLength, headerLeadingTrivia, headerTrailingTrivia, headerNewLine);
        }

        private void AssignTableHeaderTrivia(int prefixLength, TomlSyntaxTriviaMetadata[]? leadingTrivia, TomlSyntaxTriviaMetadata[]? trailingTrivia, string? newLine)
        {
            _pendingTableHeaderTriviaFrameIndex = -1;
            _pendingTableHeaderLeadingTrivia = null;
            _pendingTableHeaderTrailingTrivia = null;

            if (leadingTrivia is null && trailingTrivia is null)
            {
                return;
            }

            // The trivia goes to the last named frame opened by this header (e.g. `b` for `[a.b]`).
            for (var i = _targetExplicitFrames.Count - 1; i >= prefixLength; i--)
            {
                if (_targetExplicitFrames[i].Kind != ExplicitFrameKind.TableArrayElement)
                {
                    _pendingTableHeaderTriviaFrameIndex = i;
                    _pendingTableHeaderLeadingTrivia = leadingTrivia;
                    _pendingTableHeaderTrailingTrivia = trailingTrivia;
                    return;
                }
            }

            // No property name is emitted for this header (e.g. a subsequent `[[array]]` element), so put the
            // trivia back in source order and let the first key/value of the table pick it up as before.
            var insertIndex = 0;
            if (leadingTrivia is not null)
            {
                // That trivia is written after the header, and writers already separate array elements:
                // drop the blank lines that preceded the header.
                var skip = 0;
                while (skip < leadingTrivia.Length && leadingTrivia[skip].Kind == TokenKind.NewLine)
                {
                    skip++;
                }

                for (var i = skip; i < leadingTrivia.Length; i++)
                {
                    _pendingTrivia!.Insert(insertIndex++, leadingTrivia[i]);
                }
            }

            if (trailingTrivia is not null)
            {
                _pendingTrivia!.InsertRange(insertIndex, trailingTrivia);
                insertIndex += trailingTrivia.Length;
                if (newLine is not null)
                {
                    _pendingTrivia.Insert(insertIndex, new TomlSyntaxTriviaMetadata(TokenKind.NewLine, newLine));
                }
            }
        }

        private void BeginKeyValueEntry(int implicitBaseIndex)
        {
            _pendingKeyValueHasLeafSegment = false;

            // Parse the first key segment without going through the list-based path (fast-path for non-dotted keys).
            ParseKeySegment(out var firstSegment);
            if (_token.Kind != TokenKind.Dot)
            {
                if (_token.Kind != TokenKind.Equal)
                {
                    throw CreateException(CurrentSpan(), $"Expected `=` after key but was `{ToPrintable(_token)}`.");
                }

                // Common case: a single-segment key/value entry at the current implicit frame depth.
                if (_implicitFrames.Count == implicitBaseIndex)
                {
                    _pendingKeyValueImplicitBaseIndex = implicitBaseIndex;
                    _pendingKeyValuePrefixLength = 0;
                    _pendingKeyValueCommonPrefixLength = 0;
                    _pendingKeyValueOpenIndex = 0;
                    _pendingKeyValueOpenEmitPropertyName = false;
                    _pendingKeyValueLeafEmitted = true;
                    _pendingKeyValueClosingsCompleted = true;
                    _pendingKeyValueLeafSegment = firstSegment;
                    _pendingKeyValueHasLeafSegment = true;
                    _pendingOperation = PendingOperationKind.KeyValueEntry;

                    var leadingTrivia = ExtractPendingTrivia();
                    SetPendingEvent(new TomlParseEvent(
                        TomlParseEventKind.PropertyName,
                        span: firstSegment.Span,
                        propertyName: _decodeScalars ? firstSegment.Value : null,
                        stringValue: null,
                        data: TomlParseEventData.PackPropertyName(firstSegment.TokenKind, firstSegment.Hash)),
                        leadingTrivia: leadingTrivia);
                    return;
                }

                _pendingKeyValueImplicitBaseIndex = implicitBaseIndex;
                _pendingKeyValuePrefixLength = 0;
                _pendingKeyValueCommonPrefixLength = 0;
                _pendingKeyValueOpenIndex = 0;
                _pendingKeyValueOpenEmitPropertyName = true;
                _pendingKeyValueLeafEmitted = false;
                _pendingKeyValueClosingsCompleted = false;
                _pendingKeyValueLeafSegment = firstSegment;
                _pendingKeyValueHasLeafSegment = true;
                _pendingOperation = PendingOperationKind.KeyValueEntry;
                return;
            }

            _pathSegments.Clear();
            _pathSegments.Add(firstSegment);
            while (_token.Kind == TokenKind.Dot)
            {
                Consume(TokenKind.Dot, LexerState.Key);
                ParseKeySegment(out var segment);
                _pathSegments.Add(segment);
            }

            if (_pathSegments.Count == 0)
            {
                throw CreateException(CurrentSpan(), "Invalid key/value entry.");
            }

            if (_token.Kind != TokenKind.Equal)
            {
                throw CreateException(CurrentSpan(), $"Expected `=` after key but was `{ToPrintable(_token)}`.");
            }

            var prefixLength = _pathSegments.Count - 1;
            var common = 0;
            var currentCount = _implicitFrames.Count - implicitBaseIndex;
            while (common < currentCount && common < prefixLength &&
                   _implicitFrames[implicitBaseIndex + common].Hash == _pathSegments[common].Hash)
            {
                common++;
            }

            // The dotted keys of an inline table only define tables inside its own value, where readers see every key.
            _dottedKeyFirstDefinitions = 0;
            if (_rejectTableRedefinitions && _containers.Count == 0)
            {
                DefineTablesFromDottedKey(prefixLength, common);
            }

            _pendingKeyValueImplicitBaseIndex = implicitBaseIndex;
            _pendingKeyValuePrefixLength = prefixLength;
            _pendingKeyValueCommonPrefixLength = common;
            _pendingKeyValueOpenIndex = common;
            _pendingKeyValueOpenEmitPropertyName = true;
            _pendingKeyValueLeafEmitted = false;
            _pendingKeyValueClosingsCompleted = false;
            _pendingOperation = PendingOperationKind.KeyValueEntry;
        }

        /// <summary>
        /// Records the table or the array of tables that the header in <see cref="_pathSegments"/> defines, and makes it
        /// the current table.
        /// </summary>
        /// <exception cref="TomlException">The header defines a table again, or changes the kind of an existing key.</exception>
        private void DefineTableFromHeader(bool isTableArray)
        {
            var definitions = _tableDefinitions ??= new Dictionary<TableDefinitionKey, TableDefinition>();
            var tableId = RootTableId;
            var last = _pathSegments.Count - 1;
            for (var i = 0; i < last; i++)
            {
                var parentKey = new TableDefinitionKey(tableId, _pathSegments[i].Hash);
                if (definitions.TryGetValue(parentKey, out var parent))
                {
                    // A header can add a sub-table to any table; an array of tables stands for its last element.
                    tableId = parent.TableId;
                }
                else
                {
                    tableId = ++_lastTableId;
                    definitions.Add(parentKey, new TableDefinition(TableDefinitionKind.ImplicitByHeader, tableId));
                    _headerFirstDefinitions |= GetFirstDefinitionBit(i);
                }
            }

            var key = new TableDefinitionKey(tableId, _pathSegments[last].Hash);
            if (!definitions.TryGetValue(key, out var existing))
            {
                tableId = ++_lastTableId;
                definitions.Add(key, new TableDefinition(isTableArray ? TableDefinitionKind.TableArray : TableDefinitionKind.Header, tableId));
                _headerFirstDefinitions |= GetFirstDefinitionBit(last);
            }
            else if (isTableArray)
            {
                if (existing.Kind != TableDefinitionKind.TableArray)
                {
                    throw CreateException(_pathSegments[last].Span, $"The key `{GetKeyPathText(last, fromRoot: true)}` is already defined as a table and cannot be defined as an array of tables.");
                }

                // Each header adds an element, which starts without any sub-table defined.
                tableId = ++_lastTableId;
                definitions[key] = new TableDefinition(TableDefinitionKind.TableArray, tableId);
            }
            else
            {
                switch (existing.Kind)
                {
                    case TableDefinitionKind.ImplicitByHeader:
                        tableId = existing.TableId;
                        definitions[key] = new TableDefinition(TableDefinitionKind.Header, tableId);
                        break;
                    case TableDefinitionKind.Header:
                        throw CreateException(_pathSegments[last].Span, $"The table `{GetKeyPathText(last, fromRoot: true)}` is already defined and cannot be defined again.");
                    case TableDefinitionKind.DottedKey:
                        throw CreateException(_pathSegments[last].Span, $"The table `{GetKeyPathText(last, fromRoot: true)}` is already defined by a dotted key and cannot be defined again by a table header.");
                    default:
                        throw CreateException(_pathSegments[last].Span, $"The key `{GetKeyPathText(last, fromRoot: true)}` is already defined as an array of tables and cannot be defined as a table.");
                }
            }

            _currentTableId = tableId;
        }

        /// <summary>
        /// Records the tables that the dotted key in <see cref="_pathSegments"/> defines in the current table.
        /// </summary>
        /// <param name="prefixLength">The number of segments before the last one: each of them names a table.</param>
        /// <param name="commonPrefixLength">The number of leading segments shared with the previous dotted key, already recorded.</param>
        /// <exception cref="TomlException">The dotted key extends a table defined by a header, or an array of tables.</exception>
        private void DefineTablesFromDottedKey(int prefixLength, int commonPrefixLength)
        {
            var definitions = _tableDefinitions ??= new Dictionary<TableDefinitionKey, TableDefinition>();
            if (_dottedKeyTableIds.Length < prefixLength)
            {
                Array.Resize(ref _dottedKeyTableIds, Math.Max(prefixLength, 8));
            }

            var tableId = commonPrefixLength == 0 ? _currentTableId : _dottedKeyTableIds[commonPrefixLength - 1];
            for (var i = commonPrefixLength; i < prefixLength; i++)
            {
                var key = new TableDefinitionKey(tableId, _pathSegments[i].Hash);
                if (definitions.TryGetValue(key, out var existing))
                {
                    switch (existing.Kind)
                    {
                        case TableDefinitionKind.Header:
                            throw CreateException(_pathSegments[i].Span, $"The table `{GetKeyPathText(i, fromRoot: false)}` is already defined by a table header and cannot be extended by a dotted key.");
                        case TableDefinitionKind.TableArray:
                            throw CreateException(_pathSegments[i].Span, $"The key `{GetKeyPathText(i, fromRoot: false)}` is already defined as an array of tables and cannot be extended by a dotted key.");
                        case TableDefinitionKind.ImplicitByHeader:
                            // The dotted key defines the table: a later header can no longer do it.
                            definitions[key] = new TableDefinition(TableDefinitionKind.DottedKey, existing.TableId);
                            break;
                    }

                    tableId = existing.TableId;
                }
                else
                {
                    tableId = ++_lastTableId;
                    definitions.Add(key, new TableDefinition(TableDefinitionKind.DottedKey, tableId));
                    _dottedKeyFirstDefinitions |= GetFirstDefinitionBit(i);
                }

                _dottedKeyTableIds[i] = tableId;
            }
        }

        /// <summary>
        /// Gets the source text of the key path that ends at a segment of <see cref="_pathSegments"/>, for an error message.
        /// </summary>
        /// <param name="lastSegmentIndex">The index of the last segment to include.</param>
        /// <param name="fromRoot">
        /// <c>true</c> when the segments are a header, which names its table from the root; <c>false</c> when they are a
        /// dotted key, relative to the table of the current header.
        /// </param>
        private string GetKeyPathText(int lastSegmentIndex, bool fromRoot)
        {
            var builder = new System.Text.StringBuilder();
            if (!fromRoot)
            {
                foreach (var frame in _explicitFrames)
                {
                    if (frame.Name is { } name)
                    {
                        builder.Append(_lexer.GetString(name.Span.Offset, name.Span.Length)).Append('.');
                    }
                }
            }

            for (var i = 0; i <= lastSegmentIndex; i++)
            {
                if (i > 0)
                {
                    builder.Append('.');
                }

                var span = _pathSegments[i].Span;
                builder.Append(_lexer.GetString(span.Offset, span.Length));
            }

            return builder.ToString();
        }

        /// <summary>
        /// Gets the bit of a path segment in <see cref="_headerFirstDefinitions"/> and <see cref="_dottedKeyFirstDefinitions"/>.
        /// </summary>
        private static ulong GetFirstDefinitionBit(int segmentIndex) => segmentIndex < 64 ? 1UL << segmentIndex : 0;

        private static void BuildExplicitTargetFrames(List<KeySegment> path, bool isTableArray, List<ExplicitFrame> currentFrames, List<ExplicitFrame> frames, ulong firstDefinitions)
        {
            var explicitIndex = 0;
            var reuse = true;

            for (var i = 0; i < path.Count - 1; i++)
            {
                var segment = path[i];
                if (reuse && TryConsumeCurrentFrame(currentFrames, ref explicitIndex, segment, frames))
                {
                    continue;
                }

                reuse = false;
                frames.Add(new ExplicitFrame(ExplicitFrameKind.Table, segment, (firstDefinitions & GetFirstDefinitionBit(i)) != 0));
            }

            var last = path[path.Count - 1];
            var isLastFirstDefinition = (firstDefinitions & GetFirstDefinitionBit(path.Count - 1)) != 0;
            if (isTableArray)
            {
                frames.Add(new ExplicitFrame(ExplicitFrameKind.Array, last, isLastFirstDefinition));
                frames.Add(new ExplicitFrame(ExplicitFrameKind.TableArrayElement, name: null, isFirstDefinition: false));
                return;
            }

            frames.Add(new ExplicitFrame(ExplicitFrameKind.Table, last, isLastFirstDefinition));
        }

        private static bool TryConsumeCurrentFrame(List<ExplicitFrame> currentFrames, ref int explicitIndex, KeySegment segment, List<ExplicitFrame> targetFrames)
        {
            if (explicitIndex >= currentFrames.Count)
            {
                return false;
            }

            var current = currentFrames[explicitIndex];
            if (current.Kind == ExplicitFrameKind.Table && current.Name is { } tableName && tableName.Hash == segment.Hash)
            {
                targetFrames.Add(current);
                explicitIndex++;
                return true;
            }

            if (current.Kind == ExplicitFrameKind.Array && current.Name is { } arrayName && arrayName.Hash == segment.Hash)
            {
                var elementIndex = explicitIndex + 1;
                if (elementIndex < currentFrames.Count && currentFrames[elementIndex].Kind == ExplicitFrameKind.TableArrayElement)
                {
                    targetFrames.Add(current);
                    targetFrames.Add(currentFrames[elementIndex]);
                    explicitIndex += 2;
                    return true;
                }
            }

            return false;
        }

        private int GetExplicitCommonPrefixLength(List<ExplicitFrame> targetFrames, bool isTableArray)
        {
            var max = Math.Min(_explicitFrames.Count, targetFrames.Count);
            var common = 0;
            while (common < max && FramesEqual(_explicitFrames[common], targetFrames[common]))
            {
                common++;
            }

            if (isTableArray && targetFrames.Count >= 2)
            {
                if (common == targetFrames.Count && targetFrames[targetFrames.Count - 1].Kind == ExplicitFrameKind.TableArrayElement)
                {
                    common = targetFrames.Count - 1;
                }
                else if (common >= targetFrames.Count - 1 && FramesEqualSequence(_explicitFrames, targetFrames, targetFrames.Count - 1))
                {
                    common = targetFrames.Count - 1;
                }
            }

            return common;
        }

        private static bool FramesEqual(ExplicitFrame left, ExplicitFrame right)
        {
            if (left.Kind != right.Kind)
            {
                return false;
            }

            if (left.Kind == ExplicitFrameKind.TableArrayElement)
            {
                return true;
            }

            if (left.Name is not { } leftName || right.Name is not { } rightName)
            {
                return false;
            }

            return leftName.Hash == rightName.Hash;
        }

        private static bool FramesEqualSequence(List<ExplicitFrame> current, List<ExplicitFrame> target, int length)
        {
            if (current.Count < length || target.Count < length)
            {
                return false;
            }

            for (var i = 0; i < length; i++)
            {
                if (!FramesEqual(current[i], target[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private void ProduceValueEvent(TextPosition spanStart, LexerState nextStateAfterScalar)
        {
            if (_token.Kind == TokenKind.OpenBracket)
            {
                var span = new TomlSourceSpan(_lexer.SourcePath,
                    new TomlTextPosition(spanStart.Offset, spanStart.Line, spanStart.Column),
                    new TomlTextPosition(_token.End.Offset, _token.End.Line, _token.End.Column));
                SetPendingEvent(new TomlParseEvent(TomlParseEventKind.StartArray, span: span, propertyName: null, stringValue: null, data: 0));
                Consume(TokenKind.OpenBracket, LexerState.Value);
                _containers.Add(new ContainerFrame(ContainerKind.Array, inlineImplicitBase: 0));
                return;
            }

            if (_token.Kind == TokenKind.OpenBrace)
            {
                var span = new TomlSourceSpan(_lexer.SourcePath,
                    new TomlTextPosition(spanStart.Offset, spanStart.Line, spanStart.Column),
                    new TomlTextPosition(_token.End.Offset, _token.End.Line, _token.End.Column));
                SetPendingEvent(new TomlParseEvent(TomlParseEventKind.StartTable, span: span, propertyName: null, stringValue: null, data: 0));
                Consume(TokenKind.OpenBrace, LexerState.Key);
                _containers.Add(new ContainerFrame(ContainerKind.InlineTable, inlineImplicitBase: _implicitFrames.Count));
                return;
            }

            var eventSpan = new TomlSourceSpan(_lexer.SourcePath,
                new TomlTextPosition(spanStart.Offset, spanStart.Line, spanStart.Column),
                new TomlTextPosition(_token.End.Offset, _token.End.Line, _token.End.Column));

            if (_token.Kind.IsString())
            {
                var tokenKind = _token.Kind;
                var text = _token.StringValue;
                var parseEvent = new TomlParseEvent(TomlParseEventKind.String, span: eventSpan, propertyName: null, stringValue: text, data: (ulong)tokenKind);
                Consume(tokenKind, nextStateAfterScalar);
                var trailingTrivia = ExtractPendingTrivia();
                SetPendingEvent(parseEvent, trailingTrivia: trailingTrivia);
                return;
            }

            if (_token.Kind.IsInteger())
            {
                var tokenKind = _token.Kind;
                var parseEvent = new TomlParseEvent(TomlParseEventKind.Integer, span: eventSpan, propertyName: null, stringValue: null, data: _token.Data);
                Consume(tokenKind, nextStateAfterScalar);
                var trailingTrivia = ExtractPendingTrivia();
                SetPendingEvent(parseEvent, trailingTrivia: trailingTrivia);
                return;
            }

            if (_token.Kind.IsFloat())
            {
                var tokenKind = _token.Kind;
                var parseEvent = new TomlParseEvent(TomlParseEventKind.Float, span: eventSpan, propertyName: null, stringValue: null, data: _token.Data);
                Consume(tokenKind, nextStateAfterScalar);
                var trailingTrivia = ExtractPendingTrivia();
                SetPendingEvent(parseEvent, trailingTrivia: trailingTrivia);
                return;
            }

            if (_token.Kind == TokenKind.True || _token.Kind == TokenKind.False)
            {
                var tokenKind = _token.Kind;
                var parseEvent = new TomlParseEvent(TomlParseEventKind.Boolean, span: eventSpan, propertyName: null, stringValue: null, data: _token.Data);
                Consume(tokenKind, nextStateAfterScalar);
                var trailingTrivia = ExtractPendingTrivia();
                SetPendingEvent(parseEvent, trailingTrivia: trailingTrivia);
                return;
            }

            if (_token.Kind.IsDateTime())
            {
                var tokenKind = _token.Kind;
                var literal = _token.StringValue ?? _lexer.GetString(_token.Start.Offset, _token.End.Offset - _token.Start.Offset + 1) ?? string.Empty;
                var parseEvent = new TomlParseEvent(TomlParseEventKind.DateTime, span: eventSpan, propertyName: null, stringValue: literal, data: 0);
                Consume(tokenKind, nextStateAfterScalar);
                var trailingTrivia = ExtractPendingTrivia();
                SetPendingEvent(parseEvent, trailingTrivia: trailingTrivia);
                return;
            }

            throw CreateException(CurrentSpan(), $"Unexpected token `{ToPrintable(_token)}` while parsing a value.");
        }

        private void ParseKeyPath(List<KeySegment> segments, out TomlSourceSpan leafSpan)
        {
            leafSpan = ParseKeySegment(out var firstSegment);
            segments.Add(firstSegment);
            while (_token.Kind == TokenKind.Dot)
            {
                Consume(TokenKind.Dot, LexerState.Key);
                leafSpan = ParseKeySegment(out var segment);
                segments.Add(segment);
            }
        }

        private TomlSourceSpan ParseKeySegment(out KeySegment segment)
        {
            if (_token.Kind == TokenKind.BasicKey)
            {
                var span = CurrentSpan();
                var hash = _token.Data;
                var text = _decodeScalars ? _lexer.GetString(_token.Start.Offset, _token.End.Offset - _token.Start.Offset + 1) : null;
                Consume(TokenKind.BasicKey, LexerState.Key);
                segment = new KeySegment(TokenKind.BasicKey, span, hash, text);
                return span;
            }

            if (_token.Kind.IsString())
            {
                var span = CurrentSpan();
                var tokenKind = _token.Kind;
                var hash = ComputeKeySegmentHash(tokenKind, _token.Start, _token.End);
                var text = _decodeScalars ? (_token.StringValue ?? string.Empty) : null;
                Consume(_token.Kind, LexerState.Key);
                segment = new KeySegment(tokenKind, span, hash, text);
                return span;
            }

            throw CreateException(CurrentSpan(), $"Unexpected token `{ToPrintable(_token)}` while parsing a key.");
        }

        private ulong ComputeKeySegmentHash(TokenKind tokenKind, TextPosition start, TextPosition end)
        {
            var startOffset = start.Offset;
            var endExclusive = end.Offset + 1;

            if (tokenKind == TokenKind.BasicKey)
            {
                return HashRaw(_lexer.GetSpanUnchecked(startOffset, endExclusive - startOffset));
            }

            if (tokenKind == TokenKind.StringLiteral)
            {
                // Skip the surrounding apostrophes.
                return HashRaw(_lexer.GetSpanUnchecked(startOffset + 1, end.Offset - (startOffset + 1)));
            }

            if (tokenKind == TokenKind.String)
            {
                // Skip the surrounding quotation marks and decode escapes.
                return HashBasicString(_lexer.GetSpanUnchecked(startOffset + 1, end.Offset - (startOffset + 1)));
            }

            throw CreateException(CurrentSpan(), $"Unexpected key token kind `{tokenKind}`.");
        }

        private static bool TryReadNextCodePoint(ReadOnlySpan<char> span, ref int position, out int codePoint)
        {
            if ((uint)position >= (uint)span.Length)
            {
                codePoint = 0;
                return false;
            }

            ref var start = ref MemoryMarshal.GetReference(span);
            var c1 = Unsafe.Add(ref start, position++);

            // Fast surrogate checks (avoid char.IsHighSurrogate/IsLowSurrogate)
            if (((uint)c1 & 0xFC00u) == 0xD800u)
            {
                // High surrogate; requires a following low surrogate.
                if ((uint)position < (uint)span.Length)
                {
                    var c2 = Unsafe.Add(ref start, position++);
                    if (((uint)c2 & 0xFC00u) == 0xDC00u)
                    {
                        codePoint = char.ConvertToUtf32(c1, c2);
                        return true;
                    }

                    // Invalid pair; keep consuming and return U+FFFD.
                    codePoint = 0xFFFD;
                    return true;
                }

                // Unexpected EOF after a high surrogate.
                position = span.Length;
                codePoint = 0xFFFD;
                return true;
            }

            // Lone low surrogate is invalid.
            if (((uint)c1 & 0xFC00u) == 0xDC00u)
            {
                codePoint = 0xFFFD;
                return true;
            }

            codePoint = c1;
            return true;
        }

        private static ulong HashRaw(ReadOnlySpan<char> span)
        {
            var hash = 14695981039346656037UL;
            var position = 0;
            while (TryReadNextCodePoint(span, ref position, out var codePoint))
            {
                hash = HashAdd(hash, codePoint);
            }

            return hash;
        }

        private ulong HashBasicString(ReadOnlySpan<char> span)
        {
            var hash = 14695981039346656037UL;
            var position = 0;
            while (TryReadNextCodePoint(span, ref position, out var codePoint))
            {
                if (codePoint != '\\')
                {
                    hash = HashAdd(hash, codePoint);
                    continue;
                }

                if ((uint)position >= (uint)span.Length)
                {
                    throw CreateException(CurrentSpan(), "Invalid escape sequence in key.");
                }

                var escapeCode = span[position++];
                hash = HashAdd(hash, DecodeEscape(span, ref position, escapeCode));
            }

            return hash;
        }

        private int DecodeEscape(ReadOnlySpan<char> span, ref int position, int escapeCode)
        {
            switch (escapeCode)
            {
                case '"': return '"';
                case '\\': return '\\';
                case 'b': return '\b';
                case 'e': return 0x1B;
                case 'f': return '\f';
                case 'n': return '\n';
                case 'r': return '\r';
                case 't': return '\t';
                case 'x':
                    return ReadHex(span, ref position, digits: 2);
                case 'u':
                    return ReadHex(span, ref position, digits: 4);
                case 'U':
                    return ReadHex(span, ref position, digits: 8);
                default:
                    throw CreateException(CurrentSpan(), $"Unexpected escape character `{(char)escapeCode}` in key.");
            }
        }

        private int ReadHex(ReadOnlySpan<char> span, ref int position, int digits)
        {
            var value = 0;
            for (var i = 0; i < digits; i++)
            {
                if ((uint)position >= (uint)span.Length)
                {
                    throw CreateException(CurrentSpan(), "Incomplete hexadecimal escape sequence in key.");
                }

                var c = span[position++];
                var digit = c switch
                {
                    >= '0' and <= '9' => c - '0',
                    >= 'a' and <= 'f' => 10 + (c - 'a'),
                    >= 'A' and <= 'F' => 10 + (c - 'A'),
                    _ => -1,
                };

                if (digit < 0)
                {
                    throw CreateException(CurrentSpan(), $"Invalid hex digit `{(char)c}` in key escape sequence.");
                }

                value = (value << 4) | digit;
            }

            return value;
        }

        private static ulong HashAdd(ulong hash, int codePoint)
        {
            hash ^= unchecked((uint)codePoint);
            return hash * 1099511628211UL;
        }

        private TomlException CreateException(TomlSourceSpan span, string message) => new TomlException(span, message);

        private TomlSourceSpan CurrentSpan()
            => new TomlSourceSpan(_lexer.SourcePath,
                new TomlTextPosition(_token.Start.Offset, _token.Start.Line, _token.Start.Column),
                new TomlTextPosition(_token.End.Offset, _token.End.Line, _token.End.Column));

        private string ToPrintable(SyntaxTokenValue token)
        {
            var span = new TomlSourceSpan(_lexer.SourcePath,
                new TomlTextPosition(token.Start.Offset, token.Start.Line, token.Start.Column),
                new TomlTextPosition(token.End.Offset, token.End.Line, token.End.Column));
            return _lexer.GetString(span.Offset, span.Length).ToPrintableString() ?? token.Kind.ToString();
        }

        private void RecordDiagnostics(TomlException exception)
        {
            if (_diagnostics is null)
            {
                return;
            }

            if (exception.Diagnostics.Count > 0)
            {
                _diagnostics.AddRange(exception.Diagnostics);
                return;
            }

            if (exception.Span is { } span)
            {
                _diagnostics.Error(new SourceSpan(span.SourceName, new TextPosition(span.Start.Offset, span.Start.Line, span.Start.Column), new TextPosition(span.End.Offset, span.End.Line, span.End.Column)), exception.Message);
            }
        }

        private enum PendingOperationKind
        {
            None = 0,
            DocumentStart = 1,
            KeyValueEntry = 2,
            TableHeaderTransition = 3,
            DocumentEnd = 4,
        }

        private enum DocumentEndStage
        {
            Containers = 0,
            ImplicitFrames = 1,
            ExplicitFrames = 2,
            RootTable = 3,
            Document = 4,
        }

        private enum DocumentState
        {
            NotStarted = 0,
            Statement = 1,
            ExpectValue = 2,
            AfterValue = 3,
            Terminating = 4,
            Ended = 5,
        }

        private enum ContainerKind
        {
            Array = 0,
            InlineTable = 1,
        }

        private enum ArrayState
        {
            ExpectValueOrEnd = 0,
            AfterValue = 1,
        }

        private enum InlineTableState
        {
            ExpectKeyOrEnd = 0,
            ExpectValue = 1,
            AfterValue = 2,
        }

        private readonly struct KeySegment
        {
            public KeySegment(TokenKind tokenKind, TomlSourceSpan span, ulong hash, string? value)
            {
                TokenKind = tokenKind;
                Span = span;
                Hash = hash;
                Value = value;
            }

            public TokenKind TokenKind { get; }

            public TomlSourceSpan Span { get; }

            public ulong Hash { get; }

            public string? Value { get; }
        }

        private struct ContainerFrame
        {
            public ContainerFrame(ContainerKind kind, int inlineImplicitBase)
            {
                Kind = kind;
                InlineImplicitBase = inlineImplicitBase;
                ArrayState = ArrayState.ExpectValueOrEnd;
                InlineTableState = InlineTableState.ExpectKeyOrEnd;
            }

            public ContainerKind Kind { get; }

            public int InlineImplicitBase { get; }

            public ArrayState ArrayState { get; set; }

            public InlineTableState InlineTableState { get; set; }
        }

        private enum ExplicitFrameKind
        {
            Table = 0,
            Array = 1,
            TableArrayElement = 2,
        }

        private readonly struct ExplicitFrame
        {
            public ExplicitFrame(ExplicitFrameKind kind, KeySegment? name, bool isFirstDefinition)
            {
                Kind = kind;
                Name = name;
                IsFirstDefinition = isFirstDefinition;
            }

            public ExplicitFrameKind Kind { get; }

            public KeySegment? Name { get; }

            /// <summary>
            /// Gets whether no earlier header or dotted key defined the table or the array of tables of this frame.
            /// </summary>
            public bool IsFirstDefinition { get; }
        }

        private const int RootTableId = 0;

        private enum TableDefinitionKind
        {
            /// <summary>Created as the parent of a table named by a header, such as `a` by `[a.b]`: a header can still define it.</summary>
            ImplicitByHeader = 0,

            /// <summary>Defined by a `[table]` header.</summary>
            Header = 1,

            /// <summary>Defined by a dotted key: only the key/values under the same header can extend it.</summary>
            DottedKey = 2,

            /// <summary>Defined by `[[array]]` headers.</summary>
            TableArray = 3,
        }

        /// <summary>
        /// Identifies a key by the table that holds it and by the hash of its name, as the frames of the parser do.
        /// </summary>
        private readonly struct TableDefinitionKey : IEquatable<TableDefinitionKey>
        {
            private readonly int _parentTableId;
            private readonly ulong _nameHash;

            public TableDefinitionKey(int parentTableId, ulong nameHash)
            {
                _parentTableId = parentTableId;
                _nameHash = nameHash;
            }

            public bool Equals(TableDefinitionKey other) => _parentTableId == other._parentTableId && _nameHash == other._nameHash;

            public override bool Equals(object? obj) => obj is TableDefinitionKey other && Equals(other);

            public override int GetHashCode() => unchecked((_nameHash.GetHashCode() * 397) ^ _parentTableId);
        }

        private readonly struct TableDefinition
        {
            public TableDefinition(TableDefinitionKind kind, int tableId)
            {
                Kind = kind;
                TableId = tableId;
            }

            public TableDefinitionKind Kind { get; }

            /// <summary>Gets the identifier of the table, or of the last element of an array of tables.</summary>
            public int TableId { get; }
        }

        private sealed class PendingQueue
        {
            private TomlParseEvent[] _buffer;
            private int _head;
            private int _count;

            public PendingQueue()
            {
                _buffer = new TomlParseEvent[16];
                _head = 0;
                _count = 0;
            }

            public void Enqueue(TomlParseEvent value)
            {
                if (_count == _buffer.Length)
                {
                    Grow();
                }

                var index = (_head + _count) % _buffer.Length;
                _buffer[index] = value;
                _count++;
            }

            public bool TryDequeue(out TomlParseEvent value)
            {
                if (_count == 0)
                {
                    value = default;
                    return false;
                }

                value = _buffer[_head];
                _head = (_head + 1) % _buffer.Length;
                _count--;
                return true;
            }

            private void Grow()
            {
                var newBuffer = new TomlParseEvent[_buffer.Length * 2];
                for (var i = 0; i < _count; i++)
                {
                    newBuffer[i] = _buffer[(_head + i) % _buffer.Length];
                }

                _buffer = newBuffer;
                _head = 0;
            }
        }

        private readonly record struct TriviaAttachment(TomlSyntaxTriviaMetadata[]? Leading, TomlSyntaxTriviaMetadata[]? Trailing);

        private sealed class TriviaQueue
        {
            private TriviaAttachment[] _buffer;
            private int _head;
            private int _count;

            public TriviaQueue()
            {
                _buffer = new TriviaAttachment[16];
                _head = 0;
                _count = 0;
            }

            public void Enqueue(TriviaAttachment value)
            {
                if (_count == _buffer.Length)
                {
                    Grow();
                }

                var index = (_head + _count) % _buffer.Length;
                _buffer[index] = value;
                _count++;
            }

            public bool TryDequeue(out TriviaAttachment value)
            {
                if (_count == 0)
                {
                    value = default;
                    return false;
                }

                value = _buffer[_head];
                _head = (_head + 1) % _buffer.Length;
                _count--;
                return true;
            }

            private void Grow()
            {
                var newBuffer = new TriviaAttachment[_buffer.Length * 2];
                for (var i = 0; i < _count; i++)
                {
                    newBuffer[i] = _buffer[(_head + i) % _buffer.Length];
                }

                _buffer = newBuffer;
                _head = 0;
            }
        }
    }
}

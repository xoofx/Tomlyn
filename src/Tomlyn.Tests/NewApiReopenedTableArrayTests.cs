using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using NUnit.Framework;
using Tomlyn.Model;
using Tomlyn.Serialization;

namespace Tomlyn.Tests;

public sealed class ReopenedTableArrayItem
{
    public long N { get; set; }

    public ReopenedTableArrayMeta? Meta { get; set; }

    public List<ReopenedTableArrayMeta>? Parts { get; set; }
}

public sealed class ReopenedTableArrayMeta
{
    public long M { get; set; }

    public long K { get; set; }

    public ReopenedTableArrayMeta? Inner { get; set; }
}

public struct ReopenedTableArrayStructItem
{
    public long N { get; set; }

    public ReopenedTableArrayMeta? Meta { get; set; }
}

public sealed class ReopenedTableArrayOther
{
    public long N { get; set; }
}

public sealed class ReopenedTableArrayRequired
{
    [JsonRequired]
    public long Id { get; set; }

    public ReopenedTableArrayMeta? Meta { get; set; }
}

public sealed class ReopenedTableArrayDefaults
{
    public long N { get; set; }

    public List<ReopenedTableArrayItem> Items { get; set; } = new() { new ReopenedTableArrayItem { N = 9 } };

    public ReopenedTableArrayMeta Meta { get; set; } = new() { K = 9 };
}

public sealed class ReopenedTableArrayRoot
{
    public List<ReopenedTableArrayItem>? List { get; set; }

    public ReopenedTableArrayItem[]? Array { get; set; }

    public IEnumerable<ReopenedTableArrayItem>? Enumerable { get; set; }

    public IReadOnlyList<ReopenedTableArrayItem>? ReadOnlyList { get; set; }

    public Collection<ReopenedTableArrayItem>? Collection { get; set; }

    public LinkedList<ReopenedTableArrayItem>? Linked { get; set; }

    public HashSet<ReopenedTableArrayItem>? Set { get; set; }

    public ISet<ReopenedTableArrayItem>? SetInterface { get; set; }

    public ImmutableArray<ReopenedTableArrayItem> ImmutableArray { get; set; }

    public ImmutableArray<ReopenedTableArrayItem>? NullableImmutableArray { get; set; }

    public ImmutableList<ReopenedTableArrayItem>? ImmutableList { get; set; }

    public ImmutableHashSet<ReopenedTableArrayItem>? ImmutableSet { get; set; }

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public List<ReopenedTableArrayItem> GetterOnlyList { get; } = new();

    public List<ReopenedTableArrayStructItem>? StructList { get; set; }

    public ReopenedTableArrayStructItem[]? StructArray { get; set; }

    public Dictionary<string, List<ReopenedTableArrayItem>>? Map { get; set; }

    public ReopenedTableArrayItem? Single { get; set; }

    public List<ReopenedTableArrayItem> NotPopulated { get; } = new();

    public ReopenedTableArrayRequired? Required { get; set; }

    public ReopenedTableArrayDefaults? Defaults { get; set; }

    public List<long>? Numbers { get; set; }

    public TomlTableArray? Untyped { get; set; }

    public ReopenedTableArrayOther? Other { get; set; }
}

public sealed class ReopenedTableArrayConstructorRoot
{
    [JsonConstructor]
    public ReopenedTableArrayConstructorRoot(
        List<ReopenedTableArrayItem>? list = null,
        ReopenedTableArrayItem[]? array = null,
        ImmutableArray<ReopenedTableArrayItem>? immutableArray = null)
    {
        List = list;
        Array = array;
        ImmutableArray = immutableArray;
    }

    public List<ReopenedTableArrayItem>? List { get; }

    public ReopenedTableArrayItem[]? Array { get; }

    public ImmutableArray<ReopenedTableArrayItem>? ImmutableArray { get; }

    public ReopenedTableArrayItem[]? SetArray { get; set; }

    public ReopenedTableArrayOther? Other { get; set; }
}

public sealed record ReopenedTableArrayInitItem
{
    public long N { get; init; }

    public ReopenedTableArrayInitMeta? Meta { get; init; }

    public List<ReopenedTableArrayInitMeta>? Parts { get; init; }
}

public sealed record ReopenedTableArrayInitMeta
{
    public long M { get; init; }
}

public sealed record ReopenedTableArrayInitRequired
{
    [JsonRequired]
    public long Id { get; init; }

    public ReopenedTableArrayInitMeta? Meta { get; init; }
}

public sealed class ReopenedInitClass
{
    public long N { get; init; }

    public ReopenedTableArrayInitMeta? Meta { get; init; }
}

public sealed class ReopenedTransform
{
    private long _n;

    public long N { get => _n; init => _n = value + 1; }

    public ReopenedTableArrayInitMeta? Meta { get; init; }
}

public sealed record ReopenedPositional(long N)
{
    public ReopenedTableArrayInitMeta? Meta { get; init; }
}

public sealed class ReopenedInitializer
{
    public long N { get; init; } = System.Math.Abs(-1L);

    public ReopenedTableArrayInitMeta? Meta { get; init; }
}

public sealed record ReopenedTableArrayInitRoot
{
    public ReopenedInitClass? Plain { get; init; }

    public ReopenedTransform? Transform { get; init; }

    public ReopenedPositional? Positional { get; init; }

    public ReopenedInitializer? Initializer { get; init; }

    public List<ReopenedTableArrayInitItem>? List { get; init; }

    public ReopenedTableArrayInitItem? Single { get; init; }

    public ReopenedTableArrayInitRequired? Required { get; init; }

    public ReopenedTableArrayOther? Other { get; init; }
}

/// <summary>
/// A type with more than 64 members, which source-generated metadata tracks in an array and not in a bit mask.
/// </summary>
public sealed class ReopenedTableArrayLargeRoot
{
    public long P00 { get; set; }

    public long P01 { get; set; }

    public long P02 { get; set; }

    public long P03 { get; set; }

    public long P04 { get; set; }

    public long P05 { get; set; }

    public long P06 { get; set; }

    public long P07 { get; set; }

    public long P08 { get; set; }

    public long P09 { get; set; }

    public long P10 { get; set; }

    public long P11 { get; set; }

    public long P12 { get; set; }

    public long P13 { get; set; }

    public long P14 { get; set; }

    public long P15 { get; set; }

    public long P16 { get; set; }

    public long P17 { get; set; }

    public long P18 { get; set; }

    public long P19 { get; set; }

    public long P20 { get; set; }

    public long P21 { get; set; }

    public long P22 { get; set; }

    public long P23 { get; set; }

    public long P24 { get; set; }

    public long P25 { get; set; }

    public long P26 { get; set; }

    public long P27 { get; set; }

    public long P28 { get; set; }

    public long P29 { get; set; }

    public long P30 { get; set; }

    public long P31 { get; set; }

    public long P32 { get; set; }

    public long P33 { get; set; }

    public long P34 { get; set; }

    public long P35 { get; set; }

    public long P36 { get; set; }

    public long P37 { get; set; }

    public long P38 { get; set; }

    public long P39 { get; set; }

    public long P40 { get; set; }

    public long P41 { get; set; }

    public long P42 { get; set; }

    public long P43 { get; set; }

    public long P44 { get; set; }

    public long P45 { get; set; }

    public long P46 { get; set; }

    public long P47 { get; set; }

    public long P48 { get; set; }

    public long P49 { get; set; }

    public long P50 { get; set; }

    public long P51 { get; set; }

    public long P52 { get; set; }

    public long P53 { get; set; }

    public long P54 { get; set; }

    public long P55 { get; set; }

    public long P56 { get; set; }

    public long P57 { get; set; }

    public long P58 { get; set; }

    public long P59 { get; set; }

    public long P60 { get; set; }

    public long P61 { get; set; }

    public long P62 { get; set; }

    public long P63 { get; set; }

    public long P64 { get; set; }

    public List<ReopenedTableArrayItem>? Items { get; set; }

    public ReopenedTableArrayItem? Single { get; set; }

    public ReopenedTableArrayOther? Other { get; set; }
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[TomlSerializable(typeof(ReopenedTableArrayRoot))]
[TomlSerializable(typeof(ReopenedTableArrayConstructorRoot))]
[TomlSerializable(typeof(ReopenedTableArrayLargeRoot))]
[TomlSerializable(typeof(ReopenedTableArrayInitRoot))]
internal partial class TestReopenedTableArrayContext : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, PropertyNameCaseInsensitive = true)]
[TomlSerializable(typeof(ReopenedTableArrayRoot))]
[TomlSerializable(typeof(ReopenedTableArrayConstructorRoot))]
[TomlSerializable(typeof(ReopenedTableArrayLargeRoot))]
[TomlSerializable(typeof(ReopenedTableArrayInitRoot))]
internal partial class TestReopenedTableArrayIgnoreCaseContext : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DuplicateKeyHandling = TomlDuplicateKeyHandling.LastWins)]
[TomlSerializable(typeof(ReopenedTableArrayRoot))]
[TomlSerializable(typeof(ReopenedTableArrayConstructorRoot))]
[TomlSerializable(typeof(ReopenedTableArrayLargeRoot))]
[TomlSerializable(typeof(ReopenedTableArrayInitRoot))]
internal partial class TestReopenedTableArrayLastWinsContext : TomlSerializerContext
{
}

/// <summary>
/// An array of tables can be continued after another table (<c>[[a]]</c>, <c>[b]</c>, <c>[[a]]</c>), and a table header
/// can add a sub-table to its last element (<c>[a.meta]</c>). These tests check that typed collections keep every
/// element in both cases.
/// </summary>
public class NewApiReopenedTableArrayTests
{
    public enum Mode
    {
        Reflection,
        SourceGenerated,
        SourceGeneratedIgnoreCase,
    }

    private static readonly string[] SequenceKeys =
    [
        "list",
        "array",
        "enumerable",
        "read_only_list",
        "collection",
        "linked",
        "set",
        "set_interface",
        "immutable_array",
        "nullable_immutable_array",
        "immutable_list",
        "immutable_set",
        "getter_only_list",
        "struct_list",
        "struct_array",
    ];

    // Collections whose last element can be found again and written back.
    private static readonly string[] OrderedSequenceKeys =
    [
        "list",
        "array",
        "enumerable",
        "read_only_list",
        "collection",
        "immutable_array",
        "nullable_immutable_array",
        "immutable_list",
        "getter_only_list",
        "struct_list",
        "struct_array",
    ];

    private static readonly string[] UnorderedSequenceKeys = ["linked", "set", "set_interface", "immutable_set"];

    private static readonly string[] ConstructorKeys = ["list", "array", "immutable_array", "set_array"];

    private static IEnumerable<TestCaseData> SequenceCases() => Combine(SequenceKeys);

    private static IEnumerable<TestCaseData> OrderedSequenceCases() => Combine(OrderedSequenceKeys);

    private static IEnumerable<TestCaseData> UnorderedSequenceCases() => Combine(UnorderedSequenceKeys);

    private static IEnumerable<TestCaseData> ConstructorCases() => Combine(ConstructorKeys);

    private static IEnumerable<TestCaseData> Combine(string[] keys)
    {
        foreach (var mode in new[] { Mode.Reflection, Mode.SourceGenerated, Mode.SourceGeneratedIgnoreCase })
        {
            foreach (var key in keys)
            {
                yield return new TestCaseData(mode, key);
            }
        }
    }

    [TestCaseSource(nameof(SequenceCases))]
    public void Collection_KeepsElementsOfArrayOfTablesReopenedAfterAnotherTable(Mode mode, string key)
    {
        var toml = $"[[{key}]]\nn = 1\n\n[other]\nn = 2\n\n[[{key}]]\nn = 3\n\n[[{key}]]\nn = 4\n";

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(GetN(root, key), Is.EquivalentTo(new long[] { 1, 3, 4 }));
        Assert.That(root.Other!.N, Is.EqualTo(2));
    }

    [TestCaseSource(nameof(SequenceCases))]
    public void Collection_KeepsElementsOfArrayOfTablesReopenedSeveralTimes(Mode mode, string key)
    {
        var toml = $"[[{key}]]\nn = 1\n\n[other]\nn = 2\n\n[[{key}]]\nn = 3\n\n[single]\nn = 4\n\n[[{key}]]\nn = 5\n";

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(GetN(root, key), Is.EquivalentTo(new long[] { 1, 3, 5 }));
        Assert.That(root.Single!.N, Is.EqualTo(4));
    }

    [TestCaseSource(nameof(SequenceCases))]
    public void Collection_KeepsElementsOfReopenedArrayOfTablesWithLastWins(Mode mode, string key)
    {
        var toml = $"[[{key}]]\nn = 1\n\n[other]\nn = 2\n\n[[{key}]]\nn = 3\n";

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml, TomlDuplicateKeyHandling.LastWins);

        Assert.That(GetN(root, key), Is.EquivalentTo(new long[] { 1, 3 }));
    }

    [TestCaseSource(nameof(OrderedSequenceCases))]
    public void Collection_AddsSubtableToLastElementOfArrayOfTables(Mode mode, string key)
    {
        var toml = $"[[{key}]]\nn = 1\n\n[[{key}]]\nn = 2\n\n[other]\nn = 3\n\n[{key}.meta]\nm = 4\n";

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(GetN(root, key), Is.EqualTo(new long[] { 1, 2 }));
        Assert.That(GetMetaM(root, key), Is.EqualTo(new long?[] { null, 4 }));
    }

    [TestCaseSource(nameof(OrderedSequenceCases))]
    public void Collection_AddsSubtableThenContinuesArrayOfTables(Mode mode, string key)
    {
        var toml = $"[[{key}]]\nn = 1\n\n[other]\nn = 2\n\n[{key}.meta]\nm = 3\n\n[single]\nn = 4\n\n[[{key}]]\nn = 5\n";

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(GetN(root, key), Is.EqualTo(new long[] { 1, 5 }));
        Assert.That(GetMetaM(root, key), Is.EqualTo(new long?[] { 3, null }));
    }

    [TestCaseSource(nameof(UnorderedSequenceCases))]
    public void Collection_WithoutOrderCannotTakeSubtableOfLastElement(Mode mode, string key)
    {
        var toml = $"[[{key}]]\nn = 1\n\n[other]\nn = 2\n\n[{key}.meta]\nm = 3\n";

        var exception = Assert.Throws<TomlException>(() => Deserialize<ReopenedTableArrayRoot>(mode, toml));

        Assert.That(exception!.Message, Does.Contain("last element"));
    }

    [Test]
    public void TomlTableArrayMember_KeepsElementsOfArrayOfTablesReopenedAfterAnotherTable([Values] Mode mode)
    {
        const string toml = "[[untyped]]\nn = 1\n\n[other]\nn = 2\n\n[[untyped]]\nn = 3\n\n[single]\nn = 4\n\n[untyped.meta]\nm = 5\n";

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(root.Untyped!.Select(static table => table["n"]), Is.EqualTo(new object[] { 1L, 3L }));
        Assert.That(root.Untyped![0].ContainsKey("meta"), Is.False);
        Assert.That(((TomlTable)root.Untyped[1]["meta"])["m"], Is.EqualTo(5));
    }

    [Test]
    public void UntypedValueOfNestedDictionary_KeepsElementsOfArrayOfTablesReopenedAfterSiblingTable()
    {
        const string toml = "[[a.file]]\nn = 1\n\n[a.dir]\n\n[[a.file]]\nn = 3\n\n[a.file.meta]\nm = 7\n";

        var root = TomlSerializer.Deserialize<Dictionary<string, Dictionary<string, object>>>(toml)!;

        var file = (TomlTableArray)root["a"]["file"];
        Assert.That(file.Select(static table => table["n"]), Is.EqualTo(new object[] { 1L, 3L }));
        Assert.That(((TomlTable)file[1]["meta"])["m"], Is.EqualTo(7));
        Assert.That(root["a"]["dir"], Is.InstanceOf<TomlTable>());
    }

    [TestCaseSource(nameof(ConstructorCases))]
    public void ConstructorParameter_KeepsElementsOfArrayOfTablesReopenedAfterAnotherTable(Mode mode, string key)
    {
        var toml = $"[[{key}]]\nn = 1\n\n[other]\nn = 2\n\n[[{key}]]\nn = 3\n";

        var root = Deserialize<ReopenedTableArrayConstructorRoot>(mode, toml);

        Assert.That(GetN(root, key), Is.EqualTo(new long[] { 1, 3 }));
        Assert.That(root.Other!.N, Is.EqualTo(2));
    }

    [TestCaseSource(nameof(ConstructorCases))]
    public void ConstructorParameter_AddsSubtableToLastElementOfArrayOfTables(Mode mode, string key)
    {
        var toml = $"[[{key}]]\nn = 1\n\n[other]\nn = 2\n\n[{key}.meta]\nm = 3\n";

        var root = Deserialize<ReopenedTableArrayConstructorRoot>(mode, toml);

        Assert.That(GetN(root, key), Is.EqualTo(new long[] { 1 }));
        Assert.That(GetItems(root, key).Single().Meta!.M, Is.EqualTo(3));
    }

    [TestCase(Mode.Reflection)]
    [TestCase(Mode.SourceGenerated)]
    public void DictionaryOfLists_KeepsElementsOfArrayOfTablesReopenedAfterAnotherTable(Mode mode)
    {
        const string toml =
            """
            [[map.first]]
            n = 1

            [[map.second]]
            n = 2

            [[map.first]]
            n = 3

            [other]
            n = 4

            [[map.second]]
            n = 5

            [map.second.meta]
            m = 6
            """;

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(root.Map!["first"].Select(static item => item.N), Is.EqualTo(new long[] { 1, 3 }));
        Assert.That(root.Map["second"].Select(static item => item.N), Is.EqualTo(new long[] { 2, 5 }));
        Assert.That(root.Map["second"][1].Meta!.M, Is.EqualTo(6));
    }

    [TestCase(Mode.Reflection)]
    [TestCase(Mode.SourceGenerated)]
    public void NestedCollection_KeepsElementsReopenedInsideLastElement(Mode mode)
    {
        const string toml =
            """
            [[list]]
            n = 1

            [[list.parts]]
            m = 1

            [other]
            n = 2

            [[list.parts]]
            m = 3

            [list.parts.inner]
            m = 4
            """;

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        var item = root.List!.Single();
        Assert.That(item.N, Is.EqualTo(1));
        Assert.That(item.Parts!.Select(static part => part.M), Is.EqualTo(new long[] { 1, 3 }));
        Assert.That(item.Parts![1].Inner!.M, Is.EqualTo(4));
    }

    [TestCase(Mode.Reflection)]
    [TestCase(Mode.SourceGenerated)]
    public void NestedTable_KeepsMembersWhenReopenedThroughItsParent(Mode mode)
    {
        const string toml =
            """
            [single]
            n = 1

            [single.meta]
            m = 2

            [other]
            n = 3

            [single.meta.inner]
            m = 4
            """;

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(root.Single!.N, Is.EqualTo(1));
        Assert.That(root.Single.Meta!.M, Is.EqualTo(2));
        Assert.That(root.Single.Meta.Inner!.M, Is.EqualTo(4));
    }

    [TestCase(Mode.Reflection, TomlDuplicateKeyHandling.Error)]
    [TestCase(Mode.SourceGenerated, TomlDuplicateKeyHandling.Error)]
    [TestCase(Mode.SourceGeneratedIgnoreCase, TomlDuplicateKeyHandling.Error)]
    [TestCase(Mode.Reflection, TomlDuplicateKeyHandling.LastWins)]
    [TestCase(Mode.SourceGenerated, TomlDuplicateKeyHandling.LastWins)]
    public void TypeWithManyMembers_ContinuesReopenedTablesAndArraysOfTables(Mode mode, TomlDuplicateKeyHandling handling)
    {
        const string toml =
            """
            p00 = 1
            p64 = 2

            [[items]]
            n = 1

            [single]
            n = 2

            [other]
            n = 3

            [[items]]
            n = 4

            [single.meta]
            m = 5
            """;

        var root = Deserialize<ReopenedTableArrayLargeRoot>(mode, toml, handling);

        Assert.That(root.P00, Is.EqualTo(1));
        Assert.That(root.P64, Is.EqualTo(2));
        Assert.That(root.Items!.Select(static item => item.N), Is.EqualTo(new long[] { 1, 4 }));
        Assert.That(root.Single!.N, Is.EqualTo(2));
        Assert.That(root.Single.Meta!.M, Is.EqualTo(5));
    }

    [TestCase(Mode.Reflection)]
    [TestCase(Mode.SourceGenerated)]
    [TestCase(Mode.SourceGeneratedIgnoreCase)]
    public void TypeWithManyMembers_DuplicateKeyThrows(Mode mode)
    {
        var exception = Assert.Throws<TomlException>(() => Deserialize<ReopenedTableArrayLargeRoot>(mode, "p64 = 1\np64 = 2\n"));

        Assert.That(exception!.Message, Does.Contain("Duplicate key 'p64'"));
    }

    [TestCase(Mode.Reflection)]
    [TestCase(Mode.SourceGenerated)]
    public void NestedTable_KeepsMembersWhenReopenedByDottedKeys(Mode mode)
    {
        const string toml =
            """
            single.n = 1
            single.meta.m = 2
            other.n = 3
            single.meta.inner.m = 4
            """;

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(root.Single!.N, Is.EqualTo(1));
        Assert.That(root.Single.Meta!.M, Is.EqualTo(2));
        Assert.That(root.Single.Meta.Inner!.M, Is.EqualTo(4));
        Assert.That(root.Other!.N, Is.EqualTo(3));
    }

    [TestCase(Mode.Reflection)]
    [TestCase(Mode.SourceGenerated)]
    public void ReopenedTable_DoesNotAskAgainForItsRequiredMembers(Mode mode)
    {
        const string toml =
            """
            [required]
            id = 1

            [other]
            n = 2

            [required.meta]
            m = 3
            """;

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(root.Required!.Id, Is.EqualTo(1));
        Assert.That(root.Required.Meta!.M, Is.EqualTo(3));
    }

    [TestCase(Mode.Reflection)]
    [TestCase(Mode.SourceGenerated)]
    public void ReopenedTable_ReplacesTheDefaultValueOfAMemberDefinedForTheFirstTime(Mode mode)
    {
        // The members of 'defaults' are first defined after its table is reopened: they are read as in a table
        // that is not reopened, where a value replaces the one set by the initializer.
        const string toml =
            """
            [defaults]
            n = 1

            [other]
            n = 2

            [[defaults.items]]
            n = 3

            [defaults.meta]
            m = 4
            """;

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(root.Defaults!.N, Is.EqualTo(1));
        Assert.That(root.Defaults.Items.Select(static item => item.N), Is.EqualTo(new long[] { 3 }));
        Assert.That(root.Defaults.Meta.M, Is.EqualTo(4));
        Assert.That(root.Defaults.Meta.K, Is.EqualTo(0));
    }

    [TestCase(Mode.Reflection)]
    [TestCase(Mode.SourceGenerated)]
    public void MemberThatKeysDoNotSet_StaysUntouchedWhenItsArrayOfTablesIsReopened(Mode mode)
    {
        const string toml =
            """
            [[not_populated]]
            n = 1

            [other]
            n = 2

            [[not_populated]]
            n = 3

            [not_populated.meta]
            m = 4
            """;

        var root = Deserialize<ReopenedTableArrayRoot>(mode, toml);

        Assert.That(root.NotPopulated, Is.Empty);
        Assert.That(root.Other!.N, Is.EqualTo(2));
    }

    [Test]
    public void InitOnlyElement_KeepsMembersWhenSubtableIsAddedToLastElement([Values] Mode mode)
    {
        const string toml = "[[list]]\nn = 1\n\n[[list]]\nn = 2\n\n[other]\nn = 3\n\n[list.meta]\nm = 4\n";

        var root = Deserialize<ReopenedTableArrayInitRoot>(mode, toml);

        Assert.That(root.List!.Select(static item => item.N), Is.EqualTo(new long[] { 1, 2 }));
        Assert.That(root.List!.Select(static item => item.Meta?.M), Is.EqualTo(new long?[] { null, 4 }));
    }

    [Test]
    public void InitOnlyElement_KeepsElementsReopenedInsideLastElement([Values] Mode mode)
    {
        const string toml = "[[list]]\nn = 1\n\n[[list.parts]]\nm = 1\n\n[other]\nn = 2\n\n[[list.parts]]\nm = 3\n";

        var root = Deserialize<ReopenedTableArrayInitRoot>(mode, toml);

        var item = root.List!.Single();
        Assert.That(item.N, Is.EqualTo(1));
        Assert.That(item.Parts!.Select(static part => part.M), Is.EqualTo(new long[] { 1, 3 }));
    }

    [Test]
    public void InitOnlyTable_KeepsMembersWhenReopenedThroughItsParent([Values] Mode mode)
    {
        const string toml = "[single]\nn = 1\n\n[other]\nn = 2\n\n[single.meta]\nm = 3\n";

        var root = Deserialize<ReopenedTableArrayInitRoot>(mode, toml);

        Assert.That(root.Single!.N, Is.EqualTo(1));
        Assert.That(root.Single.Meta!.M, Is.EqualTo(3));
    }

    [Test]
    public void InitOnlyClass_KeepsMembersWhenReopened([Values] Mode mode)
    {
        const string toml = "[plain]\nn = 1\n[other]\nn = 2\n[plain.meta]\nm = 3\n";

        var root = Deserialize<ReopenedTableArrayInitRoot>(mode, toml);

        Assert.That(root.Plain!.N, Is.EqualTo(1));
        Assert.That(root.Plain.Meta!.M, Is.EqualTo(3));
    }

    [TestCase("transform")]
    [TestCase("positional")]
    [TestCase("initializer")]
    public void GeneratedInitOnlyTable_DoesNotReplayUserCodeOnReopen(string key)
    {
        var toml = $"[{key}]\nn = 1\n[other]\nn = 2\n[{key}.meta]\nm = 3\n";

        var error = Assert.Throws<TomlException>(() => Deserialize<ReopenedTableArrayInitRoot>(Mode.SourceGenerated, toml));

        Assert.That(error!.Message, Does.Contain("Cannot reopen"));
    }

    [Test]
    public void TransformingInitializer_StillRunsOnceWithoutReopening([Values] Mode mode)
    {
        const string toml = "[transform]\nn = 1\n[transform.meta]\nm = 3\n";

        var root = Deserialize<ReopenedTableArrayInitRoot>(mode, toml);

        Assert.That(root.Transform!.N, Is.EqualTo(2));
    }

    [Test]
    public void InitOnlyTable_DoesNotAskAgainForItsRequiredMembers([Values] Mode mode)
    {
        const string toml = "[required]\nid = 1\n\n[other]\nn = 2\n\n[required.meta]\nm = 3\n";

        var root = Deserialize<ReopenedTableArrayInitRoot>(mode, toml);

        Assert.That(root.Required!.Id, Is.EqualTo(1));
        Assert.That(root.Required.Meta!.M, Is.EqualTo(3));
    }

    [TestCase(Mode.Reflection, "single = { n = 1 }\n[single.meta]\nm = 2\n")]
    [TestCase(Mode.SourceGenerated, "single = { n = 1 }\n[single.meta]\nm = 2\n")]
    [TestCase(Mode.Reflection, "single = { n = 1 }\nsingle.meta.m = 2\n")]
    [TestCase(Mode.SourceGenerated, "single = { n = 1 }\nsingle.meta.m = 2\n")]
    [TestCase(Mode.Reflection, "map = { first = [{ n = 1 }] }\n[[map.first]]\nn = 2\n")]
    [TestCase(Mode.SourceGenerated, "map = { first = [{ n = 1 }] }\n[[map.first]]\nn = 2\n")]
    [TestCase(Mode.Reflection, "[map]\nfirst = [{ n = 1 }]\n[[map.first]]\nn = 2\n")]
    [TestCase(Mode.SourceGenerated, "[map]\nfirst = [{ n = 1 }]\n[[map.first]]\nn = 2\n")]
    [TestCase(Mode.Reflection, "list = [{ n = 1 }]\n[other]\nn = 2\n[[list]]\nn = 3\n")]
    [TestCase(Mode.SourceGenerated, "list = [{ n = 1 }]\n[other]\nn = 2\n[[list]]\nn = 3\n")]
    [TestCase(Mode.Reflection, "list = [{ n = 1 }]\n[list.meta]\nm = 2\n")]
    [TestCase(Mode.SourceGenerated, "list = [{ n = 1 }]\n[list.meta]\nm = 2\n")]
    [TestCase(Mode.Reflection, "numbers = [1]\nnumbers = [2]\n")]
    [TestCase(Mode.SourceGenerated, "numbers = [1]\nnumbers = [2]\n")]
    [TestCase(Mode.Reflection, "[[list]]\nn = 1\n[other]\nn = 2\n[list]\nn = 3\n")]
    [TestCase(Mode.SourceGenerated, "[[list]]\nn = 1\n[other]\nn = 2\n[list]\nn = 3\n")]
    public void ValueOfAKeyValue_CannotBeContinuedByAHeaderOrADottedKey(Mode mode, string toml)
    {
        Assert.Throws<TomlException>(() => Deserialize<ReopenedTableArrayRoot>(mode, toml));
    }

    private static T Deserialize<T>(Mode mode, string toml, TomlDuplicateKeyHandling handling = TomlDuplicateKeyHandling.Error)
    {
        if (mode == Mode.Reflection)
        {
            return TomlSerializer.Deserialize<T>(toml, new TomlSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                DuplicateKeyHandling = handling,
            })!;
        }

        TomlSerializerContext context = handling == TomlDuplicateKeyHandling.LastWins
            ? TestReopenedTableArrayLastWinsContext.Default
            : mode == Mode.SourceGeneratedIgnoreCase
                ? TestReopenedTableArrayIgnoreCaseContext.Default
                : TestReopenedTableArrayContext.Default;
        return (T)TomlSerializer.Deserialize(toml, typeof(T), context)!;
    }

    private static List<long> GetN(object root, string key)
    {
        if (root is ReopenedTableArrayRoot typedRoot)
        {
            switch (key)
            {
                case "struct_list":
                    return typedRoot.StructList!.Select(static item => item.N).ToList();
                case "struct_array":
                    return typedRoot.StructArray!.Select(static item => item.N).ToList();
            }
        }

        return GetItems(root, key).Select(static item => item.N).ToList();
    }

    private static List<long?> GetMetaM(ReopenedTableArrayRoot root, string key)
        => key switch
        {
            "struct_list" => root.StructList!.Select(static item => item.Meta?.M).ToList(),
            "struct_array" => root.StructArray!.Select(static item => item.Meta?.M).ToList(),
            _ => GetItems(root, key).Select(static item => item.Meta?.M).ToList(),
        };

    private static IEnumerable<ReopenedTableArrayItem> GetItems(object root, string key)
    {
        if (root is ReopenedTableArrayConstructorRoot constructorRoot)
        {
            return key switch
            {
                "list" => constructorRoot.List!,
                "array" => constructorRoot.Array!,
                "immutable_array" => constructorRoot.ImmutableArray!.Value,
                _ => constructorRoot.SetArray!,
            };
        }

        var typedRoot = (ReopenedTableArrayRoot)root;
        return key switch
        {
            "list" => typedRoot.List!,
            "array" => typedRoot.Array!,
            "enumerable" => typedRoot.Enumerable!,
            "read_only_list" => typedRoot.ReadOnlyList!,
            "collection" => typedRoot.Collection!,
            "linked" => typedRoot.Linked!,
            "set" => typedRoot.Set!,
            "set_interface" => typedRoot.SetInterface!,
            "immutable_array" => typedRoot.ImmutableArray,
            "nullable_immutable_array" => typedRoot.NullableImmutableArray!.Value,
            "immutable_list" => typedRoot.ImmutableList!,
            "immutable_set" => typedRoot.ImmutableSet!,
            _ => typedRoot.GetterOnlyList,
        };
    }
}

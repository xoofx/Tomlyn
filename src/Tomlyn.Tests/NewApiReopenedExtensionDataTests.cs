using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using NUnit.Framework;
using Tomlyn.Model;
using Tomlyn.Serialization;

namespace Tomlyn.Tests;

public sealed class ReopenedExtensionDataRoot
{
    public long Known { get; set; }

    public ReopenedExtensionDataRoot? Child { get; set; }

    [TomlExtensionData]
    public Dictionary<string, object>? Extra { get; set; }
}

public sealed class ReopenedExtensionDataTypedRoot
{
    public long Known { get; set; }

    [TomlExtensionData]
    public IDictionary<string, List<ReopenedTableArrayItem>> Extra { get; set; } = new Dictionary<string, List<ReopenedTableArrayItem>>();
}

public sealed class ReopenedExtensionDataConstructorRoot
{
    [JsonConstructor]
    public ReopenedExtensionDataConstructorRoot(long known = 0)
    {
        Known = known;
    }

    public long Known { get; }

    [TomlExtensionData]
    public Dictionary<string, object>? Extra { get; set; }
}

public sealed class ReopenedExtensionDataTomlTableRoot
{
    public long Known { get; set; }

    [TomlExtensionData]
    public TomlTable? Extra { get; set; }
}

public sealed class ReopenedExtensionDataDefaultsRoot
{
    [TomlExtensionData]
    public Dictionary<string, object> Extra { get; set; } = new() { ["file"] = "default", ["kept"] = "default" };
}

public sealed record ReopenedExtensionDataInitRoot
{
    public long Known { get; init; }

    public ReopenedExtensionDataInitRoot? Child { get; init; }

    [TomlExtensionData]
    public Dictionary<string, object>? Extra { get; init; }
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[TomlSerializable(typeof(ReopenedExtensionDataRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataTypedRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataConstructorRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataTomlTableRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataDefaultsRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataInitRoot))]
internal partial class TestReopenedExtensionDataContext : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, PropertyNameCaseInsensitive = true)]
[TomlSerializable(typeof(ReopenedExtensionDataRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataTypedRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataConstructorRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataTomlTableRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataDefaultsRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataInitRoot))]
internal partial class TestReopenedExtensionDataIgnoreCaseContext : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DuplicateKeyHandling = TomlDuplicateKeyHandling.LastWins)]
[TomlSerializable(typeof(ReopenedExtensionDataRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataTypedRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataConstructorRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataTomlTableRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataDefaultsRoot))]
[TomlSerializable(typeof(ReopenedExtensionDataInitRoot))]
internal partial class TestReopenedExtensionDataLastWinsContext : TomlSerializerContext
{
}

/// <summary>
/// The keys that no member maps go to the extension data of an object. These tests check that a table or an array of
/// tables kept there is continued, and not replaced, when a later header reopens it.
/// </summary>
public class NewApiReopenedExtensionDataTests
{
    public enum Mode
    {
        Reflection,
        SourceGenerated,
        SourceGeneratedIgnoreCase,
    }

    private const string ReopenedArrayOfTables =
        """
        known = 1

        [[file]]
        n = 1

        [[dir]]
        n = 2

        [[file]]
        n = 3

        [file.meta]
        m = 7
        """;

    private const string ReopenedTable =
        """
        known = 1

        [unknown.a]
        x = 1

        [other]
        y = 2

        [unknown.b]
        x = 3
        """;

    [Test]
    public void UntypedExtensionData_KeepsElementsOfArrayOfTablesReopenedAfterAnotherTable([Values] Mode mode)
    {
        var root = Deserialize<ReopenedExtensionDataRoot>(mode, ReopenedArrayOfTables);

        Assert.That(root.Known, Is.EqualTo(1));
        AssertReopenedArrayOfTables(root.Extra!);
    }

    [Test]
    public void UntypedExtensionData_KeepsTableReopenedThroughItsParent([Values] Mode mode)
    {
        var root = Deserialize<ReopenedExtensionDataRoot>(mode, ReopenedTable);

        AssertReopenedTable(root.Extra!);
    }

    [Test]
    public void UntypedExtensionData_KeepsReopenedTablesWithLastWins([Values] Mode mode)
    {
        var arrays = Deserialize<ReopenedExtensionDataRoot>(mode, ReopenedArrayOfTables, TomlDuplicateKeyHandling.LastWins);
        var tables = Deserialize<ReopenedExtensionDataRoot>(mode, ReopenedTable, TomlDuplicateKeyHandling.LastWins);

        AssertReopenedArrayOfTables(arrays.Extra!);
        AssertReopenedTable(tables.Extra!);
    }

    [Test]
    public void TypedExtensionData_KeepsElementsOfArrayOfTablesReopenedAfterAnotherTable([Values] Mode mode)
    {
        var root = Deserialize<ReopenedExtensionDataTypedRoot>(mode, ReopenedArrayOfTables);

        Assert.That(root.Known, Is.EqualTo(1));
        Assert.That(root.Extra["file"].Select(static item => item.N), Is.EqualTo(new long[] { 1, 3 }));
        Assert.That(root.Extra["file"][0].Meta, Is.Null);
        Assert.That(root.Extra["file"][1].Meta!.M, Is.EqualTo(7));
        Assert.That(root.Extra["dir"].Select(static item => item.N), Is.EqualTo(new long[] { 2 }));
    }

    [Test]
    public void TomlTableExtensionData_KeepsReopenedTablesAndArraysOfTables([Values] Mode mode)
    {
        var arrays = Deserialize<ReopenedExtensionDataTomlTableRoot>(mode, ReopenedArrayOfTables);
        var tables = Deserialize<ReopenedExtensionDataTomlTableRoot>(mode, ReopenedTable);

        Assert.That(arrays.Known, Is.EqualTo(1));
        Assert.That(GetN((TomlTableArray)arrays.Extra!["file"]), Is.EqualTo(new long[] { 1, 3 }));
        Assert.That(((TomlTable)tables.Extra!["unknown"]).Keys, Is.EquivalentTo(new[] { "a", "b" }));
    }

    [Test]
    public void ConstructorExtensionData_KeepsReopenedTablesAndArraysOfTables([Values] Mode mode)
    {
        var arrays = Deserialize<ReopenedExtensionDataConstructorRoot>(mode, ReopenedArrayOfTables);
        var tables = Deserialize<ReopenedExtensionDataConstructorRoot>(mode, ReopenedTable);

        Assert.That(arrays.Known, Is.EqualTo(1));
        AssertReopenedArrayOfTables(arrays.Extra!);
        AssertReopenedTable(tables.Extra!);
    }

    [Test]
    public void NestedExtensionData_KeepsReopenedTablesAndArraysOfTables([Values] Mode mode)
    {
        const string toml =
            """
            [child]
            known = 1

            [child.unknown.a]
            x = 1

            [[child.file]]
            n = 1

            [other]
            y = 2

            [child.unknown.b]
            x = 3

            [[child.file]]
            n = 3
            """;

        var root = Deserialize<ReopenedExtensionDataRoot>(mode, toml);

        Assert.That(root.Child!.Known, Is.EqualTo(1));
        var unknown = (TomlTable)root.Child.Extra!["unknown"];
        Assert.That(((TomlTable)unknown["a"])["x"], Is.EqualTo(1));
        Assert.That(((TomlTable)unknown["b"])["x"], Is.EqualTo(3));
        Assert.That(GetN((TomlTableArray)root.Child.Extra["file"]), Is.EqualTo(new long[] { 1, 3 }));
        Assert.That(root.Extra!.Keys, Is.EquivalentTo(new[] { "other" }));
    }

    [Test]
    public void InitOnlyExtensionData_KeepsElementsOfArrayOfTablesReopenedThroughItsParent([Values] Mode mode)
    {
        const string toml = "[child]\nknown = 1\n\n[[child.file]]\nn = 1\n\n[other]\ny = 2\n\n[[child.file]]\nn = 3\n";

        var root = Deserialize<ReopenedExtensionDataInitRoot>(mode, toml);

        Assert.That(root.Child!.Known, Is.EqualTo(1));
        Assert.That(GetN((TomlTableArray)root.Child.Extra!["file"]), Is.EqualTo(new long[] { 1, 3 }));
    }

    [Test]
    public void ExtensionData_ReplacesAnEntryItAlreadyHadWhenAHeaderDefinesItForTheFirstTime([Values] Mode mode)
    {
        var root = Deserialize<ReopenedExtensionDataDefaultsRoot>(mode, "[[file]]\nn = 1\n\n[other]\n\n[[file]]\nn = 3\n");

        Assert.That(GetN((TomlTableArray)root.Extra["file"]), Is.EqualTo(new long[] { 1, 3 }));
        Assert.That(root.Extra["kept"], Is.EqualTo("default"));
    }

    [Test]
    public void ExtensionData_DuplicateKeyThrows(
        [Values] Mode mode,
        [Values("u = 1\nu = 2\n", "u = 1\n\n[u]\nx = 1\n", "u = [{ n = 1 }]\n\n[[u]]\nn = 2\n", "u.a = 1\nu.a = 2\n")] string toml)
    {
        var exception = Assert.Throws<TomlException>(() => Deserialize<ReopenedExtensionDataRoot>(mode, toml));
        var constructorException = Assert.Throws<TomlException>(() => Deserialize<ReopenedExtensionDataConstructorRoot>(mode, toml));

        Assert.That(exception!.Message, Does.Contain("Duplicate key"));
        Assert.That(constructorException!.Message, Does.Contain("Duplicate key"));
    }

    [Test]
    public void ExtensionData_DuplicateKeyKeepsTheLastValueWithLastWins([Values] Mode mode)
    {
        var root = Deserialize<ReopenedExtensionDataRoot>(mode, "u = 1\nu = 2\n", TomlDuplicateKeyHandling.LastWins);

        Assert.That(root.Extra!["u"], Is.EqualTo(2));
    }

    private static void AssertReopenedArrayOfTables(Dictionary<string, object> extra)
    {
        var file = (TomlTableArray)extra["file"];
        Assert.That(GetN(file), Is.EqualTo(new long[] { 1, 3 }));
        Assert.That(file[0].ContainsKey("meta"), Is.False);
        Assert.That(((TomlTable)file[1]["meta"])["m"], Is.EqualTo(7));
        Assert.That(GetN((TomlTableArray)extra["dir"]), Is.EqualTo(new long[] { 2 }));
    }

    private static void AssertReopenedTable(Dictionary<string, object> extra)
    {
        var unknown = (TomlTable)extra["unknown"];
        Assert.That(((TomlTable)unknown["a"])["x"], Is.EqualTo(1));
        Assert.That(((TomlTable)unknown["b"])["x"], Is.EqualTo(3));
        Assert.That(((TomlTable)extra["other"])["y"], Is.EqualTo(2));
    }

    private static List<long> GetN(TomlTableArray tables) => tables.Select(static table => (long)table["n"]).ToList();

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
            ? TestReopenedExtensionDataLastWinsContext.Default
            : mode == Mode.SourceGeneratedIgnoreCase
                ? TestReopenedExtensionDataIgnoreCaseContext.Default
                : TestReopenedExtensionDataContext.Default;
        return (T)TomlSerializer.Deserialize(toml, typeof(T), context)!;
    }
}

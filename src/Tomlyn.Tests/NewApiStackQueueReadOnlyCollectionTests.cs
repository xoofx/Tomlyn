using System.Collections.Generic;
using System.Collections.ObjectModel;
using NUnit.Framework;
using Tomlyn.Serialization;

namespace Tomlyn.Tests;

public sealed class NewApiStackQueueReadOnlyCollectionTests
{
    private const string Values = "Stack = [3, 2, 1]\nQueue = [1, 2, 3]\nReadOnly = [1, 2, 3]\n";

    private const string ReopenedTables = """
        [[Stack]]
        Value = 1
        [[Queue]]
        Value = 1
        [[ReadOnly]]
        Value = 1
        [Other]
        [[Stack]]
        Value = 2
        [[Queue]]
        Value = 2
        [[ReadOnly]]
        Value = 2
        """;

    [TestCase(false)]
    [TestCase(true)]
    public void Serialize_WritesElementsAsArrays(bool sourceGenerated)
    {
        var model = new ScalarCollections
        {
            Stack = new Stack<int>(new[] { 1, 2, 3 }),
            Queue = new Queue<int>(new[] { 1, 2, 3 }),
            ReadOnly = new List<int> { 1, 2, 3 }.AsReadOnly(),
        };

        var toml = sourceGenerated
            ? TomlSerializer.Serialize(model, StackQueueTomlContext.Default.ScalarCollections)
            : TomlSerializer.Serialize(model);

        Assert.That(toml, Is.EqualTo(Values));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Deserialize_ReadsArraysInEnumerationOrder(bool sourceGenerated)
    {
        var model = sourceGenerated
            ? TomlSerializer.Deserialize(Values, StackQueueTomlContext.Default.ScalarCollections)!
            : TomlSerializer.Deserialize<ScalarCollections>(Values)!;

        Assert.Multiple(() =>
        {
            Assert.That(model.Stack, Is.EqualTo(new[] { 3, 2, 1 }));
            Assert.That(model.Queue, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(model.ReadOnly, Is.EqualTo(new[] { 1, 2, 3 }));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Deserialize_AppendsReopenedArraysOfTables(bool sourceGenerated)
    {
        var model = sourceGenerated
            ? TomlSerializer.Deserialize(ReopenedTables, StackQueueTomlContext.Default.TableCollections)!
            : TomlSerializer.Deserialize<TableCollections>(ReopenedTables)!;

        Assert.Multiple(() =>
        {
            Assert.That(model.Stack!.ToArray(), Has.Length.EqualTo(2));
            Assert.That(model.Stack!.Peek().Value, Is.EqualTo(1));
            Assert.That(model.Queue!.Peek().Value, Is.EqualTo(1));
            Assert.That(model.Queue!, Has.Count.EqualTo(2));
            Assert.That(model.ReadOnly!, Has.Count.EqualTo(2));
            Assert.That(model.ReadOnly![1].Value, Is.EqualTo(2));
        });
    }
}

public sealed class ScalarCollections
{
    public Stack<int>? Stack { get; set; }

    public Queue<int>? Queue { get; set; }

    public ReadOnlyCollection<int>? ReadOnly { get; set; }
}

public sealed class CollectionItem
{
    public int Value { get; set; }
}

public sealed class TableCollections
{
    public Stack<CollectionItem>? Stack { get; set; }

    public Queue<CollectionItem>? Queue { get; set; }

    public ReadOnlyCollection<CollectionItem>? ReadOnly { get; set; }

    public Dictionary<string, int>? Other { get; set; }
}

[TomlSerializable(typeof(ScalarCollections))]
[TomlSerializable(typeof(TableCollections))]
internal partial class StackQueueTomlContext : TomlSerializerContext
{
}

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using NUnit.Framework;
using Tomlyn.Serialization;

namespace Tomlyn.Tests;

public sealed class NewApiStackQueueReadOnlyCollectionTests
{
    private const string Values = "Stack = [1, 2, 3]\nQueue = [1, 2, 3]\nReadOnly = [1, 2, 3]\n";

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
    public void Deserialize_PushesAndEnqueuesInDocumentOrder(bool sourceGenerated)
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
    public void Deserialize_AcceptsPreviouslyWrittenEmptyContainers(bool generated)
    {
        const string input = "[Queue]\nCount = 0\nCapacity = 8\n[Stack]\nCount = 0\n[ReadOnly]\nCount = 0\n";
        var value = ReadScalars(input, generated);

        Assert.That(value.Queue, Is.Empty);
        Assert.That(value.Stack, Is.Empty);
        Assert.That(value.ReadOnly, Is.Empty);
    }

    [TestCase("[Stack]\nCount = 1")]
    [TestCase("[Queue]\nCount = 0\nItem = 1")]
    [TestCase("[Queue]\nCount = 0\nCapacity = -1")]
    [TestCase("[Queue]\nCount = 0\nCount = 0")]
    public void Deserialize_RejectsLossyOrMalformedLegacyTables(string input)
    {
        Assert.Throws<TomlException>(() => ReadScalars(input, false));
        Assert.Throws<TomlException>(() => ReadScalars(input, true));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void EmptyArrays_RoundTripAsArrays(bool generated)
    {
        const string input = "Stack = []\nQueue = []\nReadOnly = []\n";
        var value = ReadScalars(input, generated);

        var output = generated
            ? TomlSerializer.Serialize(value, StackQueueTomlContext.Default.ScalarCollections)
            : TomlSerializer.Serialize(value);

        Assert.That(output, Is.EqualTo(input));
    }

    private static ScalarCollections ReadScalars(string input, bool generated)
        => generated
            ? TomlSerializer.Deserialize(input, StackQueueTomlContext.Default.ScalarCollections)!
            : TomlSerializer.Deserialize<ScalarCollections>(input)!;

    [TestCase(false)]
    [TestCase(true)]
    public void Populate_AppendsToExistingMutableInstances(bool generated)
    {
        const string input = "Stack = [1, 2]\nQueue = [1, 2]";
        var value = generated
            ? TomlSerializer.Deserialize(input, StackQueueTomlContext.Default.PopulatedCollections)!
            : TomlSerializer.Deserialize<PopulatedCollections>(input)!;

        Assert.That(value.Stack, Is.EqualTo(new[] { 2, 1, 0 }));
        Assert.That(value.Queue, Is.EqualTo(new[] { 0, 1, 2 }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Populate_CannotMutateGetOnlyReadOnlyCollection(bool generated)
    {
        const string input = "ReadOnly = [1]";
        Assert.Throws<TomlException>(() => _ = generated
            ? TomlSerializer.Deserialize(input, StackQueueTomlContext.Default.PopulatedCollections)
            : TomlSerializer.Deserialize<PopulatedCollections>(input));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Deserialize_CannotReplaceQueueTailWithUpdatedValueType(bool generated)
    {
        const string input = "[[Structs]]\nValue = 1\n[Other]\n[Structs.Child]\nValue = 2";
        var error = Assert.Throws<TomlException>(() => _ = generated
            ? TomlSerializer.Deserialize(input, StackQueueTomlContext.Default.TableCollections)
            : TomlSerializer.Deserialize<TableCollections>(input));

        Assert.That(error!.Message, Does.Contain("last element of a queue"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Deserialize_ContinuesTheLastTableAfterOtherHeaders(bool generated)
    {
        var input = ReopenedTables + "\n[Stack.Child]\nValue = 3\n[Queue.Child]\nValue = 4\n[ReadOnly.Child]\nValue = 5";
        var model = generated
            ? TomlSerializer.Deserialize(input, StackQueueTomlContext.Default.TableCollections)!
            : TomlSerializer.Deserialize<TableCollections>(input)!;

        Assert.That(model.Stack!.Peek().Child!.Value, Is.EqualTo(3));
        Assert.That(model.Queue!.ToArray()[1].Child!.Value, Is.EqualTo(4));
        Assert.That(model.ReadOnly![1].Child!.Value, Is.EqualTo(5));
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
            Assert.That(model.Stack!.Peek().Value, Is.EqualTo(2));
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

public sealed class PopulatedCollections
{
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Stack<int> Stack { get; } = new(new[] { 0 });

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Queue<int> Queue { get; } = new(new[] { 0 });

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public ReadOnlyCollection<int> ReadOnly { get; } = new List<int>().AsReadOnly();
}

public sealed class CollectionItem
{
    public int Value { get; set; }

    public CollectionItem? Child { get; set; }
}

public struct ValueItem
{
    public int Value { get; set; }

    public CollectionItem? Child { get; set; }
}

public sealed class TableCollections
{
    public Queue<ValueItem>? Structs { get; set; }

    public Stack<CollectionItem>? Stack { get; set; }

    public Queue<CollectionItem>? Queue { get; set; }

    public ReadOnlyCollection<CollectionItem>? ReadOnly { get; set; }

    public Dictionary<string, int>? Other { get; set; }
}

[TomlSerializable(typeof(PopulatedCollections))]
[TomlSerializable(typeof(ScalarCollections))]
[TomlSerializable(typeof(TableCollections))]
internal partial class StackQueueTomlContext : TomlSerializerContext
{
}

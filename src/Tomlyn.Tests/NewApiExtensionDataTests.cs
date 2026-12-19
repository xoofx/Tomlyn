using System.Collections.Generic;
using System.Text.Json.Serialization;
using NUnit.Framework;
using Tomlyn.Model;
using Tomlyn.Serialization;

namespace Tomlyn.Tests;

public sealed class NewApiExtensionDataTests
{
    private sealed class ExtensionDataModel
    {
        public int Known { get; set; }

        [JsonExtensionData]
        public Dictionary<string, object?> Extra { get; set; } = new();
    }

    private sealed class NullableExtensionDataModel
    {
        public int Known { get; set; }

        [JsonExtensionData]
        public Dictionary<string, object?>? Extra { get; set; }
    }

    private sealed class TomlTableExtensionDataModel
    {
        public int Known { get; set; }

        [TomlExtensionData]
        public TomlTable? Extra { get; set; }
    }

    private sealed class ConstructorExtensionDataModel
    {
        [JsonConstructor]
        public ConstructorExtensionDataModel(int known)
        {
            Known = known;
        }

        public int Known { get; }

        [JsonExtensionData]
        public Dictionary<string, long>? Extra { get; set; }
    }

    [Test]
    public void Deserialize_StoresUnknownKeys_IntoTomlTableExtensionData()
    {
        var model = TomlSerializer.Deserialize<TomlTableExtensionDataModel>("Known = 1\nUnknown = \"x\"\n\n[Table]\nA = 2\n")!;

        Assert.That(model.Known, Is.EqualTo(1));
        Assert.That(model.Extra!["Unknown"], Is.EqualTo("x"));
        Assert.That(((TomlTable)model.Extra["Table"])["A"], Is.EqualTo(2));
    }

    [Test]
    public void Serialize_WritesTomlTableExtensionData()
    {
        var model = new TomlTableExtensionDataModel
        {
            Known = 1,
            Extra = new TomlTable { ["Unknown"] = "x" },
        };

        var toml = TomlSerializer.Serialize(model);

        Assert.That(toml, Is.EqualTo("Known = 1\nUnknown = \"x\"\n"));
    }

    [Test]
    public void Deserialize_StoresUnknownKeys_IntoExtensionDataOfTypeWithConstructor()
    {
        var model = TomlSerializer.Deserialize<ConstructorExtensionDataModel>("Known = 1\nFirst = 2\nSecond = 3\n")!;

        Assert.That(model.Known, Is.EqualTo(1));
        Assert.That(model.Extra, Is.EqualTo(new Dictionary<string, long> { ["First"] = 2, ["Second"] = 3 }));
    }

    [Test]
    public void Deserialize_StoresUnknownKeys_IntoExtensionData()
    {
        var model = TomlSerializer.Deserialize<ExtensionDataModel>("Known = 1\nUnknown = \"x\"\n");
        Assert.That(model, Is.Not.Null);
        Assert.That(model!.Known, Is.EqualTo(1));
        Assert.That(model.Extra.ContainsKey("Unknown"), Is.True);
        Assert.That(model.Extra["Unknown"], Is.EqualTo("x"));
    }

    [Test]
    public void Serialize_MergesExtensionData_IntoSurroundingTable()
    {
        var model = new ExtensionDataModel
        {
            Known = 1,
            Extra = new Dictionary<string, object?> { ["Unknown"] = "x" },
        };

        var toml = TomlSerializer.Serialize(model);
        Assert.That(toml, Does.Contain("Known"));
        Assert.That(toml, Does.Contain("Unknown"));
    }

    [Test]
    public void Serialize_ThrowsOnExtensionDataKeyConflict()
    {
        var model = new ExtensionDataModel
        {
            Known = 1,
            Extra = new Dictionary<string, object?> { ["Known"] = 2 },
        };

        Assert.Throws<TomlException>(() => TomlSerializer.Serialize(model));
    }

    [Test]
    public void Deserialize_InitializesNullExtensionDataDictionary_WhenSettable()
    {
        var model = TomlSerializer.Deserialize<NullableExtensionDataModel>("Known = 1\nUnknown = 2\n");
        Assert.That(model, Is.Not.Null);
        Assert.That(model!.Extra, Is.Not.Null);
        Assert.That(model.Extra!.ContainsKey("Unknown"), Is.True);
        Assert.That(model.Extra["Unknown"], Is.EqualTo(2L));
    }
}


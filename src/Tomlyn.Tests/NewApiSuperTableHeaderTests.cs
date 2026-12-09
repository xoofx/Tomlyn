using System.Collections.Generic;
using NUnit.Framework;
using Tomlyn.Model;
using Tomlyn.Serialization;
using Tomlyn.Syntax;

namespace Tomlyn.Tests;

public sealed class SuperTableRootConfig
{
    public Dictionary<string, SuperTableProviderConfig> Providers { get; set; } = new();
}

public sealed class SuperTableProviderConfig
{
    public string? ApiKey { get; set; }

    public Dictionary<string, SuperTableModelRequestConfig> ModelRequest { get; set; } = new();
}

public sealed class SuperTableModelRequestConfig
{
    public Dictionary<string, object>? ExtraBody { get; set; }
}

[TomlSourceGenerationOptions(
    PropertyNamingPolicy = System.Text.Json.Serialization.JsonKnownNamingPolicy.SnakeCaseLower,
    BlankLineBeforeTableHeaders = true)]
[TomlSerializable(typeof(SuperTableRootConfig))]
internal partial class TestSuperTableHeaderContext : TomlSerializerContext
{
}

public class NewApiSuperTableHeaderTests
{
    [Test]
    public void DeeplyNestedTable_WithQuotedDottedKey_OmitsEmptySuperTableHeaders()
    {
        var root = new TomlTable
        {
            ["providers"] = new TomlTable
            {
                ["neuralwatt"] = new TomlTable
                {
                    ["model_request"] = new TomlTable
                    {
                        ["kimi-k3.1-pro"] = new TomlTable
                        {
                            ["extra_body"] = new TomlTable
                            {
                                ["thinking"] = true,
                            },
                        },
                    },
                },
            },
        };

        var toml = TomlSerializer.Serialize(root);

        Assert.That(toml, Is.EqualTo(
            "[providers.neuralwatt.model_request.\"kimi-k3.1-pro\".extra_body]\n" +
            "thinking = true\n"));

        var roundtrip = TomlSerializer.Deserialize<TomlTable>(toml)!;
        var extraBody = (TomlTable)((TomlTable)((TomlTable)((TomlTable)roundtrip["providers"])["neuralwatt"])["model_request"])["kimi-k3.1-pro"];
        Assert.That(((TomlTable)extraBody["extra_body"])["thinking"], Is.EqualTo(true));
    }

    [Test]
    public void DeeplyNestedTable_WithIntermediateDirectKey_EmitsOnlyPopulatedAndLeafHeaders()
    {
        var root = new TomlTable
        {
            ["providers"] = new TomlTable
            {
                ["neuralwatt"] = new TomlTable
                {
                    ["api_key"] = "secret",
                    ["model_request"] = new TomlTable
                    {
                        ["kimi-k3.1-pro"] = new TomlTable
                        {
                            ["extra_body"] = new TomlTable
                            {
                                ["thinking"] = true,
                            },
                        },
                    },
                },
            },
        };

        var options = new TomlSerializerOptions { BlankLineBeforeTableHeaders = true };
        var toml = TomlSerializer.Serialize(root, options);

        Assert.That(toml, Is.EqualTo(
            "[providers.neuralwatt]\n" +
            "api_key = \"secret\"\n" +
            "\n" +
            "[providers.neuralwatt.model_request.\"kimi-k3.1-pro\".extra_body]\n" +
            "thinking = true\n"));
    }

    [Test]
    public void PocoAndSourceGenerated_DeeplyNestedDictionary_OmitsEmptySuperTableHeaders()
    {
        var config = new SuperTableRootConfig
        {
            Providers =
            {
                ["neuralwatt"] = new SuperTableProviderConfig
                {
                    ModelRequest =
                    {
                        ["kimi-k3.1-pro"] = new SuperTableModelRequestConfig
                        {
                            ExtraBody = new Dictionary<string, object>
                            {
                                ["thinking"] = true,
                            },
                        },
                    },
                },
            },
        };

        var reflectionOptions = new TomlSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower,
            BlankLineBeforeTableHeaders = true,
        };

        const string expected =
            "[providers.neuralwatt.model_request.\"kimi-k3.1-pro\".extra_body]\n" +
            "thinking = true\n";

        var reflectionToml = TomlSerializer.Serialize(config, reflectionOptions);
        var generatedToml = TomlSerializer.Serialize(config, TestSuperTableHeaderContext.Default.SuperTableRootConfig);

        Assert.That(reflectionToml, Is.EqualTo(expected));
        Assert.That(generatedToml, Is.EqualTo(expected));

        var roundtrip = TomlSerializer.Deserialize(generatedToml, TestSuperTableHeaderContext.Default.SuperTableRootConfig)!;
        Assert.That(roundtrip.Providers["neuralwatt"].ModelRequest["kimi-k3.1-pro"].ExtraBody!["thinking"], Is.EqualTo(true));
    }

    [Test]
    public void SiblingSubTables_UnderEmptySuperTable_OmitsSuperTableHeader()
    {
        var root = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["b"] = new TomlTable { ["x"] = 1L },
                ["c"] = new TomlTable { ["y"] = 2L },
            },
        };

        var toml = TomlSerializer.Serialize(root);

        Assert.That(toml, Is.EqualTo(
            "[a.b]\n" +
            "x = 1\n" +
            "[a.c]\n" +
            "y = 2\n"));

        var roundtrip = TomlSerializer.Deserialize<TomlTable>(toml)!;
        var a = (TomlTable)roundtrip["a"];
        Assert.That(((TomlTable)a["b"])["x"], Is.EqualTo(1L));
        Assert.That(((TomlTable)a["c"])["y"], Is.EqualTo(2L));
    }

    [Test]
    public void EmptyLeafTable_AndNestedEmptyLeafTable_ArePreserved()
    {
        var root = new TomlTable
        {
            ["leaf"] = new TomlTable(),
            ["a"] = new TomlTable
            {
                ["b"] = new TomlTable
                {
                    ["c"] = new TomlTable(),
                },
            },
        };

        var toml = TomlSerializer.Serialize(root);

        Assert.That(toml, Is.EqualTo(
            "[leaf]\n" +
            "[a.b.c]\n"));

        var roundtrip = TomlSerializer.Deserialize<TomlTable>(toml)!;
        Assert.That(roundtrip["leaf"], Is.InstanceOf<TomlTable>());
        Assert.That(((TomlTable)roundtrip["leaf"]).Count, Is.EqualTo(0));
        var c = (TomlTable)((TomlTable)((TomlTable)roundtrip["a"])["b"])["c"];
        Assert.That(c.Count, Is.EqualTo(0));
    }

    [Test]
    public void TableWithOnlyEmptyHeaderTableArray_PreservesLeafTableHeader()
    {
        // Header-style TomlTableArray emits nothing when empty; the containing table header
        // must still be emitted so the table itself does not disappear from the document.
        var root = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["items"] = new TomlTableArray(),
            },
            ["outer"] = new TomlTable
            {
                ["inner"] = new TomlTable
                {
                    ["items"] = new TomlTableArray(),
                },
            },
        };

        var toml = TomlSerializer.Serialize(root);

        Assert.That(toml, Is.EqualTo(
            "[a]\n" +
            "[outer.inner]\n"));

        var roundtrip = TomlSerializer.Deserialize<TomlTable>(toml)!;
        Assert.That(roundtrip["a"], Is.InstanceOf<TomlTable>());
        Assert.That(((TomlTable)roundtrip["outer"])["inner"], Is.InstanceOf<TomlTable>());
    }

    [Test]
    public void SuperTableWithEmptyTableArrayAndChildTable_OmitsSuperTableHeader()
    {
        var root = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["items"] = new TomlTableArray(),
                ["b"] = new TomlTable { ["x"] = 1L },
            },
        };

        var toml = TomlSerializer.Serialize(root);

        Assert.That(toml, Is.EqualTo(
            "[a.b]\n" +
            "x = 1\n"));
    }

    [Test]
    public void SuperTableWithNonEmptyTableArray_OmitsSuperTableHeader()
    {
        var root = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["b"] = new TomlTable
                {
                    ["items"] = new TomlTableArray
                    {
                        new TomlTable { ["name"] = "first" },
                        new TomlTable { ["name"] = "second" },
                    },
                },
            },
        };

        var toml = TomlSerializer.Serialize(root);

        Assert.That(toml, Is.EqualTo(
            "[[a.b.items]]\n" +
            "name = \"first\"\n" +
            "\n" +
            "[[a.b.items]]\n" +
            "name = \"second\"\n"));

        var roundtrip = TomlSerializer.Deserialize<TomlTable>(toml)!;
        var items = (TomlTableArray)((TomlTable)((TomlTable)roundtrip["a"])["b"])["items"];
        Assert.That(items.Count, Is.EqualTo(2));
        Assert.That(items[0]["name"], Is.EqualTo("first"));
        Assert.That(items[1]["name"], Is.EqualTo("second"));
    }

    [Test]
    public void TableArrayElementHeader_IsNeverOmitted_EvenWithOnlySubTablesOrEmpty()
    {
        var root = new TomlTable
        {
            ["items"] = new TomlTableArray
            {
                new TomlTable
                {
                    ["meta"] = new TomlTable
                    {
                        ["author"] = new TomlTable
                        {
                            ["name"] = "Alice",
                        },
                    },
                },
                new TomlTable(),
                new TomlTable
                {
                    ["meta"] = new TomlTable
                    {
                        ["author"] = new TomlTable
                        {
                            ["name"] = "Bob",
                        },
                    },
                },
            },
        };

        var toml = TomlSerializer.Serialize(root);

        Assert.That(toml, Is.EqualTo(
            "[[items]]\n" +
            "[items.meta.author]\n" +
            "name = \"Alice\"\n" +
            "\n" +
            "[[items]]\n" +
            "\n" +
            "[[items]]\n" +
            "[items.meta.author]\n" +
            "name = \"Bob\"\n"));

        var roundtrip = TomlSerializer.Deserialize<TomlTable>(toml)!;
        var items = (TomlTableArray)roundtrip["items"];
        Assert.That(items.Count, Is.EqualTo(3));
        Assert.That(((TomlTable)((TomlTable)items[0]["meta"])["author"])["name"], Is.EqualTo("Alice"));
        Assert.That(items[1].Count, Is.EqualTo(0));
        Assert.That(((TomlTable)((TomlTable)items[2]["meta"])["author"])["name"], Is.EqualTo("Bob"));
    }

    [Test]
    public void TableArrayElementHeader_WithOnlyNestedTableArray_IsNeverOmitted()
    {
        var root = new TomlTable
        {
            ["items"] = new TomlTableArray
            {
                new TomlTable
                {
                    ["sub"] = new TomlTableArray
                    {
                        new TomlTable { ["k"] = 1L },
                    },
                },
            },
        };

        var toml = TomlSerializer.Serialize(root);

        Assert.That(toml, Is.EqualTo(
            "[[items]]\n" +
            "[[items.sub]]\n" +
            "k = 1\n"));

        var roundtrip = TomlSerializer.Deserialize<TomlTable>(toml)!;
        var items = (TomlTableArray)roundtrip["items"];
        Assert.That(items.Count, Is.EqualTo(1));
        var sub = (TomlTableArray)items[0]["sub"];
        Assert.That(sub.Count, Is.EqualTo(1));
        Assert.That(sub[0]["k"], Is.EqualTo(1L));
    }

    [Test]
    public void TableWithInlineTableChild_KeepsHeader()
    {
        var root = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["b"] = new TomlTable
                {
                    ["inline"] = new TomlTable(inline: true) { ["x"] = 1L },
                    ["empty_inline"] = new TomlTable(inline: true),
                    ["child"] = new TomlTable { ["y"] = 2L },
                },
            },
        };

        var toml = TomlSerializer.Serialize(root);

        Assert.That(toml, Is.EqualTo(
            "[a.b]\n" +
            "inline = {x = 1}\n" +
            "empty_inline = {}\n" +
            "[a.b.child]\n" +
            "y = 2\n"));
    }

    [Test]
    public void InlineTablePolicy_WhenSmall_KeepsParentHeaderWhenChildIsInlined()
    {
        // Parent `a` is not inlineable because it contains a TomlTableArray,
        // while `small` is inlineable under WhenSmall -> `a` has a direct key-value pair and must emit `[a]`.
        var root = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["small"] = new TomlTable { ["x"] = 1L },
                ["items"] = new TomlTableArray
                {
                    new TomlTable { ["name"] = "one" },
                },
            },
        };

        var options = new TomlSerializerOptions { InlineTablePolicy = TomlInlineTablePolicy.WhenSmall };
        var toml = TomlSerializer.Serialize(root, options);

        Assert.That(toml, Is.EqualTo(
            "[a]\n" +
            "small = {x = 1}\n" +
            "[[a.items]]\n" +
            "name = \"one\"\n"));
    }

    [Test]
    public void InlineArrayOfTables_KeepsHeaderWhenInlineable_OmitsWhenFallingBackToHeaders()
    {
        var inlineableRoot = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["items"] = new TomlTableArray
                {
                    new TomlTable { ["name"] = "one" },
                },
            },
            ["b"] = new TomlTable
            {
                ["empty_items"] = new TomlTableArray(),
            },
        };

        var options = new TomlSerializerOptions { TableArrayStyle = TomlTableArrayStyle.InlineArrayOfTables };
        var inlineableToml = TomlSerializer.Serialize(inlineableRoot, options);

        Assert.That(inlineableToml, Is.EqualTo(
            "[a]\n" +
            "items = [{name = \"one\"}]\n" +
            "[b]\n" +
            "empty_items = []\n"));

        // Non-inlineable table array (contains a nested TomlTableArray) falls back to [[a.items]], so [a] is omitted.
        var fallbackRoot = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["items"] = new TomlTableArray
                {
                    new TomlTable
                    {
                        ["nested"] = new TomlTableArray
                        {
                            new TomlTable { ["k"] = 1L },
                        },
                    },
                },
            },
        };

        var fallbackToml = TomlSerializer.Serialize(fallbackRoot, options);

        Assert.That(fallbackToml, Is.EqualTo(
            "[[a.items]]\n" +
            "nested = [{k = 1}]\n"));
    }

    [Test]
    public void DottedKeyExpand_AndSpecialQuotedKeys_OmitIntermediateSuperTables()
    {
        var dict = new Dictionary<string, object>
        {
            ["a.b.c.d"] = 42L,
        };

        var expandedToml = TomlSerializer.Serialize(dict, new TomlSerializerOptions
        {
            DottedKeyHandling = TomlDottedKeyHandling.Expand,
        });

        Assert.That(expandedToml, Is.EqualTo(
            "[a.b.c]\n" +
            "d = 42\n"));

        var specialKeys = new TomlTable
        {
            ["a.b"] = new TomlTable
            {
                [""] = new TomlTable
                {
                    ["with space"] = new TomlTable
                    {
                        ["leaf"] = new TomlTable
                        {
                            ["v"] = "ok",
                        },
                    },
                },
            },
        };

        var specialToml = TomlSerializer.Serialize(specialKeys);

        Assert.That(specialToml, Is.EqualTo(
            "[\"a.b\".\"\".\"with space\".leaf]\n" +
            "v = \"ok\"\n"));

        var roundtrip = TomlSerializer.Deserialize<TomlTable>(specialToml)!;
        var leaf = (TomlTable)((TomlTable)((TomlTable)((TomlTable)roundtrip["a.b"])[""])["with space"])["leaf"];
        Assert.That(leaf["v"], Is.EqualTo("ok"));
    }

    [Test]
    public void BlankLineBeforeTableHeaders_WithSkippedSuperTables_HasNoLeadingOrDoubleBlankLines()
    {
        var options = new TomlSerializerOptions { BlankLineBeforeTableHeaders = true };

        var tablesOnly = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["b"] = new TomlTable
                {
                    ["c"] = new TomlTable { ["x"] = 1L },
                },
            },
            ["d"] = new TomlTable
            {
                ["e"] = new TomlTable { ["y"] = 2L },
            },
        };

        Assert.That(TomlSerializer.Serialize(tablesOnly, options), Is.EqualTo(
            "[a.b.c]\n" +
            "x = 1\n" +
            "\n" +
            "[d.e]\n" +
            "y = 2\n"));

        var withRootScalar = new TomlTable
        {
            ["title"] = "app",
            ["a"] = new TomlTable
            {
                ["b"] = new TomlTable
                {
                    ["items"] = new TomlTableArray
                    {
                        new TomlTable { ["k"] = 1L },
                        new TomlTable { ["k"] = 2L },
                    },
                },
            },
        };

        Assert.That(TomlSerializer.Serialize(withRootScalar, options), Is.EqualTo(
            "title = \"app\"\n" +
            "\n" +
            "[[a.b.items]]\n" +
            "k = 1\n" +
            "\n" +
            "[[a.b.items]]\n" +
            "k = 2\n"));

        var tableArrayOnly = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["items"] = new TomlTableArray
                {
                    new TomlTable { ["k"] = 1L },
                    new TomlTable { ["k"] = 2L },
                },
            },
        };

        Assert.That(TomlSerializer.Serialize(tableArrayOnly, options), Is.EqualTo(
            "[[a.items]]\n" +
            "k = 1\n" +
            "\n" +
            "[[a.items]]\n" +
            "k = 2\n"));
    }

    [Test]
    public void MetadataStore_ImplicitSuperTable_RoundTripsWithoutSpuriousHeaders()
    {
        const string input =
            "title = \"app\"\n" +
            "\n" +
            "# Leaf comment\n" +
            "[a.b.c] # Trailing comment\n" +
            "x = 1\n";

        var optionsDefault = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };
        var modelDefault = TomlSerializer.Deserialize<TomlTable>(input, optionsDefault)!;
        Assert.That(TomlSerializer.Serialize(modelDefault, optionsDefault), Is.EqualTo(input));

        var optionsBlankLine = new TomlSerializerOptions
        {
            MetadataStore = new TomlMetadataStore(),
            BlankLineBeforeTableHeaders = true,
        };
        var modelBlankLine = TomlSerializer.Deserialize<TomlTable>(input, optionsBlankLine)!;
        Assert.That(TomlSerializer.Serialize(modelBlankLine, optionsBlankLine), Is.EqualTo(input));
    }

    [Test]
    public void MetadataStore_SuperTableWithLeadingOrTrailingComment_PreservesHeaderAndComments()
    {
        const string leadingCommentInput =
            "# Super-table comment\n" +
            "[a]\n" +
            "[a.b]\n" +
            "x = 1\n";

        var leadingOptions = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };
        var leadingModel = TomlSerializer.Deserialize<TomlTable>(leadingCommentInput, leadingOptions)!;
        Assert.That(TomlSerializer.Serialize(leadingModel, leadingOptions), Is.EqualTo(leadingCommentInput));

        const string trailingCommentInput =
            "[a] # Super-table trailing\n" +
            "[a.b]\n" +
            "x = 1\n";

        var trailingOptions = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };
        var trailingModel = TomlSerializer.Deserialize<TomlTable>(trailingCommentInput, trailingOptions)!;
        Assert.That(TomlSerializer.Serialize(trailingModel, trailingOptions), Is.EqualTo(trailingCommentInput));

        // Middle super-table has a comment, outer super-table does not: omit [a], preserve [a.b].
        const string middleCommentInput =
            "# Middle comment\n" +
            "[a.b]\n" +
            "[a.b.c]\n" +
            "x = 1\n";

        var middleOptions = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };
        var middleModel = TomlSerializer.Deserialize<TomlTable>(middleCommentInput, middleOptions)!;
        Assert.That(TomlSerializer.Serialize(middleModel, middleOptions), Is.EqualTo(middleCommentInput));
    }

    [Test]
    public void MetadataStore_SuperTableWithTrailingTriviaAfterEndOfLineComment_PreservesHeader()
    {
        var store = new TomlMetadataStore();
        var options = new TomlSerializerOptions { MetadataStore = store };

        var root = new TomlTable
        {
            ["a"] = new TomlTable
            {
                ["b"] = new TomlTable { ["x"] = 1L },
            },
        };

        var rootMeta = new TomlPropertiesMetadata();
        rootMeta.SetProperty("a", new TomlPropertyMetadata
        {
            TrailingTriviaAfterEndOfLine =
            [
                new TomlSyntaxTriviaMetadata(TokenKind.Comment, "# After header"),
                new TomlSyntaxTriviaMetadata(TokenKind.NewLine, "\n"),
            ],
        });
        store.SetProperties(root, rootMeta);

        var toml = TomlSerializer.Serialize(root, options);

        Assert.That(toml, Is.EqualTo(
            "[a]\n" +
            "# After header\n" +
            "[a.b]\n" +
            "x = 1\n"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void MetadataStore_ExplicitSuperTableWithoutComments_PreservesCapturedBlankLines(bool blankLineBeforeTableHeaders)
    {
        const string input =
            "title = \"app\"\n" +
            "\n" +
            "\n" +
            "[a]\n" +
            "[a.b]\n" +
            "x = 1\n";

        var options = new TomlSerializerOptions
        {
            MetadataStore = new TomlMetadataStore(),
            BlankLineBeforeTableHeaders = blankLineBeforeTableHeaders,
        };
        var model = TomlSerializer.Deserialize<TomlTable>(input, options)!;
        var toml = TomlSerializer.Serialize(model, options);

        Assert.That(toml, Is.EqualTo(
            "title = \"app\"\n" +
            "\n" +
            "\n" +
            "[a.b]\n" +
            "x = 1\n"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void MetadataStore_NestedOmittedSuperTables_PreserveLeadingBlankLinesWithoutDoubling(bool blankLineBeforeTableHeaders)
    {
        // Blank line before [a] must survive across multiple omitted super-table levels ([a] -> [a.b] -> [a.b.c]),
        // and BlankLineBeforeTableHeaders must still separate the subsequent sibling [a.b.d].
        const string input =
            "title = \"app\"\n" +
            "\n" +
            "\n" +
            "[a]\n" +
            "[a.b]\n" +
            "[a.b.c]\n" +
            "x = 1\n" +
            "[a.b.d]\n" +
            "y = 2\n";

        var options = new TomlSerializerOptions
        {
            MetadataStore = new TomlMetadataStore(),
            BlankLineBeforeTableHeaders = blankLineBeforeTableHeaders,
        };
        var model = TomlSerializer.Deserialize<TomlTable>(input, options)!;
        var toml = TomlSerializer.Serialize(model, options);

        var expectedSiblingSeparator = blankLineBeforeTableHeaders ? "\n" : string.Empty;
        Assert.That(toml, Is.EqualTo(
            "title = \"app\"\n" +
            "\n" +
            "\n" +
            "[a.b.c]\n" +
            "x = 1\n" +
            expectedSiblingSeparator +
            "[a.b.d]\n" +
            "y = 2\n"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void MetadataStore_LeadingBlankLinesAtStartOfDocument_ArePreservedOnOmittedSuperTable(bool blankLineBeforeTableHeaders)
    {
        const string input =
            "\n" +
            "\n" +
            "[a]\n" +
            "[a.b]\n" +
            "x = 1\n";

        var options = new TomlSerializerOptions
        {
            MetadataStore = new TomlMetadataStore(),
            BlankLineBeforeTableHeaders = blankLineBeforeTableHeaders,
        };
        var model = TomlSerializer.Deserialize<TomlTable>(input, options)!;
        var toml = TomlSerializer.Serialize(model, options);

        Assert.That(toml, Is.EqualTo(
            "\n" +
            "\n" +
            "[a.b]\n" +
            "x = 1\n"));
    }
}

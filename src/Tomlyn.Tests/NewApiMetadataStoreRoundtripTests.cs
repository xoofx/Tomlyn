using System.Collections.Generic;
using NUnit.Framework;
using Tomlyn.Serialization;

namespace Tomlyn.Tests;

public class NewApiMetadataStoreRoundtripTests
{
    private sealed class Sample
    {
        public int Value { get; set; }
    }

    private sealed class Config
    {
        public string? Name { get; set; }

        public Server? Server { get; set; }

        public List<Product>? Products { get; set; }
    }

    private sealed class Server
    {
        public string? Host { get; set; }

        public int Port { get; set; }
    }

    private sealed class Product
    {
        public string? Name { get; set; }

        public int Sku { get; set; }
    }

    [Test]
    public void MetadataStore_DeserializeThenSerialize_PreservesTriviaAndHexIntegers()
    {
        var store = new TomlMetadataStore();
        var options = new TomlSerializerOptions
        {
            MetadataStore = store,
        };

        var sample = TomlSerializer.Deserialize<Sample>(
            """
            # Leading comment
            Value = 0x2A # Trailing comment
            """,
            options);

        var toml = TomlSerializer.Serialize(sample, options);

        Assert.That(toml, Does.Contain("# Leading comment"));
        Assert.That(toml, Does.Contain("# Trailing comment"));
        Assert.That(toml, Does.Contain("Value = 0x"));
    }

    [TestCase("0x2A")]
    [TestCase("0o52")]
    [TestCase("0b101010")]
    public void MetadataStore_NegativeValueInNonDecimalInteger_IsWrittenAsDecimal(string literal)
    {
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var table = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>($"a = {literal}\n", options)!;
        table["a"] = -42L;
        var tableToml = TomlSerializer.Serialize(table, options);

        Assert.That(tableToml, Is.EqualTo("a = -42\n"));
        Assert.That(TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>(tableToml)!["a"], Is.EqualTo(-42L));

        var sample = TomlSerializer.Deserialize<Sample>($"Value = {literal}\n", options)!;
        sample.Value = int.MinValue;
        var sampleToml = TomlSerializer.Serialize(sample, options);

        Assert.That(sampleToml, Is.EqualTo("Value = -2147483648\n"));
        Assert.That(TomlSerializer.Deserialize<Sample>(sampleToml)!.Value, Is.EqualTo(int.MinValue));
    }

    [Test]
    public void MetadataStore_DeserializeThenSerialize_PreservesTableAndTableArrayComments()
    {
        var store = new TomlMetadataStore();
        var options = new TomlSerializerOptions
        {
            MetadataStore = store,
        };

        // The comments keep the newlines of the input, whose raw string literal follows the line endings
        // of this file (CRLF in a Windows checkout): normalize them so that the assertions hold on every platform.
        var config = TomlSerializer.Deserialize<Config>(AssertHelper.NormalizeEndOfLine(
            """
            # Top comment
            Name = "app"

            # Server comment
            [Server]
            # Host comment
            Host = "localhost"
            # Port comment
            Port = 8080

            # Products comment
            [[Products]]
            # Product name comment
            Name = "Hammer"
            Sku = 1
            """),
            options)!;

        var toml = TomlSerializer.Serialize(config, options);

        Assert.That(toml, Does.Contain("# Top comment"));
        Assert.That(toml, Does.Contain("# Server comment\n[Server]"));
        Assert.That(toml, Does.Contain("# Host comment\nHost = "));
        Assert.That(toml, Does.Contain("# Port comment\nPort = "));
        Assert.That(toml, Does.Contain("# Products comment\n[[Products]]"));
        Assert.That(toml, Does.Contain("# Product name comment\nName = "));
    }

    [Test]
    public void MetadataStore_DeserializeThenSerialize_PreservesTableHeaderTrailingComments()
    {
        var store = new TomlMetadataStore();
        var options = new TomlSerializerOptions
        {
            MetadataStore = store,
        };

        // Normalized for the same reason as in the test above.
        var config = TomlSerializer.Deserialize<Config>(AssertHelper.NormalizeEndOfLine(
            """
            [Server] # Server trailing comment
            Host = "localhost"

            [[Products]] # Products trailing comment
            Name = "Hammer"

            # Second product comment
            [[Products]]
            Name = "Nail"
            """),
            options)!;

        var toml = TomlSerializer.Serialize(config, options);

        Assert.That(toml, Does.Contain("[Server] # Server trailing comment\nHost = "));
        Assert.That(toml, Does.Contain("[[Products]] # Products trailing comment\nName = "));
        Assert.That(toml, Does.Contain("# Second product comment\n"));
    }

    [TestCase("\r\n", TomlNewLineKind.Lf, "\n")]
    [TestCase("\n", TomlNewLineKind.CrLf, "\r\n")]
    [TestCase("\r\n", TomlNewLineKind.CrLf, "\r\n")]
    public void MetadataStore_DeserializeThenSerialize_WritesTriviaWithConfiguredNewLine(string inputNewLine, TomlNewLineKind newLine, string expectedNewLine)
    {
        var options = new TomlSerializerOptions
        {
            MetadataStore = new TomlMetadataStore(),
            NewLine = newLine,
        };
        var input = string.Join(inputNewLine,
            "# Top comment",
            "",
            "Name = \"app\" # Name comment",
            "",
            "# Server comment",
            "[Server] # Server trailing comment",
            "Host = \"localhost\"",
            "",
            "[[Products]]",
            "Name = \"Hammer\"",
            "");

        var model = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>(input, options)!;
        var toml = TomlSerializer.Serialize(model, options);

        // Newlines ending comments and blank lines are captured as trivia with the line ending of the input:
        // they must be written with the configured newline like the other lines.
        Assert.That(toml, Is.EqualTo(input.Replace(inputNewLine, expectedNewLine)));
    }

    private const string DocumentWithBlankLines =
        "\n" +
        "# Top comment\n" +
        "\n" +
        "Name = \"app\"\n" +
        "\n" +
        "\n" +
        "# Server comment\n" +
        "\n" +
        "# Server header comment\n" +
        "[Server]\n" +
        "Host = \"localhost\"\n" +
        "\n" +
        "Port = 8080\n" +
        "\n" +
        "[[Products]]\n" +
        "Name = \"Hammer\"\n" +
        "Sku = 1\n";

    [Test]
    public void MetadataStore_DeserializeThenSerialize_TomlTable_PreservesBlankLines()
    {
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var model = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>(DocumentWithBlankLines, options)!;
        var toml = TomlSerializer.Serialize(model, options);

        Assert.That(toml, Is.EqualTo(DocumentWithBlankLines));
    }

    [Test]
    public void MetadataStore_DeserializeThenSerialize_Poco_PreservesBlankLines()
    {
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var config = TomlSerializer.Deserialize<Config>(DocumentWithBlankLines, options)!;
        var toml = TomlSerializer.Serialize(config, options);

        Assert.That(toml, Is.EqualTo(DocumentWithBlankLines));
    }

    [TestCase("Name = \"app\"\n# End comment\n")]
    [TestCase("Name = \"app\" # Name comment\n\n# End comment\n\n  # Last comment\n\n")]
    [TestCase("[Server]\n# End comment\n")]
    [TestCase("[Server] # Server comment\nPort = 8080\n# Host = \"localhost\"\n")]
    [TestCase("[[Products]]\n# End comment\n")]
    [TestCase("[[Products]]\nName = \"Hammer\"\n\n[[Products]]\n# End comment\n")]
    [TestCase("# Only a comment\n")]
    [TestCase("")]
    [TestCase("\n\n")]
    [TestCase("Values = [1, 2] # Values\n# End comment\n")]
    [TestCase("Values = [[1], [2]] # Values\n# End comment\n")]
    [TestCase("Values = [] # Values\nName = \"app\"\n# End comment\n")]
    [TestCase("Server = {Port = 8080} # Server\n# End comment\n")]
    public void MetadataStore_DeserializeThenSerialize_PreservesCommentsAtEndOfDocument(string input)
    {
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var table = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>(input, options)!;
        Assert.That(TomlSerializer.Serialize(table, options), Is.EqualTo(input));
    }

    [TestCase("Name = \"app\"\n# End comment\n")]
    [TestCase("[Server]\nHost = \"localhost\"\nPort = 8080\n\n# End comment\n")]
    [TestCase("[[Products]]\nName = \"Hammer\"\nSku = 1\n\n[[Products]]\nName = \"Nail\"\nSku = 2\n# End comment\n")]
    [TestCase("# Only a comment\n")]
    public void MetadataStore_DeserializeThenSerialize_Poco_PreservesCommentsAtEndOfDocument(string input)
    {
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var config = TomlSerializer.Deserialize<Config>(input, options)!;

        Assert.That(TomlSerializer.Serialize(config, options), Is.EqualTo(input));
    }

    [TestCase("\n")]
    [TestCase("\r\n")]
    public void MetadataStore_DeserializeThenSerialize_EndsLastCommentWithConfiguredNewLine(string inputNewLine)
    {
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore(), NewLine = TomlNewLineKind.CrLf };

        var table = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>($"a = 1{inputNewLine}# One{inputNewLine}# Two", options)!;
        var toml = TomlSerializer.Serialize(table, options);

        Assert.That(toml, Is.EqualTo("a = 1\r\n# One\r\n# Two\r\n"));
    }

    [Test]
    public void MetadataStore_AddedKey_DoesNotMoveArrayCommentToEndOfDocument()
    {
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };
        var table = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>("a = [1,\n# inside\n] # array\n# end\n", options)!;
        table["b"] = 2L;

        Assert.That(TomlSerializer.Serialize(table, options), Is.EqualTo("a = [1] # array\n# inside\nb = 2\n# end\n"));
    }

    private sealed record ArrayConfig(int[] Values);

    [Test]
    public void MetadataStore_Constructor_KeepsArrayCommentSeparateFromDocumentComment()
    {
        const string input = "Values = [1] # Values\n# End\n";
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var value = TomlSerializer.Deserialize<ArrayConfig>(input, options)!;

        Assert.That(TomlSerializer.Serialize(value, options), Is.EqualTo(input));
    }

    [Test]
    public void MetadataStore_GeneratedModel_KeepsEndCommentAfterEdit()
    {
        var context = TestTomlSerializerContextInt.Default;
        var options = context.Options with { MetadataStore = new TomlMetadataStore() };
        var typeInfo = (TomlTypeInfo<GeneratedIntPerson>)context.GetTypeInfo(typeof(GeneratedIntPerson), options)!;

        var person = TomlSerializer.Deserialize("age = 1\r\n\r\n# End", typeInfo)!;
        person.Age = 2;

        Assert.That(TomlSerializer.Serialize(person, typeInfo), Is.EqualTo("age = 2\n\n# End\n"));
    }

    [Test]
    public void MetadataStore_WithoutStore_DoesNotWriteDocumentComments()
    {
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };
        var table = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>("a = 1\n# End\n", options)!;
        Assert.That(TomlSerializer.Serialize(table), Is.EqualTo("a = 1\n"));
        Assert.That(TomlSerializer.Serialize(TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>("# End\n"), options), Is.Empty);
    }

    [Test]
    public void MetadataStore_TableAddedToDocument_KeepsCommentsAtEndOfDocument()
    {
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var table = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>("a = 1\n# End comment\n", options)!;
        table["t"] = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>("b = 2\n# End of another document\n", options)!;
        var toml = TomlSerializer.Serialize(table, options);

        Assert.That(toml, Is.EqualTo("a = 1\n[t]\nb = 2\n# End comment\n"));
    }

    private sealed record Immutable(string Name);

    [Test]
    public void MetadataStore_DeserializeThenSerialize_Constructor_PreservesCommentsAtEndOfDocument()
    {
        const string input = "Name = \"app\"\n# End comment\n";
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var value = TomlSerializer.Deserialize<Immutable>(input, options)!;

        Assert.That(TomlSerializer.Serialize(value, options), Is.EqualTo(input));
    }

    [Test]
    public void MetadataStore_DeserializeThenSerialize_WithoutMetadataStore_DoesNotWriteBlankLines()
    {
        var model = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>(DocumentWithBlankLines)!;
        var toml = TomlSerializer.Serialize(model);

        Assert.That(toml, Is.EqualTo("Name = \"app\"\n[Server]\nHost = \"localhost\"\nPort = 8080\n[[Products]]\nName = \"Hammer\"\nSku = 1\n"));
    }

    [Test]
    public void MetadataStore_DeserializeThenSerialize_TableArrayElements_DoNotDoubleBlankLines()
    {
        const string input =
            "[[Products]]\n" +
            "Name = \"Hammer\"\n" +
            "\n" +
            "\n" +
            "# Second product comment\n" +
            "[[Products]]\n" +
            "Name = \"Nail\"\n" +
            "\n" +
            "[[Products]]\n" +
            "Name = \"Screw\"\n";
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var model = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>(input, options)!;
        var toml = TomlSerializer.Serialize(model, options);

        // The trivia of a subsequent array element goes after its header (as before), without the blank lines
        // that preceded the header: the writer already separates the elements with a blank line.
        Assert.That(toml, Is.EqualTo(
            "[[Products]]\n" +
            "Name = \"Hammer\"\n" +
            "\n" +
            "[[Products]]\n" +
            "# Second product comment\n" +
            "Name = \"Nail\"\n" +
            "\n" +
            "[[Products]]\n" +
            "Name = \"Screw\"\n"));
    }

    [Test]
    public void MetadataStore_DeserializeThenSerialize_BlankLinesInMultilineArray_AreNotTrivia()
    {
        const string input =
            "Values = [\n" +
            "  1,\n" +
            "\n" +
            "  2,\n" +
            "]\n" +
            "\n" +
            "Name = \"app\"\n";
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore() };

        var model = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>(input, options)!;
        var toml = TomlSerializer.Serialize(model, options);

        Assert.That(toml, Is.EqualTo("Values = [1, 2]\n\nName = \"app\"\n"));
    }

    [Test]
    public void MetadataStore_BlankLineBeforeTableHeaders_DoesNotDoubleParsedBlankLine()
    {
        const string input = "a = 1\n\n[t]\nb = 2\n[u]\nc = 3\n";
        var options = new TomlSerializerOptions { MetadataStore = new TomlMetadataStore(), BlankLineBeforeTableHeaders = true };

        var model = TomlSerializer.Deserialize<Tomlyn.Model.TomlTable>(input, options)!;
        var toml = TomlSerializer.Serialize(model, options);

        Assert.That(toml, Is.EqualTo("a = 1\n\n[t]\nb = 2\n\n[u]\nc = 3\n"));
    }
}

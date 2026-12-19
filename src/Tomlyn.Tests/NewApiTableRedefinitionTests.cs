using System.Collections.Generic;
using NUnit.Framework;
using Tomlyn.Model;
using Tomlyn.Parsing;

namespace Tomlyn.Tests;

public sealed class TableRedefinitionSection
{
    public long B { get; set; }

    public long C { get; set; }
}

public sealed class TableRedefinitionRoot
{
    public TableRedefinitionSection? A { get; set; }
}

public class NewApiTableRedefinitionTests
{
    private const string TableDefinedTwice = "[a]\nb = 1\n[a]\nc = 2\n";

    // A table defined twice by its header.
    [TestCase("[a]\nb = 1\n[a]\nc = 2\n")]
    [TestCase("[a]\n[a]\n")]
    [TestCase("[a]\n[\"a\"]\n")]
    [TestCase("[a]\n['a']\n")]
    [TestCase("[a.b]\n[a]\n[a]\n")]
    [TestCase("[a]\nx = 1\n[a.b]\ny = 2\n[a]\n")]
    [TestCase("[a.b]\n[a]\n[a.b]\n")]
    [TestCase("[x.a]\n[y]\n[x.a]\n")]
    // A table defined by a dotted key, then by a header.
    [TestCase("a.b = 1\n[a]\n")]
    [TestCase("[fruit]\napple.color = 'red'\n[fruit.apple]\n")]
    [TestCase("[fruit]\napple.taste.sweet = true\n[fruit.apple.taste]\n")]
    [TestCase("[a.b.c]\n[a]\nb.x = 1\n[a.b]\n")]
    // A table defined by a header, then extended by a dotted key.
    [TestCase("[a.b.c]\nz = 9\n[a]\nb.c.t = 1\n")]
    [TestCase("[a.b.c.d]\nz = 9\n[a]\nb.c.d.k.t = 1\n")]
    [TestCase("[a.b]\n[a]\nb.c = 1\n")]
    // An array of tables against a table.
    [TestCase("[[a]]\n[a]\n")]
    [TestCase("[a]\n[[a]]\n")]
    [TestCase("[a.b]\n[[a]]\n")]
    [TestCase("a.b = 1\n[[a]]\n")]
    [TestCase("[[a.b]]\n[a]\nb.y = 2\n")]
    [TestCase("[[a]]\n[a.b]\n[a.b]\n")]
    [TestCase("[[a]]\nb.c = 1\n[a.b]\n")]
    public void Deserialize_TableDefinedMoreThanOnce_Throws(string toml)
    {
        var exception = Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<TomlTable>(toml));

        Assert.That(exception!.Message, Does.Contain("already defined"));
    }

    [TestCase("[a.b.c]\n[a.b]\n[a]\n")]
    [TestCase("[x.y.z.w]\na = 1\n[x]\nc = 3\n")]
    [TestCase("[a]\nkey = 1\n[a.extend]\nkey = 2\n[a.extend.more]\nkey = 3\n")]
    [TestCase("[fruit.apple]\n[animal]\n[fruit.orange]\n")]
    [TestCase("[fruit]\napple.color = 'red'\napple.taste.sweet = true\n[fruit.apple.texture]\nsmooth = true\n")]
    [TestCase("[fruit]\napple.color = 'red'\n[[fruit.apple.seeds]]\nsize = 2\n")]
    [TestCase("a.b.c = 1\na.d = 2\na.b.e = 3\n[a.f]\n")]
    [TestCase("[a.b.c]\n[a]\nb.x = 1\n[a.b.d]\n")]
    [TestCase("[[a.b]]\nx = 1\n[a]\ny = 2\n")]
    [TestCase("[[a]]\n[a.b]\nx = 1\n[[a]]\n[a.b]\nx = 2\n")]
    [TestCase("[[a]]\nb.c = 1\n[[a]]\nb.c = 2\n")]
    [TestCase("[[a]]\n[[a.b]]\n[a.b.c]\n[[a.b]]\n[a.b.c]\n")]
    [TestCase("[a]\nt = { b.c = 1, b.d = 2 }\n[a.t2]\nb.c = 1\n")]
    [TestCase("[a]\n[A]\n")]
    public void Deserialize_ValidTableDefinitions_AreAccepted(string toml)
    {
        Assert.DoesNotThrow(() => TomlSerializer.Deserialize<TomlTable>(toml));
    }

    [Test]
    public void Deserialize_TableDefinedTwice_ReportsSecondHeader()
    {
        var options = new TomlSerializerOptions { SourceName = "test.toml" };

        var exception = Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<TomlTable>(TableDefinedTwice, options));

        Assert.That(exception!.Line, Is.EqualTo(3));
        Assert.That(exception.Column, Is.EqualTo(2));
        Assert.That(exception.Message, Does.Contain("The table `a` is already defined and cannot be defined again."));
    }

    [Test]
    public void Deserialize_DottedKeyExtendingHeaderTable_ReportsFullPath()
    {
        var exception = Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<TomlTable>("[a.b.c]\nz = 9\n[a]\nb.c.t = 1\n"));

        Assert.That(exception!.Line, Is.EqualTo(4));
        Assert.That(exception.Column, Is.EqualTo(3));
        Assert.That(exception.Message, Does.Contain("The table `a.b.c` is already defined by a table header and cannot be extended by a dotted key."));
    }

    [Test]
    public void Deserialize_TableDefinedTwiceIntoDictionary_Throws()
    {
        Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<Dictionary<string, Dictionary<string, long>>>(TableDefinedTwice));
    }

    [Test]
    public void Deserialize_TableDefinedTwiceIntoObject_Throws()
    {
        var options = new TomlSerializerOptions { PropertyNameCaseInsensitive = true };

        Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<TableRedefinitionRoot>(TableDefinedTwice, options));
    }

    [Test]
    public void Deserialize_TableDefinedTwiceInSkippedProperty_Throws()
    {
        // The table is not mapped to any member: the document is still invalid.
        Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<TableRedefinitionRoot>("[other]\nb = 1\n[other]\nc = 2\n"));
    }

    [Test]
    public void Deserialize_TableDefinedTwiceWithLastWins_MergesTables()
    {
        var options = new TomlSerializerOptions { DuplicateKeyHandling = TomlDuplicateKeyHandling.LastWins };

        var table = TomlSerializer.Deserialize<TomlTable>(TableDefinedTwice, options)!;

        var a = (TomlTable)table["a"];
        Assert.That(a["b"], Is.EqualTo(1L));
        Assert.That(a["c"], Is.EqualTo(2L));
    }

    [Test]
    public void TomlParser_TableDefinedTwice_ThrowsInStrictMode()
    {
        var parser = TomlParser.Create(TableDefinedTwice);

        Assert.Throws<TomlException>(() =>
        {
            while (parser.MoveNext())
            {
            }
        });
    }

    [Test]
    public void TomlParser_TableDefinedTwice_RecordsDiagnosticInTolerantMode()
    {
        var parser = TomlParser.Create(TableDefinedTwice, new TomlParserOptions { Mode = TomlParserMode.Tolerant });

        while (parser.MoveNext())
        {
        }

        Assert.That(parser.HasErrors, Is.True);
        Assert.That(parser.Diagnostics[0].Message, Does.Contain("The table `a` is already defined"));
    }
}

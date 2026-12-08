// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license. 
// See license.txt file in the project root for full license information.

using System;
using NUnit.Framework;
using Tomlyn.Helpers;
using Tomlyn.Model;
using Tomlyn.Serialization;

namespace Tomlyn.Tests;

public class SerializationTests
{
    [Test]
    public void TestCrlfInMultilineString()
    {
        var store = new TomlMetadataStore();
        var options = new TomlSerializerOptions { MetadataStore = store };

        var model = new TomlTable();
        var metadata = new TomlPropertiesMetadata();
        metadata.SetProperty("property", new TomlPropertyMetadata
        {
            DisplayKind = TomlPropertyDisplayKind.StringLiteralMulti
        });
        store.SetProperties(model, metadata);

        model["property"] = "string\r\nwith\r\nnewlines";

        var result = TomlSerializer.Serialize(model, options).Trim();
        AssertHelper.AreEqualNormalizeNewLine("property = '''string\r\nwith\r\nnewlines'''", result);
    }

    [TestCase(TomlStringStyle.MultilineBasic, "\nstarts with a newline")]
    [TestCase(TomlStringStyle.MultilineBasic, "\r\nstarts with a crlf")]
    [TestCase(TomlStringStyle.MultilineLiteral, "\nstarts with a newline")]
    [TestCase(TomlStringStyle.MultilineLiteral, "\r\nstarts with a crlf")]
    public void TestMultilineStringStartingWithNewLineRoundtrips(TomlStringStyle style, string value)
    {
        var options = new TomlSerializerOptions
        {
            StringStylePreferences = new TomlStringStylePreferences { DefaultStyle = style }
        };

        var model = new TomlTable { ["property"] = value };

        var toml = TomlSerializer.Serialize(model, options);
        var result = TomlSerializer.Deserialize<TomlTable>(toml)!;

        Assert.That(result["property"], Is.EqualTo(value));
    }

    [TestCase(TomlPropertyDisplayKind.StringMulti)]
    [TestCase(TomlPropertyDisplayKind.StringLiteralMulti)]
    public void TestFormatHelperMultilineStringStartingWithNewLineRoundtrips(TomlPropertyDisplayKind displayKind)
    {
        const string value = "\nstarts with a newline";

        var toml = $"property = {TomlFormatHelper.ToString(value, displayKind)}";
        var result = TomlSerializer.Deserialize<TomlTable>(toml)!;

        Assert.That(result["property"], Is.EqualTo(value));
    }

    [TestCase("\r\nstarts with a crlf")]
    [TestCase("crlf\r\nin the middle")]
    [TestCase("multiple\r\ncrlf\r\nlines\r\n")]
    public void TestFormatHelperMultilineBasicStringWithCrLfRoundtrips(string value)
    {
        var toml = $"property = {TomlFormatHelper.ToString(value, TomlPropertyDisplayKind.StringMulti)}";
        var result = TomlSerializer.Deserialize<TomlTable>(toml)!;

        Assert.That(result["property"], Is.EqualTo(value));
    }

    [TestCase(TomlPropertyDisplayKind.IntegerHexadecimal)]
    [TestCase(TomlPropertyDisplayKind.IntegerOctal)]
    [TestCase(TomlPropertyDisplayKind.IntegerBinary)]
    public void TestFormatHelperNegativeIntegerIsWrittenAsDecimal(TomlPropertyDisplayKind displayKind)
    {
        Assert.That(TomlFormatHelper.ToString(sbyte.MinValue, displayKind), Is.EqualTo("-128"));
        Assert.That(TomlFormatHelper.ToString(short.MinValue, displayKind), Is.EqualTo("-32768"));
        Assert.That(TomlFormatHelper.ToString(-1, displayKind), Is.EqualTo("-1"));
        Assert.That(TomlFormatHelper.ToString(long.MinValue, displayKind), Is.EqualTo("-9223372036854775808"));
    }

    [TestCase(TomlPropertyDisplayKind.IntegerHexadecimal, "0x")]
    [TestCase(TomlPropertyDisplayKind.IntegerOctal, "0o")]
    [TestCase(TomlPropertyDisplayKind.IntegerBinary, "0b")]
    public void TestFormatHelperMaxIntegerRoundtrips(TomlPropertyDisplayKind displayKind, string prefix)
    {
        var literal = TomlFormatHelper.ToString((ulong)long.MaxValue, displayKind);
        var result = TomlSerializer.Deserialize<TomlTable>($"property = {literal}")!;

        Assert.That(literal, Does.StartWith(prefix));
        Assert.That(result["property"], Is.EqualTo(long.MaxValue));
    }

    [TestCase(TomlPropertyDisplayKind.Default)]
    [TestCase(TomlPropertyDisplayKind.IntegerHexadecimal)]
    public void TestFormatHelperUInt64AboveInt64RangeThrows(TomlPropertyDisplayKind displayKind)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TomlFormatHelper.ToString(ulong.MaxValue, displayKind));
    }

    [Test]
    public void TestArrayWithPrimitives()
    {
        var model = new TomlTable()
        {
            ["mixed-array"] = new TomlArray()
            {
                new TomlTable() { ["a"] = 1 },
                2,  // If instead the second or final item in the array was the table, it works as expected.
                3
            }
        };

        var result = TomlSerializer.Serialize(model).ReplaceLineEndings("\n").Trim();
        AssertHelper.AreEqualNormalizeNewLine("mixed-array = [{a = 1}, 2, 3]", result);
    }

    [Test]
    public void TestNestedEmptyArrays()
    {
        var outer = new TomlTable
        {
            ["inner1"] = new TomlTable { },
            ["inner2"] = new TomlTable {
                { "array1", new TomlArray {} },
                { "array2", new TomlArray {} }
            },
            ["inner3"] = new TomlTable {
                { "array1", new TomlArray {} },
                { "array2", new TomlArray {} },
                { "array3", new TomlArray { "hello" } },
                { "array4", new TomlArray { } },
                { "array5", new TomlArray { } },
                { "array6", new TomlArray { } }
            },
            ["inner4"] = new TomlTable {
                { "array1", new TomlArray {} },
                { "string", "value" },
                { "array2", new TomlArray {} },
                { "array3", new TomlArray {} },
            },
        };

        var expecting = """
                        [inner1]
                        [inner2]
                        array1 = []
                        array2 = []
                        [inner3]
                        array1 = []
                        array2 = []
                        array3 = ["hello"]
                        array4 = []
                        array5 = []
                        array6 = []
                        [inner4]
                        array1 = []
                        string = "value"
                        array2 = []
                        array3 = []
                        """.ReplaceLineEndings("\n");
        
        var result = TomlSerializer.Serialize(outer).ReplaceLineEndings("\n").Trim();
        AssertHelper.AreEqualNormalizeNewLine(expecting, result);
    }
}

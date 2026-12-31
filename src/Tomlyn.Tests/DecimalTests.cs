using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Tomlyn.Serialization;

namespace Tomlyn.Tests;

public sealed class DecimalTests
{
    [TestCase("12345678901234.56")]
    [TestCase("+1_234_567_890_123_456e-2")]
    [SetCulture("fr-FR")]
    public void Deserialize_PreservesDecimalDigits(string literal)
    {
        var values = TomlSerializer.Deserialize<Dictionary<string, decimal>>($"price = {literal}");
        Assert.That(values!["price"], Is.EqualTo(12345678901234.56m));
    }

    [Test]
    public void GetDecimal_ReadsMaxValueFromTextReader()
    {
        using var input = new StringReader("value = 79228162514264337593543950335.0");
        var reader = TomlReader.Create(input);
        while (reader.Read() && reader.TokenType != TomlTokenType.Float)
        {
        }

        Assert.That(reader.GetDecimal(), Is.EqualTo(decimal.MaxValue));
    }

    [TestCase("79228162514264337593543950336.0")]
    [TestCase("inf")]
    [TestCase("nan")]
    public void Deserialize_RejectsValuesOutsideDecimalRange(string literal)
    {
        Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<Dictionary<string, decimal>>($"value = {literal}"));
    }
}

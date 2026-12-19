// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System;
using System.Globalization;
using NUnit.Framework;
using Tomlyn.Model;
using Tomlyn.Parsing;

namespace Tomlyn.Tests;

public class TomlDateTimeTest
{
    [Test]
    [TestCase(null)]
    [TestCase("IV")]
    [TestCase("fr-FR")]
    [TestCase("es-ES")]
    public void TestIConvertibleToString(string? cultureName)
    {
        var cultureInfo = cultureName is null ? null : new CultureInfo(cultureName);

        var dateTime = new TomlDateTime(new DateTime(2022, 1, 27), 0, TomlDateTimeKind.LocalDate);

        var converted = Convert.ToString(dateTime, cultureInfo);

        Assert.AreEqual("2022-01-27", converted);
    }

    [Test]
    [TestCase("1979-05-27T00:32:00.123456789Z", TomlDateTimeKind.OffsetDateTimeByZ)]
    [TestCase("1979-05-27 00:32:00.123456789123+00:00", TomlDateTimeKind.OffsetDateTimeByNumber)]
    [TestCase("1979-05-27T00:32:00.12345678", TomlDateTimeKind.LocalDateTime)]
    [TestCase("1979-05-27 00:32:00.123456789", TomlDateTimeKind.LocalDateTime)]
    [TestCase("00:32:00.123456789", TomlDateTimeKind.LocalTime)]
    public void Deserialize_TruncatesFractionalSecondsBeyondTicks(string literal, TomlDateTimeKind kind)
    {
        var options = new TomlSerializerOptions
        {
            RootValueHandling = TomlRootValueHandling.WrapInRootKey,
        };

        var value = TomlSerializer.Deserialize<TomlDateTime>($"value = {literal}\n", options);

        Assert.That(value.Kind, Is.EqualTo(kind));
        Assert.That(value.DateTime.TimeOfDay, Is.EqualTo(new TimeSpan(0, 0, 32, 0).Add(TimeSpan.FromTicks(1234567))));
        Assert.That(value.DateTime.Offset, Is.EqualTo(TimeSpan.Zero));
    }

    [Test]
    public void Deserialize_TruncatesFractionalSecondsInsteadOfRounding()
    {
        var model = TomlSerializer.Deserialize<TomlTable>("a = 1999-12-31T23:59:59.999999999Z\nb = 23:59:59.99999999999\n")!;

        var a = (TomlDateTime)model["a"];
        Assert.That(a.DateTime, Is.EqualTo(new DateTimeOffset(1999, 12, 31, 23, 59, 59, TimeSpan.Zero).AddTicks(9999999)));
        Assert.That(a.SecondPrecision, Is.EqualTo(7));

        var b = (TomlDateTime)model["b"];
        Assert.That(b.DateTime.TimeOfDay, Is.EqualTo(new TimeSpan(0, 23, 59, 59).Add(TimeSpan.FromTicks(9999999))));
        Assert.That(TomlSerializer.Serialize(model), Is.EqualTo("a = 1999-12-31T23:59:59.9999999Z\nb = 23:59:59.9999999\n"));
    }

    [Test]
    public void SyntaxParser_KeepsFractionalSecondsBeyondTicksInSourceText()
    {
        const string toml = "a = 1979-05-27T00:32:00.123456789Z\nb = 1979-05-27 00:32:00.123456789\nc = 00:32:00.123456789\n";

        var document = SyntaxParser.Parse(toml);

        Assert.That(document.HasErrors, Is.False);
        Assert.That(document.ToString(), Is.EqualTo(toml));
    }
}
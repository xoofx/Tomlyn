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
    [TestCase("24:00:00")]
    [TestCase("24:00")]
    [TestCase("24:00:00.000")]
    [TestCase("25:00:00")]
    [TestCase("1979-05-27T24:00:00")]
    [TestCase("1979-05-27 24:00:00")]
    [TestCase("1979-05-27T24:00:00Z")]
    [TestCase("1979-05-27T24:00:00-00:00")]
    [TestCase("1979-05-27T24:00:00.5+01:00")]
    public void HourOver23_IsRejected(string literal)
    {
        // `24:00:00` matters most: DateTime parsing accepts it as the end of the day since .NET 11.
        var toml = $"value = {literal}\n";

        Assert.That(SyntaxParser.Parse(toml).HasErrors, Is.True);
        Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<TomlTable>(toml));
    }

    [Test]
    [TestCase("19_79-05-27")]
    [TestCase("1_979-05-27T07:32:00")]
    [TestCase("19_79-05-27T07:32:00Z")]
    [TestCase("0_979-05-27")]
    [TestCase("0_7:32:00")]
    [TestCase("1_7:32")]
    public void Underscore_IsRejected(string literal)
    {
        // Only numbers can have underscores between their digits.
        var toml = $"value = {literal}\n";

        Assert.That(SyntaxParser.Parse(toml).HasErrors, Is.True);
        Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<TomlTable>(toml));
    }

    [Test]
    [TestCase("23:59:59", 23)]
    [TestCase("20:00", 20)]
    [TestCase("1979-05-27T23:59:59", 23)]
    [TestCase("1979-05-27T23:59:59Z", 23)]
    [TestCase("1979-05-27 19:00:00+09:00", 19)]
    public void HourUpTo23_IsAccepted(string literal, int expectedHour)
    {
        var model = TomlSerializer.Deserialize<TomlTable>($"value = {literal}\n")!;

        Assert.That(((TomlDateTime)model["value"]).DateTime.Hour, Is.EqualTo(expectedHour));
    }

    [Test]
    [TestCase("0001-01-01T00:00:00+0100")]
    [TestCase("0001-01-01T00:00:00 +01:00")]
    [TestCase("9999-12-31T23:00:00-0200")]
    [TestCase("9999-12-31T23:00:00 -02:00")]
    public void NonRfc3339DateTimeOutsideRange_ReportsTomlError(string literal)
    {
        // These reach the DateTime.TryParse recovery path. The 0001 cases threw ArgumentOutOfRangeException
        // east of UTC; the 9999 cases are the same instant overflow for time zones west of UTC.
        var toml = $"value = {literal}\n";

        Assert.That(SyntaxParser.Parse(toml).HasErrors, Is.True);
        Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<TomlTable>(toml));
        Assert.That(TomlSerializer.TryDeserialize<TomlTable>(toml, out _), Is.False);
    }

    [TestCase(DateTimeKind.Local)]
    [TestCase(DateTimeKind.Unspecified)]
    [TestCase(DateTimeKind.Utc)]
    public void ImplicitConversionFromDateTime_PreservesOffsetAndInstant(DateTimeKind kind)
    {
        var dateTime = new DateTime(2020, 1, 2, 3, 4, 5, kind);
        var expected = new DateTimeOffset(dateTime);

        TomlDateTime converted = dateTime;

        Assert.That(converted.Kind, Is.EqualTo(TomlDateTimeKind.LocalDateTime));
        Assert.That(converted.DateTime.Offset, Is.EqualTo(expected.Offset));
        Assert.That(converted.DateTime.UtcDateTime, Is.EqualTo(expected.UtcDateTime));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ImplicitConversionFromDateTime_UsesZeroOffsetOnlyOnOverflow(bool maximum)
    {
        var dateTime = maximum ? DateTime.MaxValue : DateTime.MinValue;
        var offset = TimeZoneInfo.Local.GetUtcOffset(dateTime);
        var overflows = maximum ? offset < TimeSpan.Zero : offset > TimeSpan.Zero;

        TomlDateTime converted = dateTime;

        Assert.That(converted.DateTime.DateTime, Is.EqualTo(dateTime));
        Assert.That(converted.DateTime.Offset, Is.EqualTo(overflows ? TimeSpan.Zero : offset));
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
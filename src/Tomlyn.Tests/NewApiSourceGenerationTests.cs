using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json.Serialization;
using NUnit.Framework;
using Tomlyn.Model;
using Tomlyn.Serialization;

namespace Tomlyn.Tests;

public sealed class GeneratedPerson
{
    public string Name { get; set; } = "";

    public long Age { get; set; }
}

public sealed class GeneratedIntPerson
{
    public int Age { get; set; }
}

public sealed class GeneratedSnakePerson
{
    public string FirstName { get; set; } = "";
}

public abstract class GeneratedBaseOptions
{
    [JsonPropertyName("baseValue")]
    public string? Base { get; init; }
}

public sealed class GeneratedDerivedOptions : GeneratedBaseOptions
{
    [JsonPropertyName("derivedValue")]
    public string? Derived { get; init; }
}

public abstract class GeneratedOverriddenBaseOptions
{
    [JsonPropertyName("baseValue")]
    public virtual required string? Base { get; init; }
}

public sealed class GeneratedOverriddenDerivedOptions : GeneratedOverriddenBaseOptions
{
    [JsonPropertyName("derivedValue")]
    public string? Derived { get; init; }

    public override required string? Base { get; init; }
}

public sealed class GeneratedOptionsPerson
{
    public string Name { get; set; } = "";

    public long Age { get; set; }
}

public sealed class GeneratedConvertedScalar
{
    public string Text { get; set; } = "";
}

public sealed class GeneratedConvertedScalarHolder
{
    public GeneratedConvertedScalar Value { get; set; } = new();
}

public sealed class GeneratedRuntimeConverterHolder
{
    public Guid Id { get; set; }

    public Guid? OptionalId { get; set; }
}

public sealed class GeneratedTransitiveConfig
{
    public GeneratedTransitiveBar? Foo { get; set; }

    public IReadOnlyList<GeneratedTransitiveBar> Bars { get; set; } = [];

    public List<List<GeneratedTransitiveBaz>> Matrix { get; set; } = [];

    public Dictionary<string, GeneratedTransitiveBaz> BazByName { get; set; } = [];

    public object Dynamic { get; set; } = new TomlArray();

    public List<object> DynamicList { get; set; } = [];

    public Dictionary<string, object> DynamicMap { get; set; } = [];
}

public sealed class GeneratedTransitiveBar
{
    public GeneratedTransitiveBaz? Baz { get; set; }
}

public sealed class GeneratedTransitiveBaz
{
    public string Value { get; set; } = "";
}

public sealed class GeneratedOrderedPerson
{
    [JsonPropertyOrder(-10)]
    public int Age { get; set; }

    [JsonPropertyOrder(10)]
    public string Name { get; set; } = "";
}

public sealed class GeneratedRequiredPerson
{
    [JsonRequired]
    public string Name { get; set; } = "";

    public int Age { get; set; }
}

public sealed class GeneratedInitOnlyPerson
{
    public string Name { get; init; } = "";

    public int Age { get; init; } = 42;
}

public sealed class GeneratedRequiredInitPerson
{
    public required string Name { get; init; } = "";

    public int Age { get; init; } = 42;
}

public sealed class GeneratedCtorInitRequiredPerson
{
    [JsonConstructor]
    public GeneratedCtorInitRequiredPerson(string name)
    {
        Name = name;
    }

    public required string Name { get; init; } = "";

    public int Age { get; init; } = 42;
}

public sealed class GeneratedExtensionDataPerson
{
    public string Name { get; set; } = "";

    [JsonExtensionData]
    public Dictionary<string, object?>? Extra { get; set; }
}

public sealed class GeneratedCtorPerson
{
    [JsonConstructor]
    public GeneratedCtorPerson(string firstName, int age = 42)
    {
        FirstName = firstName;
        Age = age;
    }

    [JsonPropertyName("first_name")]
    public string FirstName { get; }

    public int Age { get; }
}

public sealed class GeneratedCtorSelectionPerson
{
    public GeneratedCtorSelectionPerson()
    {
        Name = "default";
    }

    [JsonConstructor]
    public GeneratedCtorSelectionPerson(string name)
    {
        Name = name;
    }

    public string Name { get; }
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(GeneratedCat), "cat")]
[JsonDerivedType(typeof(GeneratedDog), "dog")]
public interface IGeneratedAnimal
{
}

public sealed class GeneratedCat : IGeneratedAnimal
{
    public string Name { get; set; } = "";

    public int Lives { get; set; }
}

public sealed class GeneratedDog : IGeneratedAnimal
{
    public string Name { get; set; } = "";

    public bool GoodBoy { get; set; }
}

public sealed class GeneratedTwoLevelPolymorphicConfig
{
    public required GeneratedDepartLevel Depart { get; set; }
}

[TomlPolymorphic]
public abstract class GeneratedDepartLevel
{
    public required string Name { get; set; }

    public required GeneratedGroupLevel Group { get; set; }
}

public sealed class GeneratedDepart1 : GeneratedDepartLevel
{
    public required string Field1 { get; set; }
}

[TomlPolymorphic]
public abstract class GeneratedGroupLevel
{
    public required string Name { get; set; }
}

public sealed class GeneratedGroup2 : GeneratedGroupLevel
{
    public required string Field2 { get; set; }
}

public sealed class GeneratedCallbackPerson : ITomlOnSerializing, ITomlOnSerialized, ITomlOnDeserializing, ITomlOnDeserialized
{
    public string Name { get; set; } = "";

    [TomlIgnore]
    public int OnSerializingCount { get; private set; }

    [TomlIgnore]
    public int OnSerializedCount { get; private set; }

    [TomlIgnore]
    public int OnDeserializingCount { get; private set; }

    [TomlIgnore]
    public int OnDeserializedCount { get; private set; }

    [TomlIgnore]
    public bool NameWasAlreadyAssignedInOnDeserializing { get; private set; }

    [TomlIgnore]
    public string? NameSeenInOnDeserialized { get; private set; }

    public void OnTomlSerializing() => OnSerializingCount++;

    public void OnTomlSerialized() => OnSerializedCount++;

    public void OnTomlDeserializing()
    {
        OnDeserializingCount++;
        NameWasAlreadyAssignedInOnDeserializing = Name == "Ada";
        Name = "from-callback";
    }

    public void OnTomlDeserialized()
    {
        OnDeserializedCount++;
        NameSeenInOnDeserialized = Name;
    }
}

public sealed class GeneratedCollectionsPayload
{
    public ImmutableArray<int> Numbers { get; set; }

    public ImmutableList<string>? Names { get; set; }

    public ImmutableHashSet<int>? Ids { get; set; }

    public ISet<string>? Tags { get; set; }

    public HashSet<int>? Values { get; set; }

#if NET
    public IReadOnlySet<int>? ReadOnly { get; set; }
#endif
}

public sealed class GeneratedNullablePayload
{
    public int? Count { get; set; }

    public DateTimeOffset? When { get; set; }
}

public sealed class GeneratedNullableReferencePayload
{
    public string? NullableMock { get; init; }

    public string NonNullableMock { get; init; } = string.Empty;
}

public sealed class GeneratedIncludedInternalPropertyPayload
{
    [TomlInclude]
    internal bool MyProperty { get; set; } = true;
}

public sealed class GeneratedIncludedPrivatePropertyPayload
{
    [TomlInclude]
    private bool MyProperty { get; set; } = true;
}

public enum GeneratedEnumKind
{
    A = 0,
    B = 1,
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GeneratedStringEnumKind
{
    LogLevel,
    Time,
    Component,
}

public sealed class GeneratedEnumAndObjectPayload
{
    public GeneratedEnumKind Kind { get; set; }

    public object? Value { get; set; }
}

public sealed class GeneratedTomlObjectPayload
{
    public TomlObject? Node { get; set; }
}

public sealed class GeneratedTomlContainersPayload
{
    public TomlTable? Table { get; set; }

    public TomlArray? Array { get; set; }

    public TomlTableArray? Tables { get; set; }
}

public sealed class GeneratedStringEnumPayload
{
    public List<GeneratedStringEnumKind> Order { get; set; } =
    [
        GeneratedStringEnumKind.LogLevel,
        GeneratedStringEnumKind.Time,
        GeneratedStringEnumKind.Component,
    ];
}

public sealed class GeneratedOptionsConverter : TomlConverter<string>
{
    public override string? Read(TomlReader reader) => reader.GetString();

    public override void Write(TomlWriter writer, string value) => writer.WriteStringValue(value.ToUpperInvariant());
}

public sealed class GeneratedConvertedScalarConverter : TomlConverter<GeneratedConvertedScalar>
{
    public override GeneratedConvertedScalar? Read(TomlReader reader) => new() { Text = reader.GetString()! };

    public override void Write(TomlWriter writer, GeneratedConvertedScalar value) => writer.WriteStringValue(value.Text);
}

public sealed class RuntimeGuidConverter(string wireValue, Guid value) : TomlConverter<Guid>
{
    private readonly Guid _value = value;

    public override Guid Read(TomlReader reader)
    {
        Assert.That(reader.GetString(), Is.EqualTo(wireValue));
        return _value;
    }

    public override void Write(TomlWriter writer, Guid value)
    {
        Assert.That(value, Is.EqualTo(_value));
        writer.WriteStringValue(wireValue);
    }
}

public sealed class RuntimeNullableGuidConverter(string wireValue, Guid value) : TomlConverter<Guid?>
{
    private readonly Guid _value = value;

    public override Guid? Read(TomlReader reader)
    {
        Assert.That(reader.GetString(), Is.EqualTo(wireValue));
        return _value;
    }

    public override void Write(TomlWriter writer, Guid? value)
    {
        Assert.That(value, Is.EqualTo(_value));
        writer.WriteStringValue(wireValue);
    }
}

public sealed class CountingRuntimeGuidConverterFactory(string wireValue, Guid value) : TomlConverterFactory
{
    public int CanConvertCount { get; private set; }

    public int CreateConverterCount { get; private set; }

    public override bool CanConvert(Type typeToConvert)
    {
        CanConvertCount++;
        return typeToConvert == typeof(Guid);
    }

    public override TomlConverter CreateConverter(Type typeToConvert, TomlSerializerOptions options)
    {
        CreateConverterCount++;
        return new RuntimeGuidConverter(wireValue, value);
    }
}

public sealed class ThrowingGeneratedConverterFactory : TomlConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => throw new InvalidOperationException("Source-generated converter resolution should be static.");

    public override TomlConverter CreateConverter(Type typeToConvert, TomlSerializerOptions options) => throw new InvalidOperationException("Source-generated converter resolution should be static.");
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedPerson))]
[TomlSerializable(typeof(GeneratedRuntimeConverterHolder))]
internal partial class TestTomlSerializerContext : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedPerson), TypeInfoPropertyName = "GeneratedPersonInfo")]
internal partial class TestTomlSerializerContextCustomPropertyName : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedIntPerson))]
internal partial class TestTomlSerializerContextInt : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[TomlSerializable(typeof(GeneratedSnakePerson))]
internal partial class TestTomlSerializerContextSnakeCase : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedDerivedOptions))]
internal partial class TestTomlSerializerContextInheritedMembers : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedOverriddenDerivedOptions))]
internal partial class TestTomlSerializerContextOverriddenMembers : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(
    WriteIndented = false,
    IndentSize = 4,
    NewLine = TomlNewLineKind.CrLf,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DictionaryKeyPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = TomlIgnoreCondition.Never,
    DuplicateKeyHandling = TomlDuplicateKeyHandling.LastWins,
    MaxDepth = 16,
    MappingOrder = TomlMappingOrderPolicy.OrderThenAlphabetical,
    DottedKeyHandling = TomlDottedKeyHandling.Expand,
    RootValueHandling = TomlRootValueHandling.WrapInRootKey,
    RootValueKeyName = "root",
    InlineTablePolicy = TomlInlineTablePolicy.WhenSmall,
    TableArrayStyle = TomlTableArrayStyle.InlineArrayOfTables,
    Converters = [typeof(GeneratedOptionsConverter)])]
[TomlSerializable(typeof(GeneratedOptionsPerson))]
internal partial class TestTomlSerializerContextWithOptions : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(Converters = [typeof(ThrowingGeneratedConverterFactory), typeof(GeneratedConvertedScalarConverter)])]
[TomlSerializable(typeof(GeneratedConvertedScalarHolder))]
internal partial class TestTomlSerializerContextWithConverter : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedTransitiveConfig))]
internal partial class TestTomlSerializerContextTransitive : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    MappingOrder = TomlMappingOrderPolicy.OrderThenDeclaration)]
[TomlSerializable(typeof(GeneratedOrderedPerson))]
internal partial class TestTomlSerializerContextOrdering : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedCollectionsPayload))]
internal partial class TestTomlSerializerContextCollections : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedNullablePayload))]
internal partial class TestTomlSerializerContextNullables : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedNullableReferencePayload))]
internal partial class TestTomlSerializerContextNullableReferences : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedIncludedInternalPropertyPayload))]
internal partial class TestTomlSerializerContextIncludedInternalProperty : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedIncludedPrivatePropertyPayload))]
internal partial class TestTomlSerializerContextIncludedPrivateProperty : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedEnumAndObjectPayload))]
internal partial class TestTomlSerializerContextEnumsAndObjects : TomlSerializerContext
{
    public TestTomlSerializerContextEnumsAndObjects(TomlConverter converter)
        : base(new TomlSerializerOptions { Converters = [converter] })
    {
    }
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedTomlObjectPayload))]
internal partial class TestTomlSerializerContextTomlObject : TomlSerializerContext
{
}

[TomlSerializable(typeof(GeneratedTomlContainersPayload))]
internal partial class TestTomlSerializerContextTomlContainers : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedStringEnumPayload))]
internal partial class TestTomlSerializerContextStringEnums : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedCallbackPerson))]
internal partial class TestTomlSerializerContextCallbacks : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedRequiredPerson))]
internal partial class TestTomlSerializerContextRequired : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedInitOnlyPerson))]
internal partial class TestTomlSerializerContextInitOnly : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedRequiredInitPerson))]
internal partial class TestTomlSerializerContextRequiredInit : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedCtorInitRequiredPerson))]
internal partial class TestTomlSerializerContextCtorInitRequired : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DictionaryKeyPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedExtensionDataPerson))]
internal partial class TestTomlSerializerContextExtensionData : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedCtorPerson))]
internal partial class TestTomlSerializerContextConstructor : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedCtorSelectionPerson))]
internal partial class TestTomlSerializerContextConstructorSelection : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(IGeneratedAnimal))]
internal partial class TestTomlSerializerContextPolymorphism : TomlSerializerContext
{
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[TomlDerivedTypeMapping(typeof(GeneratedDepartLevel), typeof(GeneratedDepart1), "dd1")]
[TomlDerivedTypeMapping(typeof(GeneratedGroupLevel), typeof(GeneratedGroup2), "gg2")]
[TomlSerializable(typeof(GeneratedTwoLevelPolymorphicConfig))]
internal partial class TestTomlSerializerContextTwoLevelPolymorphism : TomlSerializerContext
{
}

[TomlPolymorphic(TypeDiscriminatorPropertyName = "type")]
[TomlDerivedType(typeof(GeneratedDefaultCircle))]
[TomlDerivedType(typeof(GeneratedDefaultSquare), "square")]
public abstract class GeneratedDefaultShape
{
}

public sealed class GeneratedDefaultCircle : GeneratedDefaultShape
{
    public string Color { get; set; } = "";
    public double Radius { get; set; }
}

public sealed class GeneratedDefaultSquare : GeneratedDefaultShape
{
    public string Color { get; set; } = "";
    public double Side { get; set; }
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedDefaultShape))]
internal partial class TestTomlSerializerContextDefaultDerivedType : TomlSerializerContext
{
}

[TomlPolymorphic(TypeDiscriminatorPropertyName = "kind", UnknownDerivedTypeHandling = TomlUnknownDerivedTypeHandling.FallBackToBaseType)]
[TomlDerivedType(typeof(GeneratedAttrFallbackDerived), "derived")]
public class GeneratedAttrFallbackBase
{
    public string Name { get; set; } = "";
}

public sealed class GeneratedAttrFallbackDerived : GeneratedAttrFallbackBase
{
    public int Extra { get; set; }
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedAttrFallbackBase))]
internal partial class TestTomlSerializerContextAttrFallback : TomlSerializerContext
{
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind", UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FallBackToBaseType)]
[JsonDerivedType(typeof(GeneratedJsonAttrFallbackDerived), "derived")]
public class GeneratedJsonAttrFallbackBase
{
    public string Name { get; set; } = "";
}

public sealed class GeneratedJsonAttrFallbackDerived : GeneratedJsonAttrFallbackBase
{
    public int Extra { get; set; }
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedJsonAttrFallbackBase))]
internal partial class TestTomlSerializerContextJsonAttrFallback : TomlSerializerContext
{
}

[TomlPolymorphic(TypeDiscriminatorPropertyName = "type")]
[TomlDerivedType(typeof(GeneratedIntDiscrimCircle), 1)]
[TomlDerivedType(typeof(GeneratedIntDiscrimSquare), 2)]
public abstract class GeneratedIntDiscrimShape
{
}

public sealed class GeneratedIntDiscrimCircle : GeneratedIntDiscrimShape
{
    public string Color { get; set; } = "";
    public double Radius { get; set; }
}

public sealed class GeneratedIntDiscrimSquare : GeneratedIntDiscrimShape
{
    public string Color { get; set; } = "";
    public double Side { get; set; }
}

[TomlSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[TomlSerializable(typeof(GeneratedIntDiscrimShape))]
internal partial class TestTomlSerializerContextIntDiscriminator : TomlSerializerContext
{
}

public class NewApiSourceGenerationTests
{
    [Test]
    public void GeneratedContext_RespectsJsonPropertyOrder_WhenWriting()
    {
        var context = TestTomlSerializerContextOrdering.Default;
        var toml = TomlSerializer.Serialize(new GeneratedOrderedPerson { Name = "Ada", Age = 37 }, context.GeneratedOrderedPerson);

        var ageIndex = toml.IndexOf("age", StringComparison.Ordinal);
        var nameIndex = toml.IndexOf("name", StringComparison.Ordinal);
        Assert.That(ageIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(nameIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(ageIndex, Is.LessThan(nameIndex));
    }

    [Test]
    public void GeneratedContext_CanDeserializePoco()
    {
        var context = TestTomlSerializerContext.Default;
        var toml = """
            name = "Ada"
            age = 37
            """;

        var person = TomlSerializer.Deserialize(toml, context.GeneratedPerson);

        Assert.That(person, Is.Not.Null);
        Assert.That(person!.Name, Is.EqualTo("Ada"));
        Assert.That(person.Age, Is.EqualTo(37));
    }

    [Test]
    public void GeneratedContext_CanUseCustomTypeInfoPropertyName()
    {
        var context = TestTomlSerializerContextCustomPropertyName.Default;
        var toml = """
            name = "Ada"
            age = 37
            """;

        var person = TomlSerializer.Deserialize(toml, context.GeneratedPersonInfo);

        Assert.That(person, Is.Not.Null);
        Assert.That(person!.Name, Is.EqualTo("Ada"));
        Assert.That(person.Age, Is.EqualTo(37));
    }

    [Test]
    public void GeneratedContext_CanDeserializeInitOnlyMembers()
    {
        var context = TestTomlSerializerContextInitOnly.Default;
        var toml = """
            name = "Ada"
            """;

        var person = TomlSerializer.Deserialize(toml, context.GeneratedInitOnlyPerson);

        Assert.That(person, Is.Not.Null);
        Assert.That(person!.Name, Is.EqualTo("Ada"));
        Assert.That(person.Age, Is.EqualTo(42));
    }

    [Test]
    public void GeneratedContext_CanDeserializeRequiredKeywordMembers()
    {
        var context = TestTomlSerializerContextRequiredInit.Default;
        var toml = """
            name = "Ada"
            """;

        var person = TomlSerializer.Deserialize(toml, context.GeneratedRequiredInitPerson);

        Assert.That(person, Is.Not.Null);
        Assert.That(person!.Name, Is.EqualTo("Ada"));
        Assert.That(person.Age, Is.EqualTo(42));
    }

    [Test]
    public void GeneratedContext_Throws_WhenRequiredKeywordMemberIsMissing()
    {
        var context = TestTomlSerializerContextRequiredInit.Default;
        var toml = """
            age = 37
            """;

        var exception = Assert.Throws<TomlException>(() => TomlSerializer.Deserialize(toml, context.GeneratedRequiredInitPerson));

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Message, Does.Contain("Missing required TOML key 'name'"));
        Assert.That(exception.Message, Does.Contain(typeof(GeneratedRequiredInitPerson).FullName));
    }

    [Test]
    public void GeneratedContext_Throws_WhenRequiredMemberIsMissing()
    {
        var context = TestTomlSerializerContextRequired.Default;
        var toml = """
            age = 37
            """;

        var exception = Assert.Throws<TomlException>(() => TomlSerializer.Deserialize(toml, context.GeneratedRequiredPerson));

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Message, Does.Contain("Missing required TOML key 'name'"));
        Assert.That(exception.Message, Does.Contain(typeof(GeneratedRequiredPerson).FullName));
        Assert.That(exception.Line, Is.GreaterThanOrEqualTo(1));
        Assert.That(exception.Column, Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void GeneratedContext_CanDeserializeConstructorBoundRequiredInitMembers()
    {
        var context = TestTomlSerializerContextCtorInitRequired.Default;
        var toml = """
            name = "Ada"
            age = 37
            """;

        var model = TomlSerializer.Deserialize(toml, context.GeneratedCtorInitRequiredPerson);

        Assert.That(model, Is.Not.Null);
        Assert.That(model!.Name, Is.EqualTo("Ada"));
        Assert.That(model.Age, Is.EqualTo(37));
    }

    [Test]
    public void GeneratedContext_PreservesConstructorDefaultsForMissingInitOnlyMembers()
    {
        var context = TestTomlSerializerContextCtorInitRequired.Default;
        var toml = """
            name = "Ada"
            """;

        var model = TomlSerializer.Deserialize(toml, context.GeneratedCtorInitRequiredPerson);

        Assert.That(model, Is.Not.Null);
        Assert.That(model!.Name, Is.EqualTo("Ada"));
        Assert.That(model.Age, Is.EqualTo(42));
    }

    [Test]
    public void GeneratedContext_CapturesJsonExtensionData_WhenReading()
    {
        var context = TestTomlSerializerContextExtensionData.Default;
        var toml = """
            name = "Ada"
            unknown = 1
            """;

        var model = TomlSerializer.Deserialize(toml, context.GeneratedExtensionDataPerson);

        Assert.That(model, Is.Not.Null);
        Assert.That(model!.Name, Is.EqualTo("Ada"));
        Assert.That(model.Extra, Is.Not.Null);
        Assert.That(model.Extra!.ContainsKey("unknown"), Is.True);
        Assert.That(model.Extra["unknown"], Is.InstanceOf<long>());
        Assert.That((long)model.Extra["unknown"]!, Is.EqualTo(1));
    }

    [Test]
    public void GeneratedContext_Throws_WhenExtensionDataKeyConflictsWithMemberKey_OnWrite()
    {
        var context = TestTomlSerializerContextExtensionData.Default;
        var model = new GeneratedExtensionDataPerson
        {
            Name = "Ada",
            Extra = new Dictionary<string, object?> { ["name"] = "from-extra" },
        };

        var exception = Assert.Throws<TomlException>(() => TomlSerializer.Serialize(model, context.GeneratedExtensionDataPerson));

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Message, Does.Contain("Extension data key"));
        Assert.That(exception.Message, Does.Contain("conflicts"));
    }

    [Test]
    public void GeneratedContext_CanDeserializeUsingJsonConstructor_AndDefaultValues()
    {
        var context = TestTomlSerializerContextConstructor.Default;
        var toml = """
            first_name = "Ada"
            """;

        var model = TomlSerializer.Deserialize(toml, context.GeneratedCtorPerson);

        Assert.That(model, Is.Not.Null);
        Assert.That(model!.FirstName, Is.EqualTo("Ada"));
        Assert.That(model.Age, Is.EqualTo(42));
    }

    [Test]
    public void GeneratedContext_Throws_WhenRequiredConstructorParameterIsMissing()
    {
        var context = TestTomlSerializerContextConstructorSelection.Default;
        var toml = """
            other = 1
            """;

        var exception = Assert.Throws<TomlException>(() => TomlSerializer.Deserialize(toml, context.GeneratedCtorSelectionPerson));

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Message, Does.Contain("Missing required constructor parameter 'name'"));
        Assert.That(exception.Message, Does.Contain(typeof(GeneratedCtorSelectionPerson).FullName));
        Assert.That(exception.Line, Is.GreaterThanOrEqualTo(1));
        Assert.That(exception.Column, Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void GeneratedContext_PrefersAnnotatedJsonConstructor_WhenMultipleAreAvailable()
    {
        var context = TestTomlSerializerContextConstructorSelection.Default;
        var toml = """
            name = "Ada"
            """;

        var model = TomlSerializer.Deserialize(toml, context.GeneratedCtorSelectionPerson);

        Assert.That(model, Is.Not.Null);
        Assert.That(model!.Name, Is.EqualTo("Ada"));
    }

    [Test]
    public void GeneratedContext_CanDeserializePolymorphicInterface()
    {
        var context = TestTomlSerializerContextPolymorphism.Default;
        var toml = """
            kind = "cat"
            name = "Ada"
            lives = 9
            """;

        var model = TomlSerializer.Deserialize(toml, context.IGeneratedAnimal);

        Assert.That(model, Is.Not.Null);
        Assert.That(model, Is.InstanceOf<GeneratedCat>());
        var cat = (GeneratedCat)model!;
        Assert.That(cat.Name, Is.EqualTo("Ada"));
        Assert.That(cat.Lives, Is.EqualTo(9));
    }

    [Test]
    public void GeneratedContext_Throws_WhenPolymorphicDiscriminatorIsMissing()
    {
        var context = TestTomlSerializerContextPolymorphism.Default;
        var toml = """
            name = "Ada"
            """;

        var exception = Assert.Throws<TomlException>(() => TomlSerializer.Deserialize(toml, context.IGeneratedAnimal));

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Message, Does.Contain("Missing discriminator key 'kind'"));
        Assert.That(exception.Message, Does.Contain(typeof(IGeneratedAnimal).FullName));
        Assert.That(exception.Line, Is.GreaterThanOrEqualTo(1));
        Assert.That(exception.Column, Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void GeneratedContext_CanSerializePolymorphicInterface()
    {
        var context = TestTomlSerializerContextPolymorphism.Default;
        IGeneratedAnimal model = new GeneratedDog { Name = "Rex", GoodBoy = true };

        var toml = TomlSerializer.Serialize(model, context.IGeneratedAnimal);

        Assert.That(toml, Does.Contain("kind = \"dog\""));
        Assert.That(toml, Does.Contain("name = \"Rex\""));
        Assert.That(toml, Does.Contain("goodBoy = true"));
    }

    [Test]
    public void GeneratedContext_CanDeserializeNestedPolymorphicTables()
    {
        var context = TestTomlSerializerContextTwoLevelPolymorphism.Default;
        var toml = """
            [depart]
            "$type" = "dd1"
            name = "this is depart1"
            field1 = "depart 1 field"

            [depart.group]
            "$type" = "gg2"
            name = "this is group 2"
            field2 = "group 2 field"
            """;

        var model = TomlSerializer.Deserialize(toml, context.GeneratedTwoLevelPolymorphicConfig);

        Assert.That(model, Is.Not.Null);
        Assert.That(model!.Depart, Is.InstanceOf<GeneratedDepart1>());
        var depart = (GeneratedDepart1)model.Depart;
        Assert.That(depart.Name, Is.EqualTo("this is depart1"));
        Assert.That(depart.Field1, Is.EqualTo("depart 1 field"));
        Assert.That(depart.Group, Is.InstanceOf<GeneratedGroup2>());
        var group = (GeneratedGroup2)depart.Group;
        Assert.That(group.Name, Is.EqualTo("this is group 2"));
        Assert.That(group.Field2, Is.EqualTo("group 2 field"));
    }

    [Test]
    public void GeneratedContext_CanSerializePoco()
    {
        var context = TestTomlSerializerContext.Default;
        var toml = TomlSerializer.Serialize(new GeneratedPerson { Name = "Ada", Age = 37 }, context.GeneratedPerson);
        var roundtrip = TomlSerializer.Deserialize(toml, context.GeneratedPerson);

        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Name, Is.EqualTo("Ada"));
        Assert.That(roundtrip.Age, Is.EqualTo(37));
    }

    [Test]
    public void GeneratedContext_InvokesLifecycleCallbacks()
    {
        var context = TestTomlSerializerContextCallbacks.Default;
        var original = new GeneratedCallbackPerson { Name = "Ada" };
        var toml = TomlSerializer.Serialize(original, context.GeneratedCallbackPerson);

        Assert.That(original.OnSerializingCount, Is.EqualTo(1));
        Assert.That(original.OnSerializedCount, Is.EqualTo(1));
        Assert.That(original.OnDeserializingCount, Is.EqualTo(0));
        Assert.That(original.OnDeserializedCount, Is.EqualTo(0));

        var roundtrip = TomlSerializer.Deserialize(toml, context.GeneratedCallbackPerson);

        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Name, Is.EqualTo("Ada"));
        Assert.That(roundtrip.OnDeserializingCount, Is.EqualTo(1));
        Assert.That(roundtrip.OnDeserializedCount, Is.EqualTo(1));
        Assert.That(roundtrip.NameWasAlreadyAssignedInOnDeserializing, Is.False);
        Assert.That(roundtrip.NameSeenInOnDeserialized, Is.EqualTo("Ada"));
    }

    [Test]
    public void GeneratedContext_CanHandleIntProperties()
    {
        var context = TestTomlSerializerContextInt.Default;
        var toml = """
            age = 37
            """;

        var person = TomlSerializer.Deserialize(toml, context.GeneratedIntPerson);

        Assert.That(person, Is.Not.Null);
        Assert.That(person!.Age, Is.EqualTo(37));
    }

    [Test]
    public void GeneratedContext_CanApplySnakeCaseNamingPolicy()
    {
        var context = TestTomlSerializerContextSnakeCase.Default;
        var toml = """
            first_name = "Ada"
            """;

        var person = TomlSerializer.Deserialize(toml, context.GeneratedSnakePerson);

        Assert.That(person, Is.Not.Null);
        Assert.That(person!.FirstName, Is.EqualTo("Ada"));
    }

    [Test]
    public void GeneratedContext_CanSerializeAndDeserializeInheritedProperties()
    {
        var context = TestTomlSerializerContextInheritedMembers.Default;
        var original = new GeneratedDerivedOptions
        {
            Base = "shared",
            Derived = "leaf",
        };

        var toml = TomlSerializer.Serialize(original, context);
        var roundtrip = TomlSerializer.Deserialize<GeneratedDerivedOptions>(toml, context);

        Assert.That(toml, Does.Contain("baseValue = \"shared\""));
        Assert.That(toml, Does.Contain("derivedValue = \"leaf\""));
        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Base, Is.EqualTo("shared"));
        Assert.That(roundtrip.Derived, Is.EqualTo("leaf"));
    }

    [Test]
    public void GeneratedContext_CanDeserializeOverriddenProperties_WithInheritedJsonPropertyName()
    {
        var context = TestTomlSerializerContextOverriddenMembers.Default;
        var toml = """
            baseValue = "shared"
            derivedValue = "leaf"
            """;

        var roundtrip = TomlSerializer.Deserialize<GeneratedOverriddenDerivedOptions>(toml, context);

        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Base, Is.EqualTo("shared"));
        Assert.That(roundtrip.Derived, Is.EqualTo("leaf"));
    }

    [Test]
    public void GeneratedContext_CanSerializeOverriddenProperties_WithInheritedJsonPropertyName()
    {
        var context = TestTomlSerializerContextOverriddenMembers.Default;
        var original = new GeneratedOverriddenDerivedOptions
        {
            Base = "shared",
            Derived = "leaf",
        };

        var toml = TomlSerializer.Serialize(original, context);

        Assert.That(toml, Does.Contain("baseValue = \"shared\""));
        Assert.That(toml, Does.Contain("derivedValue = \"leaf\""));
    }

    [Test]
    public void GeneratedContext_AppliesTomlSourceGenerationOptions()
    {
        var context = TestTomlSerializerContextWithOptions.Default;
        var options = context.Options;

        Assert.That(options.WriteIndented, Is.False);
        Assert.That(options.IndentSize, Is.EqualTo(4));
        Assert.That(options.NewLine, Is.EqualTo(TomlNewLineKind.CrLf));
        Assert.That(options.PropertyNameCaseInsensitive, Is.True);
        Assert.That(options.DefaultIgnoreCondition, Is.EqualTo(TomlIgnoreCondition.Never));
        Assert.That(options.DuplicateKeyHandling, Is.EqualTo(TomlDuplicateKeyHandling.LastWins));
        Assert.That(options.MaxDepth, Is.EqualTo(16));
        Assert.That(options.MappingOrder, Is.EqualTo(TomlMappingOrderPolicy.OrderThenAlphabetical));
        Assert.That(options.DottedKeyHandling, Is.EqualTo(TomlDottedKeyHandling.Expand));
        Assert.That(options.RootValueHandling, Is.EqualTo(TomlRootValueHandling.WrapInRootKey));
        Assert.That(options.RootValueKeyName, Is.EqualTo("root"));
        Assert.That(options.InlineTablePolicy, Is.EqualTo(TomlInlineTablePolicy.WhenSmall));
        Assert.That(options.TableArrayStyle, Is.EqualTo(TomlTableArrayStyle.InlineArrayOfTables));
        Assert.That(options.Converters, Has.Count.EqualTo(1));
        Assert.That(options.Converters[0], Is.InstanceOf<GeneratedOptionsConverter>());
    }

    [Test]
    public void GeneratedContext_UsesTomlSourceGenerationOptionsConverters_ForNestedTypes()
    {
        var context = TestTomlSerializerContextWithConverter.Default;
        var toml = "Value = \"hello\"";

        var fromContext = TomlSerializer.Deserialize<GeneratedConvertedScalarHolder>(toml, context);
        var fromTypeInfo = TomlSerializer.Deserialize(toml, context.GeneratedConvertedScalarHolder);
        var fromResolverOptions = TomlSerializer.Deserialize<GeneratedConvertedScalarHolder>(
            toml,
            new TomlSerializerOptions { TypeInfoResolver = context });
        var roundtripToml = TomlSerializer.Serialize(
            new GeneratedConvertedScalarHolder { Value = new GeneratedConvertedScalar { Text = "world" } },
            context.GeneratedConvertedScalarHolder);

        Assert.That(fromContext, Is.Not.Null);
        Assert.That(fromContext!.Value.Text, Is.EqualTo("hello"));
        Assert.That(fromTypeInfo, Is.Not.Null);
        Assert.That(fromTypeInfo!.Value.Text, Is.EqualTo("hello"));
        Assert.That(fromResolverOptions, Is.Not.Null);
        Assert.That(fromResolverOptions!.Value.Text, Is.EqualTo("hello"));
        Assert.That(roundtripToml, Does.Contain("Value = \"world\""));
    }

    [Test]
    public void GeneratedContext_UsesRuntimeConverters_ForGeneratedMembers()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var optionalId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var context = TestTomlSerializerContext.Default;
        var options = context.Options with
        {
            Converters =
            [
                new RuntimeGuidConverter("ref:id", id),
                new RuntimeNullableGuidConverter("ref:optional-id", optionalId),
            ],
        };

        var value = TomlSerializer.Deserialize<GeneratedRuntimeConverterHolder>(
            "id = \"ref:id\"\noptionalId = \"ref:optional-id\"",
            options);
        var toml = TomlSerializer.Serialize(
            new GeneratedRuntimeConverterHolder { Id = id, OptionalId = optionalId },
            options);

        Assert.That(value, Is.Not.Null);
        Assert.That(value!.Id, Is.EqualTo(id));
        Assert.That(value.OptionalId, Is.EqualTo(optionalId));
        Assert.That(toml, Does.Contain("id = \"ref:id\""));
        Assert.That(toml, Does.Contain("optionalId = \"ref:optional-id\""));
    }

    [Test]
    public void GeneratedContext_ResolvesRuntimeConverters_WhenTypeInfoIsInitialized()
    {
        var id = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var factory = new CountingRuntimeGuidConverterFactory("ref:id", id);
        var context = TestTomlSerializerContext.Default;
        var options = context.Options with { Converters = [factory] };

        var typeInfo = (TomlTypeInfo<GeneratedRuntimeConverterHolder>)context.GetTypeInfo(typeof(GeneratedRuntimeConverterHolder), options)!;
        var canConvertCount = factory.CanConvertCount;
        var createConverterCount = factory.CreateConverterCount;

        var toml = TomlSerializer.Serialize(new GeneratedRuntimeConverterHolder { Id = id }, typeInfo);
        var value = TomlSerializer.Deserialize("id = \"ref:id\"", typeInfo);

        Assert.That(canConvertCount, Is.GreaterThan(0));
        Assert.That(createConverterCount, Is.GreaterThan(0));
        Assert.That(factory.CanConvertCount, Is.EqualTo(canConvertCount));
        Assert.That(factory.CreateConverterCount, Is.EqualTo(createConverterCount));
        Assert.That(toml, Does.Contain("id = \"ref:id\""));
        Assert.That(value, Is.Not.Null);
        Assert.That(value!.Id, Is.EqualTo(id));
    }

    [Test]
    public void GeneratedContext_GeneratesTransitiveMemberTypes()
    {
        var context = TestTomlSerializerContextTransitive.Default;
        var value = new GeneratedTransitiveConfig
        {
            Foo = new GeneratedTransitiveBar
            {
                Baz = new GeneratedTransitiveBaz { Value = "nested" },
            },
            Bars =
            [
                new GeneratedTransitiveBar
                {
                    Baz = new GeneratedTransitiveBaz { Value = "collection" },
                },
            ],
            Matrix =
            [
                [new GeneratedTransitiveBaz { Value = "a" }],
                [new GeneratedTransitiveBaz { Value = "b" }],
            ],
            BazByName =
            {
                ["first"] = new GeneratedTransitiveBaz { Value = "dictionary" },
            },
            Dynamic = new TomlArray { "node" },
            DynamicList = [1, "two"],
            DynamicMap =
            {
                ["answer"] = 3,
                ["items"] = new TomlArray { "x", 4 },
            },
        };

        var toml = TomlSerializer.Serialize(value, context.GeneratedTransitiveConfig);
        var roundtrip = TomlSerializer.Deserialize(toml, context.GeneratedTransitiveConfig);

        Assert.That(context.GetTypeInfo(typeof(GeneratedTransitiveBar), context.Options), Is.Not.Null);
        Assert.That(context.GetTypeInfo(typeof(GeneratedTransitiveBaz), context.Options), Is.Not.Null);
        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Foo?.Baz?.Value, Is.EqualTo("nested"));
        Assert.That(roundtrip.Bars[0].Baz?.Value, Is.EqualTo("collection"));
        Assert.That(roundtrip.Matrix[1][0].Value, Is.EqualTo("b"));
        Assert.That(roundtrip.BazByName["first"].Value, Is.EqualTo("dictionary"));
        Assert.That(roundtrip.Dynamic, Is.TypeOf<TomlArray>());
        Assert.That((TomlArray)roundtrip.Dynamic, Is.EqualTo(new TomlArray { "node" }));
        Assert.That(roundtrip.DynamicList, Is.EqualTo(new object[] { 1L, "two" }));
        Assert.That(roundtrip.DynamicMap["answer"], Is.EqualTo(3L));
        Assert.That(roundtrip.DynamicMap["items"], Is.EqualTo(new TomlArray { "x", 4L }));
    }

    [Test]
    public void GeneratedContext_CanHandleImmutableAndSetCollections()
    {
        var context = TestTomlSerializerContextCollections.Default;
        var toml = """
            numbers = [1, 2]
            names = ["a", "b"]
            ids = [1, 2, 1]
            tags = ["x", "y", "x"]
            values = [10, 20, 10]
            readOnly = [3, 4, 3]
            """;

        var payload = TomlSerializer.Deserialize(toml, context.GeneratedCollectionsPayload);

        Assert.That(payload, Is.Not.Null);
        Assert.That(payload!.Numbers.Length, Is.EqualTo(2));
        Assert.That(payload.Numbers[0], Is.EqualTo(1));
        Assert.That(payload.Numbers[1], Is.EqualTo(2));
        Assert.That(payload.Names, Is.Not.Null);
        Assert.That(payload.Names!, Has.Count.EqualTo(2));
        Assert.That(payload.Ids, Is.Not.Null);
        Assert.That(payload.Ids!, Has.Count.EqualTo(2));
        Assert.That(payload.Tags, Is.Not.Null);
        Assert.That(payload.Tags!, Has.Count.EqualTo(2));
        Assert.That(payload.Values, Is.Not.Null);
        Assert.That(payload.Values!, Has.Count.EqualTo(2));
#if NET
        Assert.That(payload.ReadOnly, Is.EquivalentTo(new[] { 3, 4 }));
#endif

        var roundtripToml = TomlSerializer.Serialize(payload, context.GeneratedCollectionsPayload);
        var roundtrip = TomlSerializer.Deserialize(roundtripToml, context.GeneratedCollectionsPayload);

        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Numbers, Is.EqualTo(payload.Numbers));
        Assert.That(roundtrip.Names, Is.EqualTo(payload.Names));
        Assert.That(roundtrip.Ids, Is.EqualTo(payload.Ids));
        Assert.That(roundtrip.Tags, Is.Not.Null);
        Assert.That(roundtrip.Tags!.SetEquals(payload.Tags!), Is.True);
        Assert.That(roundtrip.Values, Is.Not.Null);
        Assert.That(roundtrip.Values!.SetEquals(payload.Values!), Is.True);
#if NET
        Assert.That(roundtrip.ReadOnly, Is.EquivalentTo(payload.ReadOnly!));
#endif
    }

    [Test]
    public void GeneratedContext_CanHandleNullableValueTypes()
    {
        var context = TestTomlSerializerContextNullables.Default;
        var toml = """
            count = 1
            when = 1979-05-27T07:32:00Z
            """;

        var payload = TomlSerializer.Deserialize(toml, context.GeneratedNullablePayload);

        Assert.That(payload, Is.Not.Null);
        Assert.That(payload!.Count, Is.EqualTo(1));
        Assert.That(payload.When, Is.Not.Null);

        var roundtripToml = TomlSerializer.Serialize(payload, context.GeneratedNullablePayload);
        var roundtrip = TomlSerializer.Deserialize(roundtripToml, context.GeneratedNullablePayload);

        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Count, Is.EqualTo(payload.Count));
        Assert.That(roundtrip.When, Is.EqualTo(payload.When));
    }

    [Test]
    public void GeneratedContext_CanHandleNullableReferenceTypes()
    {
        var context = TestTomlSerializerContextNullableReferences.Default;

        var emptyPayload = TomlSerializer.Deserialize("", context.GeneratedNullableReferencePayload);

        Assert.That(emptyPayload, Is.Not.Null);
        Assert.That(emptyPayload!.NullableMock, Is.Null);
        Assert.That(emptyPayload.NonNullableMock, Is.EqualTo(string.Empty));

        var toml = """
            nullableMock = "hello"
            nonNullableMock = "world"
            """;

        var payload = TomlSerializer.Deserialize(toml, context.GeneratedNullableReferencePayload);

        Assert.That(payload, Is.Not.Null);
        Assert.That(payload!.NullableMock, Is.EqualTo("hello"));
        Assert.That(payload.NonNullableMock, Is.EqualTo("world"));
    }

    [Test]
    public void GeneratedContext_IncludesInternalProperty_WithTomlInclude()
    {
        var context = TestTomlSerializerContextIncludedInternalProperty.Default;

        var toml = TomlSerializer.Serialize(new GeneratedIncludedInternalPropertyPayload(), context.GeneratedIncludedInternalPropertyPayload);
        var roundtrip = TomlSerializer.Deserialize("myProperty = false\n", context.GeneratedIncludedInternalPropertyPayload);

        Assert.That(toml, Does.Contain("myProperty = true"));
        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.MyProperty, Is.False);
    }

    [Test]
    public void GeneratedContext_IncludesPrivateProperty_WithTomlInclude_WhenWriting()
    {
        var context = TestTomlSerializerContextIncludedPrivateProperty.Default;

        var toml = TomlSerializer.Serialize(new GeneratedIncludedPrivatePropertyPayload(), context.GeneratedIncludedPrivatePropertyPayload);

        Assert.That(toml, Does.Contain("myProperty = true"));
    }

    [Test]
    public void GeneratedContext_CanHandleEnumsAndUntypedObjects()
    {
        var context = TestTomlSerializerContextEnumsAndObjects.Default;
        var toml = """
            kind = "a"
            value = 1
            """;

        var payload = TomlSerializer.Deserialize(toml, context.GeneratedEnumAndObjectPayload);

        Assert.That(payload, Is.Not.Null);
        Assert.That(payload!.Kind, Is.EqualTo(GeneratedEnumKind.A));
        Assert.That(payload.Value, Is.InstanceOf<long>());
        Assert.That((long)payload.Value!, Is.EqualTo(1));

        var roundtripToml = TomlSerializer.Serialize(payload, context.GeneratedEnumAndObjectPayload);
        var roundtrip = TomlSerializer.Deserialize(roundtripToml, context.GeneratedEnumAndObjectPayload);

        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Kind, Is.EqualTo(payload.Kind));
        Assert.That(roundtrip.Value, Is.EqualTo(payload.Value));
    }

    [Test]
    public void GeneratedContext_PlainObject_ThrowsLikeReflection()
    {
        var payload = new GeneratedEnumAndObjectPayload { Value = new object() };
        var context = new TestTomlSerializerContextEnumsAndObjects(new BoundedObjectConverter(handleObject: false));

        var reflection = Assert.Throws<TomlException>(() => TomlSerializer.Serialize(payload));
        var generated = Assert.Throws<TomlException>(() => TomlSerializer.Serialize(payload, context.GeneratedEnumAndObjectPayload));

        Assert.That(reflection!.Message, Does.Contain("An untyped System.Object instance cannot be represented as TOML"));
        Assert.That(generated!.Message, Is.EqualTo(reflection.Message));
    }

    [Test]
    public void GeneratedContext_PlainObject_UsesCustomConverter()
    {
        var payload = new GeneratedEnumAndObjectPayload { Value = new object() };
        var context = new TestTomlSerializerContextEnumsAndObjects(new BoundedObjectConverter(handleObject: true));

        var toml = TomlSerializer.Serialize(payload, context.GeneratedEnumAndObjectPayload);

        Assert.That(toml, Does.Contain("value = \"custom\""));
    }

    private sealed class BoundedObjectConverter(bool handleObject) : TomlConverter
    {
        private bool _seenObject;

        public override bool CanConvert(Type typeToConvert)
        {
            if (typeToConvert != typeof(object))
            {
                return false;
            }

            // Stop recursive dispatch before it can overflow the test host's stack.
            if (_seenObject)
            {
                throw new InvalidOperationException("Re-entered the untyped object converter.");
            }

            _seenObject = true;
            return handleObject;
        }

        public override object? Read(TomlReader reader, Type typeToConvert) => throw new NotSupportedException();

        public override void Write(TomlWriter writer, object? value) => writer.WriteStringValue("custom");
    }

    [Test]
    public void GeneratedContext_CanHandleTomlObjectProperties()
    {
        var context = TestTomlSerializerContextTomlObject.Default;
        var toml = """
            [node]
            answer = 42
            """;

        var payload = TomlSerializer.Deserialize(toml, context.GeneratedTomlObjectPayload);

        Assert.That(payload, Is.Not.Null);
        Assert.That(payload!.Node, Is.InstanceOf<TomlTable>());
        Assert.That(((TomlTable)payload.Node!)["answer"], Is.EqualTo(42L));

        payload.Node = new TomlArray { "x", 2L };
        var roundtripToml = TomlSerializer.Serialize(payload, context.GeneratedTomlObjectPayload);
        var roundtrip = TomlSerializer.Deserialize(roundtripToml, context.GeneratedTomlObjectPayload);

        Assert.That(roundtripToml, Does.Contain("node = [\"x\", 2]"));
        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Node, Is.InstanceOf<TomlArray>());
        Assert.That((TomlArray)roundtrip.Node!, Is.EqualTo(new TomlArray { "x", 2L }));
    }

    [TestCase(typeof(TomlTable))]
    [TestCase(typeof(TomlArray))]
    [TestCase(typeof(TomlTableArray))]
    public void Serialize_NullTomlContainer_ThrowsTomlException(Type type)
    {
        Assert.Throws<TomlException>(() => TomlSerializer.Serialize((object?)null, type));
        Assert.Throws<TomlException>(() => TomlSerializer.Serialize((object?)null, type, TestTomlSerializerContextTomlContainers.Default));
    }

    [Test]
    public void GeneratedContext_CanSerializeTomlContainerProperties()
    {
        var payload = new GeneratedTomlContainersPayload
        {
            Table = new TomlTable { ["nested"] = new TomlTable { ["answer"] = 42L } },
            Array = new TomlArray { "x", 2L },
            Tables = new TomlTableArray { new TomlTable { ["name"] = "a" } },
        };

        var toml = TomlSerializer.Serialize(payload, TestTomlSerializerContextTomlContainers.Default.GeneratedTomlContainersPayload);

        Assert.That(toml, Is.EqualTo(TomlSerializer.Serialize(payload)));
    }

    [Test]
    public void GeneratedContext_EnumWithJsonStringEnumConverter_UsesStrings()
    {
        var context = TestTomlSerializerContextStringEnums.Default;

        var toml = TomlSerializer.Serialize(new GeneratedStringEnumPayload(), context.GeneratedStringEnumPayload);
        var roundtrip = TomlSerializer.Deserialize(toml, context.GeneratedStringEnumPayload);

        Assert.That(toml, Does.Contain("order = [\"LogLevel\", \"Time\", \"Component\"]"));
        Assert.That(roundtrip, Is.Not.Null);
        Assert.That(roundtrip!.Order, Is.EqualTo(new[]
        {
            GeneratedStringEnumKind.LogLevel,
            GeneratedStringEnumKind.Time,
            GeneratedStringEnumKind.Component,
        }));
    }

    // --- Feature 1: Default Derived Type (source-gen) ---

    [Test]
    public void GeneratedContext_DefaultDerivedType_Serialize_OmitsDiscriminator()
    {
        var context = TestTomlSerializerContextDefaultDerivedType.Default;
        GeneratedDefaultShape model = new GeneratedDefaultCircle { Color = "red", Radius = 5.0 };
        var toml = TomlSerializer.Serialize(model, context.GeneratedDefaultShape);

        Assert.That(toml, Does.Not.Contain("type"));
        Assert.That(toml, Does.Contain("color = \"red\""));
        Assert.That(toml, Does.Contain("radius = 5"));
    }

    [Test]
    public void GeneratedContext_DefaultDerivedType_Serialize_WritesDiscriminator_ForNonDefault()
    {
        var context = TestTomlSerializerContextDefaultDerivedType.Default;
        GeneratedDefaultShape model = new GeneratedDefaultSquare { Color = "blue", Side = 3.0 };
        var toml = TomlSerializer.Serialize(model, context.GeneratedDefaultShape);

        Assert.That(toml, Does.Contain("type = \"square\""));
        Assert.That(toml, Does.Contain("color = \"blue\""));
        Assert.That(toml, Does.Contain("side = 3"));
    }

    [Test]
    public void GeneratedContext_DefaultDerivedType_Deserialize_MissingDiscriminator()
    {
        var context = TestTomlSerializerContextDefaultDerivedType.Default;
        var toml = """
            color = "red"
            radius = 5.0
            """;

        var result = TomlSerializer.Deserialize(toml, context.GeneratedDefaultShape);

        Assert.That(result, Is.TypeOf<GeneratedDefaultCircle>());
        var circle = (GeneratedDefaultCircle)result!;
        Assert.That(circle.Color, Is.EqualTo("red"));
        Assert.That(circle.Radius, Is.EqualTo(5.0));
    }

    [Test]
    public void GeneratedContext_DefaultDerivedType_Deserialize_UnknownDiscriminator()
    {
        var context = TestTomlSerializerContextDefaultDerivedType.Default;
        var toml = """
            type = "triangle"
            color = "green"
            """;

        var result = TomlSerializer.Deserialize(toml, context.GeneratedDefaultShape);

        Assert.That(result, Is.TypeOf<GeneratedDefaultCircle>());
        Assert.That(((GeneratedDefaultCircle)result!).Color, Is.EqualTo("green"));
    }

    [Test]
    public void GeneratedContext_DefaultDerivedType_Roundtrip()
    {
        var context = TestTomlSerializerContextDefaultDerivedType.Default;
        GeneratedDefaultShape original = new GeneratedDefaultCircle { Color = "red", Radius = 5.0 };
        var toml = TomlSerializer.Serialize(original, context.GeneratedDefaultShape);
        var result = TomlSerializer.Deserialize(toml, context.GeneratedDefaultShape);

        Assert.That(result, Is.TypeOf<GeneratedDefaultCircle>());
        var circle = (GeneratedDefaultCircle)result!;
        Assert.That(circle.Color, Is.EqualTo("red"));
        Assert.That(circle.Radius, Is.EqualTo(5.0));
    }

    // --- Feature 2: UnknownDerivedTypeHandling on attribute (source-gen) ---

    [Test]
    public void GeneratedContext_UnknownDiscriminator_FallbackViaTomlAttribute()
    {
        var context = TestTomlSerializerContextAttrFallback.Default;
        var toml = """
            kind = "unknown"
            name = "test"
            """;

        var result = TomlSerializer.Deserialize(toml, context.GeneratedAttrFallbackBase);

        Assert.That(result, Is.TypeOf<GeneratedAttrFallbackBase>());
        Assert.That(result!.Name, Is.EqualTo("test"));
    }

    [Test]
    public void GeneratedContext_UnknownDiscriminator_FallbackViaJsonAttribute()
    {
        var context = TestTomlSerializerContextJsonAttrFallback.Default;
        var toml = """
            kind = "unknown"
            name = "test"
            """;

        var result = TomlSerializer.Deserialize(toml, context.GeneratedJsonAttrFallbackBase);

        Assert.That(result, Is.TypeOf<GeneratedJsonAttrFallbackBase>());
        Assert.That(result!.Name, Is.EqualTo("test"));
    }

    // --- Feature 3: Integer Discriminators (source-gen) ---

    [Test]
    public void GeneratedContext_IntDiscriminator_Serialize()
    {
        var context = TestTomlSerializerContextIntDiscriminator.Default;
        GeneratedIntDiscrimShape model = new GeneratedIntDiscrimCircle { Color = "red", Radius = 5.0 };
        var toml = TomlSerializer.Serialize(model, context.GeneratedIntDiscrimShape);

        Assert.That(toml, Does.Contain("type = \"1\""));
        Assert.That(toml, Does.Contain("color = \"red\""));
        Assert.That(toml, Does.Contain("radius = 5"));
    }

    [Test]
    public void GeneratedContext_IntDiscriminator_Deserialize()
    {
        var context = TestTomlSerializerContextIntDiscriminator.Default;
        var toml = """
            type = "2"
            color = "blue"
            side = 3.0
            """;

        var result = TomlSerializer.Deserialize(toml, context.GeneratedIntDiscrimShape);

        Assert.That(result, Is.TypeOf<GeneratedIntDiscrimSquare>());
        var square = (GeneratedIntDiscrimSquare)result!;
        Assert.That(square.Color, Is.EqualTo("blue"));
        Assert.That(square.Side, Is.EqualTo(3.0));
    }

    [Test]
    public void GeneratedContext_IntDiscriminator_Roundtrip()
    {
        var context = TestTomlSerializerContextIntDiscriminator.Default;
        GeneratedIntDiscrimShape original = new GeneratedIntDiscrimCircle { Color = "red", Radius = 5.0 };
        var toml = TomlSerializer.Serialize(original, context.GeneratedIntDiscrimShape);
        var result = TomlSerializer.Deserialize(toml, context.GeneratedIntDiscrimShape);

        Assert.That(result, Is.TypeOf<GeneratedIntDiscrimCircle>());
        var circle = (GeneratedIntDiscrimCircle)result!;
        Assert.That(circle.Color, Is.EqualTo("red"));
        Assert.That(circle.Radius, Is.EqualTo(5.0));
    }
}

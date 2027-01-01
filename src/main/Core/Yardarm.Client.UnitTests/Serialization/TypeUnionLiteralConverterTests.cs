#nullable enable

using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using FluentAssertions;
using RootNamespace.Models;
using RootNamespace.Serialization;
using RootNamespace.Serialization.Literals;
using RootNamespace.Serialization.Literals.Converters;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization;

public class TypeUnionLiteralConverterTests
{
    private static readonly Guid s_guid = Guid.Parse("5a7e939f-1b1c-4e6f-9f3c-2b2c5f6a7d8e");

    #region TryRead

    [Theory]
    // Guid
    [InlineData("5a7e939f-1b1c-4e6f-9f3c-2b2c5f6a7d8e", typeof(Guid), null)]
    [InlineData("5A7E939F-1B1C-4E6F-9F3C-2B2C5F6A7D8E", typeof(Guid), null)]
    // Integers
    [InlineData("0", typeof(int), "int32")]
    [InlineData("-5", typeof(int), "int32")]
    [InlineData("2147483648", typeof(long), "int64")]
    [InlineData("255", typeof(byte), "uint8")]
    // Floating point
    [InlineData("1", typeof(double), null)]
    [InlineData("1.5", typeof(decimal), "decimal")]
    [InlineData("-0.5e-3", typeof(double), null)]
    [InlineData("1E+20", typeof(float), "float")]
    // Boolean
    [InlineData("true", typeof(bool), null)]
    [InlineData("false", typeof(bool), null)]
    // Dates and times
    [InlineData("2024-01-02", typeof(DateOnly), "date")]
    [InlineData("2024-01-02", typeof(DateTime), "date")]
    [InlineData("2024-01-02T03:04:05Z", typeof(DateTimeOffset), "date-time")]
    [InlineData("2024-01-02t03:04:05.678+01:00", typeof(DateTimeOffset), "date-time")]
    [InlineData("03:04:05", typeof(TimeOnly), "partial-time")]
    [InlineData("03:04:05.1234567", typeof(TimeSpan), "partial-time")]
    [InlineData("1.03:04:05", typeof(TimeSpan), "date-span")]
    // Others
    [InlineData("https://example.com/", typeof(Uri), "uri")]
    [InlineData("in-progress", typeof(TestEnum), null)]
    [InlineData("", typeof(string), null)]
    [InlineData("5", typeof(string), null)]
    public void TryRead_ValidValue_ReturnsSameValueAsRead(string value, Type type, string? format)
    {
        // Act

        (bool isValid, object? result, object? expected) = TryRead(value, type, format);

        // Assert

        isValid.Should().BeTrue();
        result.Should().Be(expected);
    }

    [Theory]
    // Guid forms which aren't a UUID
    [InlineData("5a7e939f1b1c4e6f9f3c2b2c5f6a7d8e", typeof(Guid), null)]
    [InlineData("{5a7e939f-1b1c-4e6f-9f3c-2b2c5f6a7d8e}", typeof(Guid), null)]
    [InlineData(" 5a7e939f-1b1c-4e6f-9f3c-2b2c5f6a7d8e", typeof(Guid), null)]
    [InlineData("5", typeof(Guid), null)]
    // Not JSON numbers
    [InlineData("", typeof(int), "int32")]
    [InlineData("-", typeof(int), "int32")]
    [InlineData("007", typeof(int), "int32")]
    [InlineData("+5", typeof(int), "int32")]
    [InlineData(" 5", typeof(int), "int32")]
    [InlineData("1.0", typeof(int), "int32")]
    [InlineData("2147483648", typeof(int), "int32")]
    [InlineData("-1", typeof(uint), "uint32")]
    [InlineData("1,000", typeof(double), null)]
    [InlineData("1.", typeof(double), null)]
    [InlineData(".5", typeof(double), null)]
    [InlineData("1e", typeof(double), null)]
    [InlineData("NaN", typeof(double), null)]
    [InlineData("1e999", typeof(double), null)]
    [InlineData("1e999", typeof(float), "float")]
    // Boolean
    [InlineData("True", typeof(bool), null)]
    [InlineData("1", typeof(bool), null)]
    // Dates and times
    [InlineData("2024-01-02T03:04:05Z", typeof(DateOnly), "date")]
    [InlineData("2024-01-02", typeof(DateTimeOffset), "date-time")]
    [InlineData("1.5", typeof(DateTimeOffset), "date-time")]
    [InlineData("May 1", typeof(DateTimeOffset), "date-time")]
    [InlineData("2024-13-02T03:04:05Z", typeof(DateTimeOffset), "date-time")]
    [InlineData("", typeof(TimeOnly), "partial-time")]
    [InlineData("5", typeof(TimeOnly), "partial-time")]
    [InlineData("1.03:04:05", typeof(TimeOnly), "partial-time")]
    [InlineData("-03:04:05", typeof(TimeOnly), "partial-time")]
    [InlineData("5", typeof(TimeSpan), "date-span")]
    // Others
    [InlineData("abc", typeof(Uri), "uri")]
    [InlineData("/abc", typeof(Uri), "uri")]
    [InlineData("/abc:def", typeof(Uri), "uri")]
    [InlineData("InProgress", typeof(TestEnum), null)]
    [InlineData("0", typeof(TestEnum), null)]
    public void TryRead_InvalidValue_ReturnsFalse(string value, Type type, string? format)
    {
        // Act

        (bool isValid, _, _) = TryRead(value, type, format);

        // Assert

        isValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("5", true)]
    [InlineData("abc", false)]
    [InlineData("99999999999", false)]
    public void TryRead_NotOverridden_CallsRead(string value, bool expected)
    {
        // Arrange

        var converter = new CustomConverter();

        // Act

        bool result = converter.TryRead(value, default, out _);

        // Assert

        result.Should().Be(expected);
    }

    #endregion

    #region Union

    [Fact]
    public void Read_Integer_ReturnsIntegerCase()
    {
        // Act

        PetId result = LiteralSerializer.Deserialize<PetId>("5");

        // Assert

        result.Value.Should().Be(5L);
    }

    [Fact]
    public void Read_Uuid_ReturnsGuidCase()
    {
        // Act

        PetId result = LiteralSerializer.Deserialize<PetId>(s_guid.ToString());

        // Assert

        result.Value.Should().Be(s_guid);
    }

    [Theory]
    [InlineData("true", typeof(bool))]
    [InlineData("5", typeof(byte))]
    [InlineData("300", typeof(int))]
    [InlineData("3000000000", typeof(long))]
    [InlineData("1.5", typeof(decimal))]
    [InlineData("1e300", typeof(double))]
    [InlineData("in-progress", typeof(TestEnum))]
    [InlineData("5a7e939f-1b1c-4e6f-9f3c-2b2c5f6a7d8e", typeof(Guid))]
    [InlineData("https://example.com/", typeof(Uri))]
    [InlineData("other", typeof(string))]
    public void Read_ManyCases_ReturnsMostSpecificCase(string value, Type expectedType)
    {
        // Act

        ManyCases result = LiteralSerializer.Deserialize<ManyCases>(value);

        // Assert

        result.Value.Should().BeOfType(expectedType);
        LiteralSerializer.Serialize(result).Should().NotBeEmpty();
    }

    [Theory]
    [InlineData("in-progress", typeof(TestEnum))]
    [InlineData("large", typeof(OtherEnum))]
    [InlineData("other", typeof(TestExtensibleEnum))]
    public void Read_EnumCases_ReturnsMostSpecificCase(string value, Type expectedType)
    {
        // Act

        EnumCases result = LiteralSerializer.Deserialize<EnumCases>(value);

        // Assert

        result.Value.Should().BeOfType(expectedType);
        LiteralSerializer.Serialize(result).Should().Be(value);
    }

    [Fact]
    public void Read_NoMatchingCase_ThrowsFormatException()
    {
        // Act

        Action act = () => LiteralSerializer.Deserialize<PetId>("abc");

        // Assert

        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void Read_NullableUnion_ReturnsNullOrCase()
    {
        // Act

        PetId? nullResult = LiteralSerializer.Deserialize<PetId?>(null);
        PetId? result = LiteralSerializer.Deserialize<PetId?>("5");

        // Assert

        nullResult.Should().BeNull();
        result!.Value.Value.Should().Be(5L);
    }

    [Fact]
    public void Write_AnyCase_WritesValue()
    {
        // Act

        string integer = LiteralSerializer.Serialize(new PetId(5));
        string guid = LiteralSerializer.Serialize(new PetId(s_guid));
        string empty = LiteralSerializer.Serialize(default(PetId));
        string nullValue = LiteralSerializer.Serialize<PetId?>(null);

        // Assert

        integer.Should().Be("5");
        guid.Should().Be(s_guid.ToString());
        empty.Should().BeEmpty();
        nullValue.Should().BeEmpty();
    }

    [Fact]
    public void Write_CaseWithFormat_UsesFormatOfCase()
    {
        // Arrange

        var converter = LiteralConverterRegistry.Instance.Get<DateOrTimestamp>();
        var value = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        // Act

        // The format of the union itself is ignored
        string result = converter.Write(new DateOrTimestamp(value), "date-time");

        // Assert

        result.Should().Be("2024-01-02");
    }

    [Fact]
    public void TryWrite_AnyCase_WritesValueIfItFits()
    {
        // Arrange

        var converter = LiteralConverterRegistry.Instance.Get<PetId>();
        Span<char> buffer = stackalloc char[8];

        // Act

        bool integerResult = converter.TryWrite(new PetId(5), "", buffer, out int integerLength);
        string integer = buffer[..integerLength].ToString();
        bool guidResult = converter.TryWrite(new PetId(s_guid), "", buffer, out int guidLength);

        // Assert

        integerResult.Should().BeTrue();
        integer.Should().Be("5");
        guidResult.Should().BeFalse();
        guidLength.Should().Be(0);
    }

    [Fact]
    public void Build_PathSegment_SerializesUnion()
    {
        // Arrange

        PetId integer = new(5);
        PetId guid = new(s_guid);
        Span<char> buffer = stackalloc char[256];

        // Act

        string result = PathSegmentSerializer.Build(buffer, $"pets/{integer}/{guid}");

        // Assert

        result.Should().Be($"pets/5/{s_guid}");
    }

    [Fact]
    public void AppendList_QueryString_SerializesUnions()
    {
        // Arrange

        var builder = new QueryStringBuilder("pets");

        // Act

        builder.AppendPrimitive("id", new PetId(5), false, default);
        builder.AppendList("ids", new[] { new PetId(6), new PetId(s_guid) }, false, ",", false, default);

        // Assert

        builder.ToString().Should().Be($"pets?id=5&ids=6,{s_guid}");
    }

    #endregion

    #region Helpers

    private static (bool IsValid, object? Result, object? Expected) TryRead(string value, Type type, string? format) =>
        ((bool, object?, object?))typeof(TypeUnionLiteralConverterTests)
            .GetMethod(nameof(TryReadCore), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .MakeGenericMethod(type)
            .Invoke(null, [value, format])!;

    private static (bool, object?, object?) TryReadCore<T>(string value, string? format)
    {
        var converter = LiteralConverterRegistry.Instance.Get<T>();
        var schemaFormat = new LiteralSchemaFormat(format);

        return converter.TryRead(value, in schemaFormat, out T? result)
            ? (true, result, converter.Read(value, in schemaFormat))
            : (false, null, null);
    }

    private sealed class CustomConverter : LiteralConverter<int>
    {
        public override int Read(string? value, string? format) => int.Parse(value!, CultureInfo.InvariantCulture);

        public override string Write(int value, string? format) => throw new NotSupportedException();
    }

    [LiteralConverter(typeof(EnumLiteralConverter<TestEnum>))]
    private enum TestEnum
    {
        [EnumMember(Value = "in-progress")]
        InProgress
    }

    // Written in the form the compiler generates for a union declaration

    [Union]
    [LiteralConverter(typeof(TypeUnionLiteralConverter<PetId>))]
    private readonly struct PetId : ITypeUnion<PetId>
    {
        public object? Value { get; }

        public PetId(Guid value) => Value = value;

        public PetId(long value) => Value = value;
    }

    [Union]
    [LiteralConverter(typeof(TypeUnionLiteralConverter<DateOrTimestamp>))]
    private readonly struct DateOrTimestamp : ITypeUnion<DateOrTimestamp>
    {
        public object? Value { get; }

        public DateOrTimestamp(DateTime value) => Value = value;

        public DateOrTimestamp(DateTimeOffset value) => Value = value;
    }

    [LiteralConverter(typeof(EnumLiteralConverter<OtherEnum>))]
    private enum OtherEnum
    {
        [EnumMember(Value = "large")]
        Large
    }

    [LiteralConverter(typeof(ExtensibleEnumLiteralConverter<TestExtensibleEnum>))]
    private readonly record struct TestExtensibleEnum(string Value) : IExtensibleEnum<TestExtensibleEnum>
    {
#if NET7_0_OR_GREATER
        static TestExtensibleEnum IExtensibleEnum<TestExtensibleEnum>.Create(string value) => new(value);
#endif
    }

    // The constructors are in the opposite of the order in which they must be tried, except for the enums
    [Union]
    [LiteralConverter(typeof(TypeUnionLiteralConverter<EnumCases>))]
    private readonly struct EnumCases : ITypeUnion<EnumCases>
    {
        public object? Value { get; }

        public EnumCases(string value) => Value = value;

        public EnumCases(TestExtensibleEnum value) => Value = value;

        public EnumCases(TestEnum value) => Value = value;

        public EnumCases(OtherEnum value) => Value = value;
    }

    // The constructors are in the opposite of the order in which they must be tried
    [Union]
    [LiteralConverter(typeof(TypeUnionLiteralConverter<ManyCases>))]
    private readonly struct ManyCases : ITypeUnion<ManyCases>
    {
        public object? Value { get; }

        public ManyCases(string value) => Value = value;

        public ManyCases(Uri value) => Value = value;

        public ManyCases(Guid value) => Value = value;

        public ManyCases(TestEnum value) => Value = value;

        public ManyCases(double value) => Value = value;

        public ManyCases(decimal value) => Value = value;

        public ManyCases(long value) => Value = value;

        public ManyCases(int value) => Value = value;

        public ManyCases(byte value) => Value = value;

        public ManyCases(bool value) => Value = value;
    }

    #endregion
}

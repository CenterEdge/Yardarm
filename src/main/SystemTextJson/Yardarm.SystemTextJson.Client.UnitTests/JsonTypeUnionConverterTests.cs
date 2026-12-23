using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using RootNamespace.Serialization.Json;
using RootNamespace.Serialization.Literals;
using Xunit;

#nullable enable

namespace Yardarm.SystemTextJson.Client.UnitTests;

public class JsonTypeUnionConverterTests
{
    private const string GuidString = "5a7e939f-1b1c-4e6f-9f3c-2b2c5f6a7d8e";

    private static readonly JsonSerializerOptions s_readFromString = new()
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    [Fact]
    public void Deserialize_EachKind_ReturnsMatchingCase()
    {
        // Act

        var integer = JsonSerializer.Deserialize<TestUnion>("5");
        var number = JsonSerializer.Deserialize<TestUnion>("5.5");
        var guid = JsonSerializer.Deserialize<TestUnion>($"\"{GuidString}\"");
        var text = JsonSerializer.Deserialize<TestUnion>("\"a\\u0062c\"");
        var trueValue = JsonSerializer.Deserialize<TestUnion>("true");
        var falseValue = JsonSerializer.Deserialize<TestUnion>("false");

        // Assert

        Assert.Equal(5, Assert.IsType<int>(integer.Value));
        Assert.Equal(5.5, Assert.IsType<double>(number.Value));
        Assert.Equal(Guid.Parse(GuidString), Assert.IsType<Guid>(guid.Value));
        Assert.Equal("abc", Assert.IsType<string>(text.Value));
        Assert.True(Assert.IsType<bool>(trueValue.Value));
        Assert.False(Assert.IsType<bool>(falseValue.Value));
    }

    [Theory]
    [InlineData("\"5\"")]
    [InlineData("\"true\"")]
    public void Deserialize_StringWhichLooksLikeAnotherKind_ReturnsString(string json)
    {
        // Act

        var result = JsonSerializer.Deserialize<TestUnion>(json, s_readFromString);

        // Assert

        Assert.IsType<string>(result.Value);
    }

    [Fact]
    public void Deserialize_NumberAsString_DependsOnNumberHandling()
    {
        // Act

        var result = JsonSerializer.Deserialize<PetId>("\"5\"", s_readFromString);

        // Assert

        Assert.Equal(5L, result.Value);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<PetId>("\"5\""));
    }

    [Fact]
    public void Deserialize_NumberAcrossSegments_ReturnsNumber()
    {
        // Arrange

        var first = new Segment(Encoding.UTF8.GetBytes("12"), null);
        var last = new Segment(Encoding.UTF8.GetBytes("34"), first);
        var reader = new Utf8JsonReader(new ReadOnlySequence<byte>(first, 0, last, 2));

        // Act

        var result = JsonSerializer.Deserialize<PetId>(ref reader);

        // Assert

        Assert.Equal(1234L, result.Value);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("\"abc\"")]
    [InlineData("1.5")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void Deserialize_NoMatchingCase_ThrowsJsonException(string json)
    {
        // Act/Assert

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<PetId>(json));
    }

    [Fact]
    public void Deserialize_NullableNull_ReturnsNull()
    {
        // Act

        var result = JsonSerializer.Deserialize<PetId?>("null");

        // Assert

        Assert.Null(result);
    }

    [Fact]
    public void Serialize_EachKind_WritesValue()
    {
        // Act

        string result = JsonSerializer.Serialize(new TestUnion[]
        {
            new(5), new(5.5), new(Guid.Parse(GuidString)), new("abc"), new(true)
        });

        // Assert

        Assert.Equal($"[5,5.5,\"{GuidString}\",\"abc\",true]", result);
    }

    [Fact]
    public void Serialize_WriteAsString_WritesNumbersAsStrings()
    {
        // Arrange

        var options = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.WriteAsString };

        // Act

        string result = JsonSerializer.Serialize(new PetId(5), options);

        // Assert

        Assert.Equal("\"5\"", result);
    }

    [Fact]
    public void Serialize_Default_ThrowsJsonException()
    {
        // Act/Assert

        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(default(PetId)));
    }

    [Fact]
    public void Serialize_Uri_WritesOriginalString()
    {
        // Arrange

        const string json = "\"https://example.com/a%20b?q=%2F\"";

        // Act

        var value = JsonSerializer.Deserialize<UriOrNumber>(json);
        string result = JsonSerializer.Serialize(value);

        // Assert

        Assert.IsType<Uri>(value.Value);
        Assert.Equal(json, result);
    }

    #region Helpers

    private sealed class Segment : ReadOnlySequenceSegment<byte>
    {
        public Segment(ReadOnlyMemory<byte> memory, Segment? previous)
        {
            Memory = memory;
            if (previous is not null)
            {
                RunningIndex = previous.RunningIndex + previous.Memory.Length;
                previous.Next = this;
            }
        }
    }

    // Written in the form generated from a union declaration

    [Union]
    [JsonConverter(typeof(JsonTypeUnionConverter<PetId, PetId.UnionCases>))]
    private readonly struct PetId : IUnion
    {
        public object? Value { get; }

        public PetId(Guid value) => Value = value;

        public PetId(long value) => Value = value;

        internal readonly struct UnionCases : ITypeUnionCases<PetId>
        {
            public TypeUnionCase<PetId>[] Cases =>
            [
                new TypeUnionCase<PetId, long>(TypeUnionCaseKind.Number, "int64", static value => new PetId(value)),
                new TypeUnionCase<PetId, Guid>(TypeUnionCaseKind.String, "uuid", static value => new PetId(value))
            ];
        }
    }

    [Union]
    [JsonConverter(typeof(JsonTypeUnionConverter<UriOrNumber, UriOrNumber.UnionCases>))]
    private readonly struct UriOrNumber : IUnion
    {
        public object? Value { get; }

        public UriOrNumber(Uri value) => Value = value;

        public UriOrNumber(int value) => Value = value;

        internal readonly struct UnionCases : ITypeUnionCases<UriOrNumber>
        {
            public TypeUnionCase<UriOrNumber>[] Cases =>
            [
                new TypeUnionCase<UriOrNumber, int>(TypeUnionCaseKind.Number, "int32", static value => new UriOrNumber(value)),
                new TypeUnionCase<UriOrNumber, Uri>(TypeUnionCaseKind.String, "uri", static value => new UriOrNumber(value))
            ];
        }
    }

    [Union]
    [JsonConverter(typeof(JsonTypeUnionConverter<TestUnion, TestUnion.UnionCases>))]
    private readonly struct TestUnion : IUnion
    {
        public object? Value { get; }

        public TestUnion(string value) => Value = value;

        public TestUnion(Guid value) => Value = value;

        public TestUnion(int value) => Value = value;

        public TestUnion(double value) => Value = value;

        public TestUnion(bool value) => Value = value;

        internal readonly struct UnionCases : ITypeUnionCases<TestUnion>
        {
            public TypeUnionCase<TestUnion>[] Cases =>
            [
                new TypeUnionCase<TestUnion, bool>(TypeUnionCaseKind.Boolean, null, static value => new TestUnion(value)),
                new TypeUnionCase<TestUnion, int>(TypeUnionCaseKind.Number, "int32", static value => new TestUnion(value)),
                new TypeUnionCase<TestUnion, double>(TypeUnionCaseKind.Number, null, static value => new TestUnion(value)),
                new TypeUnionCase<TestUnion, Guid>(TypeUnionCaseKind.String, "uuid", static value => new TestUnion(value)),
                new TypeUnionCase<TestUnion, string>(TypeUnionCaseKind.String, null, static value => new TestUnion(value))
            ];
        }
    }

    #endregion
}

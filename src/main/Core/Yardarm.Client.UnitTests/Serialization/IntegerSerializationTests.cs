using System;
using System.Collections.Generic;
using System.Globalization;
using FluentAssertions;
using RootNamespace.Serialization;
using RootNamespace.Serialization.Literals;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization
{
    /// <summary>
    /// Covers every integer type a generated client can use, one per OpenAPI integer format:
    /// int8, uint8, int16, uint16, int32, uint32, int64 and uint64.
    /// </summary>
    public class IntegerSerializationTests
    {
        public static TheoryData<IntegerCase> Cases => new()
        {
            new IntegerCase<sbyte>("int8", sbyte.MinValue, "-128"),
            new IntegerCase<sbyte>("int8", sbyte.MaxValue, "127"),
            new IntegerCase<byte>("uint8", byte.MinValue, "0"),
            new IntegerCase<byte>("uint8", byte.MaxValue, "255"),
            new IntegerCase<short>("int16", short.MinValue, "-32768"),
            new IntegerCase<short>("int16", short.MaxValue, "32767"),
            new IntegerCase<ushort>("uint16", ushort.MinValue, "0"),
            new IntegerCase<ushort>("uint16", ushort.MaxValue, "65535"),
            new IntegerCase<int>("int32", int.MinValue, "-2147483648"),
            new IntegerCase<int>("int32", int.MaxValue, "2147483647"),
            new IntegerCase<uint>("uint32", uint.MinValue, "0"),
            new IntegerCase<uint>("uint32", uint.MaxValue, "4294967295"),
            new IntegerCase<long>("int64", long.MinValue, "-9223372036854775808"),
            new IntegerCase<long>("int64", long.MaxValue, "9223372036854775807"),
            new IntegerCase<ulong>("uint64", ulong.MinValue, "0"),
            new IntegerCase<ulong>("uint64", ulong.MaxValue, "18446744073709551615"),
        };

        [Theory]
        [MemberData(nameof(Cases))]
        public void LiteralSerializer_Serialize_ReturnsString(IntegerCase testCase) =>
            testCase.Serialize();

        [Theory]
        [MemberData(nameof(Cases))]
        public void LiteralSerializer_SerializeNullable_ReturnsString(IntegerCase testCase) =>
            testCase.SerializeNullable();

        [Theory]
        [MemberData(nameof(Cases))]
        public void LiteralSerializer_TrySerialize_ReturnsString(IntegerCase testCase) =>
            testCase.TrySerialize();

        [Theory]
        [MemberData(nameof(Cases))]
        public void LiteralSerializer_TrySerializeShortBuffer_Fails(IntegerCase testCase) =>
            testCase.TrySerializeShortBuffer();

        [Theory]
        [MemberData(nameof(Cases))]
        public void LiteralSerializer_Deserialize_ReturnsValue(IntegerCase testCase) =>
            testCase.Deserialize();

        [Theory]
        [MemberData(nameof(Cases))]
        public void LiteralSerializer_DeserializeNullable_ReturnsValue(IntegerCase testCase) =>
            testCase.DeserializeNullable();

        [Theory]
        [MemberData(nameof(Cases))]
        public void LiteralSerializer_DeserializeOutOfRange_Throws(IntegerCase testCase) =>
            testCase.DeserializeOutOfRange();

        [Theory]
        [MemberData(nameof(Cases))]
        public void PathSegmentSerializer_Serialize_ReturnsString(IntegerCase testCase) =>
            testCase.SerializePathSegment();

        [Theory]
        [MemberData(nameof(Cases))]
        public void PathSegmentSerializer_Build_ReturnsString(IntegerCase testCase) =>
            testCase.BuildPath();

        [Theory]
        [MemberData(nameof(Cases))]
        public void QueryStringBuilder_AppendPrimitive_ReturnsString(IntegerCase testCase) =>
            testCase.AppendQuery();

        [Theory]
        [MemberData(nameof(Cases))]
        public void HeaderSerializer_SerializePrimitive_ReturnsString(IntegerCase testCase) =>
            testCase.SerializeHeader();

        [Theory]
        [MemberData(nameof(Cases))]
        public void HeaderSerializer_DeserializePrimitive_ReturnsValue(IntegerCase testCase) =>
            testCase.DeserializeHeader();

        [Theory]
        [MemberData(nameof(Cases))]
        public void HeaderSerializer_RoundTripList_ReturnsValues(IntegerCase testCase) =>
            testCase.RoundTripHeaderList();

        public abstract class IntegerCase(string format, string expected)
        {
            public string Format { get; } = format;
            public string Expected { get; } = expected;

            public abstract void Serialize();
            public abstract void SerializeNullable();
            public abstract void TrySerialize();
            public abstract void TrySerializeShortBuffer();
            public abstract void Deserialize();
            public abstract void DeserializeNullable();
            public abstract void DeserializeOutOfRange();
            public abstract void SerializePathSegment();
            public abstract void BuildPath();
            public abstract void AppendQuery();
            public abstract void SerializeHeader();
            public abstract void DeserializeHeader();
            public abstract void RoundTripHeaderList();

            public override string ToString() => $"{Format} {Expected}";
        }

        public sealed class IntegerCase<T>(string format, T value, string expected) : IntegerCase(format, expected)
            where T : struct
        {
            public T Value { get; } = value;

            public override void Serialize() =>
                LiteralSerializer.Serialize(Value, Format).Should().Be(Expected);

            public override void SerializeNullable()
            {
                LiteralSerializer.Serialize<T?>(Value, Format).Should().Be(Expected);
                LiteralSerializer.Serialize<T?>(null, Format).Should().Be("");
            }

            public override void TrySerialize()
            {
                Span<char> buffer = stackalloc char[32];

                bool result = LiteralSerializer.TrySerialize(Value, Format, buffer, out int charsWritten);

                result.Should().BeTrue();
                buffer[..charsWritten].ToString().Should().Be(Expected);
            }

            public override void TrySerializeShortBuffer()
            {
                Span<char> buffer = stackalloc char[Expected.Length - 1];

                bool result = LiteralSerializer.TrySerialize(Value, Format, buffer, out int charsWritten);

                result.Should().BeFalse();
                charsWritten.Should().Be(0);
            }

            public override void Deserialize() =>
                LiteralSerializer.Deserialize<T>(Expected, Format).Should().Be(Value);

            public override void DeserializeNullable()
            {
                LiteralSerializer.Deserialize<T?>(Expected, Format).Should().Be(Value);
                LiteralSerializer.Deserialize<T?>(null, Format).Should().BeNull();
            }

            public override void DeserializeOutOfRange()
            {
                // One past the minimum or maximum of the type, by decimal arithmetic so it can't overflow
                decimal outOfRange = decimal.Parse(Expected, CultureInfo.InvariantCulture) + (Expected.StartsWith("-") || Expected == "0" ? -1 : 1);

                Action act = () => LiteralSerializer.Deserialize<T>(outOfRange.ToString(CultureInfo.InvariantCulture), Format);

                act.Should().Throw<OverflowException>();
            }

            public override void SerializePathSegment() =>
                PathSegmentSerializer.Serialize("id", Value, PathSegmentStyle.Simple, Format).Should().Be(Expected);

            public override void BuildPath() =>
                PathSegmentSerializer.Build($"items/{Value}/next").Should().Be($"items/{Expected}/next");

            public override void AppendQuery()
            {
                var builder = new QueryStringBuilder("base/uri");
                builder.AppendPrimitive("value", Value, false, Format);
                builder.AppendPrimitive<T?>("nullable", Value, false, Format);
                builder.AppendPrimitive<T?>("missing", null, false, Format);

                builder.ToString().Should().Be($"base/uri?value={Expected}&nullable={Expected}");
            }

            public override void SerializeHeader() =>
                HeaderSerializer.SerializePrimitive(Value, Format).Should().Be(Expected);

            public override void DeserializeHeader() =>
                HeaderSerializer.DeserializePrimitive<T>([Expected], Format).Should().Be(Value);

            public override void RoundTripHeaderList()
            {
                List<T> values = [Value, default];

                string header = HeaderSerializer.SerializeList(values, Format);

                header.Should().Be($"{Expected},0");

                // HttpHeaders splits comma-separated values before they reach the serializer
                HeaderSerializer.DeserializeList<T>(header.Split(','), Format).Should().Equal(values);
            }
        }
    }
}

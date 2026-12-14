using System;
using System.Globalization;
using FluentAssertions;
using RootNamespace.Models;
using RootNamespace.Serialization.Literals;
using RootNamespace.Serialization.Literals.Converters;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization
{
    public class LiteralSerializerTests
    {
        #region Serialize

        [Fact]
        public void Serialize_String_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize("test");

            // Assert

            result.Should().Be("test");
        }

        [Fact]
        public void Serialize_Integer_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(105);

            // Assert

            result.Should().Be("105");
        }

        [Fact]
        public void Serialize_CustomConverter_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(new IntWrapper(105));

            // Assert

            result.Should().Be("106");
        }

        [Fact]
        public void Serialize_NullableCustomConverter_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize<IntWrapper?>(new IntWrapper(105));

            // Assert

            result.Should().Be("106");
        }

        [Fact]
        public void Serialize_NullableCustomConverter_ReturnsEmptyStringForNull()
        {
            // Act

            string result = LiteralSerializer.Serialize<IntWrapper?>(null);

            // Assert

            result.Should().Be("");
        }

        [Fact]
        public void Serialize_Long_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(105L);

            // Assert

            result.Should().Be("105");
        }

        [Fact]
        public void Serialize_Float_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(1.05f);

            // Assert

            result.Should().Be("1.05");
        }

        [Fact]
        public void Serialize_Double_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(1.05);

            // Assert

            result.Should().Be("1.05");
        }

        [Fact]
        public void Serialize_True_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(true);

            // Assert

            result.Should().Be("true");
        }

        [Fact]
        public void Serialize_False_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(false);

            // Assert

            result.Should().Be("false");
        }

        [Fact]
        public void Serialize_DateTime_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(new DateTime(2020, 1, 2, 3, 4, 5));

            // Assert

            result.Should().Be("2020-01-02T03:04:05.0000000");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void Serialize_Date_ReturnsString(string format)
        {
            // Act

            string result = LiteralSerializer.Serialize(new DateTime(2020, 1, 2, 3, 4, 5), format);

            // Assert

            result.Should().Be("2020-01-02");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void Serialize_DateNonGregorianCulture_ReturnsGregorianString(string format)
        {
            // Arrange

            using var _ = new CultureScope("th-TH");

            // Act

            string result = LiteralSerializer.Serialize(new DateTime(2020, 1, 2, 3, 4, 5), format);

            // Assert

            result.Should().Be("2020-01-02");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void Serialize_DateTimeOffsetDateNonGregorianCulture_ReturnsGregorianString(string format)
        {
            // Arrange

            using var _ = new CultureScope("th-TH");

            // Act

            string result = LiteralSerializer.Serialize(
                new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(-4)), format);

            // Assert

            result.Should().Be("2020-01-02");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void Serialize_DateOnly_ReturnsString(string format)
        {
            // Act

            string result = LiteralSerializer.Serialize(new DateOnly(2020, 1, 2), format);

            // Assert

            result.Should().Be("2020-01-02");
        }

        [Fact]
        public void Serialize_DateTimeOffset_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(
                new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(-4)));

            // Assert

            result.Should().Be("2020-01-02T03:04:05.0000000-04:00");
        }

        [Theory]
        [InlineData("partial-time")]
        [InlineData("date-span")]
        public void Serialize_TimeSpan_ReturnsString(string format)
        {
            // Act

            string result = LiteralSerializer.Serialize(
                new TimeSpan(0, 3, 4, 5), format);

            // Assert

            result.Should().Be("03:04:05");
        }

        [Theory]
        [InlineData("partial-time")]
        [InlineData("date-span")]
        public void Serialize_TimeSpanMillis_ReturnsString(string format)
        {
            // Act

            string result = LiteralSerializer.Serialize(
                new TimeSpan(0, 3, 4, 5, 123), format);

            // Assert

            result.Should().Be("03:04:05.1230000");
        }

        [Theory]
        [InlineData("partial-time")]
        public void Serialize_TimeOnly_ReturnsString(string format)
        {
            // Act

            string result = LiteralSerializer.Serialize(
                new TimeOnly(3, 4, 5), format);

            // Assert

            result.Should().Be("03:04:05");
        }

        [Theory]
        [InlineData("partial-time")]
        public void Serialize_TimeOnlyMillis_ReturnsString(string format)
        {
            // Act

            string result = LiteralSerializer.Serialize(
                new TimeOnly(3, 4, 5, 123), format);

            // Assert

            result.Should().Be("03:04:05.1230000");
        }

        [Fact]
        public void Serialize_Guid_ReturnsString()
        {
            // Arrange

            var guid = Guid.NewGuid();

            // Act

            string result = LiteralSerializer.Serialize(guid);

            // Assert

            result.Should().Be(guid.ToString());
        }

        [Fact]
        public void Serialize_Enum_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(StringComparison.Ordinal);

            // Assert

            result.Should().Be("Ordinal");
        }

        [Fact]
        public void Serialize_WireValueEnum_ReturnsWireValue()
        {
            // Act

            string result = LiteralSerializer.Serialize(WireValueEnum.InProgress);

            // Assert

            result.Should().Be("in-progress");
        }

        [Fact]
        public void Serialize_NullableWireValueEnum_ReturnsWireValue()
        {
            // Act

            string result = LiteralSerializer.Serialize<WireValueEnum?>(WireValueEnum.InProgress);

            // Assert

            result.Should().Be("in-progress");
        }

        [Fact]
        public void Serialize_NullableWireValueEnum_ReturnsEmptyStringForNull()
        {
            // Act

            string result = LiteralSerializer.Serialize<WireValueEnum?>(null);

            // Assert

            result.Should().Be("");
        }

        [Fact]
        public void Serialize_WireValueEnumWithoutEnumMember_ReturnsMemberName()
        {
            // Act

            string result = LiteralSerializer.Serialize(WireValueEnum.NoEnumMember);

            // Assert

            result.Should().Be("NoEnumMember");
        }

        [Fact]
        public void Serialize_WireValueEnumUndefinedValue_ReturnsNumber()
        {
            // Act

            string result = LiteralSerializer.Serialize((WireValueEnum)99);

            // Assert

            result.Should().Be("99");
        }

        [Fact]
        public void Serialize_ExtensibleEnum_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize(ExtensibleEnum.Case1);

            // Assert

            result.Should().Be("Case1");
        }

        [Fact]
        public void Serialize_NullableExtensibleEnum_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Serialize<ExtensibleEnum?>(ExtensibleEnum.Case1);

            // Assert

            result.Should().Be("Case1");
        }

        [Fact]
        public void Serialize_NullableExtensibleEnum_ReturnsEmptyStringForNull()
        {
            // Act

            string result = LiteralSerializer.Serialize<ExtensibleEnum?>(null);

            // Assert

            result.Should().Be("");
        }

        #endregion

        #region TrySerialize Success

        [Fact]
        public void TrySerialize_String_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize("test", default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("test");
        }

        [Fact]
        public void TrySerialize_Integer_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(105, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("105");
        }

        [Fact]
        public void TrySerialize_Long_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(105L, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("105");
        }

        [Fact]
        public void TrySerialize_Float_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(1.05f, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("1.05");
        }

        [Fact]
        public void TrySerialize_Double_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(1.05, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("1.05");
        }

        [Fact]
        public void TrySerialize_True_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(true, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("true");
        }

        [Fact]
        public void TrySerialize_False_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(false, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("false");
        }

        [Fact]
        public void TrySerialize_DateTime_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(new DateTime(2020, 1, 2, 3, 4, 5),
                default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("2020-01-02T03:04:05.0000000");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void TrySerialize_Date_ReturnsString(string format)
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(new DateTime(2020, 1, 2, 3, 4, 5),
                format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("2020-01-02");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void TrySerialize_DateNonGregorianCulture_ReturnsGregorianString(string format)
        {
            // Arrange

            using var _ = new CultureScope("th-TH");
            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(new DateTime(2020, 1, 2, 3, 4, 5),
                format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("2020-01-02");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void TrySerialize_DateTimeOffsetDateNonGregorianCulture_ReturnsGregorianString(string format)
        {
            // Arrange

            using var _ = new CultureScope("th-TH");
            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(
                new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(-4)),
                format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("2020-01-02");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void DateTimeLiteralConverter_TryWriteNonGregorianCulture_ReturnsGregorianString(string format)
        {
            // Arrange

            using var _ = new CultureScope("th-TH");
            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = new DateTimeLiteralConverter().TryWrite(new DateTime(2020, 1, 2, 3, 4, 5),
                format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("2020-01-02");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void DateTimeOffsetLiteralConverter_TryWriteNonGregorianCulture_ReturnsGregorianString(string format)
        {
            // Arrange

            using var _ = new CultureScope("th-TH");
            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = new DateTimeOffsetLiteralConverter().TryWrite(
                new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(-4)),
                format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("2020-01-02");
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void TrySerialize_DateOnly_ReturnsString(string format)
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(new DateOnly(2020, 1, 2),
                format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("2020-01-02");
        }

        [Fact]
        public void TrySerialize_DateTimeOffset_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(
                new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(-4)),
                default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("2020-01-02T03:04:05.0000000-04:00");
        }

        [Theory]
        [InlineData("partial-time")]
        [InlineData("date-span")]
        public void TrySerialize_TimeSpan_ReturnsString(string format)
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(
                new TimeSpan(0, 3, 4, 5), format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("03:04:05");
        }

        [Theory]
        [InlineData("partial-time")]
        [InlineData("date-span")]
        public void TrySerialize_TimeSpanMillis_ReturnsString(string format)
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(
                new TimeSpan(0, 3, 4, 5, 123), format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("03:04:05.1230000");
        }

        [Theory]
        [InlineData("partial-time")]
        public void TrySerialize_TimeOnly_ReturnsString(string format)
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(
                new TimeOnly(3, 4, 5), format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("03:04:05");
        }

        [Theory]
        [InlineData("partial-time")]
        public void TrySerialize_TimeOnlyMillis_ReturnsString(string format)
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(
                new TimeOnly(3, 4, 5, 123), format, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("03:04:05.1230000");
        }

        [Fact]
        public void TrySerialize_Guid_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Arrange

            var guid = Guid.NewGuid();

            // Act

            bool result = LiteralSerializer.TrySerialize(guid, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be(guid.ToString());
        }

        [Fact]
        public void TrySerialize_Enum_ReturnsString()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(StringComparison.Ordinal, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("Ordinal");
        }

        [Fact]
        public void TrySerialize_WireValueEnum_ReturnsWireValue()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize(WireValueEnum.InProgress, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("in-progress");
        }

        [Fact]
        public void TrySerialize_NullableWireValueEnum_ReturnsWireValue()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize<WireValueEnum?>(WireValueEnum.InProgress, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("in-progress");
        }

        [Fact]
        public void TrySerialize_WireValueEnumUndefinedValue_ReturnsNumber()
        {
            // Arrange

            Span<char> buffer = stackalloc char[256];

            // Act

            bool result = LiteralSerializer.TrySerialize((WireValueEnum)99, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeTrue();
            buffer[..charsWritten].ToString().Should().Be("99");
        }

        [Fact]
        public void TrySerialize_WireValueEnumUndefinedValue_FailsWhenBufferTooSmall()
        {
            // Arrange

            Span<char> buffer = stackalloc char[1];

            // Act

            bool result = LiteralSerializer.TrySerialize((WireValueEnum)99, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_WireValueEnum_FailsWhenBufferTooSmall()
        {
            // Arrange

            Span<char> buffer = stackalloc char[5];

            // Act

            bool result = LiteralSerializer.TrySerialize(WireValueEnum.InProgress, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        #endregion

        #region TrySerialize Failure

        [Fact]
        public void TrySerialize_String_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[3];

            // Act

            bool result = LiteralSerializer.TrySerialize("test", default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_Integer_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[2];

            // Act

            bool result = LiteralSerializer.TrySerialize(105, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_Long_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[2];

            // Act

            bool result = LiteralSerializer.TrySerialize(105L, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_Float_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[3];

            // Act

            bool result = LiteralSerializer.TrySerialize(1.05f, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_Double_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[3];

            // Act

            bool result = LiteralSerializer.TrySerialize(1.05, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_True_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[3];

            // Act

            bool result = LiteralSerializer.TrySerialize(true, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_False_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[4];

            // Act

            bool result = LiteralSerializer.TrySerialize(false, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_DateTime_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[9];

            // Act

            bool result = LiteralSerializer.TrySerialize(new DateTime(2020, 1, 2, 3, 4, 5),
                default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void TrySerialize_Date_Fails(string format)
        {
            // Arrange

            Span<char> buffer = stackalloc char[9];

            // Act

            bool result = LiteralSerializer.TrySerialize(new DateTime(2020, 1, 2, 3, 4, 5),
                format, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_DateTimeOffset_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[9];

            // Act

            bool result = LiteralSerializer.TrySerialize(
                new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(-4)),
                default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Theory]
        [InlineData("partial-time")]
        [InlineData("date-span")]
        public void TrySerialize_TimeSpan_Fails(string format)
        {
            // Arrange

            Span<char> buffer = stackalloc char[7];

            // Act

            bool result = LiteralSerializer.TrySerialize(
                new TimeSpan(0, 3, 4, 5), format, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Theory]
        [InlineData("partial-time")]
        [InlineData("date-span")]
        public void TrySerialize_TimeSpanMillis_Fails(string format)
        {
            // Arrange

            Span<char> buffer = stackalloc char[7];

            // Act

            bool result = LiteralSerializer.TrySerialize(
                new TimeSpan(0, 3, 4, 5, 123), format, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_Guid_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[35];

            // Arrange

            var guid = Guid.NewGuid();

            // Act

            bool result = LiteralSerializer.TrySerialize(guid, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_Enum_Fails()
        {
            // Arrange

            Span<char> buffer = stackalloc char[6];

            // Act

            bool result = LiteralSerializer.TrySerialize(StringComparison.Ordinal, default, buffer, out var charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        #endregion

        #region Deserialize

        [Fact]
        public void Deserialize_String_ReturnsString()
        {
            // Act

            string result = LiteralSerializer.Deserialize<string>("test");

            // Assert

            result.Should().Be("test");
        }

        [Fact]
        public void Deserialize_Integer_ReturnsString()
        {
            // Act

            int result = LiteralSerializer.Deserialize<int>("105");

            // Assert

            result.Should().Be(105);
        }

        [Fact]
        public void Deserialize_CustomConverter_ReturnsValue()
        {
            // Act

            IntWrapper result = LiteralSerializer.Deserialize<IntWrapper>("106");

            // Assert

            result.Value.Should().Be(105);
        }

        [Fact]
        public void Deserialize_NullableCustomConverter_ReturnsValue()
        {
            // Act

            IntWrapper? result = LiteralSerializer.Deserialize<IntWrapper?>("106");

            // Assert

            result.Should().NotBeNull();
            result.Value.Value.Should().Be(105);
        }

        [Fact]
        public void Deserialize_NullableCustomConverter_ReturnsNull()
        {
            // Act

            IntWrapper? result = LiteralSerializer.Deserialize<IntWrapper?>(null);

            // Assert

            result.Should().BeNull();
        }

        [Fact]
        public void Deserialize_Object_ReturnsString()
        {
            // Act

            object? result = LiteralSerializer.Deserialize<object>("105");

            // Assert

            result.Should().BeOfType<string>().Which.Should().Be("105");
        }

        [Fact]
        public void Deserialize_ObjectNull_ReturnsNull()
        {
            // Act

            object? result = LiteralSerializer.Deserialize<object?>(null);

            // Assert

            result.Should().BeNull();
        }

        [Fact]
        public void Deserialize_Long_ReturnsString()
        {
            // Act

            long result = LiteralSerializer.Deserialize<long>("105");

            // Assert

            result.Should().Be(105L);
        }

        [Fact]
        public void Deserialize_Float_ReturnsString()
        {
            // Act

            float result = LiteralSerializer.Deserialize<float>("1.05");

            // Assert

            result.Should().Be(1.05f);
        }

        [Fact]
        public void Deserialize_Double_ReturnsString()
        {
            // Act

            double result = LiteralSerializer.Deserialize<double>("1.05");

            // Assert

            result.Should().Be(1.05);
        }

        [Fact]
        public void Deserialize_True_ReturnsString()
        {
            // Act

            bool result = LiteralSerializer.Deserialize<bool>("true");

            // Assert

            result.Should().Be(true);
        }

        [Fact]
        public void Deserialize_False_ReturnsString()
        {
            // Act

            bool result = LiteralSerializer.Deserialize<bool>("false");

            // Assert

            result.Should().BeFalse();
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void Deserialize_Date_ReturnsString(string format)
        {
            // Act

            var result = LiteralSerializer.Deserialize<DateTime>("2020-01-02", format);

            // Assert

            result.Should().Be(new DateTime(2020, 01, 02));
        }

        [Theory]
        [InlineData("date")]
        [InlineData("full-date")]
        public void Deserialize_DateOnly_ReturnsString(string format)
        {
            // Act

            var result = LiteralSerializer.Deserialize<DateOnly>("2020-01-02", format);

            // Assert

            result.Should().Be(new DateOnly(year: 2020, 01, 02));
        }

        [Theory]
        [InlineData("partial-time")]
        [InlineData("date-span")]
        public void Deserialize_TimeSpan_ReturnsString(string format)
        {
            // Act

            var result = LiteralSerializer.Deserialize<TimeSpan>("13:01:02", format);

            // Assert

            result.Should().Be(new TimeSpan(0, 13, 1, 2));
        }

        [Theory]
        [InlineData("partial-time")]
        [InlineData("date-span")]
        public void Deserialize_TimeSpanWithMillis_ReturnsString(string format)
        {
            // Act

            var result = LiteralSerializer.Deserialize<TimeSpan>("13:01:02.234000", format);

            // Assert

            result.Should().Be(new TimeSpan(0, 13, 1, 2, 234));
        }

        [Theory]
        [InlineData("partial-time")]
        public void Deserialize_TimeOnly_ReturnsString(string format)
        {
            // Act

            var result = LiteralSerializer.Deserialize<TimeOnly>("13:01:02", format);

            // Assert

            result.Should().Be(new TimeOnly(13, 1, 2));
        }

        [Theory]
        [InlineData("partial-time")]
        public void Deserialize_TimeOnlyWithMillis_ReturnsString(string format)
        {
            // Act

            var result = LiteralSerializer.Deserialize<TimeOnly>("13:01:02.234000", format);

            // Assert

            result.Should().Be(new TimeOnly(13, 1, 2, 234));
        }

        [Theory]
        [InlineData("partial-time")]
        public void Deserialize_TimeOnlyWithDays_ThrowsFormatException(string format)
        {
            // Act/Assert

            Action act = () => LiteralSerializer.Deserialize<TimeOnly>("2.13:01:02.234000", format);

            act.Should().Throw<FormatException>();
        }

        [Theory]
        [InlineData("partial-time")]
        public void Deserialize_TimeOnlyWithNegative_ThrowsFormatException(string format)
        {
            // Act/Assert

            Action act = () => LiteralSerializer.Deserialize<TimeOnly>("-13:01:02.234000", format);

            act.Should().Throw<FormatException>();
        }

        [Fact]
        public void Deserialize_DateWithUnexpectedTime_FormatException()
        {
            // Act/Assert

            var action = () => LiteralSerializer.Deserialize<DateTime>(
                "2020-01-02T03:04:05-04:00", "date");
            action.Should().Throw<FormatException>();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("date-time")]
        public void Deserialize_DateTimeOffset_ReturnsString(string format)
        {
            // Act

            var result = LiteralSerializer.Deserialize<DateTimeOffset>(
                "2020-01-02T03:04:05-04:00", format);

            // Assert

            result.Should().Be(new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(-4)));
        }

        [Fact]
        public void Deserialize_Guid_ReturnsValue()
        {
            // Range

            const string guid = "00000001-0002-0003-0004-000000000005";
            // Act

            Guid result = LiteralSerializer.Deserialize<Guid>(guid);

            // Assert

            result.Should().Be(Guid.Parse(guid));
        }

        [Fact]
        public void Deserialize_Enum_ReturnsValue()
        {
            // Act

            StringComparison result = LiteralSerializer.Deserialize<StringComparison>("Ordinal");

            // Assert

            result.Should().Be(StringComparison.Ordinal);
        }

        [Fact]
        public void Deserialize_NullableEnum_ReturnsValue()
        {
            // Act

            StringComparison? result = LiteralSerializer.Deserialize<StringComparison?>("Ordinal");

            // Assert

            result.Should().Be(StringComparison.Ordinal);
        }

        [Fact]
        public void Deserialize_WireValueEnum_ReturnsMember()
        {
            // Act

            WireValueEnum result = LiteralSerializer.Deserialize<WireValueEnum>("in-progress");

            // Assert

            result.Should().Be(WireValueEnum.InProgress);
        }

        [Fact]
        public void Deserialize_NullableWireValueEnum_ReturnsMember()
        {
            // Act

            WireValueEnum? result = LiteralSerializer.Deserialize<WireValueEnum?>("in-progress");

            // Assert

            result.Should().Be(WireValueEnum.InProgress);
        }

        [Fact]
        public void Deserialize_NullableWireValueEnum_ReturnsNull()
        {
            // Act

            WireValueEnum? result = LiteralSerializer.Deserialize<WireValueEnum?>(null);

            // Assert

            result.Should().BeNull();
        }

        [Fact]
        public void Deserialize_WireValueEnumMemberName_ReturnsMember()
        {
            // Act

            WireValueEnum result = LiteralSerializer.Deserialize<WireValueEnum>("InProgress");

            // Assert

            result.Should().Be(WireValueEnum.InProgress);
        }

        [Fact]
        public void Deserialize_WireValueEnumUnknownValue_Throws()
        {
            // Act

            Action act = () => LiteralSerializer.Deserialize<WireValueEnum>("unknown");

            // Assert

            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void Deserialize_ExtensibleEnum_ReturnsValue()
        {
            // Act
            ExtensibleEnum result = LiteralSerializer.Deserialize<ExtensibleEnum>("Case1");

            // Assert
            result.Should().Be(ExtensibleEnum.Case1);
        }

        [Fact]
        public void Deserialize_NullableExtensibleEnum_ReturnsValue()
        {
            // Act
            ExtensibleEnum? result = LiteralSerializer.Deserialize<ExtensibleEnum?>("Case1");

            // Assert
            result.Should().NotBeNull();
            result.Should().Be(ExtensibleEnum.Case1);
        }

        [Fact]
        public void Deserialize_NullableExtensibleEnum_ReturnsNull()
        {
            // Act
            ExtensibleEnum? result = LiteralSerializer.Deserialize<ExtensibleEnum?>(null);

            // Assert
            result.Should().BeNull();
        }

        #endregion

        #region JoinListT

        [Fact]
        public void JoinListT_Date_Serializes()
        {
            // Act

            var result = LiteralSerializer.JoinList(",",
                new[] {new DateTime(2020, 1, 2), new DateTime(2021, 2, 3)},
                "date");

            // Assert

            result.Should().Be("2020-01-02,2021-02-03");
        }

        [Fact]
        public void JoinListT_WireValueEnum_SerializesWireValues()
        {
            // Act

            var result = LiteralSerializer.JoinList(",",
                new[] {WireValueEnum.InProgress, WireValueEnum.Done});

            // Assert

            result.Should().Be("in-progress,done");
        }

        [Fact]
        public void DeserializeListT_WireValueEnum_ReturnsMembers()
        {
            // Act

            var result = LiteralSerializer.DeserializeList<WireValueEnum>(["in-progress", "done"]);

            // Assert

            result.Should().Equal(WireValueEnum.InProgress, WireValueEnum.Done);
        }

        #endregion

        #region LiteralSchemaFormat

        [Fact]
        public void Serialize_CustomConverter_ReceivesSchemaFormat()
        {
            // Act

            string result = LiteralSerializer.Serialize(new SchemaEcho("a"), new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Should().Be("fmt|enc|a");
        }

        [Fact]
        public void Serialize_CustomConverterFormatString_UsesFormatOverloadByDefault()
        {
            // Act

            string result = LiteralSerializer.Serialize(new SchemaEcho("a"), "fmt");

            // Assert

            // The string overload forwards to the LiteralSchemaFormat overload, so the converter sees no encoding
            result.Should().Be("fmt||a");
        }

        [Fact]
        public void Serialize_ConverterWithoutSchemaFormatOverride_ReceivesFormatString()
        {
            // Act

            string result = LiteralSerializer.Serialize(new IntWrapper(105), new LiteralSchemaFormat(null, "enc"));

            // Assert

            result.Should().Be("106");
        }

        [Fact]
        public void Deserialize_ConverterWithoutSchemaFormatOverride_ReceivesFormatString()
        {
            // Act

            IntWrapper? result = LiteralSerializer.Deserialize<IntWrapper?>("106", new LiteralSchemaFormat(null, "enc"));

            // Assert

            result.Should().Be(new IntWrapper(105));
        }

        [Fact]
        public void Deserialize_CustomConverter_ReceivesSchemaFormat()
        {
            // Act

            SchemaEcho result = LiteralSerializer.Deserialize<SchemaEcho>("a", new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Text.Should().Be("fmt|enc|a");
        }

        [Fact]
        public void Deserialize_NullableCustomConverter_ReceivesSchemaFormat()
        {
            // Act

            SchemaEcho? result = LiteralSerializer.Deserialize<SchemaEcho?>("a", new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Should().Be(new SchemaEcho("fmt|enc|a"));
        }

        [Fact]
        public void JoinList_CustomConverter_ReceivesSchemaFormat()
        {
            // Act

            string result = LiteralSerializer.JoinList(",", [new SchemaEcho("a"), new SchemaEcho("b")],
                new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Should().Be("fmt|enc|a,fmt|enc|b");
        }

        [Fact]
        public void DeserializeList_CustomConverter_ReceivesSchemaFormat()
        {
            // Act

            var result = LiteralSerializer.DeserializeList<SchemaEcho>(["a", "b"], new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Should().Equal(new SchemaEcho("fmt|enc|a"), new SchemaEcho("fmt|enc|b"));
        }

        [Fact]
        public void SerializePrimitive_HeaderCustomConverter_ReceivesSchemaFormat()
        {
            // Act

            string result = RootNamespace.Serialization.HeaderSerializer.SerializePrimitive(new SchemaEcho("a"), new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Should().Be("fmt|enc|a");
        }

        [Fact]
        public void Serialize_ReferenceTypeCustomConverter_ReceivesSchemaFormat()
        {
            // Act

            string result = LiteralSerializer.Serialize(new SchemaEchoReference("a"), new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Should().Be("fmt|enc|a");
        }

        [Fact]
        public void Deserialize_ReferenceTypeCustomConverter_ReceivesSchemaFormat()
        {
            // Act

            SchemaEchoReference? result = LiteralSerializer.Deserialize<SchemaEchoReference?>("a",
                new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Should().Be(new SchemaEchoReference("fmt|enc|a"));
        }

#if NET6_0_OR_GREATER

        [Fact]
        public void TrySerialize_ReferenceTypeCustomConverter_ReceivesSchemaFormat()
        {
            // Arrange

            Span<char> destination = stackalloc char[32];

            // Act

            bool result = LiteralSerializer.TrySerialize(new SchemaEchoReference("a"),
                new LiteralSchemaFormat("fmt", "enc"), destination, out int charsWritten);

            // Assert

            result.Should().BeTrue();
            destination[..charsWritten].ToString().Should().Be("fmt|enc|a");
        }

        [Fact]
        public void TrySerialize_ReferenceTypeCustomConverterDestinationTooSmall_ReturnsFalse()
        {
            // Arrange

            Span<char> destination = stackalloc char[4];

            // Act

            bool result = LiteralSerializer.TrySerialize(new SchemaEchoReference("a"),
                new LiteralSchemaFormat("fmt", "enc"), destination, out int charsWritten);

            // Assert

            result.Should().BeFalse();
            charsWritten.Should().Be(0);
        }

        [Fact]
        public void TrySerialize_CustomConverter_ReceivesSchemaFormat()
        {
            // Arrange

            Span<char> destination = stackalloc char[32];

            // Act

            bool result = LiteralSerializer.TrySerialize(new SchemaEcho("a"), new LiteralSchemaFormat("fmt", "enc"),
                destination, out int charsWritten);

            // Assert

            result.Should().BeTrue();
            destination[..charsWritten].ToString().Should().Be("fmt|enc|a");
        }

        [Fact]
        public void TrySerialize_NullableCustomConverter_ReceivesSchemaFormat()
        {
            // Arrange

            Span<char> destination = stackalloc char[32];

            // Act

            bool result = LiteralSerializer.TrySerialize<SchemaEcho?>(new SchemaEcho("a"),
                new LiteralSchemaFormat("fmt", "enc"), destination, out int charsWritten);

            // Assert

            result.Should().BeTrue();
            destination[..charsWritten].ToString().Should().Be("fmt|enc|a");
        }

        [Fact]
        public void TrySerialize_CustomConverterFormatSpan_UsesSpanOverload()
        {
            // Arrange

            Span<char> destination = stackalloc char[32];

            // Act

            bool result = LiteralSerializer.TrySerialize(new SchemaEcho("a"), "fmt".AsSpan(), destination,
                out int charsWritten);

            // Assert

            result.Should().BeTrue();
            destination[..charsWritten].ToString().Should().Be("string:fmt|a");
        }

#endif

        #endregion

        private sealed class CultureScope : IDisposable
        {
            private readonly CultureInfo _originalCulture = CultureInfo.CurrentCulture;

            public CultureScope(string cultureName)
            {
                CultureInfo.CurrentCulture = new CultureInfo(cultureName);
            }

            public void Dispose()
            {
                CultureInfo.CurrentCulture = _originalCulture;
            }
        }

        [LiteralConverter(typeof(CustomConverter))]
        private readonly record struct IntWrapper(int Value);

        private sealed class CustomConverter : ValueTypeLiteralConverter<IntWrapper>
        {
            private readonly Int32LiteralConverter _innerConverter = new();

            public override string Write(IntWrapper value, string format) => checked(_innerConverter.Write(value.Value + 1, format));
            protected override IntWrapper ReadCore(string value, string format) => checked(new IntWrapper(_innerConverter.Read(value, format) - 1));
        }

        [LiteralConverter(typeof(ExtensibleEnumLiteralConverter<ExtensibleEnum>))]
        private readonly record struct ExtensibleEnum(string Value) : IExtensibleEnum<ExtensibleEnum>
        {
            public static ExtensibleEnum Case1 { get; } = new(nameof(Case1));
            public static ExtensibleEnum Case2 { get; } = new(nameof(Case2));

            public static ExtensibleEnum Create(string value) => new(value);
        }

        // Matches the shape EnumSchemaGenerator produces for a closed enum
        [LiteralConverter(typeof(EnumLiteralConverter<WireValueEnum>))]
        private enum WireValueEnum
        {
            [System.Runtime.Serialization.EnumMember(Value = "in-progress")]
            InProgress,
            [System.Runtime.Serialization.EnumMember(Value = "done")]
            Done,
            NoEnumMember
        }
    }
}

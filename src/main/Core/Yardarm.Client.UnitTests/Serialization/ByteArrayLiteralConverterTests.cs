using System;
using FluentAssertions;
using RootNamespace.Serialization.Literals;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization
{
    public class ByteArrayLiteralConverterTests
    {
        // Encodes to "+/+/", which uses both characters that differ between base64 and base64url
        private static readonly byte[] s_bytes = [0xFB, 0xFF, 0xBF];

        [Fact]
        public void Serialize_ByteArray_ReturnsStandardBase64()
        {
            // Act

            string result = LiteralSerializer.Serialize(s_bytes);

            // Assert

            result.Should().Be("+/+/");
        }

        [Fact]
        public void Serialize_NullByteArray_ReturnsEmpty()
        {
            // Act

            string result = LiteralSerializer.Serialize<byte[]>(null);

            // Assert

            result.Should().BeEmpty();
        }

        [Fact]
        public void TrySerialize_ByteArray_WritesStandardBase64()
        {
            // Arrange

            Span<char> destination = stackalloc char[16];

            // Act

            bool result = LiteralSerializer.TrySerialize(s_bytes, default, destination, out int charsWritten);

            // Assert

            result.Should().BeTrue();
            destination[..charsWritten].ToString().Should().Be("+/+/");
        }

        [Fact]
        public void TrySerialize_DestinationTooSmall_ReturnsFalse()
        {
            // Arrange

            Span<char> destination = stackalloc char[2];

            // Act

            bool result = LiteralSerializer.TrySerialize(s_bytes, default, destination, out _);

            // Assert

            result.Should().BeFalse();
        }

        [Fact]
        public void Deserialize_StandardBase64_ReturnsByteArray()
        {
            // Act

            byte[] result = LiteralSerializer.Deserialize<byte[]>("+/+/");

            // Assert

            result.Should().Equal(s_bytes);
        }

        [Fact]
        public void Serialize_Base64UrlFormat_ReturnsStandardBase64()
        {
            // Act

            // base64url is a content encoding, not a format, so it has no effect as a format
            string result = LiteralSerializer.Serialize(s_bytes, "base64url");

            // Assert

            result.Should().Be("+/+/");
        }

        [Fact]
        public void Serialize_Base64UrlContentEncoding_ReturnsBase64UrlWithoutPadding()
        {
            // Act

            string result = LiteralSerializer.Serialize(new byte[] { 0xFB, 0xFF, 0xBF, 0x01 }, new LiteralSchemaFormat(null, "base64url"));

            // Assert

            result.Should().Be("-_-_AQ");
        }

        [Fact]
        public void TrySerialize_Base64UrlContentEncoding_WritesBase64Url()
        {
            // Arrange

            Span<char> destination = stackalloc char[16];

            // Act

            bool result = LiteralSerializer.TrySerialize(s_bytes, new LiteralSchemaFormat(null, "base64url"), destination, out int charsWritten);

            // Assert

            result.Should().BeTrue();
            destination[..charsWritten].ToString().Should().Be("-_-_");
        }

        [Fact]
        public void TrySerialize_Base64UrlContentEncodingDestinationTooSmall_ReturnsFalse()
        {
            // Arrange

            Span<char> destination = stackalloc char[2];

            // Act

            bool result = LiteralSerializer.TrySerialize(s_bytes, new LiteralSchemaFormat(null, "base64url"), destination, out _);

            // Assert

            result.Should().BeFalse();
        }

        [Theory]
        [InlineData("-_-_AQ")]
        [InlineData("-_-_AQ==")]
        public void Deserialize_Base64UrlContentEncoding_AcceptsWithOrWithoutPadding(string value)
        {
            // Act

            byte[] result = LiteralSerializer.Deserialize<byte[]>(value, new LiteralSchemaFormat(null, "base64url"));

            // Assert

            result.Should().Equal(0xFB, 0xFF, 0xBF, 0x01);
        }

        [Fact]
        public void Deserialize_Base64UrlContentEncodingStandardAlphabet_Throws()
        {
            // Act

            Action act = () => LiteralSerializer.Deserialize<byte[]>("+/+/", new LiteralSchemaFormat(null, "base64url"));

            // Assert

            act.Should().Throw<FormatException>();
        }

        [Fact]
        public void JoinList_ByteArraysBase64Url_JoinsBase64Url()
        {
            // Act

            string result = LiteralSerializer.JoinList(",", [s_bytes, new byte[] { 0x01 }], new LiteralSchemaFormat(null, "base64url"));

            // Assert

            result.Should().Be("-_-_,AQ");
        }

        [Fact]
        public void JoinList_ByteArrays_JoinsBase64()
        {
            // Act

            string result = LiteralSerializer.JoinList(",", [s_bytes, new byte[] { 0x01 }]);

            // Assert

            result.Should().Be("+/+/,AQ==");
        }
    }
}

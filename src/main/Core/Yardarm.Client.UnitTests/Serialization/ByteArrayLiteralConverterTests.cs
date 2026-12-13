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
        public void JoinList_ByteArrays_JoinsBase64()
        {
            // Act

            string result = LiteralSerializer.JoinList(",", [s_bytes, new byte[] { 0x01 }]);

            // Assert

            result.Should().Be("+/+/,AQ==");
        }
    }
}

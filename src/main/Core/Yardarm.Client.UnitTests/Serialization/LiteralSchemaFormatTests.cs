using FluentAssertions;
using RootNamespace.Serialization.Literals;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization
{
    public class LiteralSchemaFormatTests
    {
        [Fact]
        public void Constructor_FormatOnly_HasNoContentEncoding()
        {
            // Act

            var result = new LiteralSchemaFormat("date");

            // Assert

            result.Format.Should().Be("date");
            result.ContentEncoding.Should().BeNull();
        }

        [Fact]
        public void Constructor_NullFormat_IsDefault()
        {
            // Act

            var result = new LiteralSchemaFormat(null);

            // Assert

            result.Should().Be(default(LiteralSchemaFormat));
        }

        [Fact]
        public void Equals_SameValues_IsEqual()
        {
            // Act

            var left = new LiteralSchemaFormat("byte", "base64");
            var right = new LiteralSchemaFormat("byte", "base64");

            // Assert

            (left == right).Should().BeTrue();
            left.GetHashCode().Should().Be(right.GetHashCode());
        }

        [Fact]
        public void Equals_DifferentContentEncoding_IsNotEqual()
        {
            // Act

            var left = new LiteralSchemaFormat("byte", "base64");
            var right = new LiteralSchemaFormat("byte");

            // Assert

            (left != right).Should().BeTrue();
        }
    }
}

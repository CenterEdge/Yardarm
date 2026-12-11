using FluentAssertions;
using Microsoft.OpenApi;
using Xunit;
using Yardarm.Spec;

namespace Yardarm.UnitTests.Spec
{
    public class OpenApiSchemaTypeExtensionsTests
    {
        [Theory]
        [InlineData(JsonSchemaType.String)]
        [InlineData(JsonSchemaType.Number)]
        [InlineData(JsonSchemaType.Integer)]
        [InlineData(JsonSchemaType.Boolean)]
        [InlineData(JsonSchemaType.String | JsonSchemaType.Null)]
        [InlineData(JsonSchemaType.Integer | JsonSchemaType.Null)]
        public void IsPrimitive_PrimitiveType_True(JsonSchemaType type)
        {
            // Arrange

            IOpenApiSchema schema = new OpenApiSchema { Type = type };

            // Act

            bool result = schema.IsPrimitive;

            // Assert

            result.Should().BeTrue();
        }

        [Theory]
        [InlineData(JsonSchemaType.Object)]
        [InlineData(JsonSchemaType.Array)]
        [InlineData(JsonSchemaType.Null)]
        [InlineData(JsonSchemaType.String | JsonSchemaType.Integer)]
        public void IsPrimitive_NonPrimitiveType_False(JsonSchemaType type)
        {
            // Arrange

            IOpenApiSchema schema = new OpenApiSchema { Type = type };

            // Act

            bool result = schema.IsPrimitive;

            // Assert

            result.Should().BeFalse();
        }

        [Fact]
        public void IsPrimitive_NoType_False()
        {
            // Arrange

            IOpenApiSchema schema = new OpenApiSchema();

            // Act

            bool result = schema.IsPrimitive;

            // Assert

            result.Should().BeFalse();
        }
    }
}

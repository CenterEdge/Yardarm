using System.Runtime.Serialization;
using FluentAssertions;
using RootNamespace.Serialization.Literals;
using RootNamespace.Serialization.Literals.Converters;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization
{
    public class LiteralConverterRegistryTests
    {
        [Fact]
        public void Get_AttributeConverterOnly_UsesAttributeConverter()
        {
            // Arrange

            var registry = LiteralConverterRegistry.CreateDefaultRegistry();

            // Act

            string result = registry.Get<TestEnum>().Write(TestEnum.InProgress, null);

            // Assert

            result.Should().Be("in-progress");
        }

        [Fact]
        public void Get_ExplicitlyRegistered_TakesPrecedenceOverAttributeConverter()
        {
            // Arrange

            var registry = LiteralConverterRegistry.CreateDefaultRegistry()
                .Add(new CustomEnumConverter());

            // Act

            var converter = registry.Get<TestEnum>();

            // Assert

            converter.Write(TestEnum.InProgress, null).Should().Be("custom-InProgress");
            converter.Read("custom-InProgress", null).Should().Be(TestEnum.InProgress);
        }

        [Fact]
        public void Get_ExplicitlyRegisteredNullable_TakesPrecedenceOverAttributeConverter()
        {
            // Arrange

            var registry = LiteralConverterRegistry.CreateDefaultRegistry()
                .Add(new CustomEnumConverter());

            // Act

            var converter = registry.Get<TestEnum?>();

            // Assert

            converter.Write(TestEnum.InProgress, null).Should().Be("custom-InProgress");
            converter.Read("custom-InProgress", null).Should().Be(TestEnum.InProgress);
        }

        [Fact]
        public void Get_ExplicitlyRegisteredWithoutNullable_NullableWrapsExplicitConverter()
        {
            // Arrange

            var registry = LiteralConverterRegistry.CreateDefaultRegistry()
                .Add(new CustomEnumConverter(), registerNullable: false);

            // Act

            var converter = registry.Get<TestEnum?>();

            // Assert

            converter.Write(TestEnum.InProgress, null).Should().Be("custom-InProgress");
        }

        [LiteralConverter(typeof(EnumLiteralConverter<TestEnum>))]
        private enum TestEnum
        {
            [EnumMember(Value = "in-progress")]
            InProgress
        }

        private sealed class CustomEnumConverter : ValueTypeLiteralConverter<TestEnum>
        {
            public override string Write(TestEnum value, string format) => "custom-" + value;

            protected override TestEnum ReadCore(string value, string format) =>
                value == "custom-InProgress" ? TestEnum.InProgress : default;
        }
    }
}

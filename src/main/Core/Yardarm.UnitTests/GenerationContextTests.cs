using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using NuGet.Frameworks;
using Xunit;

namespace Yardarm.UnitTests
{
    public class GenerationContextTests
    {
        [Theory]
        [InlineData("net11.0")]
        [InlineData("net12.0")]
        public void ParseOptions_Net11OrGreater_EnablesRuntimeAsync(string targetFramework)
        {
            // Arrange

            var context = CreateContext(targetFramework);

            // Act

            var parseOptions = context.ParseOptions;

            // Assert

            parseOptions.Features.Should().Contain("runtime-async", "on");
        }

        [Theory]
        [InlineData("netstandard2.0")]
        [InlineData("net8.0")]
        [InlineData("net10.0")]
        public void ParseOptions_BeforeNet11_DoesNotEnableRuntimeAsync(string targetFramework)
        {
            // Arrange

            var context = CreateContext(targetFramework);

            // Act

            var parseOptions = context.ParseOptions;

            // Assert

            parseOptions.Features.Should().NotContainKey("runtime-async");
        }

        [Fact]
        public void ParseOptions_TargetFrameworkChanged_RecomputesRuntimeAsync()
        {
            // Arrange

            var context = CreateContext("net10.0");
            _ = context.ParseOptions;

            // Act

            context.CurrentTargetFramework = NuGetFramework.Parse("net11.0");

            // Assert

            context.ParseOptions.Features.Should().Contain("runtime-async", "on");
        }

        [Fact]
        public void PreprocessorSymbols_Net11_IncludesNet11OrGreater()
        {
            // Arrange

            var context = CreateContext("net11.0");

            // Act

            var symbols = context.PreprocessorSymbols;

            // Assert

            symbols.Should().Contain(["NET11_0", "NET11_0_OR_GREATER", "NET10_0_OR_GREATER"]);
        }

        private static GenerationContext CreateContext(string targetFramework)
        {
            var services = new ServiceCollection();
            services.AddOptions();
            services.AddSingleton(new YardarmGenerationSettings());

            return new GenerationContext(services.BuildServiceProvider())
            {
                CurrentTargetFramework = NuGetFramework.Parse(targetFramework)
            };
        }
    }
}

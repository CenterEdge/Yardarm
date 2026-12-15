using System.Linq;
using FluentAssertions;
using NuGet.Frameworks;
using Xunit;
using Yardarm.Packaging.Internal;

namespace Yardarm.UnitTests.Packaging;

public class StandardDependencyGeneratorTests
{
    [Theory]
    [InlineData("netstandard2.0", true)]
    [InlineData("netstandard2.1", true)]
    [InlineData("net8.0", true)]
    [InlineData("net9.0", false)]
    [InlineData("net10.0", false)]
    [InlineData("net11.0", false)]
    public void GetDependencies_TargetFramework_IncludesMicrosoftBclMemoryBeforeNet9(string targetFramework, bool expected)
    {
        // Act

        string[] result = new StandardDependencyGenerator()
            .GetDependencies(NuGetFramework.Parse(targetFramework))
            .Select(p => p.Name)
            .ToArray();

        // Assert

        result.Contains("Microsoft.Bcl.Memory").Should().Be(expected);
    }
}

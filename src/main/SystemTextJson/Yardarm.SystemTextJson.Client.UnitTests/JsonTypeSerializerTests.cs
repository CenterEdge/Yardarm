using System;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using RootNamespace.Serialization.Json;
using Xunit;

#nullable enable

namespace Yardarm.SystemTextJson.Client.UnitTests;

public partial class JsonTypeSerializerTests
{
    [Fact]
    public async Task Serialize_NullableValueType_UsesMetadataOfUnderlyingType()
    {
        // Arrange

        var serializer = new JsonTypeSerializer(DayOfWeekContext.Default);

        // Act

        using var content = serializer.Serialize<DayOfWeek?>(DayOfWeek.Tuesday, "application/json");

        // Assert

        Assert.Equal("2", await content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("application/json", content.Headers.ContentType?.MediaType);
    }

    // Doesn't include metadata for DayOfWeek?, as in a generated client
    [JsonSerializable(typeof(DayOfWeek))]
    private partial class DayOfWeekContext : JsonSerializerContext;
}

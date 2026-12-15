using FluentAssertions;
using Newtonsoft.Json;
using RootNamespace.Serialization.Json;
using Xunit;

namespace Yardarm.NewtonsoftJson.Client.UnitTests;

public class Base64UrlConverterTests
{
    // Encodes to "-_-_AQ" in base64url and "+/+/AQ==" in standard base64
    private static readonly byte[] s_bytes = [0xFB, 0xFF, 0xBF, 0x01];

    [Fact]
    public void Serialize_ByteArray_WritesBase64UrlWithoutPadding()
    {
        // Act

        string result = JsonConvert.SerializeObject(new Model { Data = s_bytes });

        // Assert

        result.Should().Be("""{"Data":"-_-_AQ"}""");
    }

    [Fact]
    public void Serialize_Null_WritesNull()
    {
        // Act

        string result = JsonConvert.SerializeObject(new Model());

        // Assert

        result.Should().Be("""{"Data":null}""");
    }

    [Theory]
    [InlineData("""{"Data":"-_-_AQ"}""")]
    [InlineData("""{"Data":"-_-_AQ=="}""")]
    public void Deserialize_Base64Url_ReadsByteArray(string json)
    {
        // Act

        Model result = JsonConvert.DeserializeObject<Model>(json);

        // Assert

        result.Data.Should().Equal(s_bytes);
    }

    [Fact]
    public void Deserialize_Null_ReadsNull()
    {
        // Act

        Model result = JsonConvert.DeserializeObject<Model>("""{"Data":null}""");

        // Assert

        result.Data.Should().BeNull();
    }

    [Theory]
    [InlineData("""{"Data":"+/+/AQ=="}""")]
    [InlineData("""{"Data":1}""")]
    public void Deserialize_Invalid_ThrowsJsonSerializationException(string json)
    {
        // Act

        var act = () => JsonConvert.DeserializeObject<Model>(json);

        // Assert

        act.Should().Throw<JsonSerializationException>();
    }

    [Fact]
    public void RoundTrip_ByteArray_ReturnsSameBytes()
    {
        // Act

        Model result = JsonConvert.DeserializeObject<Model>(JsonConvert.SerializeObject(new Model { Data = s_bytes }));

        // Assert

        result.Data.Should().Equal(s_bytes);
    }

    private sealed class Model
    {
        [JsonConverter(typeof(Base64UrlConverter))]
        public byte[] Data { get; set; }
    }
}

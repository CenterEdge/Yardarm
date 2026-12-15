using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using RootNamespace.Serialization.Json;
using Xunit;

namespace Yardarm.SystemTextJson.Client.UnitTests;

public class JsonBase64UrlConverterTests
{
    // Encodes to "-_-_AQ" in base64url and "+/+/AQ==" in standard base64
    private static readonly byte[] s_bytes = [0xFB, 0xFF, 0xBF, 0x01];

    [Fact]
    public void Serialize_ByteArray_WritesBase64UrlWithoutPadding()
    {
        // Act

        string result = JsonSerializer.Serialize(new Model { Data = s_bytes });

        // Assert

        result.Should().Be("""{"Data":"-_-_AQ"}""");
    }

    [Fact]
    public void Serialize_Null_WritesNull()
    {
        // Act

        string result = JsonSerializer.Serialize(new Model());

        // Assert

        result.Should().Be("""{"Data":null}""");
    }

    [Fact]
    public void Serialize_EmptyByteArray_WritesEmptyString()
    {
        // Act

        string result = JsonSerializer.Serialize(new Model { Data = [] });

        // Assert

        result.Should().Be("""{"Data":""}""");
    }

    [Fact]
    public void Serialize_Indented_WritesValueAfterPropertyName()
    {
        // Act

        string result = JsonSerializer.Serialize(new PairModel { First = s_bytes, Second = s_bytes },
            new JsonSerializerOptions { WriteIndented = true });

        // Assert

        result.ReplaceLineEndings("\n").Should().Be("{\n  \"First\": \"-_-_AQ\",\n  \"Second\": \"-_-_AQ\"\n}");
    }

    // The quoted value fits the 256 byte stack buffer up to 190 bytes of data, and larger values use a rented array
    [Theory]
    [InlineData(189)]
    [InlineData(190)]
    [InlineData(191)]
    [InlineData(192)]
    public void Serialize_StackBufferBoundary_RoundTrips(int length)
    {
        // Arrange

        byte[] data = new byte[length];
        for (int i = 0; i < data.Length; i++)
        {
            data[i] = (byte)(i * 7);
        }

        // Act

        string json = JsonSerializer.Serialize(new Model { Data = data });
        Model result = JsonSerializer.Deserialize<Model>(json);

        // Assert

        json.Should().Be($$"""{"Data":"{{System.Buffers.Text.Base64Url.EncodeToString(data)}}"}""");
        result.Data.Should().Equal(data);
    }

    [Fact]
    public void Serialize_LargeByteArray_RoundTrips()
    {
        // Arrange

        byte[] data = new byte[1000];
        for (int i = 0; i < data.Length; i++)
        {
            data[i] = (byte)i;
        }

        // Act

        string json = JsonSerializer.Serialize(new Model { Data = data });
        Model result = JsonSerializer.Deserialize<Model>(json);

        // Assert

        json.Should().NotContain("=").And.NotContain("+").And.NotContain("/");
        result.Data.Should().Equal(data);
    }

    [Theory]
    [InlineData("""{"Data":"-_-_AQ"}""")]
    [InlineData("""{"Data":"-_-_AQ=="}""")]
    // An escaped value can't be decoded from the raw UTF-8 bytes
    [InlineData("""{"Data":"\u002D_-_AQ"}""")]
    public void Deserialize_Base64Url_ReadsByteArray(string json)
    {
        // Act

        Model result = JsonSerializer.Deserialize<Model>(json);

        // Assert

        result.Data.Should().Equal(s_bytes);
    }

    [Fact]
    public void Deserialize_Null_ReadsNull()
    {
        // Act

        Model result = JsonSerializer.Deserialize<Model>("""{"Data":null}""");

        // Assert

        result.Data.Should().BeNull();
    }

    [Theory]
    [InlineData("""{"Data":"+/+/AQ=="}""")]
    [InlineData("""{"Data":1}""")]
    public void Deserialize_Invalid_ThrowsJsonException(string json)
    {
        // Act

        var act = () => JsonSerializer.Deserialize<Model>(json);

        // Assert

        act.Should().Throw<JsonException>();
    }

    private sealed class PairModel
    {
        [JsonConverter(typeof(JsonBase64UrlConverter))]
        public byte[] First { get; set; }

        [JsonConverter(typeof(JsonBase64UrlConverter))]
        public byte[] Second { get; set; }
    }

    private sealed class Model
    {
        [JsonConverter(typeof(JsonBase64UrlConverter))]
        public byte[] Data { get; set; }
    }
}

using FluentAssertions;
using Newtonsoft.Json;
using Xunit;

namespace Yardarm.NewtonsoftJson.Client.UnitTests;

// byte[] properties generated from contentEncoding: base64 rely on the default converter's standard base64
public class JsonByteArrayTests
{
    private static readonly byte[] s_bytes = [0xFB, 0xFF, 0xBF];

    [Fact]
    public void Serialize_ByteArray_WritesStandardBase64()
    {
        // Act

        string result = JsonConvert.SerializeObject(new Model { Data = s_bytes });

        // Assert

        result.Should().Be("""{"Data":"+/+/"}""");
    }

    [Fact]
    public void Deserialize_StandardBase64_ReadsByteArray()
    {
        // Act

        Model result = JsonConvert.DeserializeObject<Model>("""{"Data":"+/+/"}""");

        // Assert

        result.Data.Should().Equal(s_bytes);
    }

    private sealed class Model
    {
        public byte[] Data { get; set; }
    }
}

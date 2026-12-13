using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using RootNamespace.Serialization;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization
{
    public class PlainTextSerializerTests
    {
        // Encodes to "+/+/", which uses both characters that differ between base64 and base64url
        private static readonly byte[] s_bytes = [0xFB, 0xFF, 0xBF];

        [Fact]
        public async Task Serialize_String_WritesText()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize("test", "text/plain");

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("test");
        }

        [Fact]
        public async Task Serialize_ByteArray_WritesStandardBase64()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize(s_bytes, "text/plain");

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("+/+/");
        }

        [Fact]
        public async Task Deserialize_StandardBase64_ReturnsByteArray()
        {
            // Arrange

            var content = new StringContent("+/+/", Encoding.UTF8, "text/plain");

            // Act

            byte[] result = await new PlainTextSerializer().DeserializeAsync<byte[]>(content);

            // Assert

            result.Should().Equal(s_bytes);
        }

        [Fact]
        public async Task Deserialize_String_ReturnsText()
        {
            // Arrange

            var content = new StringContent("test", Encoding.UTF8, "text/plain");

            // Act

            string result = await new PlainTextSerializer().DeserializeAsync<string>(content);

            // Assert

            result.Should().Be("test");
        }

        [Fact]
        public async Task Serialize_Stream_WritesStreamBytes()
        {
            // Arrange

            var stream = new MemoryStream(s_bytes);

            // Act

            HttpContent result = new PlainTextSerializer().Serialize<Stream>(stream, "text/plain");

            // Assert

            result.Should().BeOfType<StreamContent>();
            result.Headers.ContentType!.MediaType.Should().Be("text/plain");
            (await result.ReadAsByteArrayAsync()).Should().Equal(s_bytes);
        }

        [Fact]
        public async Task Deserialize_Stream_ReturnsContentBytes()
        {
            // Arrange

            var content = new ByteArrayContent(s_bytes);

            // Act

            Stream result = await new PlainTextSerializer().DeserializeAsync<Stream>(content);

            // Assert

            var buffer = new MemoryStream();
            await result.CopyToAsync(buffer);
            buffer.ToArray().Should().Equal(s_bytes);
        }
    }
}

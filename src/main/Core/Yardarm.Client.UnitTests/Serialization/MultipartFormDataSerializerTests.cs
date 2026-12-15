using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using RootNamespace.Serialization;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization
{
    public class MultipartFormDataSerializerTests
    {
        [Fact]
        public async Task Serialize_Base64ContentEncoding_SendsBase64TextWithTransferEncoding()
        {
            // Arrange

            var data = new MultipartFormDataSerializationData<Body>(
                MultipartPropertyInfo<Body>.CreateWithContentEncoding(
                    p => p.Data, _ => null, "data", "base64", "application/octet-stream"));

            var serializer = new MultipartFormDataSerializer(TypeSerializerRegistry.CreateDefaultRegistry());

            // Act

            HttpContent result = serializer.Serialize(new Body { Data = [0x01] }, "multipart/form-data", data);

            // Assert

            HttpContent part = ((MultipartFormDataContent)result).Single();
            (await part.ReadAsStringAsync()).Should().Be("AQ==");
            part.Headers.ContentType!.MediaType.Should().Be("application/octet-stream");
            part.Headers.GetValues("Content-Transfer-Encoding").Should().Equal("base64");
        }

        [Fact]
        public async Task Serialize_Base64UrlContentEncoding_SendsBase64UrlTextWithoutTransferEncoding()
        {
            // Arrange

            var data = new MultipartFormDataSerializationData<Body>(
                MultipartPropertyInfo<Body>.CreateWithContentEncoding(
                    p => p.Data, _ => null, "data", "base64url", "text/plain"));

            var serializer = new MultipartFormDataSerializer(TypeSerializerRegistry.CreateDefaultRegistry());

            // Act

            HttpContent result = serializer.Serialize(new Body { Data = [0xFB, 0xFF, 0xBF, 0x01] }, "multipart/form-data", data);

            // Assert

            HttpContent part = ((MultipartFormDataContent)result).Single();
            (await part.ReadAsStringAsync()).Should().Be("-_-_AQ");
            part.Headers.ContentType!.MediaType.Should().Be("text/plain");
            part.Headers.Contains("Content-Transfer-Encoding").Should().BeFalse();
        }

        [Theory]
        [InlineData("application/json")]
        [InlineData("application/problem+json")]
        public async Task Serialize_Base64UrlContentEncodingJsonPart_SendsJsonString(string mediaType)
        {
            // Arrange

            var data = new MultipartFormDataSerializationData<Body>(
                MultipartPropertyInfo<Body>.CreateWithContentEncoding(
                    p => p.Data, _ => null, "data", "base64url", mediaType));

            var serializer = new MultipartFormDataSerializer(TypeSerializerRegistry.CreateDefaultRegistry());

            // Act

            HttpContent result = serializer.Serialize(new Body { Data = [0xFB, 0xFF, 0xBF, 0x01] }, "multipart/form-data", data);

            // Assert

            HttpContent part = ((MultipartFormDataContent)result).Single();
            (await part.ReadAsStringAsync()).Should().Be("\"-_-_AQ\"");
            part.Headers.ContentType!.MediaType.Should().Be(mediaType);
            part.Headers.Contains("Content-Transfer-Encoding").Should().BeFalse();
        }

        [Fact]
        public async Task Serialize_NoContentEncoding_SendsRawBytes()
        {
            // Arrange

            var data = new MultipartFormDataSerializationData<Body>(
                MultipartPropertyInfo<Body>.Create(
                    p => p.Data, _ => null, "data", "application/octet-stream"));

            var serializer = new MultipartFormDataSerializer(TypeSerializerRegistry.CreateDefaultRegistry());

            // Act

            HttpContent result = serializer.Serialize(new Body { Data = [0x01] }, "multipart/form-data", data);

            // Assert

            HttpContent part = ((MultipartFormDataContent)result).Single();
            (await part.ReadAsByteArrayAsync()).Should().Equal(0x01);
            part.Headers.Contains("Content-Transfer-Encoding").Should().BeFalse();
        }

        [Fact]
        public async Task Serialize_Base64ContentEncodingOnString_SendsText()
        {
            // Arrange

            var data = new MultipartFormDataSerializationData<Body>(
                MultipartPropertyInfo<Body>.CreateWithContentEncoding(
                    p => p.Text, _ => null, "text", "base64", "text/plain"));

            var serializer = new MultipartFormDataSerializer(TypeSerializerRegistry.CreateDefaultRegistry());

            // Act

            HttpContent result = serializer.Serialize(new Body { Text = "YQ==" }, "multipart/form-data", data);

            // Assert

            HttpContent part = ((MultipartFormDataContent)result).Single();
            (await part.ReadAsStringAsync()).Should().Be("YQ==");
            part.Headers.Contains("Content-Transfer-Encoding").Should().BeFalse();
        }

        [Fact]
        public async Task Serialize_StreamWithTextPlainContentType_SendsStreamBytes()
        {
            // Arrange

            var data = new MultipartFormDataSerializationData<Body>(
                MultipartPropertyInfo<Body>.Create(
                    p => p.File, _ => null, "file", "text/plain"));

            var serializer = new MultipartFormDataSerializer(TypeSerializerRegistry.CreateDefaultRegistry());

            // Act

            HttpContent result = serializer.Serialize(new Body { File = new MemoryStream([0x61, 0x62]) },
                "multipart/form-data", data);

            // Assert

            HttpContent part = ((MultipartFormDataContent)result).Single();
            (await part.ReadAsByteArrayAsync()).Should().Equal(0x61, 0x62);
            part.Headers.ContentType!.MediaType.Should().Be("text/plain");
        }

        [Fact]
        public async Task Serialize_EnumWithTextPlainContentType_SendsWireValue()
        {
            // Arrange

            var data = new MultipartFormDataSerializationData<Body>(
                MultipartPropertyInfo<Body>.Create(
                    p => p.Status, _ => null, "status", "text/plain"));

            var serializer = new MultipartFormDataSerializer(TypeSerializerRegistry.CreateDefaultRegistry());

            // Act

            HttpContent result = serializer.Serialize(new Body { Status = PlainTextSerializerTests.WireValueEnum.InProgress },
                "multipart/form-data", data);

            // Assert

            HttpContent part = ((MultipartFormDataContent)result).Single();
            (await part.ReadAsStringAsync()).Should().Be("in-progress");
        }

        private sealed class Body
        {
            public byte[] Data { get; set; }

            public Stream File { get; set; }

            public string Text { get; set; }

            public PlainTextSerializerTests.WireValueEnum Status { get; set; }
        }
    }
}

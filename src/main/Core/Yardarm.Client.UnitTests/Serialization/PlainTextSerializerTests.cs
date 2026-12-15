using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using RootNamespace.Models;
using RootNamespace.Serialization;
using RootNamespace.Serialization.Literals;
using RootNamespace.Serialization.Literals.Converters;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization
{
    public class PlainTextSerializerTests
    {
        [Fact]
        public async Task Serialize_SchemaFormat_ReachesConverter()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize(new SchemaEcho("a"), "text/plain",
                new PlainTextSerializationData { Format = "fmt", ContentEncoding = "enc" });

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("fmt|enc|a");
        }

        [Fact]
        public async Task Deserialize_SchemaFormat_ReachesConverter()
        {
            // Arrange

            var content = new StringContent("a", Encoding.UTF8, "text/plain");

            // Act

            SchemaEcho result = await new PlainTextSerializer().DeserializeAsync<SchemaEcho>(content,
                new PlainTextSerializationData { Format = "fmt", ContentEncoding = "enc" });

            // Assert

            result.Text.Should().Be("fmt|enc|a");
        }

        [Fact]
        public void SchemaFormat_PlainTextSerializationData_CombinesFormatAndContentEncoding()
        {
            // Act

            ISchemaSerializationData data = new PlainTextSerializationData { Format = "fmt", ContentEncoding = "enc" };

            // Assert

            data.SchemaFormat.Should().Be(new LiteralSchemaFormat("fmt", "enc"));
        }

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
        public async Task Serialize_ByteArrayAsObject_WritesStandardBase64()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize<object>(s_bytes, "text/plain");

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
        public async Task Serialize_ByteArrayBase64Url_WritesBase64Url()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize<object>(new byte[] { 0xFB, 0xFF, 0xBF, 0x01 },
                "text/plain", new PlainTextSerializationData { ContentEncoding = "base64url" });

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("-_-_AQ");
        }

        [Fact]
        public async Task Serialize_ByteArrayOtherContentEncoding_WritesStandardBase64()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize(s_bytes, "text/plain",
                new PlainTextSerializationData { ContentEncoding = "base64" });

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("+/+/");
        }

        [Theory]
        [InlineData("-_-_AQ")]
        [InlineData("-_-_AQ==")]
        public async Task Deserialize_Base64Url_ReturnsByteArray(string text)
        {
            // Arrange

            var content = new StringContent(text, Encoding.UTF8, "text/plain");

            // Act

            byte[] result = await new PlainTextSerializer().DeserializeAsync<byte[]>(content,
                new PlainTextSerializationData { ContentEncoding = "base64url" });

            // Assert

            result.Should().Equal(0xFB, 0xFF, 0xBF, 0x01);
        }

        [Fact]
        public async Task Deserialize_Base64UrlString_ReturnsText()
        {
            // Arrange

            var content = new StringContent("-_-_AQ", Encoding.UTF8, "text/plain");

            // Act

            string result = await new PlainTextSerializer().DeserializeAsync<string>(content,
                new PlainTextSerializationData { ContentEncoding = "base64url" });

            // Assert

            result.Should().Be("-_-_AQ");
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

        [Fact]
        public async Task Serialize_Enum_WritesWireValue()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize(WireValueEnum.InProgress, "text/plain");

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("in-progress");
        }

        [Fact]
        public async Task Serialize_NullableEnum_WritesWireValue()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize<WireValueEnum?>(WireValueEnum.InProgress, "text/plain");

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("in-progress");
        }

        [Fact]
        public async Task Serialize_ExtensibleEnum_WritesValue()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize(ExtensibleEnum.Create("in-progress"), "text/plain");

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("in-progress");
        }

        [Fact]
        public async Task Serialize_DateTimeWithDateFormat_WritesDateOnly()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize(new System.DateTime(2024, 3, 5, 13, 30, 0),
                "text/plain", new PlainTextSerializationData { Format = "date" });

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("2024-03-05");
        }

        [Fact]
        public async Task Serialize_DateTimeWithoutFormat_WritesRoundTrip()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize(new System.DateTime(2024, 3, 5, 13, 30, 0),
                "text/plain");

            // Assert

            (await result.ReadAsStringAsync()).Should().Be("2024-03-05T13:30:00.0000000");
        }

        [Fact]
        public async Task Deserialize_DateWithDateFormat_ReturnsDateTime()
        {
            // Arrange

            var content = new StringContent("2024-03-05", Encoding.UTF8, "text/plain");

            // Act

            System.DateTime result = await new PlainTextSerializer().DeserializeAsync<System.DateTime>(content,
                new PlainTextSerializationData { Format = "date" });

            // Assert

            result.Should().Be(new System.DateTime(2024, 3, 5));
        }

        [Fact]
        public async Task Serialize_Null_WritesEmptyString()
        {
            // Act

            HttpContent result = new PlainTextSerializer().Serialize<string>(null, "text/plain");

            // Assert

            (await result.ReadAsStringAsync()).Should().BeEmpty();
        }

        [Fact]
        public async Task Deserialize_WireValue_ReturnsEnum()
        {
            // Arrange

            var content = new StringContent("in-progress", Encoding.UTF8, "text/plain");

            // Act

            WireValueEnum result = await new PlainTextSerializer().DeserializeAsync<WireValueEnum>(content);

            // Assert

            result.Should().Be(WireValueEnum.InProgress);
        }

        [Fact]
        public async Task Deserialize_WireValue_ReturnsNullableEnum()
        {
            // Arrange

            var content = new StringContent("in-progress", Encoding.UTF8, "text/plain");

            // Act

            WireValueEnum? result = await new PlainTextSerializer().DeserializeAsync<WireValueEnum?>(content);

            // Assert

            result.Should().Be(WireValueEnum.InProgress);
        }

        [Fact]
        public async Task Deserialize_Value_ReturnsExtensibleEnum()
        {
            // Arrange

            var content = new StringContent("in-progress", Encoding.UTF8, "text/plain");

            // Act

            ExtensibleEnum result = await new PlainTextSerializer().DeserializeAsync<ExtensibleEnum>(content);

            // Assert

            result.Value.Should().Be("in-progress");
        }

        [Fact]
        public async Task Deserialize_UnsupportedType_Throws()
        {
            // Arrange

            var content = new StringContent("test", Encoding.UTF8, "text/plain");

            // Act

            var act = async () => await new PlainTextSerializer().DeserializeAsync<Body>(content);

            // Assert

            await act.Should().ThrowAsync<System.InvalidOperationException>();
        }

        [LiteralConverter(typeof(EnumLiteralConverter<WireValueEnum>))]
        public enum WireValueEnum
        {
            [System.Runtime.Serialization.EnumMember(Value = "in-progress")]
            InProgress,
            [System.Runtime.Serialization.EnumMember(Value = "done")]
            Done
        }

        [LiteralConverter(typeof(ExtensibleEnumLiteralConverter<ExtensibleEnum>))]
        internal readonly record struct ExtensibleEnum(string Value) : IExtensibleEnum<ExtensibleEnum>
        {
            public static ExtensibleEnum Create(string value) => new(value);
        }

        private sealed class Body;
    }
}

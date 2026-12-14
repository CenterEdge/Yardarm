using System;
using System.Collections.Generic;
using FluentAssertions;
using RootNamespace.Serialization;
using RootNamespace.Serialization.Literals;
using Xunit;

namespace Yardarm.Client.UnitTests.Serialization
{
    public class QueryStringBuilderTests
    {
        #region ToString

        [Fact]
        public void ToString_NoParameters_ReturnsUri()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri");
        }

        [Fact]
        public void ToString_OnePrimitive_AddsWithQuestionMark()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", "value", false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=value");
        }

        [Fact]
        public void ToString_TwoPrimitives_AddsWithQuestionMarkAndAmpersand()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", "value", false);
            builder.AppendPrimitive("name2", "value2", false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=value&name2=value2");
        }

        [Fact]
        public void ToString_PrimitiveAllowReserved_DoesNotEscapeReserved()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", ":/?#[]@!$&'()*+,;=", true);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=:/?#[]@!$&'()*+,;=");
        }

        [Fact]
        public void ToString_PrimitiveAllowReserved_EscapesSpace()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", "kids/teens & up", true);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=kids/teens%20&%20up");
        }

        [Fact]
        public void ToString_PrimitiveNoAllowReserved_Escapes()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", "value ", false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=value%20");
        }

        [Fact]
        public void ToString_Date_AddsWithDateFormat()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", new DateTime(2020, 1, 2), false, "date");

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=2020-01-02");
        }

        [Fact]
        public void ToString_NullRefType_Skips()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", (string) null, false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri");
        }

        [Fact]
        public void ToString_NullValueType_Skips()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", (long?) null, false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri");
        }

        [Fact]
        public void ToString_NonNullValueType_Serializes()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", (long?) 10, false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=10");
        }

        [Fact]
        public void ToString_ListExplode_MultipleValues()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendList("name", ["value1", "value2"], true, ",", false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=value1&name=value2");
        }

        [Fact]
        public void ToString_ListExplode_SkipsNulls()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendList("name", new[] { "value1", null, "value2" }, true, ",", false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=value1&name=value2");
        }

        [Fact]
        public void ToString_ListExplodeAllowReserved_EscapesOnlyNonReserved()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendList("name", ["a/b", "kids/teens & up"], true, ",", true);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=a/b&name=kids/teens%20&%20up");
        }

        [Fact]
        public void ToString_ListExplodeNoAllowReserved_Escapes()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendList("name", ["value1", "value2 "], true, ",", false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=value1&name=value2%20");
        }

        [Fact]
        public void ToString_DateListExplode_MultipleValuesWithDateFormat()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendList("name", new[] { new DateTime(2020, 1, 2), new DateTime(2021, 3, 4) }, true, ",", false, "date");

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=2020-01-02&name=2021-03-04");
        }

        [Fact]
        public void ToString_ListDelimited_Concatenates()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendList("name", ["value1", "value2"], false, "%20", false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=value1%20value2");
        }

        [Fact]
        public void ToString_ListDelimitedAllowReserved_EscapesOnlyNonReserved()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendList("name", ["toys", "kids/teens & up", "a+b"], false, "|", true);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=toys|kids/teens%20&%20up|a+b");
        }

        [Fact]
        public void ToString_ListDelimitedNoAllowReserved_Escapes()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendList("name", ["value1", "value2 "], false, "%20", false);

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=value1%20value2%20");
        }

        [Fact]
        public void ToString_DateListDelimited_ConcatenatesWithDateFormat()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendList("name", new[] { new DateTime(2020, 1, 2), new DateTime(2021, 3, 4) }, false, "%20", false, "date");

            // Act

            var result = builder.ToString();

            // Assert

            result.Should().Be("base/uri?name=2020-01-02%202021-03-04");
        }

        #endregion

        #region EscapeAllowReserved

        [Theory]
        [InlineData("")]
        [InlineData("AZaz09-._~")]
        [InlineData(":/?#[]@!$&'()*+,;=")]
        public void EscapeAllowReserved_UnreservedAndReserved_Unchanged(string value)
        {
            // Act

            var result = QueryStringBuilder.EscapeAllowReserved(value);

            // Assert

            result.Should().Be(value);
        }

        [Theory]
        [InlineData(" ", "%20")]
        [InlineData("\"", "%22")]
        [InlineData("<>", "%3C%3E")]
        [InlineData("\\", "%5C")]
        [InlineData("^`", "%5E%60")]
        [InlineData("{|}", "%7B%7C%7D")]
        [InlineData("\t\n", "%09%0A")]
        [InlineData("\u007F", "%7F")]
        public void EscapeAllowReserved_DisallowedAscii_Escapes(string value, string expected)
        {
            // Act

            var result = QueryStringBuilder.EscapeAllowReserved(value);

            // Assert

            result.Should().Be(expected);
        }

        [Theory]
        [InlineData("caf\u00E9", "caf%C3%A9")]
        [InlineData("\u20AC5", "%E2%82%AC5")]
        [InlineData("a\uD83D\uDE00b", "a%F0%9F%98%80b")]
        public void EscapeAllowReserved_NonAscii_EscapesAsUtf8(string value, string expected)
        {
            // Act

            var result = QueryStringBuilder.EscapeAllowReserved(value);

            // Assert

            result.Should().Be(expected);
        }

        [Theory]
        [InlineData("a%20b", "a%20b")]
        [InlineData("%2f%2F", "%2f%2F")]
        [InlineData("%C3%A9", "%C3%A9")]
        [InlineData("%09%af%AF%fA", "%09%af%AF%fA")]
        public void EscapeAllowReserved_PercentEncodedTriplet_PassesThrough(string value, string expected)
        {
            // Act

            var result = QueryStringBuilder.EscapeAllowReserved(value);

            // Assert

            result.Should().Be(expected);
        }

        [Theory]
        [InlineData("%", "%25")]
        [InlineData("100%", "100%25")]
        [InlineData("%2", "%252")]
        [InlineData("%G0", "%25G0")]
        [InlineData("%0G", "%250G")]
        [InlineData("%/0", "%25/0")]
        [InlineData("%:0", "%25:0")]
        [InlineData("%@0", "%25@0")]
        [InlineData("%`0", "%25%600")]
        [InlineData("%g0", "%25g0")]
        [InlineData("%Ł0", "%25%C5%810")]
        [InlineData("50% off", "50%25%20off")]
        public void EscapeAllowReserved_PercentNotStartingTriplet_Escapes(string value, string expected)
        {
            // Act

            var result = QueryStringBuilder.EscapeAllowReserved(value);

            // Assert

            result.Should().Be(expected);
        }

        [Fact]
        public void EscapeAllowReserved_Mixed_EscapesOnlyDisallowed()
        {
            // Act

            var result = QueryStringBuilder.EscapeAllowReserved("kids/teens & up|\u00E9%41");

            // Assert

            result.Should().Be("kids/teens%20&%20up%7C%C3%A9%41");
        }

        [Theory]
        [InlineData(" a ", "%20a%20")]
        [InlineData("  ", "%20%20")]
        [InlineData("a b|c", "a%20b%7Cc")]
        [InlineData("|a|", "%7Ca%7C")]
        public void EscapeAllowReserved_EscapeRunsAtBoundaries_Escapes(string value, string expected)
        {
            // Act

            var result = QueryStringBuilder.EscapeAllowReserved(value);

            // Assert

            result.Should().Be(expected);
        }

        [Fact]
        public void EscapeAllowReserved_EverySingleChar_EscapesOnlyDisallowed()
        {
            // Arrange

            const string allowed =
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~" + // unreserved
                ":/?#[]@" + // gen-delims
                "!$&'()*+,;="; // sub-delims

            // Act

            var mismatches = new System.Collections.Generic.List<int>();
            for (int code = 0; code <= char.MaxValue; code++)
            {
                char ch = (char) code;
                if (char.IsSurrogate(ch) || ch == '%')
                {
                    // Lone surrogates can't be encoded, '%' is covered by the percent tests
                    continue;
                }

                string value = ch.ToString();
                string expected = allowed.IndexOf(ch) >= 0 ? value : Uri.EscapeDataString(value);

                if (QueryStringBuilder.EscapeAllowReserved(value) != expected)
                {
                    mismatches.Add(code);
                }
            }

            // Assert

            mismatches.Should().BeEmpty();
        }

        [Fact]
        public void EscapeAllowReserved_NothingToEscape_ReturnsSameInstance()
        {
            // Arrange

            var value = "a/b?c=d";

            // Act

            var result = QueryStringBuilder.EscapeAllowReserved(value);

            // Assert

            result.Should().BeSameAs(value);
        }

        #endregion

        #region Escape

        [Fact]
        public void Escape_AllowReserved_LeavesReserved()
        {
            // Act

            var result = QueryStringBuilder.Escape("a/b c", true);

            // Assert

            result.Should().Be("a/b%20c");
        }

        [Fact]
        public void Escape_NoAllowReserved_EscapesReserved()
        {
            // Act

            var result = QueryStringBuilder.Escape("a/b c", false);

            // Assert

            result.Should().Be("a%2Fb%20c");
        }

        #endregion

        #region AppendQueryParameter

        [Fact]
        public void AppendQueryParameter_NullUri_ReturnsNull()
        {
            // Act

            var result = QueryStringBuilder.AppendQueryParameter(null, "name", "value");

            // Assert

            result.Should().BeNull();
        }

        [Fact]
        public void AppendQueryParameter_UriWithoutQuery_AppendsWithQuestionMark()
        {
            // Act

            var result = QueryStringBuilder.AppendQueryParameter(new Uri("http://localhost"), "name", "value");

            // Assert

            result.Query.Should().Be("?name=value");
        }

        [Fact]
        public void AppendQueryParameter_UriWithQuery_AppendsWithAmpersand()
        {
            // Act

            var result = QueryStringBuilder.AppendQueryParameter(new Uri("http://localhost?foo=bar"), "name", "value");

            // Assert

            result.Query.Should().Be("?foo=bar&name=value");
        }

        [Fact]
        public void AppendQueryParameter_SpecialCharacters_AppendsWithEscaping()
        {
            // Act

            var result = QueryStringBuilder.AppendQueryParameter(new Uri("http://localhost"), "my name", "foo bar");

            // Assert

            result.Query.Should().Be("?my%20name=foo%20bar");
        }

        #endregion

        #region AppendObject

        private static readonly KeyValuePair<string, string>[] Color =
        [
            new("R", "100"),
            new("G", "200"),
            new("B", "150")
        ];

        [Fact]
        public void AppendObject_Null_DoesNothing()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");

            // Act

            builder.AppendObject<string>("color", null, false, ",", false);

            // Assert

            builder.ToString().Should().Be("base/uri");
        }

        [Fact]
        public void AppendObject_FormExplode_AppendsEachProperty()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");

            // Act

            builder.AppendObject("color", Color, true, ",", false);

            // Assert

            builder.ToString().Should().Be("base/uri?R=100&G=200&B=150");
        }

        [Fact]
        public void AppendObject_FormNoExplode_AppendsCommaDelimited()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");

            // Act

            builder.AppendObject("color", Color, false, ",", false);

            // Assert

            builder.ToString().Should().Be("base/uri?color=R,100,G,200,B,150");
        }

        [Fact]
        public void AppendObject_SpaceDelimited_AppendsSpaceDelimited()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");

            // Act

            builder.AppendObject("color", Color, false, "%20", false);

            // Assert

            builder.ToString().Should().Be("base/uri?color=R%20100%20G%20200%20B%20150");
        }

        [Fact]
        public void AppendObject_PipeDelimited_AppendsPipeDelimited()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");

            // Act

            builder.AppendObject("color", Color, false, "|", false);

            // Assert

            builder.ToString().Should().Be("base/uri?color=R|100|G|200|B|150");
        }

        [Fact]
        public void AppendObject_AfterOtherParameter_AppendsWithAmpersand()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            builder.AppendPrimitive("name", "value", false);

            // Act

            builder.AppendObject("color", Color, false, "|", false);

            // Assert

            builder.ToString().Should().Be("base/uri?name=value&color=R|100|G|200|B|150");
        }

        [Fact]
        public void AppendObject_NullValues_SkipsProperties()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            KeyValuePair<string, string>[] properties = [new("R", null), new("G", "200"), new("B", null)];

            // Act

            builder.AppendObject("color", properties, false, "|", false);

            // Assert

            builder.ToString().Should().Be("base/uri?color=G|200");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AppendObject_AllNullValues_DoesNothing(bool explode)
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            KeyValuePair<string, string>[] properties = [new("R", null), new("G", null)];

            // Act

            builder.AppendObject("color", properties, explode, "|", false);

            // Assert

            builder.ToString().Should().Be("base/uri");
        }

        [Theory]
        [InlineData(false, "base/uri?a%20b=c%2Fd")]
        [InlineData(true, "base/uri?a%20b=c/d")]
        public void AppendObject_Explode_EscapesKeysAndHonorsAllowReserved(bool allowReserved, string expected)
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            KeyValuePair<string, string>[] properties = [new("a b", "c/d")];

            // Act

            builder.AppendObject("obj", properties, true, ",", allowReserved);

            // Assert

            builder.ToString().Should().Be(expected);
        }

        [Theory]
        [InlineData(false, "base/uri?obj=a%2Fb%20c%2Fd")]
        [InlineData(true, "base/uri?obj=a/b%20c/d")]
        public void AppendObject_NoExplode_HonorsAllowReserved(bool allowReserved, string expected)
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            KeyValuePair<string, string>[] properties = [new("a/b", "c/d")];

            // Act

            builder.AppendObject("obj", properties, false, "%20", allowReserved);

            // Assert

            builder.ToString().Should().Be(expected);
        }

        [Fact]
        public void AppendObject_NoExplodeAllowReserved_EncodesUnsafeKeyAndValueCharacters()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            KeyValuePair<string, string>[] properties = [new("a b/c", "d e/f")];

            // Act

            builder.AppendObject("obj", properties, false, "|", true);

            // Assert

            builder.ToString().Should().Be("base/uri?obj=a%20b/c|d%20e/f");
        }

        [Fact]
        public void AppendObject_Dictionary_AppliesFormat()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            var properties = new Dictionary<string, DateTime>
            {
                ["start"] = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)
            };

            // Act

            builder.AppendObject("range", properties, false, "|", false, "date");

            // Assert

            builder.ToString().Should().Be("base/uri?range=start|2020-01-02");
        }

        [Fact]
        public void SerializeProperty_Null_ReturnsNull()
        {
            // Act

            var result = QueryStringBuilder.SerializeProperty<int?>(null);

            // Assert

            result.Should().BeNull();
        }

        [Fact]
        public void SerializeProperty_Value_Serializes()
        {
            // Act

            var result = QueryStringBuilder.SerializeProperty(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), "date");

            // Assert

            result.Should().Be("2020-01-02");
        }

        [Fact]
        public void SerializeProperty_BoxedBoolean_SerializesLowercase()
        {
            // Act

            var result = QueryStringBuilder.SerializeProperty<object>(true);

            // Assert

            result.Should().Be("true");
        }

        [Fact]
        public void SerializeProperty_BoxedDateTime_HonorsFormat()
        {
            // Act

            var result = QueryStringBuilder.SerializeProperty<object>(
                new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), "date");

            // Assert

            result.Should().Be("2020-01-02");
        }

        [Fact]
        public void SerializeProperty_BoxedInteger_SerializesInvariant()
        {
            // Act

            var result = QueryStringBuilder.SerializeProperty<object>(1234);

            // Assert

            result.Should().Be("1234");
        }

        [Fact]
        public void SerializeProperties_AdditionalProperties_AppendsAfterDeclared()
        {
            // Arrange

            KeyValuePair<string, string> declared = new("r", "100");
            var additionalProperties = new Dictionary<string, DateTime>
            {
                ["when"] = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)
            };

            // Act

            var result = QueryStringBuilder.SerializeProperties([declared], additionalProperties, "date");

            // Assert

            result.Should().Equal(new[]
            {
                new KeyValuePair<string, string>("r", "100"),
                new KeyValuePair<string, string>("when", "2020-01-02")
            });
        }

        [Fact]
        public void SerializeProperties_NullAdditionalProperties_ReturnsDeclared()
        {
            // Arrange

            KeyValuePair<string, string> declared = new("r", "100");

            // Act

            var result = QueryStringBuilder.SerializeProperties<int>([declared], null);

            // Assert

            result.Should().Equal(new[] { new KeyValuePair<string, string>("r", "100") });
        }

        [Fact]
        public void AppendObject_SerializedAdditionalProperties_SkipsNullValues()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");
            var additionalProperties = new Dictionary<string, object>
            {
                ["g"] = 200,
                ["b"] = null
            };

            // Act

            builder.AppendObject("color",
                QueryStringBuilder.SerializeProperties([new KeyValuePair<string, string>("r", "100")], additionalProperties),
                true, ",", false);

            // Assert

            builder.ToString().Should().Be("base/uri?r=100&g=200");
        }

        #endregion

        #region LiteralSchemaFormat

        [Fact]
        public void AppendPrimitive_SchemaFormat_ReachesConverter()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");

            // Act

            builder.AppendPrimitive("name", new SchemaEcho("a"), false, new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            builder.ToString().Should().Be("base/uri?name=fmt%7Cenc%7Ca");
        }

        [Fact]
        public void AppendList_SchemaFormat_ReachesConverter()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");

            // Act

            builder.AppendList("name", [new SchemaEcho("a"), new SchemaEcho("b")], false, ",", false,
                new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            builder.ToString().Should().Be("base/uri?name=fmt%7Cenc%7Ca,fmt%7Cenc%7Cb");
        }

        [Fact]
        public void AppendObject_SchemaFormat_ReachesConverter()
        {
            // Arrange

            var builder = new QueryStringBuilder("base/uri");

            // Act

            builder.AppendObject("name", [new KeyValuePair<string, SchemaEcho>("key", new SchemaEcho("a"))], true, ",",
                false, new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            builder.ToString().Should().Be("base/uri?key=fmt%7Cenc%7Ca");
        }

        [Fact]
        public void SerializeProperty_SchemaFormat_ReachesConverter()
        {
            // Act

            string? result = QueryStringBuilder.SerializeProperty(new SchemaEcho("a"), new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Should().Be("fmt|enc|a");
        }

        [Fact]
        public void SerializeProperties_SchemaFormat_ReachesConverter()
        {
            // Act

            var result = QueryStringBuilder.SerializeProperties([],
                [new KeyValuePair<string, SchemaEcho>("key", new SchemaEcho("a"))],
                new LiteralSchemaFormat("fmt", "enc"));

            // Assert

            result.Should().ContainSingle().Which.Should().Be(new KeyValuePair<string, string?>("key", "fmt|enc|a"));
        }

        #endregion
    }
}

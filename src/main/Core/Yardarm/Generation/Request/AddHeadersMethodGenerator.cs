using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Generation.MediaType;
using Yardarm.Generation.Response;
using Yardarm.Helpers;
using Yardarm.Names;
using Yardarm.Serialization;
using Yardarm.Spec;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Generation.Request;

public class AddHeadersMethodGenerator(
    IRequestsNamespace requestsNamespace,
    IMediaTypeSelector mediaTypeSelector,
    ISerializerSelector serializerSelector,
    GenerationContext context,
    INameFormatterSelector nameFormatterSelector,
    ISerializationNamespace serializationNamespace,
    IResponseBodyResolver responseBodyResolver)
    : IRequestMemberGenerator
{
    public const string AddHeadersMethodName = "AddHeaders";
    public const string ContextParameterName = "context";
    public const string RequestMessageParameterName = "requestMessage";

    protected IMediaTypeSelector MediaTypeSelector { get; } = mediaTypeSelector;
    protected ISerializerSelector SerializerSelector { get; } = serializerSelector;
    protected GenerationContext Context { get; } = context;
    protected INameFormatterSelector NameFormatterSelector { get; } = nameFormatterSelector;
    protected ISerializationNamespace SerializationNamespace { get; } = serializationNamespace;


    public IEnumerable<MemberDeclarationSyntax> Generate(ILocatedOpenApiElement<OpenApiOperation> operation,
        ILocatedOpenApiElement<IOpenApiMediaType>? mediaType)
    {
        if (mediaType is not null)
        {
            // Only generate for the main request, not media types
            return [];
        }

        return
        [
            MethodDeclaration(
                attributeLists: default,
                modifiers: TokenList(Token(SyntaxKind.ProtectedKeyword), Token(SyntaxKind.OverrideKeyword)),
                PredefinedType(Token(SyntaxKind.VoidKeyword)),
                explicitInterfaceSpecifier: null,
                Identifier(AddHeadersMethodName),
                typeParameterList: default,
                ParameterList(SeparatedList(
                [
                    Parameter(
                        attributeLists: default,
                        modifiers: default,
                        requestsNamespace.BuildRequestContext,
                        Identifier(ContextParameterName),
                        @default: null),
                    Parameter(
                        attributeLists: default,
                        modifiers: default,
                        WellKnownTypes.System.Net.Http.HttpRequestMessage.Name,
                        Identifier(RequestMessageParameterName),
                        @default: null)
                ])),
                constraintClauses: default,
                Block(GenerateStatements(operation)),
                expressionBody: null),
        ];
    }

    protected virtual IEnumerable<StatementSyntax> GenerateStatements(
        ILocatedOpenApiElement<OpenApiOperation> operation)
    {
        ILocatedOpenApiElement<OpenApiResponses> responseSet = operation.GetResponseSet();
        ILocatedOpenApiElement<IOpenApiResponse> primaryResponse = responseSet
            .GetResponses()
            .OrderBy(p => p.Key)
            .First();

        // Accept every media type supported by both the operation and the configured serializers, highest quality first.
        //
        // Each response code has a single .NET body type, generated from the media type selected for that response, so
        // filtering based on the .NET type applies only within a single response. A media type is included for a response
        // only if it can be read as that response's body type, for example a media type whose serializer can't stream is
        // excluded for a response with an IAsyncEnumerable<T> body. The header is then the union, with the highest
        // quality, across all responses. Different response codes may offer a different mix of media types, such as a
        // 404 which only offers XML, and omitting a media type that any response needs would prevent receiving that response.
        //
        // This is a known limitation: a media type which is only acceptable for one response may be advertised for the
        // whole operation, so the server could choose it for a response which can't read it. For example, a 200 response
        // may stream application/jsonl as IAsyncEnumerable<T> while application/xml is only List<T>, and XML is advertised
        // because a 404 response only offers XML. We accept this risk, since servers rarely choose a lower quality format
        // when the preferred one is available. Lowering the quality of such media types could mitigate this.
        //
        // OrderByDescending is stable, so ties keep their order in the spec.
        var acceptedMediaTypes = responseSet
            .GetResponses()
            .SelectMany(p => responseBodyResolver.GetCompatibleMediaTypes(p))
            .Select(p => (p.MediaType.Key, p.Quality))
            .GroupBy(p => p.Key)
            .Select(g => (Key: g.Key, Quality: g.Max(p => p.Quality)))
            .OrderByDescending(p => p.Quality)
            .ToList();

        if (acceptedMediaTypes.Count > 0)
        {
            foreach ((string key, double quality) in acceptedMediaTypes)
            {
                yield return ExpressionStatement(InvocationExpression(
                        SyntaxHelpers.MemberAccess(RequestMessageParameterName, "Headers", "Accept", "Add"))
                    .AddArgumentListArguments(
                        Argument(ObjectCreationExpression(WellKnownTypes.System.Net.Http.Headers.MediaTypeWithQualityHeaderValue.Name)
                            .AddArgumentListArguments(
                                Argument(SyntaxHelpers.StringLiteral(key)),
                                Argument(LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(quality)))))));
            }
        }
        else if (MediaTypeSelector.Select(primaryResponse) is { } mediaType)
        {
            // No serializer-backed media types, fall back to the selector (e.g. binary strings) without a quality
            yield return ExpressionStatement(InvocationExpression(
                    SyntaxHelpers.MemberAccess(RequestMessageParameterName, "Headers", "Accept", "Add"))
                .AddArgumentListArguments(
                    Argument(ObjectCreationExpression(WellKnownTypes.System.Net.Http.Headers.MediaTypeWithQualityHeaderValue.Name)
                        .AddArgumentListArguments(
                            Argument(SyntaxHelpers.StringLiteral(mediaType.Key))))));
        }

        INameFormatter propertyNameFormatter = NameFormatterSelector.GetFormatter(NameKind.Property);
        foreach (var headerParameter in operation.GetAllParameters()
            .Where(p => p.Element.In == ParameterLocation.Header)
            .Select(p => p.Element))
        {
            string propertyName = propertyNameFormatter.Format(headerParameter.Name ?? string.Empty);

            ExpressionSyntax valueExpression;
            if (headerParameter.Schema?.IsType(JsonSchemaType.Array) == true)
            {
                valueExpression = InvocationExpression(
                    MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SerializationNamespace.HeaderSerializer,
                        IdentifierName("SerializeList")),
                    ArgumentList(SeparatedList(
                    [
                        Argument(IdentifierName(propertyName)),
                        // Each item is serialized on its own, so it takes the item format
                        Argument(LiteralSchemaFormatGenerator.Generate(SerializationNamespace, headerParameter.Schema?.Items))
                    ])));
            }
            else
            {
                valueExpression = InvocationExpression(
                    MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SerializationNamespace.HeaderSerializer,
                        IdentifierName("SerializePrimitive")),
                    ArgumentList(SeparatedList(
                    [
                        Argument(IdentifierName(propertyName)),
                        Argument(LiteralSchemaFormatGenerator.Generate(SerializationNamespace, headerParameter.Schema))
                    ])));
            }

            StatementSyntax statement = ExpressionStatement(InvocationExpression(
                    SyntaxHelpers.MemberAccess(RequestMessageParameterName, "Headers", "Add"))
                .AddArgumentListArguments(
                    Argument(SyntaxHelpers.StringLiteral(headerParameter.Name)),
                    Argument(valueExpression)));

            if (!headerParameter.Required)
            {
                statement = MethodHelpers.IfNotNull(
                    IdentifierName(propertyName),
                    Block(statement));
            }

            yield return statement;
        }
    }

    public static InvocationExpressionSyntax InvokeAddHeaders(ExpressionSyntax requestInstance,
        ExpressionSyntax contextInstance,
        ExpressionSyntax requestMessageInstance) =>
        InvocationExpression(
                MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                    requestInstance,
                    IdentifierName(AddHeadersMethodName)))
            .AddArgumentListArguments(Argument(contextInstance), Argument(requestMessageInstance));
}

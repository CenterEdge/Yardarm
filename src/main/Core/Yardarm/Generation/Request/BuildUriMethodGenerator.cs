using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;
using Yardarm.Generation.Schema;
using Yardarm.Helpers;
using Yardarm.Names;
using Yardarm.Serialization;
using Yardarm.Spec;
using Yardarm.Spec.Path;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Yardarm.Generation.Request;

public class BuildUriMethodGenerator(
    GenerationContext context,
    ISerializationNamespace serializationNamespace,
    IRequestsNamespace requestsNamespace)
    : IRequestMemberGenerator
{
    public const string BuildUriMethodName = "BuildUri";
    public const string ContextParameterName = "context";

    protected GenerationContext Context { get; } = context;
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
                WellKnownTypes.System.Uri.Name,
                explicitInterfaceSpecifier: null,
                Identifier(BuildUriMethodName),
                typeParameterList: default,
                ParameterList(SingletonSeparatedList(
                    Parameter(
                        attributeLists: default,
                        modifiers: default,
                        requestsNamespace.BuildRequestContext,
                        Identifier(ContextParameterName),
                        @default: null))),
                constraintClauses: default,
                Block(GenerateBody(operation, mediaType)),
                expressionBody: null)
        ];
    }

    private Func<PathSegment, InterpolationSyntax> CreateLegacyParameterInterpolationBuilder(
        Dictionary<string, IOpenApiParameter> allParameters,
        INameFormatter propertyNameFormatter)
    {
        // Uses less performant string interpolation that generates intermediate strings
        // for target frameworks < .NET 6.0

        return pathSegment =>
        {
            allParameters.TryGetValue(pathSegment.Value, out var parameter);
            IOpenApiSchema? schema = GetValueSchema(parameter);

            if (schema?.IsType(JsonSchemaType.Array) == true)
            {
                return Interpolation(InvocationExpression(
                    MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                        SerializationNamespace.PathSegmentSerializer,
                        IdentifierName("SerializeList")),
                    ArgumentList(SeparatedList([
                        Argument(SyntaxHelpers.StringLiteral(pathSegment.Value)),
                        Argument(IdentifierName(propertyNameFormatter.Format(pathSegment.Value))),
                        Argument(GetStyleExpression(parameter)),
                        Argument(GetExplodeExpression(parameter)),
                        Argument(LiteralSchemaFormatGenerator.Generate(SerializationNamespace, schema.Items))
                    ]))));
            }
            else
            {
                return Interpolation(InvocationExpression(
                    MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                        SerializationNamespace.PathSegmentSerializer,
                        IdentifierName("Serialize")),
                    ArgumentList(SeparatedList([
                        Argument(SyntaxHelpers.StringLiteral(pathSegment.Value)),
                        Argument(IdentifierName(propertyNameFormatter.Format(pathSegment.Value))),
                        Argument(GetStyleExpression(parameter)),
                        Argument(LiteralSchemaFormatGenerator.Generate(SerializationNamespace, schema))
                    ]))));
            }
        };
    }

    private static Func<PathSegment, InterpolationSyntax> CreateModernParameterInterpolationBuilder(
        Dictionary<string, IOpenApiParameter> allParameters,
        INameFormatter propertyNameFormatter,
        Func<PathSegment, InterpolationSyntax> legacyBuilder)
    {
        // Uses more performant string interpolation, passing explode, style, and name via the
        // alignment and format values. See PathSegmentInterpolatedStringHandler for details.

        return pathSegment =>
        {
            allParameters.TryGetValue(pathSegment.Value, out var parameter);
            IOpenApiSchema? schema = GetValueSchema(parameter);

            // For arrays, the format and content encoding apply to each item, so they come from the item schema
            IOpenApiSchema? formatSchema = schema?.IsType(JsonSchemaType.Array) == true
                ? schema.Items
                : schema;

            // The interpolation format can only pass the schema format, not a content encoding such as base64url,
            // so those parameters are serialized by PathSegmentSerializer and appended as strings
            if (LiteralSchemaFormatGenerator.GetContentEncoding(formatSchema) is not null)
            {
                return legacyBuilder(pathSegment);
            }

            int alignment = 0;
            string? format = null;

            if (parameter is not null)
            {
                format = formatSchema?.Format;

                if (parameter.Style == ParameterStyle.Label)
                {
                    alignment = 1;
                }
                else if (parameter.Style == ParameterStyle.Matrix)
                {
                    alignment = 2 + pathSegment.Value.Length;
                    if (parameter.Explode)
                    {
                        alignment = -alignment;
                    }

                    format = $"{pathSegment.Value}{format}";
                }
            }

            return Interpolation(
                IdentifierName(propertyNameFormatter.Format(pathSegment.Value)),
                alignment != 0
                    ? InterpolationAlignmentClause(Token(SyntaxKind.CommaToken), LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(alignment)))
                    : null,
                format is not null
                    ? InterpolationFormatClause(Token(SyntaxKind.ColonToken), Token(default, SyntaxKind.InterpolatedStringTextToken, format, format, default))
                    : null);
        };
    }

    public IEnumerable<StatementSyntax> GenerateBody(ILocatedOpenApiElement<OpenApiOperation> operation,
        ILocatedOpenApiElement<IOpenApiMediaType>? mediaType)
    {
        var propertyNameFormatter = Context.NameFormatterSelector.GetFormatter(NameKind.Property);

        var path = (LocatedOpenApiElement<IOpenApiPathItem>)operation.Parent!;

        var allParameters = operation.GetAllParameters()
            .Select(p => p.Element)
            .Where(p => p.Name is not null)
            .ToDictionary(p => p.Name!, p => p);

        PathSegment[] parsedPath = PathParser.Parse(path.Key);

        ExpressionSyntax pathExpression;
        if (parsedPath is [] or [{ Type: PathSegmentType.Text }])
        {
            // No path parameters, just return the path, but use the parsed value that trims the leading slash
            pathExpression = SyntaxHelpers.StringLiteral(parsedPath.Length > 0 ? parsedPath[0].Value : "");
        }
        else if (Context.CurrentTargetFramework.Version.Major >= 6)
        {
            pathExpression = parsedPath.ToInterpolatedStringExpression(
                CreateModernParameterInterpolationBuilder(allParameters, propertyNameFormatter,
                    CreateLegacyParameterInterpolationBuilder(allParameters, propertyNameFormatter)));

            // Yield a 256 character stackalloc for an initial buffer
            yield return LocalDeclarationStatement(VariableDeclaration(
                type: QualifiedName(
                    IdentifierName("System"),
                    GenericName(
                        Identifier("Span"),
                        TypeArgumentList(SingletonSeparatedList<TypeSyntax>(PredefinedType(Token(SyntaxKind.CharKeyword)))))),
                variables: SingletonSeparatedList(VariableDeclarator(
                    Identifier("initialBuffer"),
                    argumentList: null,
                    initializer: EqualsValueClause(
                        StackAllocArrayCreationExpression(
                            ArrayType(PredefinedType(Token(SyntaxKind.CharKeyword)))
                            .WithRankSpecifiers(SingletonList(
                            ArrayRankSpecifier(SingletonSeparatedList<ExpressionSyntax>(
                                LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(256))
                            ))))))))));

            // Wrap in a call to PathSegmentSerializer.Serialize to ensure the handler is used
            pathExpression = InvocationExpression(
                MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                    SerializationNamespace.PathSegmentSerializer,
                    IdentifierName("Build")),
                ArgumentList(SeparatedList([
                    Argument(IdentifierName("initialBuffer")),
                    Argument(pathExpression)
                ])));
        }
        else
        {
            pathExpression = parsedPath.ToInterpolatedStringExpression(
                CreateLegacyParameterInterpolationBuilder(allParameters, propertyNameFormatter));
        }

        ILocatedOpenApiElement<IOpenApiParameter>[] queryParameters = operation.GetAllParameters()
            .Where(p => p.Element.Name is not null && (p.Element.In ?? ParameterLocation.Query) == ParameterLocation.Query)
            .ToArray();

        if (queryParameters.Length > 0)
        {
            const string queryStringBuilderVariableName = "queryStringBuilder";

            yield return LocalDeclarationStatement(VariableDeclaration(SerializationNamespace.QueryStringBuilder,
                SingletonSeparatedList(VariableDeclarator(
                    Identifier(queryStringBuilderVariableName),
                    null,
                    EqualsValueClause(ImplicitObjectCreationExpression(
                        Token(SyntaxKind.NewKeyword),
                        ArgumentList(SingletonSeparatedList(
                            Argument(pathExpression))),
                        null))))));

            foreach (ILocatedOpenApiElement<IOpenApiParameter> locatedQueryParameter in queryParameters)
            {
                IOpenApiParameter queryParameter = locatedQueryParameter.Element;
                IOpenApiSchema? querySchema = GetValueSchema(queryParameter);

                if (TryGenerateAppendObject(locatedQueryParameter, queryStringBuilderVariableName,
                        propertyNameFormatter) is { } appendObjectStatement)
                {
                    yield return appendObjectStatement;
                }
                else if (querySchema?.IsType(JsonSchemaType.Array) == true)
                {
                    yield return ExpressionStatement(InvocationExpression(MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            IdentifierName(queryStringBuilderVariableName),
                            IdentifierName("AppendList")),
                        ArgumentList(SeparatedList(
                        [
                            Argument(SyntaxHelpers.StringLiteral(Uri.EscapeDataString(queryParameter.Name!))),
                            Argument(IdentifierName(propertyNameFormatter.Format(queryParameter.Name!))),
                            Argument(LiteralExpression(queryParameter.Explode ? SyntaxKind.TrueLiteralExpression: SyntaxKind.FalseLiteralExpression)),
                            Argument(GetQueryDelimiterExpression(queryParameter)),
                            Argument(LiteralExpression(queryParameter.AllowReserved ? SyntaxKind.TrueLiteralExpression: SyntaxKind.FalseLiteralExpression)),
                            Argument(LiteralSchemaFormatGenerator.Generate(SerializationNamespace, querySchema.Items))
                        ]))));
                }
                else
                {
                    yield return ExpressionStatement(InvocationExpression(MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            IdentifierName(queryStringBuilderVariableName),
                            IdentifierName("AppendPrimitive")),
                        ArgumentList(SeparatedList(
                        [
                            Argument(SyntaxHelpers.StringLiteral(Uri.EscapeDataString(queryParameter.Name!))),
                            Argument(IdentifierName(propertyNameFormatter.Format(queryParameter.Name!))),
                            Argument(LiteralExpression(queryParameter.AllowReserved ? SyntaxKind.TrueLiteralExpression: SyntaxKind.FalseLiteralExpression)),
                            Argument(LiteralSchemaFormatGenerator.Generate(SerializationNamespace, querySchema))
                        ]))));
                }
            }

            yield return ReturnStatement(ObjectCreationExpression(
                WellKnownTypes.System.Uri.Name,
                ArgumentList(SeparatedList(
                [
                    Argument(InvocationExpression(MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                        IdentifierName(queryStringBuilderVariableName), IdentifierName("ToString")))),
                    Argument(WellKnownTypes.System.UriKind.RelativeOrAbsolute),
                ])),
                initializer: null));
        }
        else
        {
            yield return ReturnStatement(ObjectCreationExpression(
                WellKnownTypes.System.Uri.Name,
                ArgumentList(SeparatedList(
                [
                    Argument(pathExpression),
                    Argument(WellKnownTypes.System.UriKind.RelativeOrAbsolute),
                ])),
                initializer: null));
        }
    }

    private StatementSyntax? TryGenerateAppendObject(ILocatedOpenApiElement<IOpenApiParameter> locatedParameter,
        string queryStringBuilderVariableName, INameFormatter propertyNameFormatter)
    {
        IOpenApiParameter parameter = locatedParameter.Element;

        if (parameter.Style is not (null or ParameterStyle.Form or ParameterStyle.SpaceDelimited or ParameterStyle.PipeDelimited)
            || locatedParameter.GetSchema() is not { } schema
            || !schema.Element.IsType(JsonSchemaType.Object))
        {
            return null;
        }

        // OpenAPI does not define exploded spaceDelimited or pipeDelimited objects, so only form style may explode
        bool explode = parameter.Style is null or ParameterStyle.Form
            && parameter.Explode;

        ExpressionSyntax parameterValue = IdentifierName(propertyNameFormatter.Format(parameter.Name!));

        ITypeGenerator schemaGenerator = Context.TypeGeneratorRegistry.Get(schema);

        ExpressionSyntax properties;
        ExpressionSyntax format = SyntaxHelpers.StringLiteral(null);
        if (schemaGenerator is DictionarySchemaGenerator)
        {
            IOpenApiSchema valueSchema = schema.GetAdditionalPropertiesOrDefault().Element;
            if (!IsLiteral(valueSchema))
            {
                return null;
            }

            properties = parameterValue;
            format = LiteralSchemaFormatGenerator.Generate(SerializationNamespace, valueSchema);
        }
        else if (schemaGenerator is ObjectSchemaGenerator and not AllOfSchemaGenerator
                 && schemaGenerator.TypeInfo.Name is QualifiedNameSyntax { Right.Identifier.ValueText: var ownerName })
        {
            // Composed schemas (allOf, oneOf, anyOf) keep the AppendPrimitive fallback: their generated types
            // don't expose every property directly. Nested objects and arrays are not defined for query parameter
            // object serialization, so include only primitives and unions of primitives.
            var primitiveProperties = schema.GetProperties()
                .Where(p => IsLiteral(p.Element))
                .ToArray();

            IOpenApiSchema? additionalPropertiesSchema = schema.Element.AllowsUndeclaredProperties
                && schema.GetAdditionalPropertiesOrDefault().Element is var valueSchema
                && IsLiteral(valueSchema)
                ? valueSchema
                : null;

            if (primitiveProperties.Length == 0 && additionalPropertiesSchema is null)
            {
                return null;
            }

            TypeSyntax keyValuePairType = WellKnownTypes.System.Collections.Generic.KeyValuePair.Name(
                PredefinedType(Token(SyntaxKind.StringKeyword)),
                NullableType(PredefinedType(Token(SyntaxKind.StringKeyword))));

            ExpressionSyntax propertyArray = ArrayCreationExpression(
                ArrayType(keyValuePairType, SingletonList(ArrayRankSpecifier(
                    SingletonSeparatedList<ExpressionSyntax>(OmittedArraySizeExpression())))),
                InitializerExpression(SyntaxKind.ArrayInitializerExpression,
                    SeparatedList<ExpressionSyntax>(primitiveProperties.Select(property =>
                        ObjectCreationExpression(keyValuePairType)
                            .AddArgumentListArguments(
                                Argument(SyntaxHelpers.StringLiteral(property.Key)),
                                Argument(InvocationExpression(
                                    MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                                        SerializationNamespace.QueryStringBuilder,
                                        IdentifierName("SerializeProperty")),
                                    ArgumentList(SeparatedList(
                                    [
                                        Argument(MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                                            parameterValue,
                                            IdentifierName(ObjectSchemaGenerator.GetPropertyName(Context, property.Key, ownerName)))),
                                        Argument(LiteralSchemaFormatGenerator.Generate(SerializationNamespace, property.Element))
                                    ])))))))));

            if (additionalPropertiesSchema is not null)
            {
                // Append primitive additional property values after the declared properties
                propertyArray = InvocationExpression(
                    MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                        SerializationNamespace.QueryStringBuilder,
                        IdentifierName("SerializeProperties")),
                    ArgumentList(SeparatedList(
                    [
                        Argument(propertyArray),
                        Argument(MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                            parameterValue,
                            IdentifierName(Context.NameFormatterSelector.GetFormatter(NameKind.Property)
                                .Format("AdditionalProperties")))),
                        Argument(LiteralSchemaFormatGenerator.Generate(SerializationNamespace, additionalPropertiesSchema))
                    ])));
            }

            properties = ConditionalExpression(
                IsPatternExpression(parameterValue, ConstantPattern(LiteralExpression(SyntaxKind.NullLiteralExpression))),
                LiteralExpression(SyntaxKind.NullLiteralExpression),
                propertyArray);
        }
        else
        {
            return null;
        }

        return ExpressionStatement(InvocationExpression(MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                IdentifierName(queryStringBuilderVariableName),
                IdentifierName("AppendObject")),
            ArgumentList(SeparatedList(
            [
                Argument(SyntaxHelpers.StringLiteral(Uri.EscapeDataString(parameter.Name!))),
                Argument(properties),
                Argument(LiteralExpression(explode ? SyntaxKind.TrueLiteralExpression : SyntaxKind.FalseLiteralExpression)),
                Argument(GetQueryDelimiterExpression(parameter)),
                Argument(LiteralExpression(parameter.AllowReserved ? SyntaxKind.TrueLiteralExpression : SyntaxKind.FalseLiteralExpression)),
                Argument(format)
            ]))));
    }

    // Primitives and unions of primitives are both serialized as a single literal
    private bool IsLiteral(IOpenApiSchema schema) =>
        schema.IsPrimitive || TypeUnionSchemaGenerator.IsTypeUnion(schema, Context);

    /// <summary>
    /// Gets the schema of the parameter's value. A nullable <c>oneOf</c> wrapper is generated as its non-null
    /// alternative, so that alternative is returned, so a nullable array is serialized as a list and keeps its
    /// item format.
    /// </summary>
    private static IOpenApiSchema? GetValueSchema(IOpenApiParameter? parameter) =>
        parameter?.Schema is { } schema && schema.TryGetNullableUnderlyingSchema(out IOpenApiSchema? underlyingSchema)
            ? underlyingSchema
            : parameter?.Schema;

    private static ExpressionSyntax GetQueryDelimiterExpression(IOpenApiParameter parameter) =>
        parameter.Style switch
        {
            ParameterStyle.SpaceDelimited => SyntaxHelpers.StringLiteral("%20"),
            ParameterStyle.PipeDelimited => SyntaxHelpers.StringLiteral("|"),
            _ => SyntaxHelpers.StringLiteral(",")
        };

    public static InvocationExpressionSyntax InvokeBuildUri(ExpressionSyntax requestInstance,
        ExpressionSyntax contextInstance) =>
        InvocationExpression(
                MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                    requestInstance,
                    IdentifierName(BuildUriMethodName)))
            .AddArgumentListArguments(Argument(contextInstance));

    protected ExpressionSyntax GetStyleExpression(IOpenApiParameter? parameter) =>
        MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
            SerializationNamespace.PathSegmentStyle,
            parameter?.Style switch
            {
                ParameterStyle.Label => IdentifierName("Label"),
                ParameterStyle.Matrix => IdentifierName("Matrix"),
                _ => IdentifierName("Simple")
            });

    protected ExpressionSyntax GetExplodeExpression(IOpenApiParameter parameter) =>
        parameter.Explode
            ? LiteralExpression(SyntaxKind.TrueLiteralExpression)
            : LiteralExpression(SyntaxKind.FalseLiteralExpression);
}

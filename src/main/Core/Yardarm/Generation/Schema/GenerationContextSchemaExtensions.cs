using System;
using Microsoft.OpenApi;
using Yardarm.Spec;

namespace Yardarm.Generation.Schema;

/// <summary>
/// Extensions for inspecting schemas where the result depends on the generation options.
/// </summary>
public static class GenerationContextSchemaExtensions
{
    extension(GenerationContext context)
    {
        /// <summary>
        /// Gets whether the type generated for a schema should be annotated as nullable because the schema allows null.
        /// </summary>
        /// <remarks>
        /// In addition to <c>schema.Nullable</c>, this includes a null alternative of a type union. A union doesn't
        /// have a case for null, so it can only be represented by making the union nullable.
        /// </remarks>
        /// <param name="schema">The schema to inspect.</param>
        /// <returns><c>true</c> if the schema allows null.</returns>
        public bool IsNullable(IOpenApiSchema schema)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(schema);

            return schema.Nullable || TypeUnionSchemaGenerator.IsNullableTypeUnion(schema, context);
        }
    }
}

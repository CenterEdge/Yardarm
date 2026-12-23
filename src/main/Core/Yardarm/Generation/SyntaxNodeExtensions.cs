using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Yardarm.Generation.Schema;

namespace Yardarm.Generation;

public static class SyntaxNodeExtensions
{
    private const string ResourceNameKey = "ResourceName";
    private const string IncludedFileNameKey = "IncludedFileName";
    private const string SpecialMemberKey = "SpecialMember";

    /// <param name="node">Compilation unit.</param>
    extension(CompilationUnitSyntax node)
    {
        /// <summary>
        /// Annotates a <see cref="CompilationUnitSyntax"/> as derived from a specific resource file name.
        /// </summary>
        /// <param name="resourceName">Resource name which was the source of the compilation unit.</param>
        /// <returns></returns>
        public CompilationUnitSyntax AddResourceNameAnnotation(string resourceName) =>
            node.WithAdditionalAnnotations(
                new SyntaxAnnotation(ResourceNameKey, resourceName));

        /// <summary>
        /// Gets the resource file name that was the source of a <see cref="CompilationUnitSyntax"/>, if any.
        /// </summary>
        /// <returns>The resource name or null.</returns>
        public string? GetResourceNameAnnotation() =>
            node.GetAnnotations(ResourceNameKey).FirstOrDefault()?.Data;

        /// <summary>
        /// Annotates a <see cref="CompilationUnitSyntax"/> as derived from a specific included file name.
        /// </summary>
        /// <param name="resourceName">File name which was the source of the compilation unit.</param>
        /// <returns>Modified compilation unit.</returns>
        public CompilationUnitSyntax AddIncludedFileNameAnnotation(string resourceName) =>
            node.WithAdditionalAnnotations(
                new SyntaxAnnotation(IncludedFileNameKey, resourceName));

        /// <summary>
        /// Gets the included file name that was the source of a <see cref="CompilationUnitSyntax"/>, if any.
        /// </summary>
        /// <returns>The file name or null.</returns>
        public string? GetIncludedFileNameAnnotation() =>
            node.GetAnnotations(IncludedFileNameKey).FirstOrDefault()?.Data;
    }

    /// <param name="node">Syntax node to check.</param>
    extension<T>(T node)
        where T : SyntaxNode
    {
        /// <summary>
        /// Annotates a <see cref="SyntaxNode"/> as a special member.
        /// </summary>
        /// <typeparam name="T">Type of syntax node.</typeparam>
        /// <param name="specialMember">The special member name.</param>
        /// <returns>The modified SyntaxNode.</returns>
        public T AddSpecialMemberAnnotation(string specialMember) =>
            node.WithAdditionalAnnotations(
                new SyntaxAnnotation(SpecialMemberKey, specialMember));

        /// <summary>
        /// Gets the special member annotation on a <see cref="SyntaxNode"/>, if any.
        /// </summary>
        /// <typeparam name="T">Type of syntax node.</typeparam>
        /// <returns>The special member name or null.</returns>
        public string? GetSpecialMemberAnnotation() =>
            node.GetAnnotations(SpecialMemberKey).FirstOrDefault()?.Data;

        /// <summary>
        /// Gets the resource file name that was the source of a <see cref="CompilationUnitSyntax"/>, if any.
        /// </summary>
        /// <param name="specialMember">Special member to find.</param>
        /// <returns>All special members of the given type.</returns>
        public IEnumerable<SyntaxNode> GetSpecialMembers(string specialMember) =>
            node.GetAnnotatedNodes(SpecialMemberKey)
                .Where(p => p.GetSpecialMemberAnnotation() == specialMember);

        /// <summary>
        /// Returns <c>true</c> if the <see cref="SyntaxNode"/> is an externally discriminated union, otherwise <c>false</c>.
        /// </summary>
        /// <returns><c>true</c> if the <see cref="SyntaxNode"/> is an externally discriminated union, otherwise <c>false</c>.</returns>
        /// <remarks>
        /// An externally discriminated union is a union type that is serialized as an object with a single property, the name of that
        /// property determining the type of value of the union. The contents of the case are serialized within the property.
        /// </remarks>
        public bool IsExternallyDiscriminatedUnion()
        {
            ArgumentNullException.ThrowIfNull(node);

            return node.GetGeneratorAnnotation() == typeof(ExternallyDiscriminatedUnionSchemaGenerator);
        }

        /// <summary>
        /// Returns <c>true</c> if the <see cref="SyntaxNode"/> is a type union, otherwise <c>false</c>.
        /// </summary>
        /// <returns><c>true</c> if the <see cref="SyntaxNode"/> is a type union, otherwise <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> may not be <c>null</c>.</exception>
        /// <remarks>
        /// A type union is a union of simple types, such as a <see cref="Guid"/> and an integer, that is serialized as
        /// the value itself. The type of the value is determined from the value.
        /// </remarks>
        public bool IsTypeUnion()
        {
            ArgumentNullException.ThrowIfNull(node);

            return node.GetGeneratorAnnotation() == typeof(TypeUnionSchemaGenerator);
        }

        /// <summary>
        /// Returns <c>true</c> if the <see cref="SyntaxNode"/> is an extensible enumeration, otherwise <c>false</c>.
        /// </summary>
        /// <returns><c>true</c> if the <see cref="SyntaxNode"/> is an extensible enumeration, otherwise <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> may not be <c>null</c>.</exception>
        /// An extensible enumeration is a strongly-typed string value that can accept any string, not just well-known values.
        public bool IsExtensibleEnumeration()
        {
            ArgumentNullException.ThrowIfNull(node);

            return node.GetGeneratorAnnotation() == typeof(ExtensibleEnumSchemaGenerator);
        }
    }
}

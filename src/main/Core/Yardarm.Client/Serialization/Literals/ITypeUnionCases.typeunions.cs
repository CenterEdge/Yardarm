using System.Runtime.CompilerServices;

namespace RootNamespace.Serialization.Literals;

/// <summary>
/// Lists the cases of a type union, so converters can read and write the union without reflection.
/// </summary>
/// <remarks>
/// Implementations must be structs. The converters are only referenced by an attribute, and Native AOT doesn't generate
/// the code for a generic type referenced that way if any of its type arguments is a reference type.
/// </remarks>
/// <typeparam name="TUnion">Type of the union.</typeparam>
internal interface ITypeUnionCases<TUnion>
    where TUnion : struct, IUnion
{
    /// <summary>
    /// Creates the list of cases, in the order they are tried when reading, from the most to the least specific.
    /// </summary>
    TypeUnionCase<TUnion>[] Cases { get; }
}

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RootNamespace.Serialization.Literals;

/// <summary>
/// Implemented by unions of simple types so that their public constructors, which the converters use to find the cases,
/// are preserved when trimming or using Native AOT.
/// </summary>
/// <remarks>
/// Native AOT ignores <see cref="DynamicallyAccessedMembersAttribute"/> on the type parameter of a converter which is only
/// referenced in an attribute, without a warning, and so does trimming on .NET 11. It is respected in the interface list
/// of a type, so the converters require this interface.
/// </remarks>
/// <typeparam name="TSelf">Type of the union.</typeparam>
// Don't add a struct constraint to TSelf. It makes trimming on .NET 11 ignore the annotation, also without a warning.
internal interface ITypeUnion<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TSelf> : IUnion
    where TSelf : ITypeUnion<TSelf>
{
}

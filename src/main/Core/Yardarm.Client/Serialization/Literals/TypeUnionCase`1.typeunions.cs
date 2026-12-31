using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using RootNamespace.Serialization.Literals.Converters;

namespace RootNamespace.Serialization.Literals;

/// <summary>
/// A single case of a type union, read and written using the <see cref="LiteralConverter{T}"/> registered for the
/// type of the case.
/// </summary>
/// <typeparam name="TUnion">Type of the union.</typeparam>
/// <remarks>
/// The cases are found using the public constructors of the union, since the compiler adds one for each case. The
/// <see cref="DynamicallyAccessedMembersAttribute"/> on <typeparamref name="TUnion"/> preserves them when trimming, and
/// <see cref="LiteralConverterAttribute.ConvertedType"/> preserves them for Native AOT.
/// </remarks>
internal sealed class TypeUnionCase<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TUnion>
    where TUnion : struct, IUnion
{
    private readonly Type _type;
    private readonly LiteralSchemaFormat _format;
#if NET8_0_OR_GREATER
    private readonly ConstructorInvoker _constructor;
#else
    private readonly ConstructorInfo _constructor;
#endif

    private TypeUnionCase(ConstructorInfo constructor)
    {
        _type = constructor.GetParameters()[0].ParameterType;
#if NET8_0_OR_GREATER
        _constructor = ConstructorInvoker.Create(constructor);
#else
        _constructor = constructor;
#endif

        // DateTime is the only type with a different literal based on the format, and it is only generated for dates
        _format = new LiteralSchemaFormat(_type == typeof(DateTime) ? "date" : null);

        Kind = GetKind(_type);
    }

    /// <summary>
    /// Gets the kind of JSON value which represents the case.
    /// </summary>
    public TypeUnionCaseKind Kind { get; }

    private LiteralConverter Converter => LiteralConverterRegistry.Instance.Get(_type);

    /// <summary>
    /// Gets the cases of the union in the order they should be tried when reading, from the most to the least specific.
    /// </summary>
    public static TypeUnionCase<TUnion>[] GetCases() =>
    [
        .. typeof(TUnion).GetConstructors()
            .Where(p => p.GetParameters().Length == 1)
            .Select(p => new TypeUnionCase<TUnion>(p))
            .OrderBy(p => p.GetReadRank())
    ];

    /// <summary>
    /// Returns <c>true</c> if a value held by the union is of this case.
    /// </summary>
    public bool IsMatch(object value) => value.GetType() == _type;

    /// <summary>
    /// Tries to read a literal as this case.
    /// </summary>
    /// <param name="value">Literal to read.</param>
    /// <param name="result">The union holding the value, if the literal is valid for this case.</param>
    /// <returns><c>true</c> if the literal is valid for this case, otherwise <c>false</c>.</returns>
    public bool TryRead(string value, out TUnion result)
    {
        if (Converter.TryReadObject(value, in _format, out object? caseValue))
        {
#if NET8_0_OR_GREATER
            result = (TUnion)_constructor.Invoke(caseValue);
#else
            result = (TUnion)_constructor.Invoke([caseValue]);
#endif
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Writes a value of this case as a literal.
    /// </summary>
    public string Write(object value) => Converter.WriteObject(value, in _format);

#if NET6_0_OR_GREATER

    /// <summary>
    /// Tries to write a value of this case as a literal to a character buffer.
    /// </summary>
    public bool TryWrite(object value, Span<char> destination, out int charsWritten) =>
        Converter.TryWriteObject(value, in _format, destination, out charsWritten);

#endif

    private static TypeUnionCaseKind GetKind(Type type)
    {
        if (type.IsEnum)
        {
            // The type code of an enum is the type code of its underlying integer
            return TypeUnionCaseKind.String;
        }

        return Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => TypeUnionCaseKind.Boolean,
            >= TypeCode.SByte and <= TypeCode.Decimal => TypeUnionCaseKind.Number,
            _ => TypeUnionCaseKind.String
        };
    }

    // Types which accept fewer values are first, since otherwise the types which also accept those values would always
    // be chosen
    private int GetReadRank() =>
        Kind switch
        {
            TypeUnionCaseKind.Boolean => 0,
            TypeUnionCaseKind.Number => Type.GetTypeCode(_type) switch
            {
                // Floating point types are ordered from the most to the least precise
                TypeCode.Decimal => 100,
                TypeCode.Double => 101,
                TypeCode.Single => 102,
                // Type codes for integers are in order of size
                TypeCode integer => (int)integer
            },
            _ when _type.IsEnum => 200,
            _ when _type == typeof(Uri) => 202,
            // An extensible enum also accepts any string, but is more descriptive
            _ when IsExtensibleEnum(_type) => 203,
            _ when _type == typeof(string) => 204,
            // Types with a specific format, such as Guid or DateTimeOffset
            _ => 201
        };

    private static bool IsExtensibleEnum(Type type) =>
        type.GetCustomAttribute<LiteralConverterAttribute>()?.ConverterType is { IsGenericType: true } converterType
        && converterType.GetGenericTypeDefinition() == typeof(ExtensibleEnumLiteralConverter<>);
}

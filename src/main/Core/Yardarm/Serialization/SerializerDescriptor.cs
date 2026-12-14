using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.OpenApi;

namespace Yardarm.Serialization
{
    public class SerializerDescriptor
    {
        public IImmutableSet<SerializerMediaType> MediaTypes { get; }

        public string NameSegment { get; }

        public TypeSyntax SerializerType { get; }

        /// <summary>
        /// If true, the serializer supports deserializing list bodies as <c>IAsyncEnumerable&lt;T&gt;</c> via
        /// <c>DeserializeSequenceAsync</c>, which allows response bodies to be streamed.
        /// </summary>
        public bool SupportsStreaming { get; }

        /// <summary>
        /// Optional filter for the schemas this serializer can handle, given the media type's schema, which may be
        /// <c>null</c>. If it returns false, the media type is treated as having no serializer. If <c>null</c>, all
        /// schemas are supported.
        /// </summary>
        public Func<IOpenApiSchema?, bool>? SupportsSchema { get; init; }

        public SerializerDescriptor(IImmutableSet<SerializerMediaType> mediaTypes, string nameSegment, TypeSyntax serializerType)
            : this(mediaTypes, nameSegment, serializerType, supportsStreaming: false)
        {
        }

        public SerializerDescriptor(IImmutableSet<SerializerMediaType> mediaTypes, string nameSegment, TypeSyntax serializerType,
            bool supportsStreaming)
        {
            ArgumentNullException.ThrowIfNull(mediaTypes);
            ArgumentNullException.ThrowIfNull(nameSegment);
            ArgumentNullException.ThrowIfNull(serializerType);

            MediaTypes = mediaTypes;
            NameSegment = nameSegment;
            SerializerType = serializerType;
            SupportsStreaming = supportsStreaming;
        }
    }
}

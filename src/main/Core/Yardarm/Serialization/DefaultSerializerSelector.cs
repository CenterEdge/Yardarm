using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.OpenApi;
using Yardarm.Spec;

namespace Yardarm.Serialization
{
    public class DefaultSerializerSelector : ISerializerSelector
    {
        private readonly Dictionary<string, SerializerDescriptorWithPriority> _descriptors;

        public DefaultSerializerSelector(IEnumerable<SerializerDescriptor> descriptors)
        {
            ArgumentNullException.ThrowIfNull(descriptors);

            _descriptors = descriptors
                .SelectMany(
                    p => p.MediaTypes,
                    (descriptor, mediaType) => (descriptor, mediaType))
                .ToDictionary(
                    p => p.mediaType.MediaType,
                    p => new SerializerDescriptorWithPriority
                    {
                        Descriptor = p.descriptor, Quality = p.mediaType.Quality
                    });
        }

        public SerializerDescriptorWithPriority? Select(ILocatedOpenApiElement<IOpenApiMediaType> mediaType)
        {
            if (_descriptors.TryGetValue(mediaType.Key, out SerializerDescriptorWithPriority descriptor)
                && descriptor.Descriptor.SupportsSchema?.Invoke(mediaType.Element.Schema) != false)
            {
                return descriptor;
            }

            return null;
        }
    }
}

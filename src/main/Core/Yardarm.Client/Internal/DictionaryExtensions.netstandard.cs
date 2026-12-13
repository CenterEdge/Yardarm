using System.Collections.Generic;

namespace RootNamespace.Internal;

/// <summary>
/// Polyfills <see cref="Dictionary{TKey, TValue}"/> members missing from .NET Standard 2.0.
/// </summary>
internal static class DictionaryExtensions
{
    extension<TKey, TValue>(Dictionary<TKey, TValue> dictionary)
        where TKey : notnull
    {
        public bool TryAdd(TKey key, TValue value)
        {
            if (dictionary.ContainsKey(key))
            {
                return false;
            }

            dictionary.Add(key, value);
            return true;
        }
    }
}

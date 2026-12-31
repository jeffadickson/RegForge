using System.Text;
using System.Text.Json;
using RegForge.Core.Model;

namespace RegForge.Core.Translators;

/// <summary>
/// An index parallel to the validated JSON document. Key objects by property path and
/// array ordinal, never by JsonElement hash (siblings can all have the same hash).
/// The System.Text.Json reader handles escapes, comments and repeated names in subtrees.
/// </summary>
internal sealed class JsonLocations
{
    private Dictionary<string, JsonLocations>? _properties;
    private List<JsonLocations>? _items;
    private readonly SourceSpan? _key;

    private JsonLocations(SourceSpan? key) => _key = key;

    internal JsonLocations(string file, string input)
    {
        // Use the original text, including any whitespace before the root object.
        var bytes = Encoding.UTF8.GetBytes(input);
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions
            { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        reader.Read();
        Index(ref reader, bytes, new Cursor(file));
    }

    internal JsonLocations? this[string name] => _properties?.GetValueOrDefault(name);
    internal JsonLocations? this[int index] => _items?[index];
    internal SourceSpan? At(string name) => this[name]?._key;

    // Compare uses model names, while source formats may name the same property
    // differently. Preserve the source token even when the value is inherited.
    internal void Bind(ExchangeMap map, string path, string property, string key, JsonLocations? inherited = null)
    {
        if ((At(key) ?? inherited?.At(key)) is { } token)
            map.PropertyLocations[(path, property)] = token;
    }

    internal void Track(ExchangeMap map, string path, bool metadata = false)
    {
        if (_properties == null) return;
        foreach (var (name, value) in _properties)
            if (value._key is { } position)
            {
                if (metadata)
                {
                    // A user extension can share a name with an access mode or reset.
                    map.MetadataLocations[(path, name)] = position;
                    map.PropertyLocations.TryAdd((path, name), position);
                }
                else map.PropertyLocations[(path, name)] = position;
            }
    }

    private void Index(ref Utf8JsonReader reader, ReadOnlySpan<byte> bytes, Cursor cursor)
    {
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            _items = [];
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                var item = new JsonLocations(null);
                item.Index(ref reader, bytes, cursor);
                _items.Add(item);
            }
        }
        else if (reader.TokenType == JsonTokenType.StartObject)
        {
            _properties = new(StringComparer.Ordinal);
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                var property = reader.GetString()!;
                var item = new JsonLocations(cursor.At(bytes, checked((int)reader.TokenStartIndex)));
                reader.Read();
                item.Index(ref reader, bytes, cursor);
                // JsonElement.GetProperty otherwise uses the last value, silently
                // discarding both the earlier value and its source location.
                if (!_properties.TryAdd(property, item))
                    throw new InvalidDataException($"Duplicate JSON member '{property}' at {item._key}.");
            }
        }
    }

    private sealed class Cursor(string file)
    {
        private int _line = 1, _column = 1, _offset;

        // TokenStartIndex counts UTF-8 bytes. RegForge reports one-based UTF-16 columns.
        // Advance only through the delta since the previous property, including CRLF.
        internal SourceSpan At(ReadOnlySpan<byte> bytes, int end)
        {
            while (_offset < end)
            {
                var span = bytes[_offset..end];
                int next = span.IndexOfAny((byte)'\r', (byte)'\n');
                if (next < 0)
                {
                    _column += Encoding.UTF8.GetCharCount(span);
                    _offset = end;
                    break;
                }
                _offset += next + 1;
                if (_offset < end && bytes[_offset - 1] == '\r' && bytes[_offset] == '\n') _offset++;
                _line++;
                _column = 1;
            }
            return new(file, _line, _column);
        }
    }
}

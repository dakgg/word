using System;
using System.Collections;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// SheetLoader's array<T> columns keep comma-separated values in one CSV field.
public class TableArrayConverter : JsonConverter
{
    public override bool CanWrite => false;
    public override bool CanConvert(Type type) => type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.StartArray)
        {
            return JArray.Load(reader).ToObject(type, serializer);
        }

        var text = reader.Value?.ToString();
        var array = string.IsNullOrWhiteSpace(text) ? new JArray()
            : new JArray(text.Split(',').Select(value => new JValue(value.Trim())));
        return array.ToObject(type, serializer);
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) =>
        throw new NotSupportedException();
}

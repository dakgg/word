using System;
using System.IO;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// this converts to any type from nested json string
/// </summary>
public class RawJsonConverter : JsonConverter
{
    public override bool CanConvert(Type objectType) => true;
    public override bool CanWrite => true;
    public override bool CanRead => true;

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null)
        {
            writer.WriteNull();
            return;
        }
        var innerWriter = new StringWriter();
        serializer.Serialize(innerWriter, value);
        writer.WriteValue(innerWriter.ToString());
    }

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        var str = reader.Value?.ToString();
        if (string.IsNullOrEmpty(str))
        {
            return null;
        }

        var token = JToken.Parse(str);
        using (var innerReader = token.CreateReader())
        {
            return serializer.Deserialize(innerReader, objectType);
        }
    }
}

using System;

namespace Newtonsoft.Json.UnityConverters
{
    /// <summary>
    /// this converts to any type from nested json string
    /// </summary>
    public class BundlePathConverter : JsonConverter<BundlePath>
    {
        public override bool CanWrite => true;
        public override bool CanRead => true;

        public override void WriteJson(JsonWriter writer, BundlePath value, JsonSerializer serializer)
        {
            writer.WriteValue(value.ToString());
        }

        public override BundlePath ReadJson(JsonReader reader, Type objectType, BundlePath existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            return BundlePath.FromString(reader.Value.ToString());
        }
    }
}

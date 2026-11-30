using System;
using System.Collections;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// this converts to any type from nested raw string
/// </summary>
public class RawStringConverter : JsonConverter
{
    public string[] Keys
    {
        get;
        private set;
    }

    public RawStringConverter() => SetKey();
    public RawStringConverter(string key) => SetKey(key);
    public RawStringConverter(string key1, string key2) => SetKey(key1, key2);
    public RawStringConverter(string key1, string key2, string key3) => SetKey(key1, key2, key3);
    public RawStringConverter(string key1, string key2, string key3, string key4) => SetKey(key1, key2, key3, key4);
    public RawStringConverter(string key1, string key2, string key3, string key4, string key5) => SetKey(key1, key2, key3, key4, key5);
    private static readonly string[] s_listSeparators = { "||" };
    private static readonly string[] s_valueSeparators = { "," };
    private void SetKey(params string[] keys) => Keys = keys;

    public override bool CanConvert(Type objectType) => true;
    public override bool CanWrite => false;
    public override bool CanRead => true;

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        throw new System.NotImplementedException();
    }

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        if (reader.Value == null)
        {
            return null;
        }

        if (objectType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(objectType))
        {
            var strArr = reader.Value.ToString();
            if (string.IsNullOrWhiteSpace(strArr))
            {
                return null;
            }

            var objArr = strArr.Split(s_listSeparators, StringSplitOptions.RemoveEmptyEntries);

            var arr = new JArray();
            for (int i = 0; i < objArr.Length; i++)
            {
                var str = objArr[i];
                arr.Add(GetSingleObject(str));
            }

            using (var innerReader = arr.CreateReader())
            {
                var result = serializer.Deserialize(innerReader, objectType);
                return result;
            }
        }
        else
        {
            var str = reader.Value.ToString();
            if (string.IsNullOrWhiteSpace(str))
            {
                return null;
            }

            var obj = GetSingleObject(str);

            using (var innerReader = obj.CreateReader())
            {
                var result = serializer.Deserialize(innerReader, objectType);
                return result;
            }
        }
    }

    public JToken GetSingleObject(string value)
    {
        if (Keys.Length == 0)
        {
            return new JValue(value.Trim());
        }

        var valueArr = value.Split(s_valueSeparators, StringSplitOptions.RemoveEmptyEntries);
        var obj = new JObject();
        for (int i = 0; i < Keys.Length; i++)
        {
            if (i >= valueArr.Length)
            {
                continue;
            }

            obj[Keys[i]] = valueArr[i].Trim();
        }
        return obj;
    }
}

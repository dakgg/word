using Newtonsoft.Json;
using Newtonsoft.Json.UnityConverters;
using Newtonsoft.Json.UnityConverters.Math;

public static class TableJsonUtils
{
    public static JsonSerializerSettings Settings { get; } = CreateSettings();
    public static JsonSerializer Serializer => JsonSerializer.Create(Settings);

    private static JsonSerializerSettings CreateSettings()
    {
        var settings = new JsonSerializerSettings();
        settings.Converters.Add(new Color32Converter());
        settings.Converters.Add(new ColorConverter());
        settings.Converters.Add(new QuaternionConverter());
        settings.Converters.Add(new Vector2Converter());
        settings.Converters.Add(new Vector3Converter());
        settings.Converters.Add(new Vector2IntConverter());
        settings.Converters.Add(new Vector3IntConverter());
        settings.Converters.Add(new Vector4Converter());
        settings.Converters.Add(new BundlePathConverter());
        return settings;
    }
}

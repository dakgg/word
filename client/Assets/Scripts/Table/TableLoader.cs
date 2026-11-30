using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

public static class TableLoader
{
    public static Task<TableData> LoadAsync(IEnumerable<TextAsset> tables,
        IEnumerable<TextAsset> localizedTables = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Unity assets must be read on the calling (main) thread before parsing in the background.
        var files = new TableData.Files
        {
            Tables = ReadAssets(tables),
            LocalizedTables = localizedTables == null ? null : ReadAssets(localizedTables)
        };
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var data = new TableData(files);
            cancellationToken.ThrowIfCancellationRequested();
            return data;
        }, cancellationToken);
    }

    public static TableData Load(IEnumerable<TextAsset> tables, IEnumerable<TextAsset> localizedTables = null,
        Action<TableData> initialize = null)
    {
        return new TableData(new TableData.Files
        {
            Tables = ReadAssets(tables),
            LocalizedTables = localizedTables == null ? null : ReadAssets(localizedTables)
        }, initialize);
    }

    public static TableData LoadDirectory(string directory, string language = null, Action<TableData> initialize = null)
    {
        if (language != null && (string.IsNullOrWhiteSpace(language) || language == "." || language == ".." ||
            language.IndexOfAny(new[] { '/', '\\' }) >= 0))
        {
            throw new ArgumentException("Language must be a single directory name", nameof(language));
        }

        return new TableData(new TableData.Files
        {
            Tables = ReadDirectory(directory),
            LocalizedTables = language == null ? null : ReadDirectory(Path.Combine(directory, language))
        }, initialize);
    }

    public static string[] GetSupportedLanguages(string directory) =>
        JsonConvert.DeserializeObject<string[]>(File.ReadAllText(Path.Combine(directory, "_support_.txt")));

    private static Dictionary<string, string> ReadDirectory(string directory)
    {
        var result = new Dictionary<string, string>();
        foreach (var path in Directory.GetFiles(directory, "*.csv", SearchOption.TopDirectoryOnly))
        {
            result.Add(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path));
        }

        return result;
    }

    private static Dictionary<string, string> ReadAssets(IEnumerable<TextAsset> assets)
    {
        if (assets == null)
        {
            throw new ArgumentNullException(nameof(assets));
        }

        var result = new Dictionary<string, string>();
        foreach (var asset in assets)
        {
            result.Add(asset.name, asset.text);
        }

        return result;
    }
}

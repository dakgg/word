using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public static class TableRuntimeLoader
{
    public const string SupportedLanguagesAddress = "Tables/SupportedLanguages";
    public const string CommonLabel = "Tables.Common";
    public const string LanguageLabelPrefix = "Tables.";

    public readonly struct Result
    {
        public string Language
        {
            get;
        }
        public TableData Data
        {
            get;
        }

        public Result(string language, TableData data)
        {
            Language = language;
            Data = data;
        }
    }

    public static async Task<Result> LoadAsync(SystemLanguage language,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var manifest = Addressables.LoadAssetAsync<TextAsset>(SupportedLanguagesAddress);
        AsyncOperationHandle<IList<TextAsset>> common = default;
        AsyncOperationHandle<IList<TextAsset>> localized = default;
        try
        {
            await manifest.Task;
            cancellationToken.ThrowIfCancellationRequested();
            if (manifest.Status != AsyncOperationStatus.Succeeded)
            {
                throw new IOException("Failed to load the supported table languages.", manifest.OperationException);
            }

            var supported = JsonConvert.DeserializeObject<string[]>(manifest.Result.text);
            var selected = TableLanguage.Resolve(language, supported);
            common = Addressables.LoadAssetsAsync<TextAsset>(CommonLabel, null);
            localized = Addressables.LoadAssetsAsync<TextAsset>(LanguageLabelPrefix + selected, null);
            await Task.WhenAll(common.Task, localized.Task);
            cancellationToken.ThrowIfCancellationRequested();
            if (common.Status != AsyncOperationStatus.Succeeded ||
                localized.Status != AsyncOperationStatus.Succeeded ||
                common.Result.Count == 0 || localized.Result.Count == 0)
            {
                throw new IOException($"Failed to load common tables or '{selected}' tables.",
                    common.OperationException ?? localized.OperationException);
            }

            var data = await TableLoader.LoadAsync(common.Result, localized.Result, cancellationToken);
            if (data.Questions == null || data.Questions.Count == 0)
            {
                throw new InvalidDataException("The question table is missing or empty.");
            }

            return new Result(selected, data);
        }
        finally
        {
            if (localized.IsValid())
            {
                Addressables.Release(localized);
            }
            if (common.IsValid())
            {
                Addressables.Release(common);
            }
            if (manifest.IsValid())
            {
                Addressables.Release(manifest);
            }
        }
    }
}

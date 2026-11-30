using System;
using System.Collections.Generic;
using UnityEngine;

public static class TableLanguage
{
    public static string Resolve(SystemLanguage language, IReadOnlyCollection<string> supportedLanguages,
        string fallbackLanguage = "en")
    {
        if (supportedLanguages == null || supportedLanguages.Count == 0)
        {
            throw new ArgumentException("Supported table languages are required.", nameof(supportedLanguages));
        }

        string preferred;
        switch (language)
        {
            case SystemLanguage.Korean:
                preferred = "ko";
                break;
            case SystemLanguage.Japanese:
                // SheetLoader currently exports Japanese as jp rather than the ISO code ja.
                preferred = "jp";
                break;
            case SystemLanguage.English:
                preferred = "en";
                break;
            default:
                preferred = fallbackLanguage;
                break;
        }

        foreach (var supported in supportedLanguages)
        {
            if (string.Equals(supported, preferred, StringComparison.Ordinal))
            {
                return supported;
            }
        }

        foreach (var supported in supportedLanguages)
        {
            if (string.Equals(supported, fallbackLanguage, StringComparison.Ordinal))
            {
                return supported;
            }
        }

        throw new InvalidOperationException($"No tables are available for {language} or fallback '{fallbackLanguage}'.");
    }
}

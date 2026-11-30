using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;

public static class TableCsvUtils
{
    public static JArray ProcessCsv(string csv)
    {
        var rows = ReadRows(csv).ToList();
        var result = new JArray();
        if (rows.Count == 0)
        {
            return result;
        }

        var headers = rows[0];
        var columns = new List<int>();
        var names = new HashSet<string>();
        for (int c = 0; c < headers.Count; c++)
        {
            if (string.IsNullOrWhiteSpace(headers[c]) || headers[c].StartsWith("#"))
            {
                continue;
            }

            if (!names.Add(headers[c]))
            {
                throw new InvalidDataException($"Duplicate CSV column '{headers[c]}'");
            }

            columns.Add(c);
        }
        if (columns.Count == 0)
        {
            return result;
        }

        for (int r = 1; r < rows.Count; r++)
        {
            var row = rows[r];
            if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0]) || row[0].StartsWith("#"))
            {
                continue;
            }

            if (row.Count > headers.Count)
            {
                throw new InvalidDataException($"CSV row {r + 1} has more values than headers");
            }

            var obj = new JObject();
            foreach (var c in columns)
            {
                var value = c < row.Count ? row[c] : "";
                // Keep the source loader's empty/# cell semantics and escaped newlines.
                if (string.IsNullOrWhiteSpace(value) || value == "#")
                {
                    continue;
                }

                obj[headers[c]] = value;
            }
            result.Add(obj);
        }
        return result;
    }

    public static IEnumerable<string> ProcessCsvRow(string row)
    {
        var rows = ReadRows(row).ToList();
        if (rows.Count > 1)
        {
            throw new InvalidDataException("Expected a single CSV record");
        }

        return rows.Count == 0 ? new[] { "" } : rows[0];
    }

    public static JArray MergeCsv(string commonCsv, string localizedCsv)
    {
        var common = ProcessCsv(commonCsv);
        var localized = ProcessCsv(localizedCsv);
        var commonHeader = ReadRows(commonCsv).FirstOrDefault();
        var localizedHeader = ReadRows(localizedCsv).FirstOrDefault();
        var key = commonHeader?.FirstOrDefault(h => !string.IsNullOrWhiteSpace(h) && !h.StartsWith("#"));
        var languageKey = localizedHeader?.FirstOrDefault(h => !string.IsNullOrWhiteSpace(h) && !h.StartsWith("#"));
        if (key == null || key != languageKey)
        {
            throw new InvalidDataException("Common and localized CSVs must start with the same row-key column");
        }

        var index = new Dictionary<string, JObject>();
        foreach (JObject row in common)
        {
            var id = row.Value<string>(key);
            if (string.IsNullOrWhiteSpace(id) || !index.TryAdd(id, row))
            {
                throw new InvalidDataException($"Empty or duplicate CSV key '{id}'");
            }
        }
        var translatedKeys = new HashSet<string>();
        foreach (JObject row in localized)
        {
            var id = row.Value<string>(key);
            if (id == null || !translatedKeys.Add(id))
            {
                throw new InvalidDataException($"Empty or duplicate localized key '{id}'");
            }

            if (!index.TryGetValue(id, out var target))
            {
                throw new InvalidDataException($"Localized key '{id}' has no common row");
            }

            foreach (var property in row.Properties())
            {
                if (property.Name != key)
                {
                    target[property.Name] = property.Value.DeepClone();
                }
            }
        }
        return common;
    }

    private static IEnumerable<List<string>> ReadRows(string csv)
    {
        if (string.IsNullOrEmpty(csv))
        {
            yield break;
        }

        var row = new List<string>();
        var field = new StringBuilder();
        bool quoted = false;
        bool wasQuoted = false;
        bool closedQuote = false;
        int start = csv[0] == '\ufeff' ? 1 : 0;
        for (int i = start; i < csv.Length; i++)
        {
            char ch = csv[i];
            if (quoted)
            {
                if (ch != '"')
                {
                    field.Append(ch);
                }
                else if (i + 1 < csv.Length && csv[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    quoted = false;
                    closedQuote = true;
                }
                continue;
            }
            if (ch == ',' || ch == '\r' || ch == '\n')
            {
                row.Add(Value(field, wasQuoted));
                field.Clear();
                wasQuoted = closedQuote = false;
                if (ch == ',')
                {
                    continue;
                }

                if (ch == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n')
                {
                    i++;
                }

                yield return row;
                row = new List<string>();
                continue;
            }
            if (closedQuote)
            {
                if (!char.IsWhiteSpace(ch))
                {
                    throw new InvalidDataException("Unexpected text after a quoted CSV field");
                }

                continue;
            }
            if (ch == '"')
            {
                if (field.ToString().Trim().Length > 0)
                {
                    throw new InvalidDataException("Unexpected quote in an unquoted CSV field");
                }

                field.Clear();
                quoted = wasQuoted = true;
            }
            else
            {
                field.Append(ch);
            }
        }
        if (quoted)
        {
            throw new InvalidDataException("Unterminated quoted CSV field");
        }

        if (field.Length > 0 || row.Count > 0 || wasQuoted)
        {
            row.Add(Value(field, wasQuoted));
            yield return row;
        }
    }

    private static string Value(StringBuilder field, bool quoted) =>
        (quoted ? field.ToString() : field.ToString().Trim()).Replace("\\n", "\n");
}

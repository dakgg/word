using System;
using System.Collections.Generic;
#if !SERVER
using UnityEngine.AddressableAssets;
#endif

public class TableTestContext
{
    public bool Success { get; private set; } = true;
    bool m_AddStackTrace;
    private bool m_IncludeStringTest;
    private bool m_IncludeNonStringTest;
    TableData.IDebugId m_CurrentKey;
    System.Text.StringBuilder m_Builder = new System.Text.StringBuilder();
    List<IEnumerable<object>> m_Testables = new List<IEnumerable<object>>();

    public TableTestContext(bool withStackTrace, bool withStringTest, bool withNonStringTest)
    {
        m_AddStackTrace = withStackTrace;
        m_IncludeStringTest = withStringTest;
        m_IncludeNonStringTest = withNonStringTest;
    }

    public void Info(string comment)
    {
        AppendBuilder($"{m_CurrentKey?.GetDebugId()} : {comment}");
    }

    public void AddLazyTestIfNeeded<TTable>(IEnumerable<TTable> testable) where TTable : class
    {
        if (!typeof(TableData.ITestable).IsAssignableFrom(typeof(TTable))) return;
        m_Testables.Add(testable);
    }

    public void AssertAsset(BundlePath bundlePath) => AssertAsset(bundlePath.Key);

    public void AssertAsset(string key)
    {
        if (!m_IncludeNonStringTest) return;
#if !SERVER
        if (string.IsNullOrWhiteSpace(key))
        {
            Fail("asset path is invalid");
            return;
        }

        var loc = Addressables.LoadResourceLocationsAsync(key);
        try { AssertInternal(loc.WaitForCompletion().Count > 0, $"Asset {key} does not exist"); }
        finally { Addressables.Release(loc); }
#endif
    }

    public void AssertKey<TTable>(string key, TableData.TableDictionary<TTable> dict)
        where TTable : TableData.KeyBase<TTable>, new()
    {
        if (!m_IncludeNonStringTest || string.IsNullOrWhiteSpace(key)) return;
        AssertInternal(dict.TryGet(key, out _), $"{typeof(TTable).Name} - {key} does not exist");
    }

    public void AssertSubKey<TTable, TSubKey>(TSubKey key, TableData.TableDictionaryWithSubKey<TTable, TSubKey> dict)
        where TTable : TableData.KeyBase<TTable>, new()
    {
        if (!m_IncludeNonStringTest) return;
        AssertInternal(dict.SubDictionary.TryGetValue(key, out _), $"{typeof(TTable).Name} - {key}(Subkey) does not exist");
    }

    public void AssertKey<TTable>(int key, TableData.TableDictionary<TTable> dict)
        where TTable : TableData.KeyBase<TTable>, new()
    {
        if (!m_IncludeNonStringTest || key == 0) return;
        AssertInternal(dict.TryGet(key, out _), $"{typeof(TTable).Name} - {key} does not exist");
    }

    public void AssertScene(string sceneNameOrPath)
    {
        if (!m_IncludeNonStringTest) return;
#if !SERVER
        if (string.IsNullOrWhiteSpace(sceneNameOrPath))
        {
            Fail("scene path is invalid");
            return;
        }

        var loc = Addressables.LoadResourceLocationsAsync(sceneNameOrPath);
        try { AssertInternal(loc.WaitForCompletion().Count > 0, $"Scene {sceneNameOrPath} does not exist"); }
        finally { Addressables.Release(loc); }
#endif
    }

    public void Assert(bool condition, string comment)
    {
        if (!m_IncludeNonStringTest) return;
        AssertInternal(condition, comment);
    }

    private void AssertInternal(bool condition, string comment)
    {
        if (condition) return;
        AppendBuilder(comment);
        Success = false;
    }

    private void AppendBuilder(string comment)
    {
        m_Builder.AppendLine($"{m_CurrentKey?.GetDebugId()} : {comment}");
        if (!m_AddStackTrace) return;
        var stackTrace = new System.Diagnostics.StackTrace(true);
        m_Builder.AppendLine(
            $" - {stackTrace.GetFrame(0)}\n{stackTrace.GetFrame(1)}\n{stackTrace.GetFrame(2)}\n{stackTrace.GetFrame(3)}\n{stackTrace.GetFrame(4)}\n");
    }

    private void AppendBuilder(string comment, Exception exception)
    {
        m_Builder.AppendLine($"{m_CurrentKey?.GetDebugId()} : {comment}");
        if (!m_AddStackTrace) return;
        m_Builder.AppendLine($" - {exception.Message}:{exception.StackTrace}\n");
    }

    public Func<string, bool> StringExists;
    public Func<string, object[], bool> StringFormatExists;

    public void AssertStringTable(string sid) => AssertStringTable(sid, $"{sid} not found");
    public void AssertStringTable(string sid, params object[] args) => AssertStringTable(sid, $"#{sid} - parameter not matched ({args.Length})", args);

    public void AssertStringTable(string sid, string message)
    {
        if (!m_IncludeStringTest) return;
#if !SERVER
        AssertInternal(StringExists != null && StringExists(sid), message);
#endif
    }
    public void AssertStringTable(string sid, string message, params object[] args)
    {
        if (!m_IncludeStringTest) return;
#if !SERVER
        AssertInternal(StringFormatExists != null && StringFormatExists(sid, args), message);
#endif
    }

    public void Fail(string comment)
    {
        AppendBuilder($"{m_CurrentKey?.GetDebugId()} : {comment}");
        Success = false;
    }

    public void Fail(string comment, Exception exception)
    {
        AppendBuilder($"{m_CurrentKey?.GetDebugId()} : {comment}", exception);
        Success = false;
    }

    public override string ToString()
    {
        return m_Builder.ToString();
    }

    public void DoLazyTest(TableData data)
    {
        foreach (var enumerable in m_Testables)
        {
            foreach (TableData.ITestable testable in enumerable)
            {
                m_CurrentKey = testable as TableData.IDebugId;
                testable.Test(data);
            }
        }
    }

    public void ForceSetDebugKey(string keyValue)
    {
        m_CurrentKey = new ForceDebugKey(keyValue);
    }

    private class ForceDebugKey : TableData.IDebugId
    {
        readonly string m_DebugKey;
        public ForceDebugKey(string key) => m_DebugKey = key;
        public string GetDebugId() => m_DebugKey;
    }
}

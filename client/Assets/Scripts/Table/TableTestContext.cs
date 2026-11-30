using System;
using System.Collections.Generic;
#if !SERVER
using UnityEngine.AddressableAssets;
#endif

public class TableTestContext
{
    public bool Success { get; private set; } = true;
    private bool _addStackTrace;
    private bool _includeStringTest;
    private bool _includeNonStringTest;
    private TableData.IDebugId _currentKey;
    private System.Text.StringBuilder _builder = new System.Text.StringBuilder();
    private List<IEnumerable<object>> _testables = new List<IEnumerable<object>>();

    public TableTestContext(bool withStackTrace, bool withStringTest, bool withNonStringTest)
    {
        _addStackTrace = withStackTrace;
        _includeStringTest = withStringTest;
        _includeNonStringTest = withNonStringTest;
    }

    public void Info(string comment)
    {
        AppendBuilder($"{_currentKey?.GetDebugId()} : {comment}");
    }

    public void AddLazyTestIfNeeded<TTable>(IEnumerable<TTable> testable) where TTable : class
    {
        if (!typeof(TableData.ITestable).IsAssignableFrom(typeof(TTable)))
        {
            return;
        }

        _testables.Add(testable);
    }

    public void AssertAsset(BundlePath bundlePath) => AssertAsset(bundlePath.Key);

    public void AssertAsset(string key)
    {
        if (!_includeNonStringTest)
        {
            return;
        }
#if !SERVER
        if (string.IsNullOrWhiteSpace(key))
        {
            Fail("asset path is invalid");
            return;
        }

        var loc = Addressables.LoadResourceLocationsAsync(key);
        try
        {
            AssertInternal(loc.WaitForCompletion().Count > 0, $"Asset {key} does not exist");
        }
        finally
        {
            Addressables.Release(loc);
        }
#endif
    }

    public void AssertKey<TTable>(string key, TableData.TableDictionary<TTable> dict)
        where TTable : TableData.KeyBase<TTable>, new()
    {
        if (!_includeNonStringTest || string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        AssertInternal(dict.TryGet(key, out _), $"{typeof(TTable).Name} - {key} does not exist");
    }

    public void AssertSubKey<TTable, TSubKey>(TSubKey key, TableData.TableDictionaryWithSubKey<TTable, TSubKey> dict)
        where TTable : TableData.KeyBase<TTable>, new()
    {
        if (!_includeNonStringTest)
        {
            return;
        }

        AssertInternal(dict.SubDictionary.TryGetValue(key, out _), $"{typeof(TTable).Name} - {key}(Subkey) does not exist");
    }

    public void AssertKey<TTable>(int key, TableData.TableDictionary<TTable> dict)
        where TTable : TableData.KeyBase<TTable>, new()
    {
        if (!_includeNonStringTest || key == 0)
        {
            return;
        }

        AssertInternal(dict.TryGet(key, out _), $"{typeof(TTable).Name} - {key} does not exist");
    }

    public void AssertScene(string sceneNameOrPath)
    {
        if (!_includeNonStringTest)
        {
            return;
        }
#if !SERVER
        if (string.IsNullOrWhiteSpace(sceneNameOrPath))
        {
            Fail("scene path is invalid");
            return;
        }

        var loc = Addressables.LoadResourceLocationsAsync(sceneNameOrPath);
        try
        {
            AssertInternal(loc.WaitForCompletion().Count > 0, $"Scene {sceneNameOrPath} does not exist");
        }
        finally
        {
            Addressables.Release(loc);
        }
#endif
    }

    public void Assert(bool condition, string comment)
    {
        if (!_includeNonStringTest)
        {
            return;
        }

        AssertInternal(condition, comment);
    }

    private void AssertInternal(bool condition, string comment)
    {
        if (condition)
        {
            return;
        }

        AppendBuilder(comment);
        Success = false;
    }

    private void AppendBuilder(string comment)
    {
        _builder.AppendLine($"{_currentKey?.GetDebugId()} : {comment}");
        if (!_addStackTrace)
        {
            return;
        }

        var stackTrace = new System.Diagnostics.StackTrace(true);
        _builder.AppendLine(
            $" - {stackTrace.GetFrame(0)}\n{stackTrace.GetFrame(1)}\n{stackTrace.GetFrame(2)}\n{stackTrace.GetFrame(3)}\n{stackTrace.GetFrame(4)}\n");
    }

    private void AppendBuilder(string comment, Exception exception)
    {
        _builder.AppendLine($"{_currentKey?.GetDebugId()} : {comment}");
        if (!_addStackTrace)
        {
            return;
        }

        _builder.AppendLine($" - {exception.Message}:{exception.StackTrace}\n");
    }

    public Func<string, bool> StringExists;
    public Func<string, object[], bool> StringFormatExists;

    public void AssertStringTable(string sid) => AssertStringTable(sid, $"{sid} not found");
    public void AssertStringTable(string sid, params object[] args) => AssertStringTable(sid, $"#{sid} - parameter not matched ({args.Length})", args);

    public void AssertStringTable(string sid, string message)
    {
        if (!_includeStringTest)
        {
            return;
        }
#if !SERVER
        AssertInternal(StringExists != null && StringExists(sid), message);
#endif
    }
    public void AssertStringTable(string sid, string message, params object[] args)
    {
        if (!_includeStringTest)
        {
            return;
        }
#if !SERVER
        AssertInternal(StringFormatExists != null && StringFormatExists(sid, args), message);
#endif
    }

    public void Fail(string comment)
    {
        AppendBuilder($"{_currentKey?.GetDebugId()} : {comment}");
        Success = false;
    }

    public void Fail(string comment, Exception exception)
    {
        AppendBuilder($"{_currentKey?.GetDebugId()} : {comment}", exception);
        Success = false;
    }

    public override string ToString()
    {
        return _builder.ToString();
    }

    public void DoLazyTest(TableData data)
    {
        foreach (var enumerable in _testables)
        {
            foreach (TableData.ITestable testable in enumerable)
            {
                _currentKey = testable as TableData.IDebugId;
                testable.Test(data);
            }
        }
    }

    public void ForceSetDebugKey(string keyValue)
    {
        _currentKey = new ForceDebugKey(keyValue);
    }

    private class ForceDebugKey : TableData.IDebugId
    {
        private readonly string _debugKey;
        public ForceDebugKey(string key) => _debugKey = key;
        public string GetDebugId() => _debugKey;
    }
}

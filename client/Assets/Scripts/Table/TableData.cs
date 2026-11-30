using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public partial class TableData
{
    public struct Files
    {
        public IDictionary<string, string> Tables;
        public IDictionary<string, string> LocalizedTables;
    }

    public static TableData Current
    {
        get;
        private set;
    }
    public static void SetTableData(TableData table) => Current = table;
    public static TableTestContext TestContext;

    private JsonSerializer _serializer;
    private IDictionary<string, string> _csvFiles;
    private IDictionary<string, string> _localizedCsvFiles;
    private Dictionary<(string file, string key), Dictionary<string, JObject>> _parsedFiles;
    private List<(JToken jToken, IDeserializeCallback table)> _deserializeCallbacks;

    public TableData(Files files, Action<TableData> initialize = null)
    {
        _serializer = JsonSerializer.Create(TableJsonUtils.Settings);
        _csvFiles = files.Tables ?? throw new ArgumentNullException(nameof(files.Tables));
        _localizedCsvFiles = files.LocalizedTables;
        _parsedFiles = new Dictionary<(string file, string key), Dictionary<string, JObject>>();
        _deserializeCallbacks = new List<(JToken jToken, IDeserializeCallback table)>();

        InitializeTables();
        initialize?.Invoke(this);
        foreach (var tuple in _deserializeCallbacks)
        {
            TestContext?.ForceSetDebugKey(tuple.table.GetDebugId());
            try
            {
                tuple.table.OnDeserialized(this, tuple.jToken);
            }
            catch (Exception exception)
            {
                ReportError($"{tuple.table.GetDebugId()}: failed to run OnDeserialized", exception);
            }
        }

        _serializer = null;
        _csvFiles = null;
        _localizedCsvFiles = null;
        _parsedFiles = null;
        _deserializeCallbacks = null;
    }

    private partial void InitializeTables();

    private JArray ReadCsv(string fileName)
    {
        if (_csvFiles == null)
        {
            throw new InvalidOperationException("Build tables inside InitializeTables or the constructor initializer callback.");
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("A CSV table name is required", nameof(fileName));
        }

        if (!_csvFiles.TryGetValue(fileName, out var csv))
        {
            throw new System.IO.FileNotFoundException($"CSV table '{fileName}' was not supplied");
        }

        return _localizedCsvFiles != null && _localizedCsvFiles.TryGetValue(fileName, out var localized)
            ? TableCsvUtils.MergeCsv(csv, localized)
            : TableCsvUtils.ProcessCsv(csv);
    }

    internal static void ReportError(string message, Exception exception = null, TableTestContext context = null)
    {
        context = context ?? TestContext;
        if (context == null)
        {
            throw new System.IO.InvalidDataException(message, exception);
        }

        if (exception == null)
        {
            context.Fail(message);
        }
        else
        {
            context.Fail(message, exception);
        }
    }

    public TTable BuildSettings<TTable>(string fileName) where TTable : SettingBase<TTable>, new()
    {
        var jArray = ReadCsv(fileName);
        var deserialized = new TTable().PopulateSettings(jArray, _serializer);
        if (deserialized is IDeserializeCallback callbcakObj)
        {
            _deserializeCallbacks.Add((jArray, callbcakObj));
        }

        return deserialized;
    }

    private bool TryGetParsedCsv(string fileName, string keyField, out Dictionary<string, JObject> dict)
    {
        var key = (fileName, keyField);

        if (_parsedFiles.TryGetValue(key, out dict))
        {
            return dict != null;
        }

        if (!_csvFiles.ContainsKey(fileName))
        {
            ReportError($"Requested csv file not exist {fileName}");
            _parsedFiles.Add(key, null);
            return false;
        }

        dict = new Dictionary<string, JObject>();
        foreach (var jToken in ReadCsv(fileName))
        {
            var jObj = (JObject)jToken;
            if (jObj.TryGetValue(keyField, out var keyToken))
            {
                if (!dict.TryAdd(keyToken.ToString(), jObj))
                {
                    ReportError($"Csv {fileName} KeyField {keyField} has duplicated value - {keyToken} ");
                }
            }
            else
            {
                ReportError($"Csv {fileName} KeyField {keyField} not found ");
            }
        }
        _parsedFiles.Add(key, dict);
        return true;
    }

    public TableDictionary<TTable> BuildTableDictionary<TTable>(string fileName) where TTable : KeyBase<TTable>
    {
        return new TableDictionary<TTable>(BuildTableList<TTable>(fileName), TestContext);
    }

    public TableDictionaryWithSubKey<TTable, TSubKey> BuildTableDictionaryWithSubKey<TTable, TSubKey>(string fileName, Func<TTable, TSubKey> subKeySelector) where TTable : KeyBase<TTable>, new()
    {
        return new TableDictionaryWithSubKey<TTable, TSubKey>(BuildTableList<TTable>(fileName), TestContext, subKeySelector);
    }

    public List<TTable> BuildTableList<TTable>(string fileName) where TTable : KeyBase<TTable>
    {
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(TTable).TypeHandle);

        var arr = ReadCsv(fileName);
        var selector = Base<TTable>.TypeInfo ?? TypeInfo<TTable>.Empty;
        var result = new List<TTable>();

        foreach (var jToken in arr)
        {
            var jObj = (JObject)jToken;
            var sid = jObj.TryGetValue("SID", out var sidToken) ? sidToken.Value<string>() : string.Empty;

            foreach (var partialInfo in selector.PartialClasses)
            {
                if (!jObj.TryGetValue(partialInfo.RefFieldName, out var keyToken))
                {
                    ReportError($"{sid} - {typeof(TTable).Name} RefField {partialInfo.RefFieldName} not found");
                    continue;
                }

                if (!TryGetParsedCsv(partialInfo.TableFile, partialInfo.KeyFieldName, out var dict))
                {
                    ReportError($"{typeof(TTable).Name} Failed to get SubJObject of TableFile {partialInfo.TableFile}, RefKey {keyToken.ToString()}");
                    continue;
                }

                if (!dict.TryGetValue(keyToken.ToString(), out var subJObj))
                {
                    ReportError($"{typeof(TTable).Name} SubJObj {partialInfo.FieldName} not exists");
                    continue;
                }

                if (jObj.ContainsKey(partialInfo.FieldName))
                {
                    ReportError($"{typeof(TTable).Name} PartialClassKey {partialInfo.FieldName} already exists");
                    continue;
                }

                jObj.Add(partialInfo.FieldName, subJObj);
            }

            if (string.IsNullOrWhiteSpace(selector.TypeSelectorFieldName))
            {
                if (typeof(TTable).IsAbstract)
                {
                    throw new Exception("Type is abstract while need actual class");
                }

                var deserialized = Activator.CreateInstance<TTable>().Populate(jObj, _serializer);
                if (deserialized is IDeserializeCallback callbcakObj)
                {
                    _deserializeCallbacks.Add((jObj, callbcakObj));
                }

                result.Add(deserialized);
            }
            else
            {
                if (!jObj.ContainsKey(selector.TypeSelectorFieldName))
                {
                    ReportError($"Type Selecting Field {selector.TypeSelectorFieldName} not found ");
                }
                else
                {
                    var typeKey = jObj[selector.TypeSelectorFieldName].ToString();

                    if (!selector.SubClasses.TryGetValue(typeKey, out var subInfo))
                    {
                        //type not found
                        ReportError($"In Table {typeof(TTable).Name} Subclass {typeKey} not found");
                    }
                    else
                    {
                        if (subInfo.TableFile != null) //need more data from other csvfile
                        {
                            if (!jObj.TryGetValue(subInfo.RefFieldName, out var token))
                            {
                                ReportError($"In Table {typeof(TTable).Name} {jObj.Value<string>("SID")} RefField {subInfo.RefFieldName} not found");
                            }
                            else
                            {
                                var refKey = token.ToString();

                                if (TryGetParsedCsv(subInfo.TableFile, subInfo.KeyFieldName, out var dict) && dict.TryGetValue(refKey, out var subJObj))
                                {
                                    foreach (var kv in subJObj)
                                    {
                                        var newKey = $"{typeKey}.{kv.Key}";
                                        if (jObj.ContainsKey(newKey))
                                        {
                                            ReportError($"SubClassKey {newKey} already exists");
                                        }
                                        else
                                        {
                                            jObj.Add(newKey, kv.Value);
                                        }
                                    }
                                }
                                else
                                {
                                    ReportError($"Failed to get SubJObject of TableFile {subInfo.TableFile}, RefKey {refKey}");
                                }
                            }
                        }

                        var deserialized = subInfo.Activator().Populate(jObj, _serializer);
                        if (deserialized is IDeserializeCallback callbcakObj)
                        {
                            _deserializeCallbacks.Add((jObj, callbcakObj));
                        }

                        result.Add(deserialized);
                    }
                }
            }
        }

        TestContext?.AddLazyTestIfNeeded(result);

        return result;
    }

    public class TableDictionaryWithSubKey<TTable, TSubKey> : TableDictionary<TTable> where TTable : KeyBase<TTable>, new()
    {
        public Dictionary<TSubKey, TableDictionary<TTable>> SubDictionary
        {
            get;
            private set;
        }

        public TableDictionaryWithSubKey(List<TTable> tableList, TableTestContext testContext, Func<TTable, TSubKey> subKeySelector) : base(tableList, testContext)
        {
            SubDictionary = tableList.GroupBy(subKeySelector.Invoke).ToDictionary(grp => grp.Key, grp => new TableDictionary<TTable>(grp.ToList(), testContext));
        }
        public TTable Get(TSubKey subKey, int tableId) => SubDictionary[subKey].Get(tableId);
        public bool TryGet(TSubKey subKey, int tableId, out TTable table)
        {
            table = default;
            return SubDictionary.TryGetValue(subKey, out var dictionary) && dictionary.TryGet(tableId, out table);
        }

        public TTable Get(TSubKey subKey, string tableSid) => SubDictionary[subKey].Get(tableSid);
        public bool TryGet(TSubKey subKey, string tableSid, out TTable table)
        {
            table = default;
            return SubDictionary.TryGetValue(subKey, out var dictionary) && dictionary.TryGet(tableSid, out table);
        }
    }

    public class TableDictionary<TTable> : IEnumerable<TTable> where TTable : KeyBase<TTable>
    {
        private readonly Dictionary<int, TTable> _idDictionary;
        private readonly Dictionary<string, TTable> _sidDictionary;

        public TableDictionary(List<TTable> tableList, TableTestContext testContext)
        {
            _idDictionary = new Dictionary<int, TTable>(tableList.Count);
            _sidDictionary = new Dictionary<string, TTable>(tableList.Count);

            foreach (var table in tableList)
            {
                var key = table.GetId();
                if (!_idDictionary.TryAdd(key, table))
                {
                    ReportError($"Type {typeof(TTable)} Key duplicate - {key}", context: testContext);
                }

                var strKey = table.GetStringId();
                if (string.IsNullOrWhiteSpace(strKey))
                {
                    ReportError($"Type {typeof(TTable)} string Key null - {key}", context: testContext);
                }
                else if (!_sidDictionary.TryAdd(strKey, table))
                {
                    ReportError($"Type {typeof(TTable)} Key duplicate - {strKey}", context: testContext);
                }
            }
        }

        public TTable Get(int id)
        {
            return _idDictionary[id];
        }

        public int Count => _idDictionary.Count;

        public TTable GetOrDefault(int id) => _idDictionary.GetValueOrDefault(id);

        public TTable GetOrDefault(string sid) => _sidDictionary.GetValueOrDefault(sid);

        public bool TryGet(int id, out TTable table) => _idDictionary.TryGetValue(id, out table);

        public TTable Get(string sid) => _sidDictionary[sid];

        public bool TryGet(string sid, out TTable table)
        {
            if (string.IsNullOrWhiteSpace(sid))
            {
                table = default;
                return false;
            }
            return _sidDictionary.TryGetValue(sid, out table);
        }

        public string GetSid(int id) => _idDictionary[id].GetStringId();

        public int GetId(string sid) => _sidDictionary[sid].GetId();

        public Enumerator GetEnumerator() => new(_idDictionary.GetEnumerator());

        IEnumerator<TTable> IEnumerable<TTable>.GetEnumerator() => GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<TTable>
        {
            private Dictionary<int, TTable>.Enumerator _inner;

            public Enumerator(Dictionary<int, TTable>.Enumerator inner) => _inner = inner;

            // ReSharper disable once MemberHidesStaticFromOuterClass
            public TTable Current => _inner.Current.Value;

            object IEnumerator.Current => _inner.Current.Value;

            void IDisposable.Dispose()
            {
                Dispose(_inner);
                static void Dispose<T>(T value) where T : IDisposable => value.Dispose();
            }

            public bool MoveNext() => _inner.MoveNext();

            void IEnumerator.Reset()
            {
                Reset(_inner);
                static void Reset<T>(T value) where T : IEnumerator => value.Reset();
            }
        }
    }

    public static IReadOnlyList<T> GetEmptyList<T>() => EmptyCollections<T>.List;

    private static class EmptyCollections<T>
    {
        public static IReadOnlyList<T> List { get; } = new List<T>();
    }

    #region TableData Base classes
    public interface ITestable : IDebugId
    {
        /// <summary>
        /// Table test function
        /// </summary>
        /// <param name="currentTable">built table</param>
        void Test(TableData currentTable);
    }

    public interface IDebugId
    {
        string GetDebugId();
    }

    public interface IIdProvider : IDebugId
    {
        int GetId();
        string GetStringId();
        string IDebugId.GetDebugId() => GetStringId();
    }

    public interface IDeserializeCallback : IDebugId
    {
        /// <summary>
        /// Called after deserialized
        /// </summary>
        void OnDeserialized(TableData current, JToken jToken);
    }

    public abstract class KeyBase<TTable> : Base<TTable>, IIdProvider where TTable : class
    {
        public abstract int GetId();
        public virtual string GetStringId() => GetId().ToString();
        public override string GetDebugId() => $"{typeof(TTable).Name}-{GetId()}-{GetStringId()}";
    }

    public class SettingBase<TTable> : Base<TTable> where TTable : class, new()
    {
        public TTable PopulateSettings(JArray array, JsonSerializer serializer)
        {
            var jObj = new JObject();
            foreach (var raw in array)
            {
                jObj.Add(raw["SID"].ToString(), raw["Value"]);
            }
            base.Populate(jObj, serializer);
            return this as TTable;
        }

        public override string GetDebugId() => typeof(TTable).Name;
    }

    [JsonObject(MemberSerialization.OptIn)]
    public abstract class Base<TTable> : IDebugId where TTable : class
    {
        public TSubTable As<TSubTable>() where TSubTable : Base<TTable> => (TSubTable)this;

        //subclass info for populating multi-type array
        public static TypeInfo<TTable> TypeInfo;

        public virtual TTable Populate(Newtonsoft.Json.Linq.JToken jToken, Newtonsoft.Json.JsonSerializer serializer)
        {
            using (var reader = jToken.CreateReader())
            {
                serializer.Populate(reader, this);
            }
            return this as TTable;
        }

        public abstract string GetDebugId();
    }
    public class TypeInfo<TBase> where TBase : class
    {
        public static readonly TypeInfo<TBase> Empty = new TypeInfo<TBase>();

        public struct SubInfo
        {
            public string TableFile;
            public string RefFieldName;
            public string KeyFieldName;
            public Func<TBase> Activator;
        }

        public struct PartialInfo
        {
            public string TableFile;
            public string RefFieldName;
            public string KeyFieldName;
            public string FieldName;
        }

        public Dictionary<string, SubInfo> SubClasses = new Dictionary<string, SubInfo>();
        public List<PartialInfo> PartialClasses = new List<PartialInfo>();
        public string TypeSelectorFieldName
        {
            get;
            private set;
        }

        public TypeInfo(string typeFieldName = null)
        {
            TypeSelectorFieldName = typeFieldName;
        }

        public void AddSub<TSub>(string name) where TSub : TBase, new()
        {
            //type of reference field,
            //key of referencing field
            var newInfo = new SubInfo() { Activator = () => new TSub() };
            SubClasses.Add(name, newInfo);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="fieldName">JsonProperty Key</param>
        /// <param name="tableFile"></param>
        /// <param name="refFieldName"></param>
        /// <param name="keyFieldName"></param>
        /// <typeparam name="TSub"></typeparam>
        public void AddMember<TSub>(string fieldName, string tableFile, string refFieldName, string keyFieldName) where TSub : new()
        {
            if (string.IsNullOrWhiteSpace(tableFile))
            {
                throw new ArgumentNullException($"Invalid tableFile Path : {tableFile}");
            }

            //type of reference field,
            //key of referencing field
            var newInfo = new PartialInfo()
            {
                FieldName = fieldName,
                TableFile = tableFile,
                RefFieldName = refFieldName,
                KeyFieldName = keyFieldName,
            };

            PartialClasses.Add(newInfo);
        }

        public void AddSub<TSub>(string name, string tableFile, string refFieldName, string keyFieldName) where TSub : TBase, new()
        {
            if (string.IsNullOrWhiteSpace(TypeSelectorFieldName))
            {
                throw new Exception("You must assign type field selector to user subclass functionality");
            }

            if (string.IsNullOrWhiteSpace(tableFile))
            {
                throw new ArgumentNullException($"Invalid tableFile Path : {tableFile}");
            }

            //type of reference field,
            //key of referencing field
            var newInfo = new SubInfo()
            {
                TableFile = tableFile,
                Activator = () => new TSub(),
                RefFieldName = refFieldName,
                KeyFieldName = keyFieldName,
            };

            SubClasses.Add(name, newInfo);
        }
    }
    #endregion
}

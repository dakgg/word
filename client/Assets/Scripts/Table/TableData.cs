using System;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public partial class TableData
{
    public struct Files
    {
        public IDictionary<string, string> Tables;
        public IDictionary<string, string> LocalizedTables;
    }

    public static TableData Current { get; private set; }
    public static void SetTableData(TableData table) => Current = table;
    public static TableTestContext TestContext;

    JsonSerializer m_Serializer;
    IDictionary<string, string> m_CsvFiles;
    IDictionary<string, string> m_LocalizedCsvFiles;
    Dictionary<(string file, string key), Dictionary<string, JObject>> m_ParsedFiles;
    List<(JToken jToken, IDeserializeCallback table)> m_DeserializeCallbacks;

    public TableData(Files files, Action<TableData> initialize = null)
    {
        m_Serializer = JsonSerializer.Create(TableJsonUtils.Settings);
        m_CsvFiles = files.Tables ?? throw new ArgumentNullException(nameof(files.Tables));
        m_LocalizedCsvFiles = files.LocalizedTables;
        m_ParsedFiles = new Dictionary<(string file, string key), Dictionary<string, JObject>>();
        m_DeserializeCallbacks = new List<(JToken jToken, IDeserializeCallback table)>();

        InitializeTables();
        initialize?.Invoke(this);
        foreach (var tuple in m_DeserializeCallbacks)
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

        m_Serializer = null;
        m_CsvFiles = null;
        m_LocalizedCsvFiles = null;
        m_ParsedFiles = null;
        m_DeserializeCallbacks = null;
    }

    partial void InitializeTables();

    JArray ReadCsv(string fileName)
    {
        if (m_CsvFiles == null)
            throw new InvalidOperationException("Build tables inside InitializeTables or the constructor initializer callback.");
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("A CSV table name is required", nameof(fileName));
        if (!m_CsvFiles.TryGetValue(fileName, out var csv))
            throw new System.IO.FileNotFoundException($"CSV table '{fileName}' was not supplied");
        return m_LocalizedCsvFiles != null && m_LocalizedCsvFiles.TryGetValue(fileName, out var localized)
            ? TableCsvUtils.MergeCsv(csv, localized)
            : TableCsvUtils.ProcessCsv(csv);
    }

    internal static void ReportError(string message, Exception exception = null, TableTestContext context = null)
    {
        context = context ?? TestContext;
        if (context == null) throw new System.IO.InvalidDataException(message, exception);
        if (exception == null) context.Fail(message);
        else context.Fail(message, exception);
    }

    public TTable BuildSettings<TTable>(string fileName) where TTable : SettingBase<TTable>, new()
    {
        var jArray = ReadCsv(fileName);
        var deserialized = new TTable().PopulateSettings(jArray, m_Serializer);
        if (deserialized is IDeserializeCallback callbcakObj) m_DeserializeCallbacks.Add((jArray, callbcakObj));
        return deserialized;
    }

    bool TryGetParsedCsv(string fileName, string keyField, out Dictionary<string, JObject> dict)
    {
        var key = (fileName, keyField);

        if (m_ParsedFiles.TryGetValue(key, out dict))
        {
            return dict != null;
        }

        if (!m_CsvFiles.ContainsKey(fileName))
        {
            ReportError($"Requested csv file not exist {fileName}");
            m_ParsedFiles.Add(key, null);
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
        m_ParsedFiles.Add(key, dict);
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

        foreach(var jToken in arr)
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

            if(string.IsNullOrWhiteSpace(selector.TypeSelectorFieldName))
            {
                if (typeof(TTable).IsAbstract) throw new Exception("Type is abstract while need actual class");
                var deserialized = Activator.CreateInstance<TTable>().Populate(jObj, m_Serializer);
                if (deserialized is IDeserializeCallback callbcakObj) m_DeserializeCallbacks.Add((jObj, callbcakObj));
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

                        var deserialized = subInfo.Activator().Populate(jObj, m_Serializer);
                        if (deserialized is IDeserializeCallback callbcakObj) m_DeserializeCallbacks.Add((jObj, callbcakObj));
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
        public Dictionary<TSubKey, TableDictionary<TTable>> SubDictionary { get; private set; }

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

    public class TableDictionary<TTable>: IEnumerable<TTable> where TTable : KeyBase<TTable>
    {
        private readonly Dictionary<int, TTable> m_IdDictionary;
        private readonly Dictionary<string, TTable> m_SidDictionary;

        public TableDictionary(List<TTable> tableList, TableTestContext testContext)
        {
            m_IdDictionary = new Dictionary<int, TTable>(tableList.Count);
            m_SidDictionary = new Dictionary<string, TTable>(tableList.Count);

            foreach (var table in tableList)
            {
                var key = table.GetId();
                if (!m_IdDictionary.TryAdd(key, table))
                {
                    ReportError($"Type {typeof(TTable)} Key duplicate - {key}", context: testContext);
                }

                var strKey = table.GetStringId();
                if (string.IsNullOrWhiteSpace(strKey))
                {
                    ReportError($"Type {typeof(TTable)} string Key null - {key}", context: testContext);
                }
                else if (!m_SidDictionary.TryAdd(strKey, table))
                {
                    ReportError($"Type {typeof(TTable)} Key duplicate - {strKey}", context: testContext);
                }
            }
        }

        public TTable Get(int id)
        {
            return m_IdDictionary[id];
        }

        public int Count => m_IdDictionary.Count;

        public TTable GetOrDefault(int id) => m_IdDictionary.GetValueOrDefault(id);

        public TTable GetOrDefault(string sid) => m_SidDictionary.GetValueOrDefault(sid);

        public bool TryGet(int id, out TTable table) => m_IdDictionary.TryGetValue(id, out table);

        public TTable Get(string sid) => m_SidDictionary[sid];

        public bool TryGet(string sid, out TTable table)
        {
            if (string.IsNullOrWhiteSpace(sid))
            {
                table = default;
                return false;
            }
            return m_SidDictionary.TryGetValue(sid, out table);
        }

        public string GetSid(int id) => m_IdDictionary[id].GetStringId();

        public int GetId(string sid) => m_SidDictionary[sid].GetId();

        public Enumerator GetEnumerator() => new(m_IdDictionary.GetEnumerator());

        IEnumerator<TTable> IEnumerable<TTable>.GetEnumerator() => GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<TTable>
        {
            Dictionary<int, TTable>.Enumerator m_Inner;

            public Enumerator(Dictionary<int, TTable>.Enumerator inner) => m_Inner = inner;

            // ReSharper disable once MemberHidesStaticFromOuterClass
            public TTable Current => m_Inner.Current.Value;

            object IEnumerator.Current => m_Inner.Current.Value;

            void IDisposable.Dispose()
            {
                _Dispose(m_Inner);
                static void _Dispose<T>(T value) where T : IDisposable => value.Dispose();
            }

            public bool MoveNext() => m_Inner.MoveNext();

            void IEnumerator.Reset()
            {
                _Reset(m_Inner);
                static void _Reset<T>(T value) where T : IEnumerator => value.Reset();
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
        public string TypeSelectorFieldName { get; private set; }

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
            if (string.IsNullOrWhiteSpace(tableFile)) throw new ArgumentNullException($"Invalid tableFile Path : {tableFile}");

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
            if (string.IsNullOrWhiteSpace(TypeSelectorFieldName)) throw new Exception("You must assign type field selector to user subclass functionality");
            if (string.IsNullOrWhiteSpace(tableFile)) throw new ArgumentNullException($"Invalid tableFile Path : {tableFile}");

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


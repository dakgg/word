using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class TableLoaderTests
{
    [TearDown]
    public void ResetContext()
    {
        TableData.TestContext = null;
        TableData.SetTableData(null);
    }

    private static TableData.Files Files(string name, string csv) => new TableData.Files
    {
        Tables = new Dictionary<string, string> { [name] = csv }
    };

    [Test]
    public void CsvPreservesQuotedCommasQuotesAndRealNewlines()
    {
        var rows = TableCsvUtils.ProcessCsv("\ufeffid,text\r\n1,\"one, \"\"two\"\"\r\nthree\"\r\n");
        Assert.That(rows.Count, Is.EqualTo(1));
        Assert.That(rows[0].Value<string>("text"), Is.EqualTo("one, \"two\"\r\nthree"));
    }

    [Test]
    public void CsvSkipsCommentsAndIgnoredColumnsAndPadsShortRows()
    {
        var rows = TableCsvUtils.ProcessCsv("id,#note,,text\n#comment,x,x,x\n\n1,x,x,hello\\nworld\n2\n");
        Assert.That(rows.Count, Is.EqualTo(2));
        Assert.That(rows[0].Value<string>("text"), Is.EqualTo("hello\nworld"));
        Assert.That(((JObject)rows[0]).Count, Is.EqualTo(2));
        Assert.That(rows[1]["text"], Is.Null);
        Assert.That(TableCsvUtils.ProcessCsv(null).Count, Is.Zero);
        Assert.That(TableCsvUtils.ProcessCsv("").Count, Is.Zero);
    }

    [Test]
    public void CsvRowPreservesEmptyAndQuotedFields()
    {
        Assert.That(TableCsvUtils.ProcessCsvRow("1,\"a,b\",\"\"\"quoted\"\"\","),
            Is.EqualTo(new[] { "1", "a,b", "\"quoted\"", "" }));
    }

    [Test]
    public void MalformedCsvAndDuplicateColumnsAreRejected()
    {
        Assert.Throws<InvalidDataException>(() => TableCsvUtils.ProcessCsv("id,text\n1,\"open"));
        Assert.Throws<InvalidDataException>(() => TableCsvUtils.ProcessCsv("id,id\n1,2"));
        Assert.Throws<InvalidDataException>(() => TableCsvUtils.ProcessCsv("id\n1,2"));
    }

    [Test]
    public void LocalizedRowsJoinByKeyRatherThanRowOrder()
    {
        var rows = TableCsvUtils.MergeCsv("id,stage\n1,7\n2,8\n", "id,question\n2,둘\n1,하나\n");
        Assert.That(rows[0].Value<string>("question"), Is.EqualTo("하나"));
        Assert.That(rows[1].Value<string>("question"), Is.EqualTo("둘"));
        Assert.Throws<InvalidDataException>(() => TableCsvUtils.MergeCsv("id\n1", "id,text\n2,x"));
        Assert.Throws<InvalidDataException>(() => TableCsvUtils.MergeCsv("id\n1", "id,text\n1,x\n1,y"));
    }

    [Test]
    public void QuestionTableLoadsTranslatedArraysAndStageDictionaries()
    {
        var files = Files("base", "id,stage,order\n1,7,2\n2,7,1\n");
        files.LocalizedTables = new Dictionary<string, string>
        {
            ["base"] = "id,question,answer,hint\n1,문제,\"정답,오답\",힌트\n2,,,\n"
        };
        var data = new TableData(files);
        Assert.That(data.Questions.Get(1).Question, Is.EqualTo("문제"));
        Assert.That(data.Questions.Get(1).Order, Is.EqualTo(2));
        Assert.That(data.Questions.Get(2).Order, Is.EqualTo(1));
        Assert.That(data.Questions.Get("1").Answers, Is.EqualTo(new[] { "정답", "오답" }));
        Assert.That(data.Questions.Get(2).Answers, Is.Empty);
        Assert.That(data.Questions.Get(7, 1).Hint, Is.EqualTo("힌트"));
        Assert.That(data.Questions.Get(1).Explanation, Is.Empty);
        Assert.That(data.Questions.Count(), Is.EqualTo(2));
        Assert.That(data.Questions.TryGet(99, 1, out _), Is.False);
        Assert.That(data.Questions.TryGet(99, "1", out _), Is.False);
        Assert.That(data.Questions.TryGet((string)null, out _), Is.False);
        TableData.SetTableData(data);
        Assert.That(TableData.Current, Is.SameAs(data));
    }

    [Test]
    public void QuestionLoadsExplanationColumnFromTranslatedTable()
    {
        var files = Files("base", "id,stage,order\n1,1,1\n2,1,2\n");
        files.LocalizedTables = new Dictionary<string, string>
        {
            ["base"] = "id,question,answer,hint,explanation\n1,문제,\"정답,오답\",힌트,\"해설, 쉼표 포함\"\n2,문제2,\"가,나\",힌트2,\n"
        };
        var data = new TableData(files);
        Assert.That(data.Questions.Get(1).Explanation, Is.EqualTo("해설, 쉼표 포함"));
        Assert.That(data.Questions.Get(2).Explanation, Is.Empty);
    }

    [TestCase("ko")]
    [TestCase("en")]
    [TestCase("jp")]
    public void ExportedQuestionsHaveTenQuestionsPerStage(string language)
    {
        var data = TableLoader.LoadDirectory(Path.Combine(Application.dataPath, "Data"), language);

        Assert.That(data.Questions.Count, Is.EqualTo(500));
        Assert.That(data.Questions.SubDictionary.Keys.OrderBy(stage => stage), Is.EqualTo(Enumerable.Range(1, 50)));
        foreach (var stage in data.Questions.SubDictionary)
        {
            Assert.That(stage.Value.Count, Is.EqualTo(10), $"Stage {stage.Key}");
            Assert.That(stage.Value.All(question => question.Stage == stage.Key), Is.True);
            Assert.That(stage.Value.Select(question => question.Order).OrderBy(order => order),
                Is.EqualTo(Enumerable.Range(1, 10)), $"Stage {stage.Key} order");
            foreach (var question in stage.Value)
            {
                Assert.That(question.Answers.Length, Is.EqualTo(4), $"Question {question.Id}");
                Assert.That(question.Answers.Distinct().Count(), Is.EqualTo(4), $"Question {question.Id}");
                Assert.That(question.Question, Does.Not.Contain("H₂O"));
                Assert.That(question.Answers.All(answer => !answer.Contains("H₂O")), Is.True);
            }
        }
    }

    [Test]
    public void ListsAndSettingsUseJsonPropertyMappings()
    {
        var files = Files("rows", "Id,Name\n1,first\n2,second\n");
        files.Tables.Add("settings", "SID,Value\nspeed,12\n");
        List<SimpleRow> list = null;
        SettingsRow settings = null;
        new TableData(files, data =>
        {
            list = data.BuildTableList<SimpleRow>("rows");
            settings = data.BuildSettings<SettingsRow>("settings");
        });
        Assert.That(list.Select(row => row.Name), Is.EqualTo(new[] { "first", "second" }));
        Assert.That(settings.Speed, Is.EqualTo(12));
    }

    [Test]
    public void DuplicateIntegerAndStringKeysAreRejected()
    {
        Assert.Throws<InvalidDataException>(() => new TableData(Files("base", "id,stage\n1,1\n1,2")));
        var rows = new List<NamedRow> { new NamedRow { Id = 1, Sid = "same" }, new NamedRow { Id = 2, Sid = "same" } };
        Assert.Throws<InvalidDataException>(() => new TableData.TableDictionary<NamedRow>(rows, null));
        var context = new TableTestContext(false, false, true);
        new TableData.TableDictionary<NamedRow>(rows, context);
        Assert.That(context.Success, Is.False);
    }

    [Test]
    public void ReferencedCsvPopulatesMemberObjects()
    {
        var files = Files("rows", "Id,DetailId\n1,a\n2,a");
        files.Tables.Add("details", "Id,Value\na,42");
        List<ReferenceRow> rows = null;
        new TableData(files, data => rows = data.BuildTableList<ReferenceRow>("rows"));
        Assert.That(rows.Select(row => row.Detail.Value), Is.EqualTo(new[] { 42, 42 }));
    }

    [Test]
    public void SubtypeSelectorSupportsInlineAndReferencedCsvData()
    {
        var files = Files("rows", "Id,Kind,Ref,Name\n1,plain,,inline\n2,special,a,");
        files.Tables.Add("details", "Id,Value\na,42");
        List<PolymorphicRow> rows = null;
        new TableData(files, data => rows = data.BuildTableList<PolymorphicRow>("rows"));
        Assert.That(rows[0], Is.TypeOf<PlainRow>());
        Assert.That(((PlainRow)rows[0]).Name, Is.EqualTo("inline"));
        Assert.That(rows[1], Is.TypeOf<SpecialRow>());
        Assert.That(((SpecialRow)rows[1]).Value, Is.EqualTo(42));
    }

    [Test]
    public void MissingReferencesAndUnknownSubtypesFailInsteadOfReturningPartialData()
    {
        Assert.Throws<InvalidDataException>(() => new TableData(Files("rows", "Id,DetailId\n1,missing"),
            data => data.BuildTableList<ReferenceRow>("rows")));
        Assert.Throws<InvalidDataException>(() => new TableData(Files("rows", "Id,Kind\n1,unknown"),
            data => data.BuildTableList<PolymorphicRow>("rows")));
    }

    [Test]
    public void DeserializedCallbacksRunAfterAllTablesAreBuiltAndSupportLazyValidation()
    {
        var files = Files("base", "id,stage\n1,1");
        files.Tables.Add("callbacks", "Id,Name\n1,callback");
        var context = new TableTestContext(false, false, true);
        TableData.TestContext = context;
        List<CallbackRow> rows = null;
        var data = new TableData(files, table => rows = table.BuildTableList<CallbackRow>("callbacks"));
        Assert.That(rows[0].SawQuestions, Is.EqualTo(1));
        context.DoLazyTest(data);
        Assert.That(context.Success, Is.True);
    }

    [Test]
    public void RawStringAndNestedJsonConvertersPreserveSourceFormats()
    {
        var row = JsonConvert.DeserializeObject<RawRow>("{\"Items\":\"apple,2||pear,3\",\"Numbers\":\"[1,2]\"}", TableJsonUtils.Settings);
        Assert.That(row.Items.Select(item => item.Name), Is.EqualTo(new[] { "apple", "pear" }));
        Assert.That(row.Items.Select(item => item.Amount), Is.EqualTo(new[] { 2, 3 }));
        Assert.That(row.Numbers, Is.EqualTo(new[] { 1, 2 }));
        var empty = JsonConvert.DeserializeObject<RawRow>("{\"Items\":null,\"Numbers\":null}", TableJsonUtils.Settings);
        Assert.That(empty.Items, Is.Null);
        Assert.That(empty.Numbers, Is.Null);
    }

    [Test]
    public void UnityValueAndAssetPathConvertersReadTableCells()
    {
        var row = JsonConvert.DeserializeObject<UnityRow>("{\"Position\":{\"x\":1,\"y\":2,\"z\":3},\"Icon\":\"icon@bundle\",\"Tint\":{\"r\":1,\"g\":0.5,\"b\":0,\"a\":1}}", TableJsonUtils.Settings);
        Assert.That(row.Position.x, Is.EqualTo(1));
        Assert.That(row.Position.z, Is.EqualTo(3));
        Assert.That(row.Icon.Key, Is.EqualTo("icon@bundle"));
        Assert.That(row.Tint.g, Is.EqualTo(0.5f));
    }

    [Test]
    public void DirectoryLoaderReadsSheetLoaderOutputAndLanguageManifest()
    {
        var dir = Path.Combine(Path.GetTempPath(), "word-table-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "ko"));
        try
        {
            File.WriteAllText(Path.Combine(dir, "base.csv"), "id,stage\n1,1");
            File.WriteAllText(Path.Combine(dir, "ko/base.csv"), "id,question,answer,hint\n1,질문,정답,힌트");
            File.WriteAllText(Path.Combine(dir, "_support_.txt"), "[\"ko\"]");
            Assert.That(TableLoader.LoadDirectory(dir, "ko").Questions.Get(1).Question, Is.EqualTo("질문"));
            Assert.That(TableLoader.GetSupportedLanguages(dir), Is.EqualTo(new[] { "ko" }));
            Assert.Throws<ArgumentException>(() => TableLoader.LoadDirectory(dir, "../ko"));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Test, Category("UnityOnly")]
    public void TextAssetLoaderWorksWithoutFilesystemAccess()
    {
        var common = new TextAsset("id,stage\n1,1") { name = "base" };
        var localized = new TextAsset("id,question\n1,질문") { name = "base" };
        try
        {
            Assert.That(TableLoader.Load(new[] { common }, new[] { localized }).Questions.Get(1).Question, Is.EqualTo("질문"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(common);
            UnityEngine.Object.DestroyImmediate(localized);
        }
    }

    public class SimpleRow : TableData.KeyBase<SimpleRow>
    {
        [JsonProperty]
        public int Id;
        [JsonProperty]
        public string Name;
        public override int GetId() => Id;
    }

    public class NamedRow : TableData.KeyBase<NamedRow>
    {
        [JsonProperty]
        public int Id;
        [JsonProperty]
        public string Sid;
        public override int GetId() => Id;
        public override string GetStringId() => Sid;
    }

    public class SettingsRow : TableData.SettingBase<SettingsRow>
    {
        [JsonProperty("speed")]
        public int Speed;
    }

    public class DetailRow
    {
        [JsonProperty]
        public int Value;
    }

    public class ReferenceRow : TableData.KeyBase<ReferenceRow>
    {
        static ReferenceRow()
        {
            TypeInfo = new TableData.TypeInfo<ReferenceRow>();
            TypeInfo.AddMember<DetailRow>("Detail", "details", "DetailId", "Id");
        }
        [JsonProperty]
        public int Id;
        [JsonProperty]
        public DetailRow Detail;
        public override int GetId() => Id;
    }

    public abstract class PolymorphicRow : TableData.KeyBase<PolymorphicRow>
    {
        static PolymorphicRow()
        {
            TypeInfo = new TableData.TypeInfo<PolymorphicRow>("Kind");
            TypeInfo.AddSub<PlainRow>("plain");
            TypeInfo.AddSub<SpecialRow>("special", "details", "Ref", "Id");
        }
        [JsonProperty]
        public int Id;
        public override int GetId() => Id;
    }
    public class PlainRow : PolymorphicRow
    {
        [JsonProperty]
        public string Name;
    }
    public class SpecialRow : PolymorphicRow
    {
        [JsonProperty("special.Value")]
        public int Value;
    }

    public class CallbackRow : TableData.KeyBase<CallbackRow>, TableData.IDeserializeCallback, TableData.ITestable
    {
        [JsonProperty]
        public int Id;
        public override int GetId() => Id;
        public int SawQuestions;
        public void OnDeserialized(TableData data, JToken row) => SawQuestions = data.Questions.Count;
        public void Test(TableData data) => TableData.TestContext.Assert(SawQuestions == 1, "Callback must run after initialization");
    }

    public class RawItem
    {
        public string Name;
        public int Amount;
    }
    public class RawRow
    {
        [JsonConverter(typeof(RawStringConverter), "Name", "Amount")]
        public RawItem[] Items;
        [JsonConverter(typeof(RawJsonConverter))]
        public int[] Numbers;
    }
    public class UnityRow
    {
        public Vector3 Position;
        public BundlePath Icon;
        public Color Tint;
    }
}

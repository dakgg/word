using System;
using System.Collections;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class TableStartupTests
{
    [TestCase(SystemLanguage.Korean, "ko")]
    [TestCase(SystemLanguage.English, "en")]
    [TestCase(SystemLanguage.Japanese, "jp")]
    [TestCase(SystemLanguage.French, "en")]
    [TestCase(SystemLanguage.Unknown, "en")]
    public void DeviceLanguageUsesExportedLanguageCodeOrEnglish(SystemLanguage language, string expected)
    {
        Assert.That(TableLanguage.Resolve(language, new[] { "ko", "en", "jp" }), Is.EqualTo(expected));
    }

    [Test]
    public void MissingPreferredLanguageUsesSupportedFallback()
    {
        Assert.That(TableLanguage.Resolve(SystemLanguage.Korean, new[] { "en", "jp" }), Is.EqualTo("en"));
        Assert.Throws<InvalidOperationException>(() =>
            TableLanguage.Resolve(SystemLanguage.French, new[] { "ko", "jp" }));
        Assert.Throws<ArgumentException>(() =>
            TableLanguage.Resolve(SystemLanguage.Korean, Array.Empty<string>()));
    }

    [UnityTest]
    public IEnumerator AsyncLoaderSnapshotsAssetsBeforeBackgroundParsing()
    {
        var common = new TextAsset("id,stage\n1,7") { name = "base" };
        var localized = new TextAsset("id,question,answer\n1,질문,정답") { name = "base" };
        var current = TableData.Current;
        var task = TableLoader.LoadAsync(new[] { common }, new[] { localized });
        UnityEngine.Object.DestroyImmediate(common);
        UnityEngine.Object.DestroyImmediate(localized);
        while (!task.IsCompleted)
        {
            yield return null;
        }

        Assert.That(task.IsFaulted, Is.False, task.Exception?.ToString());
        Assert.That(task.Result.Questions.Get(1).Stage, Is.EqualTo(7));
        Assert.That(task.Result.Questions.Get(1).Question, Is.EqualTo("질문"));
        Assert.That(task.Result.Questions.Get(1).Answers, Is.EqualTo(new[] { "정답" }));
        Assert.That(TableData.Current, Is.SameAs(current), "Only the title publishes successful data.");
    }

    [UnityTest]
    public IEnumerator InvalidAsyncTableFaultsWithoutPublishingPartialData()
    {
        var common = new TextAsset("id,stage\n1,1\n1,2") { name = "base" };
        var current = TableData.Current;
        var task = TableLoader.LoadAsync(new[] { common });
        UnityEngine.Object.DestroyImmediate(common);
        while (!task.IsCompleted)
        {
            yield return null;
        }

        Assert.That(task.Exception?.GetBaseException(), Is.TypeOf<System.IO.InvalidDataException>());
        Assert.That(TableData.Current, Is.SameAs(current));
    }

    [Test]
    public void CancelledLoadDoesNotReadAssetsOrPublishData()
    {
        using (var cancellation = new CancellationTokenSource())
        {
            cancellation.Cancel();
            var current = TableData.Current;
            Assert.Throws<OperationCanceledException>(() =>
                TableLoader.LoadAsync(null, cancellationToken: cancellation.Token));
            Assert.That(TableData.Current, Is.SameAs(current));
        }
    }
}

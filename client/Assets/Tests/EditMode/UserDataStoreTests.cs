using System;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

public class UserDataStoreTests
{
    private string _key;

    [SetUp]
    public void CreateTemporaryKey()
    {
        _key = "word-userdata-tests-" + Guid.NewGuid().ToString("N");
    }

    [Test]
    public void MissingKeyUsesStartingCoinsAndEmptyProgress()
    {
        var store = new UserDataStore(_key);
        store.Load();

        Assert.That(store.Data.Coins, Is.EqualTo(UserData.StartingCoins));
        Assert.That(store.Data.LastSucceededQuestionIndex, Is.EqualTo(-1));
        Assert.That(store.Data.BookmarkedQuestionIndices, Is.Empty);
        Assert.That(PlayerPrefs.HasKey(_key), Is.False);
    }

    [Test]
    public void SaveStoresJsonInPlayerPrefsAndNewStoreRestoresAllFields()
    {
        var store = new UserDataStore(_key);
        store.Data.Coins = 120;
        store.Data.LastSucceededQuestionIndex = 42;
        store.Data.BookmarkedQuestionIndices.AddRange(new[] { 5, 12, 48 });
        store.Save();

        var restored = new UserDataStore(_key);
        restored.Load();
        Assert.That(restored.Data.Coins, Is.EqualTo(120));
        Assert.That(restored.Data.LastSucceededQuestionIndex, Is.EqualTo(42));
        Assert.That(restored.Data.BookmarkedQuestionIndices, Is.EqualTo(new[] { 5, 12, 48 }));
        var saved = JsonConvert.DeserializeObject<UserData>(PlayerPrefs.GetString(_key));
        Assert.That(saved.Coins, Is.EqualTo(120));
        Assert.That(saved.LastSucceededQuestionIndex, Is.EqualTo(42));
        Assert.That(saved.BookmarkedQuestionIndices, Is.EqualTo(new[] { 5, 12, 48 }));
    }

    [Test]
    public void RepeatedSaveReplacesPreviousCoinsAndBookmarks()
    {
        var store = new UserDataStore(_key);
        store.Data.Coins = 100;
        store.Data.BookmarkedQuestionIndices.Add(7);
        store.Save();
        store.Data.Coins = 75;
        store.Data.BookmarkedQuestionIndices.Clear();
        store.Save();

        var restored = new UserDataStore(_key);
        restored.Load();
        Assert.That(restored.Data.Coins, Is.EqualTo(75));
        Assert.That(restored.Data.BookmarkedQuestionIndices, Is.Empty);
    }

    [Test]
    public void MissingFieldsKeepDefaultsAndUnknownFieldsAreIgnored()
    {
        PlayerPrefs.SetString(_key, "{\"coins\":25,\"futureField\":true}");
        var store = new UserDataStore(_key);
        store.Load();

        Assert.That(store.Data.Coins, Is.EqualTo(25));
        Assert.That(store.Data.LastSucceededQuestionIndex, Is.EqualTo(-1));
        Assert.That(store.Data.BookmarkedQuestionIndices, Is.Empty);
    }

    [TestCase("{\"bookmarkedQuestionIndices\":null}")]
    [TestCase("{}")]
    public void NullOrMissingBookmarksBecomeAnEmptyList(string json)
    {
        PlayerPrefs.SetString(_key, json);
        var store = new UserDataStore(_key);
        store.Load();

        Assert.That(store.Data.BookmarkedQuestionIndices, Is.Not.Null.And.Empty);
    }

    [Test]
    public void DuplicateBookmarksAreLoadedOnce()
    {
        PlayerPrefs.SetString(_key, "{\"bookmarkedQuestionIndices\":[8,2,8,2]}");
        var store = new UserDataStore(_key);
        store.Load();

        Assert.That(store.Data.BookmarkedQuestionIndices, Is.EqualTo(new[] { 8, 2 }));
    }

    [Test]
    public void InvalidJsonDoesNotReplaceDataOrOverwritePreference()
    {
        const string invalidJson = "{broken json";
        PlayerPrefs.SetString(_key, invalidJson);
        var store = new UserDataStore(_key);
        store.Data.Coins = 15;

        Assert.Throws<JsonReaderException>(() => store.Load());
        Assert.That(store.Data.Coins, Is.EqualTo(15));
        Assert.That(PlayerPrefs.GetString(_key), Is.EqualTo(invalidJson));
    }

    [Test]
    public void NullDocumentIsRejected()
    {
        PlayerPrefs.SetString(_key, "null");
        var store = new UserDataStore(_key);

        Assert.Throws<JsonSerializationException>(() => store.Load());
    }

    [Test]
    public void LoadingMissingKeyResetsPreviouslyLoadedData()
    {
        var store = new UserDataStore(_key);
        store.Data.Coins = 10;
        store.Data.LastSucceededQuestionIndex = 42;
        store.Data.BookmarkedQuestionIndices.Add(7);
        store.Save();
        PlayerPrefs.DeleteKey(_key);

        store.Load();

        Assert.That(store.Data.Coins, Is.EqualTo(UserData.StartingCoins));
        Assert.That(store.Data.LastSucceededQuestionIndex, Is.EqualTo(-1));
        Assert.That(store.Data.BookmarkedQuestionIndices, Is.Empty);
    }

    [TearDown]
    public void DeleteTemporaryKey()
    {
        PlayerPrefs.DeleteKey(_key);
        PlayerPrefs.Save();
    }
}

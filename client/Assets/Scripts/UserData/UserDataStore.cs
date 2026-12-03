using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

public sealed class UserDataStore
{
    public const string DefaultKey = "userdata";

    public string Key
    {
        get;
    }

    public UserData Data
    {
        get;
        private set;
    } = new UserData();

    public UserDataStore(string key = DefaultKey)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("A user data PlayerPrefs key is required.", nameof(key));
        }

        Key = key;
    }

    public void Load()
    {
        if (!PlayerPrefs.HasKey(Key))
        {
            Data = new UserData();
            return;
        }

        var data = JsonConvert.DeserializeObject<UserData>(PlayerPrefs.GetString(Key));
        if (data == null)
        {
            throw new JsonSerializationException("User data must be a JSON object.");
        }

        data.BookmarkedQuestionIndices = data.BookmarkedQuestionIndices?.Distinct().ToList() ?? new List<int>();
        Data = data;
    }

    public void Save()
    {
        PlayerPrefs.SetString(Key, JsonConvert.SerializeObject(Data));
        PlayerPrefs.Save();
    }
}

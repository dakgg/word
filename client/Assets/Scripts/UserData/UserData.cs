using System.Collections.Generic;
using Newtonsoft.Json;

public sealed class UserData
{
    public const int StartingCoins = 10;

    [JsonProperty("coins")]
    public int Coins
    {
        get;
        set;
    } = StartingCoins;

    [JsonProperty("soundEnabled")]
    public bool SoundEnabled
    {
        get;
        set;
    } = true;

    // Store QuestionTable.Id, rather than the position within a stage.
    [JsonProperty("lastSucceededQuestionIndex")]
    public int LastSucceededQuestionIndex
    {
        get;
        set;
    } = -1;

    [JsonProperty("bookmarkedQuestionIndices")]
    public List<int> BookmarkedQuestionIndices
    {
        get;
        set;
    } = new List<int>();
}

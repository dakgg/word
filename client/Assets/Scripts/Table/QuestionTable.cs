using System;
using Newtonsoft.Json;

public class QuestionTable : TableData.KeyBase<QuestionTable>
{
    [JsonProperty("id")]
    public int Id
    {
        get;
        private set;
    }

    [JsonProperty("stage")]
    public int Stage
    {
        get;
        private set;
    }

    [JsonProperty("order")]
    public int Order { get; private set; }

    [JsonProperty("question")]
    public string Question { get; private set; } = "";

    [JsonProperty("answer"), JsonConverter(typeof(TableArrayConverter))]
    public string[] Answers { get; private set; } = Array.Empty<string>();

    [JsonProperty("hint")]
    public string Hint { get; private set; } = "";

    // Shown after a correct answer. Empty when the sheet has no explanation for the question.
    [JsonProperty("explanation")]
    public string Explanation { get; private set; } = "";

    public override int GetId() => Id;
}

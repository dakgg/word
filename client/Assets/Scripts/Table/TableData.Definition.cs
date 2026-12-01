public partial class TableData
{
    public TableDictionaryWithSubKey<QuestionTable, int> Questions
    {
        get;
        private set;
    }

    private partial void InitializeTables()
    {
        if (_csvFiles.ContainsKey("base"))
        {
            Questions = BuildTableDictionaryWithSubKey<QuestionTable, int>("base", row => row.Stage);
        }
    }
}

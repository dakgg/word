public partial class TableData
{
    public TableDictionaryWithSubKey<QuestionTable, int> Questions { get; private set; }

    partial void InitializeTables()
    {
        if (m_CsvFiles.ContainsKey("base"))
            Questions = BuildTableDictionaryWithSubKey<QuestionTable, int>("base", row => row.Group);
    }
}

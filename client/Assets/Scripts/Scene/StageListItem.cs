using System;
using UnityEngine;

public enum StageState
{
    NotStarted,
    InProgress,
    Completed
}

[Serializable]
public class StageListItem
{
    [SerializeField]
    private int _id;
    [SerializeField]
    private string _title;
    [SerializeField]
    private StageState _state;

    public int Id => _id;
    public string Title => _title;
    public StageState State => _state;

    public StageListItem(int id, string title, StageState state)
    {
        _id = id;
        _title = title;
        _state = state;
    }
}

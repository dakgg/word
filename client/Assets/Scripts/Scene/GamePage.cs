using System;
using System.Collections.Generic;
using System.Linq;
using Dakgg.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[ViewLoad("GamePage")]
public class GamePage : PageView
{
    [SerializeField]
    private StageScroller _stageScroller;
    [SerializeField]
    private TMP_Text _progressText;
    [SerializeField]
    private Image _progressFill;
    [SerializeField]
    private GameObject _progressExample;
    [SerializeField]
    private GameObject _scrollHint;

    private StageListItem _continueStage;
    private ViewRequest _playRequest;
    private bool _isLeaving;

    public event Action<StageListItem> StageSelected;
    public StageScroller StageScroller => _stageScroller;

    private void Start()
    {
        _stageScroller.StageSelected += OnStageSelected;

        var stages = TableData.Current?.Questions?.SubDictionary.Keys
            .OrderBy(stage => stage)
            .Select(stage => new StageListItem(stage, $"스테이지 {stage:00}", StageState.NotStarted));
        SetStages(stages);
    }

    public void SetStages(IEnumerable<StageListItem> stages, bool isPreview = false)
    {
        var items = stages?.ToList() ?? new List<StageListItem>();
        _stageScroller.CellData = items;
        var completed = items.Count(stage => stage.State == StageState.Completed);
        _progressText.text = $"{completed} / {items.Count} 완료";
        _progressFill.fillAmount = items.Count == 0 ? 0f : (float)completed / items.Count;
        if (_progressExample != null)
        {
            _progressExample.SetActive(isPreview);
        }
        _scrollHint.SetActive(items.Count > 0);
        _continueStage = items.FirstOrDefault(stage => stage.State == StageState.InProgress)
            ?? items.FirstOrDefault(stage => stage.State == StageState.NotStarted)
            ?? items.FirstOrDefault();
        var action = _continueStage?.State == StageState.InProgress ? "이어하기"
            : _continueStage?.State == StageState.Completed ? "다시 풀기" : "시작하기";
    }

    public void ContinueStage()
    {
        if (_continueStage != null)
        {
            _stageScroller.OnClick(_stageScroller.CellData.IndexOf(_continueStage));
        }
    }

    private void OnStageSelected(StageListItem stage)
    {
        if (_playRequest != null && !_playRequest.IsCompleted)
        {
            return;
        }

        StageSelected?.Invoke(stage);
        var stages = TableData.Current?.Questions?.SubDictionary;
        if (stages != null && stages.ContainsKey(stage.Id))
        {
            _playRequest = ViewRequest.Open<PlayPage>(page => page.OpenStage(stage.Id));
        }
    }

    private void OnDestroy()
    {
        if (_stageScroller != null)
        {
            _stageScroller.StageSelected -= OnStageSelected;
        }
    }
}

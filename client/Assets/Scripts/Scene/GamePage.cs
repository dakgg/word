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
    private List<StageListItem> _previewStages = new List<StageListItem>();
    [SerializeField]
    private TMP_Text _progressText;
    [SerializeField]
    private Image _progressFill;
    [SerializeField]
    private Button _continueButton;
    [SerializeField]
    private TMP_Text _continueText;
    [SerializeField]
    private Button _homeButton;
    [SerializeField]
    private GameObject _emptyState;
    [SerializeField]
    private GameObject _progressExample;
    [SerializeField]
    private GameObject _stateExample;
    [SerializeField]
    private GameObject _scrollHint;

    private StageListItem _continueStage;
    private bool _hasStages;
    private bool _isLeaving;

    public event Action<StageListItem> StageSelected;
    public StageScroller StageScroller => _stageScroller;

    private void Start()
    {
        _stageScroller.StageSelected += OnStageSelected;
        _continueButton.onClick.AddListener(ContinueStage);
        _homeButton.onClick.AddListener(ReturnToTitle);
        if (!_hasStages)
        {
            SetStages(_previewStages, true);
        }
    }

    public void SetStages(IEnumerable<StageListItem> stages, bool isPreview = false)
    {
        var items = stages?.ToList() ?? new List<StageListItem>();
        _hasStages = true;
        _stageScroller.CellData = items;
        var completed = items.Count(stage => stage.State == StageState.Completed);
        _progressText.text = $"{completed} / {items.Count} 완료";
        _progressFill.fillAmount = items.Count == 0 ? 0f : (float)completed / items.Count;
        _progressExample.SetActive(isPreview);
        _stateExample.SetActive(isPreview);
        _emptyState.SetActive(items.Count == 0);
        _scrollHint.SetActive(items.Count > 0);
        _continueStage = items.FirstOrDefault(stage => stage.State == StageState.InProgress)
            ?? items.FirstOrDefault(stage => stage.State == StageState.NotStarted)
            ?? items.FirstOrDefault();
        _continueButton.interactable = _continueStage != null;
        var action = _continueStage?.State == StageState.InProgress ? "이어하기"
            : _continueStage?.State == StageState.Completed ? "다시 풀기" : "시작하기";
        _continueText.text = _continueStage == null ? "스테이지 없음" : $"스테이지 {_continueStage.Id:00} {action}";
    }

    public void ContinueStage()
    {
        if (_continueStage != null)
        {
            _stageScroller.OnClick(_stageScroller.CellData.IndexOf(_continueStage));
        }
    }

    private void OnStageSelected(StageListItem stage) => StageSelected?.Invoke(stage);

    private void ReturnToTitle()
    {
        if (!_isLeaving)
        {
            _isLeaving = true;
            SceneManager.LoadSceneAsync("TitleScene");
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

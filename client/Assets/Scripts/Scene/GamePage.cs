using System;
using System.Collections.Generic;
using System.Linq;
using Dakgg.UI;
using TMPro;
using UnityEngine;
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
    private GameObject _emptyState;
    [SerializeField]
    private Button _bookmarkReplayButton;
    [SerializeField]
    private TMP_Text _bookmarkCountText;

    private StageListItem _continueStage;
    private ViewRequest _playRequest;
    private ViewRequest<bool> _confirmRequest;
    private GameManager _game;

    public event Action<StageListItem> StageSelected;
    public StageScroller StageScroller => _stageScroller;

    private void Start()
    {
        _stageScroller.StageSelected += OnStageSelected;
        _bookmarkReplayButton.onClick.AddListener(ConfirmBookmarkReplay);
        _game = GameManager.Instance;
        _game.BookmarksChanged += UpdateBookmarkCount;
        UpdateBookmarkCount();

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
        _emptyState.SetActive(items.Count == 0);
        _continueStage = items.FirstOrDefault(stage => stage.State == StageState.InProgress)
            ?? items.FirstOrDefault(stage => stage.State == StageState.NotStarted)
            ?? items.FirstOrDefault();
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
        if ((_playRequest != null && !_playRequest.IsCompleted) || (_confirmRequest != null && !_confirmRequest.IsCompleted))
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

    private void UpdateBookmarkCount()
    {
        var count = _game.BookmarkCount;
        _bookmarkCountText.text = $"{count}개 ›";
        _bookmarkReplayButton.interactable = count > 0;
    }

    public void ConfirmBookmarkReplay()
    {
        if (_game == null || _game.BookmarkCount == 0 || (_playRequest != null && !_playRequest.IsCompleted)
            || (_confirmRequest != null && !_confirmRequest.IsCompleted))
        {
            return;
        }

        _confirmRequest = ViewRequest<bool>.Open<ConfirmModal>(modal =>
            modal.Show("북마크 다시 풀기", $"북마크한 문제 {_game.BookmarkCount}개를\n다시 풀까요?"));
        _confirmRequest.OnDone += OnBookmarkReplayConfirmed;
    }

    private void OnBookmarkReplayConfirmed(object sender, EventArgs args)
    {
        if (_confirmRequest.TryGetResult(out var confirmed) && confirmed && _game.BookmarkCount > 0 && IsViewActive)
        {
            _playRequest = ViewRequest.Open<PlayPage>(page => page.OpenBookmarkedQuestions());
        }
    }

    private void OnDestroy()
    {
        if (_stageScroller != null)
        {
            _stageScroller.StageSelected -= OnStageSelected;
        }

        if (_game != null)
        {
            _game.BookmarksChanged -= UpdateBookmarkCount;
        }

        if (_confirmRequest != null)
        {
            _confirmRequest.OnDone -= OnBookmarkReplayConfirmed;
        }
    }
}

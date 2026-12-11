using System;
using System.Collections.Generic;
using System.Linq;
using Dakgg.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[ViewLoad("GamePage")]
public class GamePage : PageView, IViewFocusListener, IViewRemovedListener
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
    private UIButton _bookmarkReplayButton;
    [SerializeField]
    private TMP_Text _bookmarkCountText;
    [SerializeField]
    private TMP_Text _coinText;
    [SerializeField]
    private UIButton _optionsButton;

    private StageListItem _continueStage;
    private ViewRequest _playRequest;
    private ViewRequest<bool> _confirmRequest;
    private ViewRequest<bool> _optionsRequest;
    private GameManager _game;
    private int _stageAwaitingAd;
    private object _stageAdRequest;

    public event Action<StageListItem> StageSelected;

    // The provider calls the completion callback on the Unity main thread.
    public event Action<int, Action<bool>> RewardedStageRequested;
    public StageScroller StageScroller => _stageScroller;

    private void Start()
    {
        _stageScroller.StageSelected += OnStageSelected;
        _bookmarkReplayButton.AddButtonEvent(ConfirmBookmarkReplay);
        _optionsButton.AddButtonEvent(OpenOptions);
        _game = GameManager.Instance;
        _game.BookmarksChanged += UpdateBookmarkCount;
        UpdateBookmarkCount();
        UpdateCoinCount();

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

    public void OnViewFocus(bool focusStatus)
    {
        if (focusStatus && _game != null)
        {
            UpdateCoinCount();
        }
    }

    private void UpdateCoinCount()
    {
        _coinText.text = _game.UserData.Coins.ToString();
    }

    private bool CanUseStageList => _game != null && IsViewActive && IsViewFocused && _stageAdRequest == null
        && (_playRequest == null || _playRequest.IsCompleted)
        && (_confirmRequest == null || _confirmRequest.IsCompleted)
        && (_optionsRequest == null || _optionsRequest.IsCompleted);

    private void OpenOptions()
    {
        if (CanUseStageList)
        {
            _optionsRequest = ViewRequest<bool>.Open<OptionModal>(modal => modal.ShowForStages());
        }
    }

    private void OnStageSelected(StageListItem stage)
    {
        var stages = TableData.Current?.Questions?.SubDictionary;
        if (!CanUseStageList || stages == null || !stages.TryGetValue(stage.Id, out var questions) || questions.Count == 0)
        {
            return;
        }

        if (_game.CanStartStage)
        {
            OpenStage(stage.Id, false);
        }
        else
        {
            _stageAwaitingAd = stage.Id;
            _confirmRequest = ViewRequest<bool>.Open<ConfirmModal>(modal => modal.Show(
                "광고를 보고 시작하시겠습니까?", "코인이 없어요.\n광고 시청을 완료하면 시작할 수 있어요."));
            _confirmRequest.OnDone += OnStageAdConfirmed;
        }

        StageSelected?.Invoke(stage);
    }

    private void OpenStage(int stageId, bool adCompleted)
    {
        _playRequest = ViewRequest.Open<PlayPage>(page =>
        {
            if (!IsViewActive)
            {
                page.ReturnToStages();
                return;
            }

            if (adCompleted)
            {
                page.OpenStageAfterAd(stageId);
            }
            else
            {
                page.OpenStage(stageId);
            }
        });
    }

    private void OnStageAdConfirmed(object sender, EventArgs args)
    {
        var stageId = _stageAwaitingAd;
        var confirmation = _confirmRequest;
        _confirmRequest = null;
        if (!IsViewActive || !confirmation.TryGetResult(out var confirmed) || !confirmed)
        {
            return;
        }

        var requestAd = RewardedStageRequested;
        if (requestAd == null)
        {
            ShowAdUnavailable("광고를 이용할 수 없어요");
            return;
        }

        var request = new object();
        _stageAdRequest = request;
        try
        {
            requestAd(stageId, CompleteAd);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Unable to start the stage ad: {exception.Message}");
            CompleteAd(false);
        }

        void CompleteAd(bool adCompleted)
        {
            if (_stageAdRequest != request)
            {
                return;
            }

            _stageAdRequest = null;
            if (!IsViewActive)
            {
                return;
            }

            if (adCompleted)
            {
                OpenStage(stageId, true);
            }
            else
            {
                ShowAdUnavailable("광고를 완료하지 못했어요");
            }
        }
    }

    private void ShowAdUnavailable(string title)
    {
        _confirmRequest = ViewRequest<bool>.Open<ConfirmModal>(modal => modal.ShowNotice(
            title, "잠시 후 다시 시도해 주세요."));
    }

    private void UpdateBookmarkCount()
    {
        var count = _game.BookmarkCount;
        _bookmarkCountText.text = $"{count}개 ›";
        _bookmarkReplayButton.interactable = count > 0;
    }

    public void ConfirmBookmarkReplay()
    {
        if (!CanUseStageList || _game.BookmarkCount == 0)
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

    public void OnViewRemoved()
    {
        _stageAdRequest = null;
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
            _confirmRequest.OnDone -= OnStageAdConfirmed;
        }

        _stageAdRequest = null;
    }
}

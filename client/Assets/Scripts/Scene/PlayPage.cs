using System;
using System.Collections;
using Dakgg.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum PlayPageState
{
    Question,
    Hint,
    Success,
    Failure
}

[ViewLoad("PlayPage")]
public class PlayPage : PageView, IViewRemovedListener
{
    // Runtime label offsets are authored in 360 x 640 design units; the canvas reference is 1080 x 1920.
    private const float UiScale = 3f;
    private const float RetryModalDelay = 0.6f;
    private const float SuccessPanelHeight = 172f;
    private const float FailurePanelHeight = 146f;

    [SerializeField]
    private RectTransform _safeArea;
    [SerializeField]
    private TMP_Text _stageText;
    [SerializeField]
    private TMP_Text _progressText;
    [SerializeField]
    private TMP_Text _coinText;
    [SerializeField]
    private Image _timerFill;
    [SerializeField]
    private TMP_Text _questionText;
    [SerializeField]
    private UIButton[] _answerButtons;
    [SerializeField]
    private TMP_Text[] _answerTexts;
    [SerializeField]
    private TMP_Text[] _answerStatusTexts;
    [SerializeField]
    private Sprite _answerSprite;
    [SerializeField]
    private Sprite _successSprite;
    [SerializeField]
    private Sprite _failureSprite;
    [SerializeField]
    private UIButton _bookmarkButton;
    [SerializeField]
    private Image _bookmarkIcon;
    [SerializeField]
    private Sprite _bookmarkOutlineSprite;
    [SerializeField]
    private Sprite _bookmarkFilledSprite;
    [SerializeField]
    private Sprite _bookmarkSavedSprite;
    [SerializeField]
    private GameObject _hintOffer;
    [SerializeField]
    private UIButton _hintAdButton;
    [SerializeField]
    private GameObject _helpPanel;
    [SerializeField]
    private TMP_Text _hintText;
    [SerializeField]
    private Image _feedbackPanel;
    [SerializeField]
    private TMP_Text _feedbackHeading;
    [SerializeField]
    private TMP_Text _feedbackTitle;
    [SerializeField]
    private TMP_Text _feedbackDetail;
    [SerializeField]
    private UIButton _optionsButton;
    [SerializeField]
    private UIButton _nextButton;
    [SerializeField]
    private TMP_Text _nextButtonText;
    [SerializeField]
    private UIAnimation _questionAnimation;
    [SerializeField]
    private UIAnimation _feedbackAnimation;
    [SerializeField]
    private UIAnimation _hintAnimation;
    [SerializeField]
    private UIAnimation _bookmarkAnimation;

    private GameManager _game;
    private ViewRequest<bool> _retryRequest;
    private ViewRequest<bool> _optionsRequest;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;
    private bool _hintAdAvailable;
    private static readonly Color s_primary = new Color32(37, 99, 235, 255);
    private static readonly Color s_text = new Color32(28, 28, 30, 255);
    private static readonly Color s_success = new Color32(24, 114, 61, 255);
    private static readonly Color s_failure = new Color32(180, 35, 24, 255);

    public int StageId => _game == null ? 0 : _game.StageId;
    public int QuestionIndex => _game == null ? 0 : _game.QuestionIndex;
    public int QuestionCount => _game == null ? 0 : _game.QuestionCount;
    public QuestionTable CurrentQuestion => _game == null ? null : _game.CurrentQuestion;
    public bool IsHintVisible => _helpPanel.activeSelf;
    public PlayPageState State { get; private set; }

    public event Action<int, int> RewardedHintRequested;

    private void Awake()
    {
        for (var i = 0; i < _answerButtons.Length; i++)
        {
            var answerIndex = i;
            _answerButtons[i].AddButtonEvent(() => SelectAnswer(answerIndex));
        }

        _hintAdButton.AddButtonEvent(RequestHintAd);
        _bookmarkButton.AddButtonEvent(ToggleBookmark);
        _nextButton.AddButtonEvent(ContinueToNextQuestion);
        _optionsButton.AddButtonEvent(OpenOptions);
        _helpPanel.SetActive(false);
        _hintAdButton.interactable = false;
        UpdateLayout();
    }

    private void LateUpdate()
    {
        if (_lastSafeArea != Screen.safeArea || _lastScreenSize != new Vector2Int(Screen.width, Screen.height))
        {
            UpdateLayout();
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        UpdateLayout();
    }

    private void UpdateLayout()
    {
        if (_safeArea == null || Screen.width == 0 || Screen.height == 0)
        {
            return;
        }

        _lastSafeArea = Screen.safeArea;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        _safeArea.anchorMin = new Vector2(_lastSafeArea.xMin / Screen.width, _lastSafeArea.yMin / Screen.height);
        _safeArea.anchorMax = new Vector2(_lastSafeArea.xMax / Screen.width, _lastSafeArea.yMax / Screen.height);
    }

    public void OpenStage(int stageId) => OpenStage(stageId, false);

    internal void OpenStageAfterAd(int stageId) => OpenStage(stageId, true);

    private void OpenStage(int stageId, bool adCompleted)
    {
        Subscribe();
        if (!_game.TryStartStage(stageId, adCompleted))
        {
            ReturnToStages();
            return;
        }

        UpdateLayout();
    }

    public void OpenBookmarkedQuestions()
    {
        Subscribe();
        if (!_game.StartBookmarkReview())
        {
            ReturnToStages();
        }

        UpdateLayout();
    }

    private void Subscribe()
    {
        Unsubscribe();
        _game = GameManager.Instance;
        _game.QuestionChanged += ShowQuestion;
        _game.TimeChanged += ShowTime;
        _game.QuestionResolved += ShowResult;
        _game.StageFinished += OnStageFinished;
        _game.BookmarksChanged += ShowBookmark;
        _hintAdAvailable = false;
    }

    private void ShowQuestion()
    {
        State = PlayPageState.Question;
        _stageText.text = _game.IsBookmarkReview ? "북마크 다시 풀기" : $"스테이지 {StageId:00}";
        _progressText.text = $"문제 {QuestionIndex + 1:00} / {QuestionCount:00}";
        _questionText.text = CurrentQuestion.Question;
        _optionsButton.interactable = true;
        ShowCoins();
        ShowBookmark();
        _helpPanel.SetActive(false);
        _hintText.text = string.Empty;
        _feedbackPanel.gameObject.SetActive(false);
        _hintOffer.SetActive(true);
        _hintAdButton.interactable = _hintAdAvailable && !string.IsNullOrWhiteSpace(CurrentQuestion.Hint);
        for (var i = 0; i < _answerButtons.Length; i++)
        {
            var visible = i < _game.Answers.Count;
            _answerButtons[i].gameObject.SetActive(visible);
            _answerButtons[i].interactable = true;
            _answerButtons[i].image.sprite = _answerSprite;
            _answerButtons[i].image.color = Color.white;
            _answerTexts[i].color = s_text;
            _answerTexts[i].text = visible ? _game.Answers[i] : string.Empty;
            _answerTexts[i].rectTransform.anchoredPosition = new Vector2(10f, -6f) * UiScale;
            _answerTexts[i].rectTransform.sizeDelta = new Vector2(130f, 40f) * UiScale;
            _answerStatusTexts[i].gameObject.SetActive(false);
        }

        _questionAnimation.ShowAnimation();
    }

    public void SelectAnswer(int answerIndex)
    {
        if (_game != null)
        {
            _game.SubmitAnswer(answerIndex);
        }
    }

    public void ToggleBookmark()
    {
        if (_game != null && CurrentQuestion != null && IsViewActive && IsViewFocused)
        {
            _game.ToggleBookmark(CurrentQuestion.Id);
            _bookmarkAnimation.ShowAnimation();
        }
    }

    private void ShowBookmark()
    {
        var bookmarked = _game != null && CurrentQuestion != null && _game.IsBookmarked(CurrentQuestion.Id);
        _bookmarkButton.image.sprite = bookmarked ? _bookmarkSavedSprite : _answerSprite;
        _bookmarkButton.image.pixelsPerUnitMultiplier = bookmarked ? 16f / 12f : 1f;
        _bookmarkButton.image.color = bookmarked ? s_primary : Color.white;
        _bookmarkIcon.sprite = bookmarked ? _bookmarkFilledSprite : _bookmarkOutlineSprite;
        _bookmarkIcon.color = bookmarked ? Color.white : s_primary;
    }

    private void ShowCoins()
    {
        _coinText.text = _game.UserData.Coins.ToString();
    }

    private void ShowTime(float seconds, float totalSeconds)
    {
        _timerFill.fillAmount = totalSeconds > 0f ? Mathf.Clamp01(seconds / totalSeconds) : 0f;
    }

    private void ShowResult(bool success, bool timedOut)
    {
        State = success ? PlayPageState.Success : PlayPageState.Failure;
        var color = success ? s_success : s_failure;
        var sprite = success ? _successSprite : _failureSprite;
        _helpPanel.SetActive(false);
        _hintOffer.SetActive(false);
        _hintText.text = string.Empty;
        _feedbackPanel.sprite = sprite;
        _feedbackPanel.rectTransform.sizeDelta = new Vector2(312f, success ? SuccessPanelHeight : FailurePanelHeight) * UiScale;
        _feedbackPanel.gameObject.SetActive(true);
        _feedbackHeading.text = success ? "문제 성공" : "문제 실패";
        _feedbackTitle.text = success ? "정답이에요!" : timedOut ? "시간이 끝났어요!" : "아쉬워요!";
        _feedbackDetail.text = success ? GetExplanation()
            : timedOut ? $"제한 시간 {GameManager.QuestionDuration:0}초가 지났어요." : "선택한 답이 정답과 달라요.";
        _feedbackHeading.color = _feedbackTitle.color = _feedbackDetail.color = color;
        _optionsButton.interactable = false;
        _nextButton.gameObject.SetActive(success);
        if (success)
        {
            _nextButton.interactable = true;
            _nextButtonText.text = QuestionIndex == QuestionCount - 1 ? "스테이지 마치기" : "다음 문제";
        }

        _feedbackAnimation.ShowAnimation();
        if (!success)
        {
            StartCoroutine(OpenRetryModal(_game.QuestionVersion));
        }

        foreach (var button in _answerButtons)
        {
            button.interactable = false;
        }

        var index = _game.SelectedAnswerIndex;
        if (index < 0 || index >= _answerButtons.Length)
        {
            return;
        }

        _answerButtons[index].image.sprite = sprite;
        _answerTexts[index].color = color;
        _answerTexts[index].rectTransform.anchoredPosition = new Vector2(10f, -24f) * UiScale;
        _answerTexts[index].rectTransform.sizeDelta = new Vector2(130f, 20f) * UiScale;
        var status = _answerStatusTexts[index];
        status.text = success ? "정답" : "오답";
        status.color = color;
        status.gameObject.SetActive(true);
    }

    private string GetExplanation()
    {
        var explanation = CurrentQuestion.Explanation;
        return string.IsNullOrWhiteSpace(explanation) ? $"정답은 ‘{CurrentQuestion.Answers[0]}’예요." : explanation;
    }

    public void ContinueToNextQuestion()
    {
        if (_game != null && State == PlayPageState.Success && IsViewActive && IsViewFocused)
        {
            _nextButton.interactable = false;
            _game.ContinueAfterSuccess();
        }
    }

    public void OpenOptions()
    {
        if (_game == null || (State != PlayPageState.Question && State != PlayPageState.Hint) || _game.IsTimerPaused
            || !IsViewActive || !IsViewFocused || (_optionsRequest != null && !_optionsRequest.IsCompleted))
        {
            return;
        }

        _game.SetPaused(true);
        _optionsRequest = ViewRequest<bool>.Open<OptionModal>(modal => modal.Show());
        _optionsRequest.OnDone += OnOptionsClosed;
    }

    private void OnOptionsClosed(object sender, EventArgs args)
    {
        var request = _optionsRequest;
        _optionsRequest = null;
        request.OnDone -= OnOptionsClosed;
        if (_game == null)
        {
            return;
        }

        _game.SetPaused(false);
        // 계속하기 resumes the same question; 나가기 (and nothing else) leaves for the stage list.
        if (request.TryGetResult(out var leave) && leave && IsViewActive)
        {
            ReturnToStages();
        }
    }

    private IEnumerator OpenRetryModal(int questionVersion)
    {
        yield return new WaitForSecondsRealtime(RetryModalDelay);
        if (_game == null || State != PlayPageState.Failure || _game.QuestionVersion != questionVersion
            || !IsViewActive || (_retryRequest != null && !_retryRequest.IsCompleted))
        {
            yield break;
        }

        var coins = _game.UserData.Coins;
        var canRetry = _game.CanRetry;
        var body = canRetry ? $"코인 {GameManager.RetryCost}개를 사용해\n이 문제를 다시 풀까요?"
            : $"코인이 부족해서\n다시 도전할 수 없어요.";
        _retryRequest = ViewRequest<bool>.Open<ConfirmModal>(modal => modal.Show("다시 도전할까요?", body, canRetry));
        _retryRequest.OnDone += OnRetryAnswered;
    }

    private void OnRetryAnswered(object sender, EventArgs args)
    {
        var request = _retryRequest;
        _retryRequest = null;
        request.OnDone -= OnRetryAnswered;
        var retry = request.TryGetResult(out var confirmed) && confirmed;
        if (!IsViewActive || _game == null || State != PlayPageState.Failure)
        {
            return;
        }

        // Yes: pay the coin and replay this question (QuestionChanged resets the screen). No: back to the stage list.
        if (!retry || !_game.RetryQuestion())
        {
            ReturnToStages();
        }
    }

    public void SetHintAdAvailable(bool available)
    {
        _hintAdAvailable = available;
        _hintAdButton.interactable = available && State == PlayPageState.Question
            && _game != null && !_game.IsTimerPaused && !string.IsNullOrWhiteSpace(CurrentQuestion?.Hint);
    }

    public void RequestHintAd()
    {
        if (!_hintAdButton.interactable || _game == null || RewardedHintRequested == null
            || !_game.BeginHintAd(_game.QuestionVersion))
        {
            return;
        }

        _hintAdButton.interactable = false;
        RewardedHintRequested.Invoke(CurrentQuestion.Id, _game.QuestionVersion);
    }

    // Only a successful rewarded-ad callback may reveal the requested question's hint.
    public bool ShowHintAfterReward(int questionId, int questionVersion)
    {
        if (!IsViewActive || !IsViewFocused || _game == null || CurrentQuestion == null
            || CurrentQuestion.Id != questionId || string.IsNullOrWhiteSpace(CurrentQuestion.Hint)
            || !_game.EndHintAd(questionVersion))
        {
            return false;
        }

        _hintText.text = CurrentQuestion.Hint;
        State = PlayPageState.Hint;
        _hintOffer.SetActive(false);
        _feedbackPanel.gameObject.SetActive(false);
        _helpPanel.SetActive(true);
        _hintAnimation.ShowAnimation();
        return true;
    }

    public void HintAdFailed(int questionVersion)
    {
        if (_game != null && _game.EndHintAd(questionVersion))
        {
            SetHintAdAvailable(_hintAdAvailable);
        }
    }

    private void OnStageFinished(int stageId, int correctAnswers, int questionCount)
    {
        ReturnToStages();
    }

    public void ReturnToStages()
    {
        if (CurrentRequestBase != null && !CurrentRequestBase.IsCompleted)
        {
            this.Complete();
        }
    }

    public void OnViewRemoved()
    {
        ReleaseRetryRequest();
        ReleaseOptionsRequest();
        if (_game != null)
        {
            _game.StopStage();
        }

        Unsubscribe();
        _helpPanel.SetActive(false);
        _hintText.text = string.Empty;
    }

    private void ReleaseOptionsRequest()
    {
        if (_optionsRequest != null)
        {
            _optionsRequest.OnDone -= OnOptionsClosed;
            _optionsRequest = null;
        }
    }

    private void ReleaseRetryRequest()
    {
        if (_retryRequest != null)
        {
            _retryRequest.OnDone -= OnRetryAnswered;
            _retryRequest = null;
        }
    }

    private void Unsubscribe()
    {
        if (_game == null)
        {
            return;
        }

        _game.QuestionChanged -= ShowQuestion;
        _game.TimeChanged -= ShowTime;
        _game.QuestionResolved -= ShowResult;
        _game.StageFinished -= OnStageFinished;
        _game.BookmarksChanged -= ShowBookmark;
        _game = null;
    }

    private void OnDestroy()
    {
        ReleaseRetryRequest();
        ReleaseOptionsRequest();
        if (_game != null)
        {
            _game.StopStage();
        }

        Unsubscribe();
    }
}

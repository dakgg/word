using System;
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
    [SerializeField]
    private RectTransform _safeArea;
    [SerializeField]
    private RectTransform _layout;
    [SerializeField]
    private TMP_Text _stageText;
    [SerializeField]
    private TMP_Text _progressText;
    [SerializeField]
    private TMP_Text _timerText;
    [SerializeField]
    private Image _timerFill;
    [SerializeField]
    private TMP_Text _questionText;
    [SerializeField]
    private Button[] _answerButtons;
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
    private Button _bookmarkButton;
    [SerializeField]
    private TMP_Text _bookmarkText;
    [SerializeField]
    private Sprite _bookmarkSavedSprite;
    [SerializeField]
    private GameObject _hintOffer;
    [SerializeField]
    private Button _hintAdButton;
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
    private UIAnimation _questionAnimation;
    [SerializeField]
    private UIAnimation _feedbackAnimation;
    [SerializeField]
    private UIAnimation _hintAnimation;
    [SerializeField]
    private UIAnimation _bookmarkAnimation;

    private GameManager _game;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;
    private bool _hintAdAvailable;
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
            _answerButtons[i].onClick.AddListener(() => SelectAnswer(answerIndex));
        }

        _hintAdButton.onClick.AddListener(RequestHintAd);
        _bookmarkButton.onClick.AddListener(ToggleBookmark);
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
        if (_safeArea == null || _layout == null || Screen.width == 0 || Screen.height == 0)
        {
            return;
        }

        _lastSafeArea = Screen.safeArea;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        _safeArea.anchorMin = new Vector2(_lastSafeArea.xMin / Screen.width, _lastSafeArea.yMin / Screen.height);
        _safeArea.anchorMax = new Vector2(_lastSafeArea.xMax / Screen.width, _lastSafeArea.yMax / Screen.height);
        var scale = Mathf.Min(_safeArea.rect.width / 360f, _safeArea.rect.height / 640f);
        _layout.localScale = Vector3.one * scale;
    }

    public void OpenStage(int stageId)
    {
        Subscribe();
        _game.StartStage(stageId);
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
            _answerTexts[i].rectTransform.anchoredPosition = new Vector2(10f, -6f);
            _answerTexts[i].rectTransform.sizeDelta = new Vector2(130f, 40f);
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
        _bookmarkButton.image.color = bookmarked ? new Color32(37, 99, 235, 255) : Color.white;
        _bookmarkText.text = bookmarked ? "저장됨" : "북마크";
        _bookmarkText.color = bookmarked ? Color.white : new Color32(37, 99, 235, 255);
    }

    private void ShowTime(float seconds, float totalSeconds)
    {
        var remaining = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        _timerText.text = $"남은 시간 {remaining / 60:00}:{remaining % 60:00}";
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
        _feedbackPanel.gameObject.SetActive(true);
        _feedbackHeading.text = success ? "문제 성공" : "문제 실패";
        _feedbackTitle.text = success ? "정답이에요!" : timedOut ? "시간이 끝났어요!" : "아쉬워요!";
        _feedbackDetail.text = success ? (QuestionIndex == QuestionCount - 1 ? "스테이지를 마쳤어요." : "다음 문제로 넘어갑니다.")
            : timedOut ? "제한 시간 5초가 지났어요." : "선택한 답이 정답과 달라요.";
        _feedbackHeading.color = _feedbackTitle.color = _feedbackDetail.color = color;
        _feedbackAnimation.ShowAnimation();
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
        _answerTexts[index].rectTransform.anchoredPosition = new Vector2(10f, -24f);
        _answerTexts[index].rectTransform.sizeDelta = new Vector2(130f, 20f);
        var status = _answerStatusTexts[index];
        status.text = success ? "정답" : "오답";
        status.color = color;
        status.gameObject.SetActive(true);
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
        if (_game != null)
        {
            _game.StopStage();
        }

        Unsubscribe();
        _helpPanel.SetActive(false);
        _hintText.text = string.Empty;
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
        if (_game != null)
        {
            _game.StopStage();
        }

        Unsubscribe();
    }
}

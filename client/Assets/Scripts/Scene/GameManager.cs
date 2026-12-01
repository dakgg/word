using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum GamePlayState
{
    Idle,
    Playing,
    ShowingResult
}

[DisallowMultipleComponent]
public class GameManager : MonoBehaviour
{
    public const float QuestionDuration = 5f;

    [SerializeField, Min(0f)]
    private float _feedbackDuration = 1.2f;

    private static GameManager s_instance;
    private readonly List<QuestionTable> _questions = new List<QuestionTable>();
    private readonly List<string> _answers = new List<string>();
    private readonly List<int> _answerOrder = new List<int>();
    private readonly HashSet<int> _bookmarkedQuestionIds = new HashSet<int>();
    private float _feedbackRemaining;
    private bool _hintAdPending;

    public static GameManager Instance
    {
        get
        {
            if (s_instance == null)
            {
                s_instance = FindFirstObjectByType<GameManager>();
                if (s_instance == null)
                {
                    s_instance = new GameObject("GameManager").AddComponent<GameManager>();
                }
            }

            return s_instance;
        }
    }

    public int StageId { get; private set; }
    public int QuestionIndex { get; private set; }
    public int QuestionCount => _questions.Count;
    public QuestionTable CurrentQuestion => _questions.Count == 0 ? null : _questions[QuestionIndex];
    public IReadOnlyList<string> Answers => _answers;
    public int SelectedAnswerIndex { get; private set; } = -1;
    public int CorrectAnswerCount { get; private set; }
    public int QuestionVersion { get; private set; }
    public float RemainingSeconds { get; private set; }
    public GamePlayState State { get; private set; }
    public bool IsTimerPaused => _hintAdPending;
    public bool IsBookmarkReview { get; private set; }
    public int BookmarkCount => GetBookmarkedQuestions().Count;

    public event Action QuestionChanged;
    public event Action<float, float> TimeChanged;
    public event Action<bool, bool> QuestionResolved;
    public event Action<int, int, int> StageFinished;
    public event Action BookmarksChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        s_instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        _ = Instance;
    }

    private void Awake()
    {
        if (s_instance != null && s_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        s_instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void StartStage(int stageId)
    {
        var stages = TableData.Current?.Questions?.SubDictionary;
        if (stages == null || !stages.TryGetValue(stageId, out var questions) || questions.Count == 0)
        {
            throw new ArgumentException($"Stage {stageId} has no questions.", nameof(stageId));
        }

        BeginQuestions(stageId, questions
            .OrderBy(question => question.Order > 0 ? question.Order : question.Id)
            .ThenBy(question => question.Id), false);
    }

    public bool IsBookmarked(int questionId) => _bookmarkedQuestionIds.Contains(questionId);

    public bool ToggleBookmark(int questionId)
    {
        if (TableData.Current?.Questions == null || !TableData.Current.Questions.TryGet(questionId, out _))
        {
            return false;
        }

        if (!_bookmarkedQuestionIds.Remove(questionId))
        {
            _bookmarkedQuestionIds.Add(questionId);
        }

        BookmarksChanged?.Invoke();
        return IsBookmarked(questionId);
    }

    public List<QuestionTable> GetBookmarkedQuestions()
    {
        var questions = TableData.Current?.Questions;
        return questions == null ? new List<QuestionTable>()
            : _bookmarkedQuestionIds.Select(questions.GetOrDefault)
                .Where(question => question != null).OrderBy(question => question.Id).ToList();
    }

    public bool StartBookmarkReview()
    {
        var questions = GetBookmarkedQuestions();
        if (questions.Count == 0)
        {
            return false;
        }

        BeginQuestions(0, questions, true);
        return true;
    }

    private void BeginQuestions(int stageId, IEnumerable<QuestionTable> questions, bool bookmarkReview)
    {
        StageId = stageId;
        IsBookmarkReview = bookmarkReview;
        QuestionIndex = 0;
        CorrectAnswerCount = 0;
        _questions.Clear();
        _questions.AddRange(questions);
        StartQuestion();
    }

    private void StartQuestion()
    {
        QuestionVersion++;
        SelectedAnswerIndex = -1;
        RemainingSeconds = QuestionDuration;
        State = GamePlayState.Playing;
        _hintAdPending = false;
        _answerOrder.Clear();
        for (var i = 0; i < CurrentQuestion.Answers.Length; i++)
        {
            _answerOrder.Add(i);
        }

        for (var i = _answerOrder.Count - 1; i > 0; i--)
        {
            var other = UnityEngine.Random.Range(0, i + 1);
            var value = _answerOrder[i];
            _answerOrder[i] = _answerOrder[other];
            _answerOrder[other] = value;
        }

        _answers.Clear();
        _answers.AddRange(_answerOrder.Select(index => CurrentQuestion.Answers[index]));
        QuestionChanged?.Invoke();
        TimeChanged?.Invoke(RemainingSeconds, QuestionDuration);
    }

    private void Update()
    {
        if (State == GamePlayState.Playing && !_hintAdPending)
        {
            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.unscaledDeltaTime);
            TimeChanged?.Invoke(RemainingSeconds, QuestionDuration);
            if (State == GamePlayState.Playing && RemainingSeconds <= 0f)
            {
                ResolveQuestion(false, true);
            }
        }
        else if (State == GamePlayState.ShowingResult)
        {
            _feedbackRemaining -= Time.unscaledDeltaTime;
            if (_feedbackRemaining <= 0f)
            {
                AdvanceQuestion();
            }
        }
    }

    public bool SubmitAnswer(int answerIndex)
    {
        if (State != GamePlayState.Playing || _hintAdPending || answerIndex < 0 || answerIndex >= _answerOrder.Count)
        {
            return false;
        }

        SelectedAnswerIndex = answerIndex;
        // The sheet contract specifies that the first source answer is correct.
        ResolveQuestion(_answerOrder[answerIndex] == 0, false);
        return true;
    }

    private void ResolveQuestion(bool correct, bool timedOut)
    {
        State = GamePlayState.ShowingResult;
        _feedbackRemaining = _feedbackDuration;
        _hintAdPending = false;
        if (correct)
        {
            CorrectAnswerCount++;
        }

        QuestionResolved?.Invoke(correct, timedOut);
    }

    private void AdvanceQuestion()
    {
        if (QuestionIndex == _questions.Count - 1)
        {
            State = GamePlayState.Idle;
            QuestionVersion++;
            StageFinished?.Invoke(StageId, CorrectAnswerCount, QuestionCount);
            return;
        }

        QuestionIndex++;
        StartQuestion();
    }

    public bool BeginHintAd(int questionVersion)
    {
        if (State != GamePlayState.Playing || questionVersion != QuestionVersion || _hintAdPending)
        {
            return false;
        }

        _hintAdPending = true;
        return true;
    }

    public bool EndHintAd(int questionVersion)
    {
        if (State != GamePlayState.Playing || questionVersion != QuestionVersion || !_hintAdPending)
        {
            return false;
        }

        _hintAdPending = false;
        return true;
    }

    public void StopStage()
    {
        State = GamePlayState.Idle;
        _hintAdPending = false;
        RemainingSeconds = 0f;
        QuestionVersion++;
    }

    private void OnDestroy()
    {
        if (s_instance == this)
        {
            s_instance = null;
        }
    }
}

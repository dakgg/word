using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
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
    public const float QuestionDuration = 15f;
    public const int StageStartCost = 1;
    public const int RetryCost = 1;

    private static GameManager s_instance;
    private readonly List<QuestionTable> _questions = new List<QuestionTable>();
    private readonly List<string> _answers = new List<string>();
    private readonly List<int> _answerOrder = new List<int>();
    private UserDataStore _userDataStore;
    private bool _hintAdPending;
    private bool _paused;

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

    public int StageId
    {
        get; private set;
    }
    public int QuestionIndex
    {
        get; private set;
    }
    public int QuestionCount => _questions.Count;
    public QuestionTable CurrentQuestion => _questions.Count == 0 ? null : _questions[QuestionIndex];
    public IReadOnlyList<string> Answers => _answers;
    public int SelectedAnswerIndex { get; private set; } = -1;
    public int CorrectAnswerCount
    {
        get; private set;
    }
    public int QuestionVersion
    {
        get; private set;
    }
    public float RemainingSeconds
    {
        get; private set;
    }
    public GamePlayState State
    {
        get; private set;
    }
    public bool LastResultCorrect
    {
        get; private set;
    }
    public bool CanStartStage => UserData.Coins >= StageStartCost;
    public bool CanRetry => UserData.Coins >= RetryCost;
    public bool IsTimerPaused => _hintAdPending || _paused;
    public bool IsBookmarkReview
    {
        get; private set;
    }
    public int BookmarkCount => GetBookmarkedQuestions().Count;
    public UserData UserData => _userDataStore.Data;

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
        LoadUserData();
        DontDestroyOnLoad(gameObject);
    }

    public void LoadUserData(string key = UserDataStore.DefaultKey)
    {
        _userDataStore = new UserDataStore(key);
        try
        {
            _userDataStore.Load();
        }
        catch (Exception exception) when (exception is JsonException || exception is PlayerPrefsException)
        {
            Debug.LogWarning($"Unable to load user data: {exception.Message}");
        }

        ApplySound();
        BookmarksChanged?.Invoke();
    }

    public bool SoundEnabled => UserData.SoundEnabled;

    public void SetSoundEnabled(bool enabled)
    {
        UserData.SoundEnabled = enabled;
        ApplySound();
        SaveUserData();
    }

    private void ApplySound() => AudioListener.volume = UserData.SoundEnabled ? 1f : 0f;

    public void SaveUserData()
    {
        try
        {
            _userDataStore.Save();
        }
        catch (Exception exception) when (exception is JsonException || exception is PlayerPrefsException)
        {
            Debug.LogWarning($"Unable to save user data: {exception.Message}");
        }
    }

    internal bool TryStartStage(int stageId, bool adCompleted)
    {
        var stages = TableData.Current?.Questions?.SubDictionary;
        if ((!adCompleted && !CanStartStage) || stages == null
            || !stages.TryGetValue(stageId, out var questions) || questions.Count == 0)
        {
            return false;
        }

        if (!adCompleted)
        {
            UserData.Coins -= StageStartCost;
            SaveUserData();
        }

        BeginQuestions(stageId, questions
            .OrderBy(question => question.Order > 0 ? question.Order : question.Id)
            .ThenBy(question => question.Id), false);
        return true;
    }

    public bool IsBookmarked(int questionId) => UserData.BookmarkedQuestionIndices.Contains(questionId);

    public bool ToggleBookmark(int questionId)
    {
        if (TableData.Current?.Questions == null || !TableData.Current.Questions.TryGet(questionId, out _))
        {
            return false;
        }

        if (!UserData.BookmarkedQuestionIndices.Remove(questionId))
        {
            UserData.BookmarkedQuestionIndices.Add(questionId);
        }

        SaveUserData();
        BookmarksChanged?.Invoke();
        return IsBookmarked(questionId);
    }

    public List<QuestionTable> GetBookmarkedQuestions()
    {
        var questions = TableData.Current?.Questions;
        return questions == null ? new List<QuestionTable>()
            : UserData.BookmarkedQuestionIndices.Select(questions.GetOrDefault)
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
        _paused = false;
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
        if (State == GamePlayState.Playing && !IsTimerPaused)
        {
            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.unscaledDeltaTime);
            TimeChanged?.Invoke(RemainingSeconds, QuestionDuration);
            if (State == GamePlayState.Playing && RemainingSeconds <= 0f)
            {
                ResolveQuestion(false, true);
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
        LastResultCorrect = correct;
        _hintAdPending = false;
        if (correct)
        {
            CorrectAnswerCount++;
            UserData.LastSucceededQuestionIndex = CurrentQuestion.Id;
            SaveUserData();
        }

        QuestionResolved?.Invoke(correct, timedOut);
    }

    // After a correct answer the player moves on explicitly, once the explanation has been read.
    public bool ContinueAfterSuccess()
    {
        if (State != GamePlayState.ShowingResult || !LastResultCorrect)
        {
            return false;
        }

        AdvanceQuestion();
        return true;
    }

    // After a wrong answer or a timeout the player may pay RetryCost coins to attempt the same question again.
    public bool RetryQuestion()
    {
        if (State != GamePlayState.ShowingResult || LastResultCorrect || !CanRetry)
        {
            return false;
        }

        UserData.Coins -= RetryCost;
        SaveUserData();
        StartQuestion();
        return true;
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

    // Pauses the question timer while a window such as the options window is open.
    public void SetPaused(bool paused)
    {
        _paused = paused && State == GamePlayState.Playing;
    }

    public void StopStage()
    {
        State = GamePlayState.Idle;
        _hintAdPending = false;
        _paused = false;
        RemainingSeconds = 0f;
        QuestionVersion++;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && s_instance == this)
        {
            SaveUserData();
        }
    }

    private void OnApplicationQuit()
    {
        if (s_instance == this)
        {
            SaveUserData();
        }
    }

    private void OnDestroy()
    {
        if (s_instance == this)
        {
            s_instance = null;
        }
    }
}

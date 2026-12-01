using System.Collections;
using System.IO;
using System.Linq;
using Dakgg.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PlayPageTests
{
    private GamePage _stages;
    private PlayPage _play;

    [UnitySetUp]
    public IEnumerator OpenSelectedStage()
    {
        TableData.SetTableData(TableLoader.LoadDirectory(Path.Combine(Application.dataPath, "Data"), "ko"));
        GameManager.Instance.StopStage();
        foreach (var question in GameManager.Instance.GetBookmarkedQuestions())
        {
            GameManager.Instance.ToggleBookmark(question.Id);
        }
        yield return SceneManager.LoadSceneAsync("GameScene");
        var deadline = Time.realtimeSinceStartup + 10f;
        while (_stages == null && Time.realtimeSinceStartup < deadline)
        {
            _stages = Object.FindFirstObjectByType<GamePage>();
            yield return null;
        }

        Assert.That(_stages, Is.Not.Null);
        Canvas.ForceUpdateCanvases();
        var cell = _stages.StageScroller.GetComponentsInChildren<StageCell>().First(item => item.Item.Id == 2);
        cell.OnPointerClick(new PointerEventData(EventSystem.current));
        while (_play == null && Time.realtimeSinceStartup < deadline)
        {
            ViewManager.TryGetActive(out _play);
            yield return null;
        }

        Assert.That(_play, Is.Not.Null);
        yield return null;
        Canvas.ForceUpdateCanvases();
    }

    [UnityTest]
    public IEnumerator StageClickLoadsMatchingQuestionsAndHidesHintContent()
    {
        Assert.That(_play.StageId, Is.EqualTo(2));
        Assert.That(_play.QuestionCount, Is.EqualTo(10));
        Assert.That(_play.CurrentQuestion.Id, Is.EqualTo(QuestionAt(2, 1).Id));
        Assert.That(_play.CurrentQuestion.Order, Is.EqualTo(1));
        Assert.That(_play.IsViewFocused, Is.True);
        Assert.That(_stages.IsViewFocused, Is.False);
        Assert.That(_play.IsHintVisible, Is.False);
        Assert.That(_play.transform.Find("SafeArea/PlayLayout/HintOffer").gameObject.activeSelf, Is.True);
        Assert.That(_play.transform.Find("SafeArea/PlayLayout/NextButton"), Is.Null);
        Assert.That(_play.transform.Find("SafeArea/PlayLayout/BackButton"), Is.Null);
        Assert.That(_play.transform.Find("SafeArea/PlayLayout/BookmarkButton"), Is.Not.Null);
        Assert.That(FindText("Question").text, Is.EqualTo(QuestionAt(2, 1).Question));
        var answers = _play.GetComponentsInChildren<Button>().Where(button => button.name.StartsWith("Answer")).ToArray();
        Assert.That(answers.Length, Is.EqualTo(4));
        Assert.That(answers.Select(button => button.GetComponentInChildren<TMP_Text>().text),
            Is.EquivalentTo(_play.CurrentQuestion.Answers));
        Assert.That(GameManager.Instance.RemainingSeconds, Is.InRange(4f, 5f));
        Assert.That(FindText("RemainingTime").text, Is.EqualTo("남은 시간 00:05"));
        var layout = (RectTransform)_play.transform.Find("SafeArea/PlayLayout");
        Assert.That(layout.rect.size, Is.EqualTo(new Vector2(360f, 640f)));
        var offer = (RectTransform)layout.Find("HintOffer");
        var banner = (RectTransform)layout.Find("BannerPlaceholder");
        Assert.That(offer.anchoredPosition.y - offer.rect.height, Is.GreaterThan(banner.anchoredPosition.y));
        yield return new WaitForSecondsRealtime(0.22f);
        Capture("word-play-default.png");
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator CorrectAnswerShowsSuccessOnceThenResetsTimerForNextQuestion()
    {
        var game = GameManager.Instance;
        var correct = game.Answers.ToList().IndexOf(_play.CurrentQuestion.Answers[0]);
        _play.SelectAnswer(correct);
        _play.SelectAnswer(correct);
        Assert.That(_play.State, Is.EqualTo(PlayPageState.Success));
        Assert.That(game.CorrectAnswerCount, Is.EqualTo(1));
        Assert.That(FindText("FeedbackPanel/Title").text, Is.EqualTo("정답이에요!"));
        Assert.That(_play.IsHintVisible, Is.False);
        yield return new WaitForSecondsRealtime(0.2f);
        Capture("word-play-success.png");
        yield return new WaitForSecondsRealtime(1.4f);
        Assert.That(_play.QuestionIndex, Is.EqualTo(1));
        Assert.That(_play.CurrentQuestion.Id, Is.EqualTo(QuestionAt(2, 2).Id));
        Assert.That(game.RemainingSeconds, Is.InRange(4f, 5f));
        Assert.That(_play.State, Is.EqualTo(PlayPageState.Question));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator WrongAnswerShowsFailureAndDoesNotRevealHint()
    {
        var game = GameManager.Instance;
        var wrong = game.Answers.ToList().FindIndex(answer => answer != _play.CurrentQuestion.Answers[0]);
        _play.SelectAnswer(wrong);
        Assert.That(_play.State, Is.EqualTo(PlayPageState.Failure));
        Assert.That(game.CorrectAnswerCount, Is.Zero);
        Assert.That(FindText("FeedbackPanel/Title").text, Is.EqualTo("아쉬워요!"));
        Assert.That(_play.IsHintVisible, Is.False);
        yield return new WaitForSecondsRealtime(0.2f);
        Capture("word-play-failure.png");
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator FiveSecondsWithoutAnswerShowsTimeoutFailure()
    {
        Assert.That(GameManager.QuestionDuration, Is.EqualTo(5f));
        yield return new WaitForSecondsRealtime(5.1f);
        Assert.That(_play.State, Is.EqualTo(PlayPageState.Failure));
        Assert.That(GameManager.Instance.RemainingSeconds, Is.Zero);
        Assert.That(FindText("RemainingTime").text, Is.EqualTo("남은 시간 00:00"));
        Assert.That(FindText("FeedbackPanel/Title").text, Is.EqualTo("시간이 끝났어요!"));
        Assert.That(_play.IsHintVisible, Is.False);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator HintRequiresMatchingRewardAndOldCallbackCannotRevealNextQuestion()
    {
        var game = GameManager.Instance;
        var ad = _play.GetComponentsInChildren<Button>().Single(button => button.name == "HintAdButton");
        Assert.That(ad.interactable, Is.False);
        var requestedId = 0;
        var requestedVersion = 0;
        _play.RewardedHintRequested += (id, version) =>
        {
            requestedId = id;
            requestedVersion = version;
        };
        _play.SetHintAdAvailable(true);
        ad.onClick.Invoke();
        Assert.That(requestedId, Is.EqualTo(_play.CurrentQuestion.Id));
        Assert.That(_play.IsHintVisible, Is.False);
        var remaining = game.RemainingSeconds;
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.That(game.RemainingSeconds, Is.EqualTo(remaining).Within(0.01f));
        Assert.That(_play.ShowHintAfterReward(requestedId, requestedVersion + 1), Is.False);
        Assert.That(_play.ShowHintAfterReward(requestedId, requestedVersion), Is.True);
        Assert.That(_play.IsHintVisible, Is.True);
        Assert.That(FindText("HelpPanel/Hint").text, Is.EqualTo(_play.CurrentQuestion.Hint));
        yield return new WaitForSecondsRealtime(0.2f);
        Capture("word-play-hint.png");
        yield return null;
        var correct = game.Answers.ToList().IndexOf(_play.CurrentQuestion.Answers[0]);
        _play.SelectAnswer(correct);
        yield return new WaitForSecondsRealtime(1.4f);
        Assert.That(_play.IsHintVisible, Is.False);
        Assert.That(_play.ShowHintAfterReward(requestedId, requestedVersion), Is.False);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator BackStopsTimerAndReopeningResetsStageWithoutDuplicateManager()
    {
        var game = GameManager.Instance;
        new GameObject("DuplicateGameManager").AddComponent<GameManager>();
        yield return null;
        Assert.That(Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        _play.ReturnToStages();
        yield return null;
        Assert.That(game.State, Is.EqualTo(GamePlayState.Idle));
        Assert.That(_stages.IsViewFocused, Is.True);
        _stages.StageScroller.OnClick(2);
        yield return null;
        yield return null;
        Assert.That(_play.StageId, Is.EqualTo(3));
        Assert.That(_play.QuestionIndex, Is.Zero);
        Assert.That(_play.CurrentQuestion.Id, Is.EqualTo(QuestionAt(3, 1).Id));
        Assert.That(_play.IsHintVisible, Is.False);
        Assert.That(game.RemainingSeconds, Is.InRange(4f, 5f));
        LogAssert.NoUnexpectedReceived();
    }

    private static QuestionTable QuestionAt(int stage, int order)
    {
        return TableData.Current.Questions.SubDictionary[stage].Single(question => question.Order == order);
    }

    [UnityTest]
    public IEnumerator BookmarkToggleUpdatesLabelAndCountWithoutResettingTimer()
    {
        var game = GameManager.Instance;
        var questionId = _play.CurrentQuestion.Id;
        var remaining = game.RemainingSeconds;
        var bookmark = _play.transform.Find("SafeArea/PlayLayout/BookmarkButton").GetComponent<Button>();
        bookmark.onClick.Invoke();
        Assert.That(game.IsBookmarked(questionId), Is.True);
        Assert.That(game.BookmarkCount, Is.EqualTo(1));
        Assert.That(FindText("BookmarkButton/Label").text, Is.EqualTo("저장됨"));
        Assert.That(game.RemainingSeconds, Is.EqualTo(remaining));
        yield return new WaitForSecondsRealtime(0.2f);
        Capture("word-play-bookmarked.png");
        yield return null;
        bookmark.onClick.Invoke();
        Assert.That(game.IsBookmarked(questionId), Is.False);
        Assert.That(game.BookmarkCount, Is.Zero);
        Assert.That(FindText("BookmarkButton/Label").text, Is.EqualTo("북마크"));
        _play.ReturnToStages();
        yield return null;
        var button = _stages.transform.Find("SafeArea/StagesLayout/BookmarkReplayButton").GetComponent<Button>();
        Assert.That(button.interactable, Is.False);
        Assert.That(button.transform.Find("Count").GetComponent<TMP_Text>().text, Is.EqualTo("0개 ›"));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator BookmarkReplayRequiresConfirmationAndKeepsSavedQuestionsAfterCompletion()
    {
        var game = GameManager.Instance;
        var questionId = _play.CurrentQuestion.Id;
        _play.ToggleBookmark();
        _play.ReturnToStages();
        yield return null;
        yield return new WaitForSecondsRealtime(0.15f);
        Capture("word-stages.png");
        yield return null;
        _stages.ConfirmBookmarkReplay();
        var deadline = Time.realtimeSinceStartup + 10f;
        ConfirmModal modal;
        while (!ViewManager.TryGetActive(out modal) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(modal, Is.Not.Null);
        yield return null;
        yield return new WaitForSecondsRealtime(0.22f);
        Assert.That(modal.IsViewFocused, Is.True);
        Assert.That(_stages.IsViewFocused, Is.False);
        Assert.That(modal.GetComponent<Image>().raycastTarget, Is.True);
        Assert.That(modal.GetComponent<Image>().color.a, Is.EqualTo(0.44f).Within(0.001f));
        Assert.That(modal.transform.Find("SafeArea/ModalLayout/Panel/Body").GetComponent<TMP_Text>().text,
            Is.EqualTo("북마크한 문제 1개를\n다시 풀까요?"));
        Capture("word-confirm-modal.png");
        yield return null;
        modal.transform.Find("SafeArea/ModalLayout/Panel/NoButton").GetComponent<Button>().onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.That(_stages.IsViewFocused, Is.True);
        Assert.That(game.State, Is.EqualTo(GamePlayState.Idle));
        Assert.That(game.BookmarkCount, Is.EqualTo(1));

        _stages.ConfirmBookmarkReplay();
        yield return null;
        Assert.That(ViewManager.TryGetActive(out modal), Is.True);
        modal.transform.Find("SafeArea/ModalLayout/Panel/YesButton").GetComponent<Button>().onClick.Invoke();
        while (!ViewManager.TryGetActive(out _play) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(_play, Is.Not.Null);
        Assert.That(game.IsBookmarkReview, Is.True);
        Assert.That(_play.QuestionCount, Is.EqualTo(1));
        Assert.That(_play.CurrentQuestion.Id, Is.EqualTo(questionId));
        Assert.That(FindText("Stage").text, Is.EqualTo("북마크 다시 풀기"));
        var correct = game.Answers.ToList().IndexOf(_play.CurrentQuestion.Answers[0]);
        _play.SelectAnswer(correct);
        yield return new WaitForSecondsRealtime(1.4f);
        Assert.That(_stages.IsViewFocused, Is.True);
        Assert.That(game.BookmarkCount, Is.EqualTo(1));
        Assert.That(game.IsBookmarked(questionId), Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    private TMP_Text FindText(string path)
    {
        return _play.transform.Find("SafeArea/PlayLayout/" + path).GetComponent<TMP_Text>();
    }

    [UnityTest]
    public IEnumerator UIAnimationsFinishAtRestUsingUnscaledTime()
    {
        var timeScale = Time.timeScale;
        Time.timeScale = 0f;
        try
        {
            yield return new WaitForSecondsRealtime(0.25f);
            var layout = _play.transform.Find("SafeArea/PlayLayout");
            Assert.That(layout.Find("Question").GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f).Within(0.01f));
            _play.ToggleBookmark();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(layout.Find("BookmarkButton").localScale, Is.EqualTo(Vector3.one));
            Assert.That(GameManager.QuestionDuration, Is.EqualTo(5f));
            Assert.That(GameManager.Instance.RemainingSeconds, Is.InRange(3f, 5f));
        }
        finally
        {
            Time.timeScale = timeScale;
        }

        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator TenQuestionsFinishStageAndReturnToSelection()
    {
        var game = GameManager.Instance;
        for (var index = 0; index < 10; index++)
        {
            Assert.That(_play.QuestionIndex, Is.EqualTo(index));
            Assert.That(_play.CurrentQuestion.Order, Is.EqualTo(index + 1));
            Assert.That(_play.CurrentQuestion.Id, Is.EqualTo(QuestionAt(2, index + 1).Id));
            var correct = game.Answers.ToList().IndexOf(_play.CurrentQuestion.Answers[0]);
            _play.SelectAnswer(correct);
            yield return new WaitForSecondsRealtime(1.4f);
        }

        Assert.That(game.State, Is.EqualTo(GamePlayState.Idle));
        Assert.That(game.CorrectAnswerCount, Is.EqualTo(10));
        Assert.That(_play.IsViewActive, Is.False);
        Assert.That(_stages.IsViewFocused, Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    private static void Capture(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(Application.temporaryCachePath, name));
    }

    [UnityTearDown]
    public IEnumerator ClosePlay()
    {
        if (_play != null && _play.IsViewActive)
        {
            _play.ReturnToStages();
        }

        GameManager.Instance.StopStage();
        _play = null;
        _stages = null;
        var cleanup = SceneManager.CreateScene("PlayPageTestCleanup");
        SceneManager.SetActiveScene(cleanup);
        var scene = SceneManager.GetSceneByName("GameScene");
        if (scene.isLoaded)
        {
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        var manager = Object.FindFirstObjectByType<ViewManager>();
        if (manager != null)
        {
            Object.Destroy(manager.gameObject);
        }

        TableData.SetTableData(null);
        yield return null;
    }
}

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
    private string _userDataKey;

    [UnitySetUp]
    public IEnumerator OpenSelectedStage()
    {
        TableData.SetTableData(TableLoader.LoadDirectory(Path.Combine(Application.dataPath, "Data"), "ko"));
        _userDataKey = "word-play-userdata-" + System.Guid.NewGuid().ToString("N");
        GameManager.Instance.LoadUserData(_userDataKey);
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
        var bookmarkRect = (RectTransform)_play.transform.Find("SafeArea/PlayLayout/BookmarkButton");
        Assert.That(bookmarkRect.rect.width, Is.EqualTo(50.4f * 3f).Within(0.1f));
        Assert.That(bookmarkRect.rect.height, Is.EqualTo(30.8f * 3f).Within(0.1f));
        Assert.That(FindText("Question").text, Is.EqualTo(QuestionAt(2, 1).Question));
        var answers = _play.GetComponentsInChildren<UIButton>().Where(button => button.name.StartsWith("Answer")).ToArray();
        Assert.That(answers.Length, Is.EqualTo(4));
        Assert.That(answers.Select(button => button.GetComponentInChildren<TMP_Text>().text),
            Is.EquivalentTo(_play.CurrentQuestion.Answers));
        Assert.That(GameManager.Instance.RemainingSeconds, Is.InRange(14f, 15f));
        Assert.That(FindText("Coins").text, Is.EqualTo("10"));
        Assert.That(_play.transform.Find("SafeArea/PlayLayout/RemainingTime"), Is.Null);
        var layout = (RectTransform)_play.transform.Find("SafeArea/PlayLayout");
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
        var restored = new UserDataStore(_userDataKey);
        restored.Load();
        Assert.That(restored.Data.LastSucceededQuestionIndex, Is.EqualTo(_play.CurrentQuestion.Id));
        Assert.That(FindText("FeedbackPanel/Title").text, Is.EqualTo("정답이에요!"));
        // The sheet's explanation, or the answer sentence when the sheet has none for this question.
        var explanation = _play.CurrentQuestion.Explanation;
        Assert.That(FindText("FeedbackPanel/Detail").text, Is.EqualTo(string.IsNullOrWhiteSpace(explanation)
            ? $"정답은 ‘{_play.CurrentQuestion.Answers[0]}’예요." : explanation));
        Assert.That(_play.IsHintVisible, Is.False);
        var next = _play.transform.Find("SafeArea/PlayLayout/FeedbackPanel/NextButton").GetComponent<UIButton>();
        Assert.That(next.gameObject.activeInHierarchy, Is.True);
        Assert.That(FindText("FeedbackPanel/NextButton/Label").text, Is.EqualTo("다음 문제"));
        yield return new WaitForSecondsRealtime(0.2f);
        Capture("word-play-success.png");
        // The question no longer advances on its own; the player moves on with the next button.
        yield return new WaitForSecondsRealtime(1.4f);
        Assert.That(_play.QuestionIndex, Is.Zero);
        Assert.That(_play.State, Is.EqualTo(PlayPageState.Success));
        next.Click();
        Assert.That(_play.QuestionIndex, Is.EqualTo(1));
        Assert.That(_play.CurrentQuestion.Id, Is.EqualTo(QuestionAt(2, 2).Id));
        Assert.That(game.RemainingSeconds, Is.InRange(14f, 15f));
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
        Assert.That(game.UserData.LastSucceededQuestionIndex, Is.EqualTo(-1));
        Assert.That(FindText("FeedbackPanel/Title").text, Is.EqualTo("아쉬워요!"));
        Assert.That(_play.IsHintVisible, Is.False);
        yield return new WaitForSecondsRealtime(0.2f);
        Capture("word-play-failure.png");
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator FifteenSecondsWithoutAnswerShowsTimeoutFailure()
    {
        Assert.That(GameManager.QuestionDuration, Is.EqualTo(15f));
        yield return new WaitForSecondsRealtime(5.1f);
        Assert.That(_play.State, Is.EqualTo(PlayPageState.Question));
        Assert.That(GameManager.Instance.RemainingSeconds, Is.GreaterThan(0f));
        yield return new WaitForSecondsRealtime(10f);
        Assert.That(_play.State, Is.EqualTo(PlayPageState.Failure));
        Assert.That(GameManager.Instance.RemainingSeconds, Is.Zero);
        Assert.That(_play.transform.Find("SafeArea/PlayLayout/RemainingTime"), Is.Null);
        Assert.That(FindText("Coins").text, Is.EqualTo("10"));
        Assert.That(FindText("FeedbackPanel/Title").text, Is.EqualTo("시간이 끝났어요!"));
        Assert.That(FindText("FeedbackPanel/Detail").text, Is.EqualTo("제한 시간 15초가 지났어요."));
        Assert.That(_play.IsHintVisible, Is.False);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator HintRequiresMatchingRewardAndOldCallbackCannotRevealNextQuestion()
    {
        var game = GameManager.Instance;
        var ad = _play.GetComponentsInChildren<UIButton>().Single(button => button.name == "HintAdButton");
        Assert.That(ad.interactable, Is.False);
        var requestedId = 0;
        var requestedVersion = 0;
        _play.RewardedHintRequested += (id, version) =>
        {
            requestedId = id;
            requestedVersion = version;
        };
        _play.SetHintAdAvailable(true);
        ad.Click();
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
        _play.ContinueToNextQuestion();
        yield return null;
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
        Assert.That(game.RemainingSeconds, Is.InRange(14f, 15f));
        LogAssert.NoUnexpectedReceived();
    }

    private static QuestionTable QuestionAt(int stage, int order)
    {
        return TableData.Current.Questions.SubDictionary[stage].Single(question => question.Order == order);
    }

    [UnityTest]
    public IEnumerator ReloadRestoresCoinsLastSuccessAndBookmarks()
    {
        var game = GameManager.Instance;
        var questionId = _play.CurrentQuestion.Id;
        game.UserData.Coins = 37;
        _play.ToggleBookmark();
        var correct = game.Answers.ToList().IndexOf(_play.CurrentQuestion.Answers[0]);
        _play.SelectAnswer(correct);
        game.LoadUserData(_userDataKey);

        Assert.That(game.UserData.Coins, Is.EqualTo(37));
        Assert.That(game.UserData.LastSucceededQuestionIndex, Is.EqualTo(questionId));
        Assert.That(game.UserData.BookmarkedQuestionIndices, Is.EqualTo(new[] { questionId }));
        Assert.That(game.IsBookmarked(questionId), Is.True);
        game.ToggleBookmark(questionId);
        game.LoadUserData(_userDataKey);
        Assert.That(game.UserData.BookmarkedQuestionIndices, Is.Empty);
        Assert.That(game.BookmarkCount, Is.Zero);
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator BookmarkToggleUpdatesIconAndCountWithoutResettingTimer()
    {
        var game = GameManager.Instance;
        var questionId = _play.CurrentQuestion.Id;
        var remaining = game.RemainingSeconds;
        var bookmark = _play.transform.Find("SafeArea/PlayLayout/BookmarkButton").GetComponent<UIButton>();
        var icon = bookmark.transform.Find("Icon").GetComponent<Image>();
        Assert.That(icon.sprite.name, Is.EqualTo("icon-bookmark@3x"));
        Assert.That(icon.raycastTarget, Is.False);
        bookmark.Click();
        Assert.That(game.IsBookmarked(questionId), Is.True);
        Assert.That(game.BookmarkCount, Is.EqualTo(1));
        Assert.That(icon.sprite.name, Is.EqualTo("icon-bookmark-filled@3x"));
        Assert.That(game.RemainingSeconds, Is.EqualTo(remaining));
        yield return new WaitForSecondsRealtime(0.2f);
        Capture("word-play-bookmarked.png");
        yield return null;
        bookmark.Click();
        Assert.That(game.IsBookmarked(questionId), Is.False);
        Assert.That(game.BookmarkCount, Is.Zero);
        Assert.That(icon.sprite.name, Is.EqualTo("icon-bookmark@3x"));
        _play.ReturnToStages();
        yield return null;
        var button = _stages.transform.Find("SafeArea/StagesLayout/BookmarkReplayButton").GetComponent<UIButton>();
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
        var background = modal.transform.Find("Background").GetComponent<Image>();
        Assert.That(background.raycastTarget, Is.True);
        Assert.That(background.color.a, Is.EqualTo(0.44f).Within(0.001f));
        Assert.That(modal.transform.Find("SafeArea").GetComponent<SafeArea>(), Is.Not.Null);
        Assert.That(modal.transform.Find("SafeArea/ModalLayout/Panel/Body").GetComponent<TMP_Text>().text,
            Is.EqualTo("북마크한 문제 1개를\n다시 풀까요?"));
        Capture("word-confirm-modal.png");
        yield return null;
        modal.transform.Find("SafeArea/ModalLayout/Panel/NoButton").GetComponent<UIButton>().Click();
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.That(_stages.IsViewFocused, Is.True);
        Assert.That(game.State, Is.EqualTo(GamePlayState.Idle));
        Assert.That(game.BookmarkCount, Is.EqualTo(1));

        _stages.ConfirmBookmarkReplay();
        yield return null;
        Assert.That(ViewManager.TryGetActive(out modal), Is.True);
        modal.transform.Find("SafeArea/ModalLayout/Panel/YesButton").GetComponent<UIButton>().Click();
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
        _play.ContinueToNextQuestion();
        yield return new WaitForSecondsRealtime(0.4f);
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
            Assert.That(GameManager.QuestionDuration, Is.EqualTo(15f));
            Assert.That(GameManager.Instance.RemainingSeconds, Is.InRange(13f, 15f));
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
            _play.ContinueToNextQuestion();
            yield return null;
        }

        Assert.That(game.State, Is.EqualTo(GamePlayState.Idle));
        Assert.That(game.CorrectAnswerCount, Is.EqualTo(10));
        Assert.That(_play.IsViewActive, Is.False);
        Assert.That(_stages.IsViewFocused, Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator CorrectAnswerShowsSheetExplanationAndLastQuestionOffersFinish()
    {
        var game = GameManager.Instance;
        for (var index = 0; index < 9; index++)
        {
            _play.SelectAnswer(game.Answers.ToList().IndexOf(_play.CurrentQuestion.Answers[0]));
            _play.ContinueToNextQuestion();
            yield return null;
        }

        typeof(QuestionTable).GetProperty("Explanation").GetSetMethod(true)
            .Invoke(_play.CurrentQuestion, new object[] { "지구가 태양을 한 바퀴 도는 데 1년이 걸려요." });
        _play.SelectAnswer(game.Answers.ToList().IndexOf(_play.CurrentQuestion.Answers[0]));
        Assert.That(FindText("FeedbackPanel/Detail").text, Is.EqualTo("지구가 태양을 한 바퀴 도는 데 1년이 걸려요."));
        Assert.That(FindText("FeedbackPanel/NextButton/Label").text, Is.EqualTo("스테이지 마치기"));
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator WrongAnswerAsksToRetryAndYesSpendsOneCoinAndRestartsSameQuestion()
    {
        var game = GameManager.Instance;
        game.UserData.Coins = 5;
        var question = _play.CurrentQuestion;
        _play.SelectAnswer(game.Answers.ToList().FindIndex(answer => answer != question.Answers[0]));
        Assert.That(_play.State, Is.EqualTo(PlayPageState.Failure));
        Assert.That(_play.transform.Find("SafeArea/PlayLayout/FeedbackPanel/NextButton").gameObject.activeInHierarchy, Is.False);
        var modal = (ConfirmModal)null;
        var deadline = Time.realtimeSinceStartup + 5f;
        while (!ViewManager.TryGetActive(out modal) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(modal, Is.Not.Null);
        yield return new WaitForSecondsRealtime(0.25f);
        Assert.That(modal.transform.Find("SafeArea/ModalLayout/Panel/Title").GetComponent<TMP_Text>().text, Is.EqualTo("다시 도전할까요?"));
        Assert.That(modal.transform.Find("SafeArea/ModalLayout/Panel/Body").GetComponent<TMP_Text>().text,
            Is.EqualTo("코인 1개를 사용해\n이 문제를 다시 풀까요?"));
        Capture("word-retry-modal.png");
        yield return null;
        modal.transform.Find("SafeArea/ModalLayout/Panel/YesButton").GetComponent<UIButton>().Click();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.That(game.UserData.Coins, Is.EqualTo(4));
        Assert.That(FindText("Coins").text, Is.EqualTo("4"));
        var restored = new UserDataStore(_userDataKey);
        restored.Load();
        Assert.That(restored.Data.Coins, Is.EqualTo(4));
        Assert.That(_play.CurrentQuestion.Id, Is.EqualTo(question.Id));
        Assert.That(_play.QuestionIndex, Is.Zero);
        Assert.That(_play.State, Is.EqualTo(PlayPageState.Question));
        Assert.That(game.RemainingSeconds, Is.InRange(14f, 15f));
        Assert.That(_play.IsViewFocused, Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator RetryNoReturnsToStagesWithoutSpendingCoins()
    {
        var game = GameManager.Instance;
        game.UserData.Coins = 5;
        _play.SelectAnswer(game.Answers.ToList().FindIndex(answer => answer != _play.CurrentQuestion.Answers[0]));
        var modal = (ConfirmModal)null;
        var deadline = Time.realtimeSinceStartup + 5f;
        while (!ViewManager.TryGetActive(out modal) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(modal, Is.Not.Null);
        yield return new WaitForSecondsRealtime(0.25f);
        modal.transform.Find("SafeArea/ModalLayout/Panel/NoButton").GetComponent<UIButton>().Click();
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.That(game.UserData.Coins, Is.EqualTo(5));
        Assert.That(game.State, Is.EqualTo(GamePlayState.Idle));
        Assert.That(_play.IsViewActive, Is.False);
        Assert.That(_stages.IsViewFocused, Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator RetryIsUnavailableWithoutCoins()
    {
        var game = GameManager.Instance;
        game.UserData.Coins = 0;
        _play.SelectAnswer(game.Answers.ToList().FindIndex(answer => answer != _play.CurrentQuestion.Answers[0]));
        var modal = (ConfirmModal)null;
        var deadline = Time.realtimeSinceStartup + 5f;
        while (!ViewManager.TryGetActive(out modal) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(modal, Is.Not.Null);
        yield return new WaitForSecondsRealtime(0.25f);
        Assert.That(game.RetryQuestion(), Is.False);
        Assert.That(modal.transform.Find("SafeArea/ModalLayout/Panel/YesButton").GetComponent<UIButton>().interactable, Is.False);
        Assert.That(modal.transform.Find("SafeArea/ModalLayout/Panel/Body").GetComponent<TMP_Text>().text, Does.Contain("코인이 부족해서"));
        modal.transform.Find("SafeArea/ModalLayout/Panel/NoButton").GetComponent<UIButton>().Click();
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.That(game.UserData.Coins, Is.Zero);
        Assert.That(_stages.IsViewFocused, Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator TopBarHasOptionsButtonCoinsAndBlueTimerFill()
    {
        var layout = _play.transform.Find("SafeArea/PlayLayout");
        var options = (RectTransform)layout.Find("OptionsButton");
        var coins = (RectTransform)layout.Find("Coins");
        Assert.That(options.GetComponent<UIButton>(), Is.Not.Null);
        var optionsIcon = options.Find("Icon").GetComponent<Image>();
        Assert.That(optionsIcon.sprite.name, Is.EqualTo("icon-options@3x"));
        Assert.That(optionsIcon.raycastTarget, Is.False);
        var heartIcon = coins.Find("Icon").GetComponent<Image>();
        Assert.That(heartIcon.sprite.name, Is.EqualTo("icon-heart@3x"));
        Assert.That(heartIcon.raycastTarget, Is.False);
        Assert.That(options.anchoredPosition.x, Is.LessThan(coins.anchoredPosition.x));
        Assert.That(FindText("Coins").alignment, Is.EqualTo(TextAlignmentOptions.Right));
        Assert.That(layout.Find("TimerTrack/TimerFill").GetComponent<Image>().color, Is.EqualTo((Color)new Color32(37, 99, 235, 255)));
        yield return new WaitForSecondsRealtime(0.2f);
        Capture("word-play-topbar.png");
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator OptionsWindowPausesTimerAndContinueResumesSameQuestion()
    {
        var game = GameManager.Instance;
        var questionId = _play.CurrentQuestion.Id;
        var options = _play.transform.Find("SafeArea/PlayLayout/OptionsButton").GetComponent<UIButton>();
        options.Click();
        var modal = (OptionModal)null;
        var deadline = Time.realtimeSinceStartup + 5f;
        while (!ViewManager.TryGetActive(out modal) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(modal, Is.Not.Null);
        yield return new WaitForSecondsRealtime(0.25f);
        Assert.That(game.IsTimerPaused, Is.True);
        Assert.That(modal.transform.Find("SafeArea/ModalLayout/Panel/Title").GetComponent<TMP_Text>().text, Is.EqualTo("옵션"));
        Assert.That(modal.transform.Find("SafeArea/ModalLayout/Panel/ResumeButton/Label").GetComponent<TMP_Text>().text, Is.EqualTo("계속하기"));
        Assert.That(modal.transform.Find("SafeArea/ModalLayout/Panel/LeaveButton/Label").GetComponent<TMP_Text>().text, Is.EqualTo("나가기"));
        var soundButton = modal.transform.Find("SafeArea/ModalLayout/Panel/SoundButton").GetComponent<UIButton>();
        var soundValue = modal.transform.Find("SafeArea/ModalLayout/Panel/SoundButton/Pill/Value").GetComponent<TMP_Text>();
        Assert.That(game.SoundEnabled, Is.True);
        Assert.That(soundValue.text, Is.EqualTo("켜짐"));
        soundButton.Click();
        Assert.That(game.SoundEnabled, Is.False);
        Assert.That(AudioListener.volume, Is.EqualTo(0f));
        Assert.That(soundValue.text, Is.EqualTo("꺼짐"));
        Capture("word-options-modal-sound-off.png");
        soundButton.Click();
        Assert.That(game.SoundEnabled, Is.True);
        Assert.That(AudioListener.volume, Is.EqualTo(1f));
        Assert.That(soundValue.text, Is.EqualTo("켜짐"));
        var remaining = game.RemainingSeconds;
        Capture("word-options-modal.png");
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.That(game.RemainingSeconds, Is.EqualTo(remaining).Within(0.001f));
        modal.transform.Find("SafeArea/ModalLayout/Panel/ResumeButton").GetComponent<UIButton>().Click();
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.That(game.IsTimerPaused, Is.False);
        Assert.That(_play.CurrentQuestion.Id, Is.EqualTo(questionId));
        Assert.That(_play.IsViewFocused, Is.True);
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.That(game.RemainingSeconds, Is.LessThan(remaining));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator OptionsLeaveReturnsToStagesAndOptionsAreDisabledOnResultScreens()
    {
        var game = GameManager.Instance;
        var options = _play.transform.Find("SafeArea/PlayLayout/OptionsButton").GetComponent<UIButton>();
        game.UserData.Coins = 5;
        _play.SelectAnswer(game.Answers.ToList().IndexOf(_play.CurrentQuestion.Answers[0]));
        Assert.That(options.interactable, Is.False);
        options.Click();
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.That(game.IsTimerPaused, Is.False);
        _play.ContinueToNextQuestion();
        yield return null;
        Assert.That(options.interactable, Is.True);
        options.Click();
        var modal = (OptionModal)null;
        var deadline = Time.realtimeSinceStartup + 5f;
        while (!ViewManager.TryGetActive(out modal) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(modal, Is.Not.Null);
        yield return new WaitForSecondsRealtime(0.25f);
        modal.transform.Find("SafeArea/ModalLayout/Panel/LeaveButton").GetComponent<UIButton>().Click();
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.That(game.State, Is.EqualTo(GamePlayState.Idle));
        Assert.That(game.IsTimerPaused, Is.False);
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
        GameManager.Instance.LoadUserData();
        PlayerPrefs.DeleteKey(_userDataKey);
        PlayerPrefs.Save();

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

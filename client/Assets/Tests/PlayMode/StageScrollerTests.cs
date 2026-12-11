using System;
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
using Object = UnityEngine.Object;

public class StageScrollerTests
{
    private GamePage _page;
    private string _userDataKey;

    [UnitySetUp]
    public IEnumerator OpenStages()
    {
        TableData.SetTableData(TableLoader.LoadDirectory(Path.Combine(Application.dataPath, "Data"), "ko"));
        GameManager.Instance.StopStage();
        _userDataKey = "word-stages-userdata-" + Guid.NewGuid().ToString("N");
        GameManager.Instance.LoadUserData(_userDataKey);
        yield return SceneManager.LoadSceneAsync("GameScene");
        var deadline = Time.realtimeSinceStartup + 10f;
        while (_page == null && Time.realtimeSinceStartup < deadline)
        {
            _page = Object.FindFirstObjectByType<GamePage>();
            yield return null;
        }
        Assert.That(_page, Is.Not.Null);
        yield return null;
        Canvas.ForceUpdateCanvases();
    }

    [UnityTest]
    public IEnumerator StageLabelsUseTextMeshProAndRenderKoreanGlyphs()
    {
        Assert.That(_page.GetComponentsInChildren<UnityEngine.UI.Text>(true), Is.Empty);
        var labels = _page.GetComponentsInChildren<TMP_Text>(true);
        Assert.That(labels, Is.Not.Empty);
        foreach (var label in labels)
        {
            Assert.That(label.font, Is.Not.Null, label.name);
            Assert.That(label.font.HasCharacters(label.text), Is.True, label.text);
        }
        var layout = _page.transform.Find("SafeArea/StagesLayout");
        Assert.That(layout.Find("Heading"), Is.Null);
        var heading = layout.Find("ListHeading").GetComponent<TMP_Text>();
        heading.ForceMeshUpdate();
        Assert.That(heading.textInfo.characterCount, Is.EqualTo("스테이지 목록".Length));
        Assert.That(layout.Find("OptionsButton").GetComponent<UIButton>(), Is.Not.Null);
        Assert.That(layout.Find("Coins").GetComponent<TMP_Text>().text, Is.EqualTo("10"));
        var progress = _page.transform.Find("SafeArea/StagesLayout/ProgressPanel/Progress").GetComponent<TMP_Text>();
        progress.ForceMeshUpdate();
        Assert.That(progress.textInfo.meshInfo.Sum(mesh => mesh.vertexCount), Is.GreaterThan(0), "Progress count must be visible.");
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator ScrollingReusesCellsAndReachesLastStage()
    {
        var scroller = _page.StageScroller;
        var stageCount = TableData.Current.Questions.SubDictionary.Count;
        Assert.That(scroller.CellData.Count, Is.EqualTo(stageCount));
        Assert.That(scroller.DefaultCellSize, Is.EqualTo(new Vector2(936f, 132f)));
        var initial = scroller.GetComponentsInChildren<StageCell>();
        Assert.That(initial.Length, Is.GreaterThan(0).And.LessThan(stageCount));
        Assert.That(initial.Min(cell => cell.Item.Id), Is.EqualTo(1));
        scroller.ScrollRect.verticalNormalizedPosition = 0f;
        yield return null;
        yield return null;
        var last = scroller.GetComponentsInChildren<StageCell>();
        Assert.That(last.Max(cell => cell.Item.Id), Is.EqualTo(TableData.Current.Questions.SubDictionary.Keys.Max()));
        Assert.That(last.Any(cell => initial.Contains(cell)), Is.True, "Visible cells must be reused.");

        var layout = _page.transform.Find("SafeArea/StagesLayout");
        var viewport = scroller.ScrollRect.viewport;
        var banner = (RectTransform)layout.Find("BannerPlaceholder");
        var viewportCorners = new Vector3[4];
        var bannerCorners = new Vector3[4];
        viewport.GetWorldCorners(viewportCorners);
        banner.GetWorldCorners(bannerCorners);
        Assert.That(viewportCorners[0].y, Is.GreaterThan(bannerCorners[1].y));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator CellClickSpendsOneCoinAndPublishesTheStageWithoutChangingProgress()
    {
        StageListItem selected = null;
        _page.StageSelected += item => selected = item;
        var cell = _page.StageScroller.GetComponentsInChildren<StageCell>().First();
        cell.OnPointerClick(new PointerEventData(EventSystem.current));
        cell.OnPointerClick(new PointerEventData(EventSystem.current));
        Assert.That(selected, Is.SameAs(cell.Item));
        Assert.That(_page.StageScroller.CellData.Count(item => item.State == StageState.Completed), Is.Zero);
        var deadline = Time.realtimeSinceStartup + 10f;
        PlayPage play;
        while (!ViewManager.TryGetActive(out play) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(play, Is.Not.Null);
        Assert.That(play.StageId, Is.EqualTo(selected.Id));
        Assert.That(GameManager.Instance.UserData.Coins, Is.EqualTo(9));
        var saved = new UserDataStore(_userDataKey);
        saved.Load();
        Assert.That(saved.Data.Coins, Is.EqualTo(9));

        play.ReturnToStages();
        yield return null;
        Assert.That(_page.transform.Find("SafeArea/StagesLayout/Coins").GetComponent<TMP_Text>().text, Is.EqualTo("9"));
    }

    [UnityTest]
    public IEnumerator ZeroCoinsStartsOnlyAfterTheChosenStageAdCompletes()
    {
        var game = GameManager.Instance;
        game.UserData.Coins = 0;
        var stage = _page.StageScroller.CellData[0];
        Action<bool> completeAd = null;
        _page.RewardedStageRequested += (id, complete) =>
        {
            Assert.That(id, Is.EqualTo(stage.Id));
            completeAd = complete;
        };

        _page.StageScroller.OnClick(0);
        ConfirmModal modal = null;
        var deadline = Time.realtimeSinceStartup + 5f;
        while (!ViewManager.TryGetActive(out modal) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(modal, Is.Not.Null);
        var title = modal.transform.Find("SafeArea/ModalLayout/Panel/Title").GetComponent<TMP_Text>();
        Assert.That(title.text, Is.EqualTo("광고를 보고 시작하시겠습니까?"));
        modal.Respond(false);
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.That(completeAd, Is.Null);
        Assert.That(game.State, Is.EqualTo(GamePlayState.Idle));

        _page.StageScroller.OnClick(0);
        modal = null;
        deadline = Time.realtimeSinceStartup + 5f;
        while (!ViewManager.TryGetActive(out modal) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(modal, Is.Not.Null);
        modal.Respond(true);
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.That(completeAd, Is.Not.Null);
        Assert.That(game.State, Is.EqualTo(GamePlayState.Idle));
        completeAd(true);
        completeAd(true);

        PlayPage play = null;
        deadline = Time.realtimeSinceStartup + 5f;
        while (!ViewManager.TryGetActive(out play) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(play, Is.Not.Null);
        Assert.That(play.StageId, Is.EqualTo(stage.Id));
        Assert.That(game.UserData.Coins, Is.Zero);
    }

    [UnityTest]
    public IEnumerator ReplacingStagesWithEmptyListClearsCellsAndShowsEmptyState()
    {
        StageListItem selected = null;
        _page.StageSelected += item => selected = item;
        _page.SetStages(new StageListItem[0]);
        yield return null;
        _page.ContinueStage();
        Assert.That(selected, Is.Null);
        Assert.That(_page.StageScroller.GetComponentsInChildren<StageCell>(), Is.Empty);
        var layout = _page.transform.Find("SafeArea/StagesLayout");
        Assert.That(layout.Find("ContinueButton"), Is.Null);
        Assert.That(layout.Find("HomeButton"), Is.Null);
        Assert.That(layout.Find("StageScroller/Viewport/EmptyState").gameObject.activeSelf, Is.True);
    }

    [UnityTearDown]
    public IEnumerator CloseStages()
    {
        if (ViewManager.TryGetActive<PlayPage>(out var play))
        {
            play.ReturnToStages();
        }

        GameManager.Instance.StopStage();
        GameManager.Instance.LoadUserData();
        PlayerPrefs.DeleteKey(_userDataKey);
        PlayerPrefs.Save();
        _page = null;
        var cleanup = SceneManager.CreateScene("StageScrollerTestCleanup");
        SceneManager.SetActiveScene(cleanup);
        yield return SceneManager.UnloadSceneAsync("GameScene");
        var manager = Object.FindFirstObjectByType<ViewManager>();
        if (manager != null)
        {
            Object.Destroy(manager.gameObject);
        }

        TableData.SetTableData(null);
        yield return null;
    }
}

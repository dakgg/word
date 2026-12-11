using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using Dakgg.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SceneStartupTests
{
    [UnityTest]
    public IEnumerator LogoOpensTitleAndStartKeepsLoadedTablesInGame()
    {
        TableData.SetTableData(null);
        yield return SceneManager.LoadSceneAsync("LogoScene");
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("LogoScene"));
        var deadline = Time.realtimeSinceStartup + 20f;
        LogoPage logo = null;
        while (logo == null && Time.realtimeSinceStartup < deadline)
        {
            logo = Object.FindFirstObjectByType<LogoPage>();
            yield return null;
        }

        Assert.That(logo, Is.Not.Null);
        yield return new WaitForSecondsRealtime(1f);
        var logoImage = logo.transform.Find("Logo").GetComponent<Image>();
        Assert.That(logoImage.sprite, Is.Not.Null);
        Assert.That(logoImage.sprite.name, Is.EqualTo("logo_2"));
        Assert.That(logoImage.preserveAspect, Is.True);
        Assert.That(logoImage.rectTransform.rect.width, Is.EqualTo(1574f));
        Assert.That(logoImage.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f).Within(0.01f));
        while (SceneManager.GetActiveScene().name != "TitleScene" && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("TitleScene"));
        TitlePage title = null;
        while (title == null && Time.realtimeSinceStartup < deadline)
        {
            title = Object.FindFirstObjectByType<TitlePage>();
            yield return null;
        }

        Assert.That(title, Is.Not.Null);
        if (!title.IsLoaded)
        {
            title.EnterGame();
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("TitleScene"));
        }
        while (!title.IsLoaded && title.LoadException == null && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(title.LoadException, Is.Null);
        Assert.That(title.IsLoaded, Is.True);
        Assert.That(title.IsLoading, Is.False);
        Assert.That(title.Language, Is.EqualTo(TableLanguage.Resolve(Application.systemLanguage, new[] { "ko", "en", "jp" })));
        var data = TableData.Current;
        Assert.That(data.Questions.Count, Is.GreaterThan(0));
        var start = title.transform.Find("SafeArea/StartButton").GetComponent<UIButton>();
        Assert.That(start.interactable, Is.True);
        start.Click();
        title.EnterGame(); // A duplicate request must not start another transition.
        while (SceneManager.GetActiveScene().name != "GameScene" && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("GameScene"));
        Assert.That(TableData.Current, Is.SameAs(data));
        GamePage game = null;
        while (game == null && Time.realtimeSinceStartup < deadline)
        {
            game = Object.FindFirstObjectByType<GamePage>();
            yield return null;
        }

        Assert.That(game, Is.Not.Null);
        Assert.That(game.StageScroller.CellData.Select(stage => stage.Id),
            Is.EqualTo(data.Questions.SubDictionary.Keys.OrderBy(stage => stage)));
        Assert.That(game.StageScroller.CellData.All(stage => stage.State == StageState.NotStarted), Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator PackagedTablesLoadForEverySupportedDeviceLanguage()
    {
        foreach (var language in new[] { SystemLanguage.Korean, SystemLanguage.English, SystemLanguage.Japanese })
        {
            Task<TableRuntimeLoader.Result> task = TableRuntimeLoader.LoadAsync(language);
            var deadline = Time.realtimeSinceStartup + 15f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(task.IsCompleted, Is.True);
            Assert.That(task.IsFaulted, Is.False, task.Exception?.ToString());
            Assert.That(task.Result.Language, Is.EqualTo(TableLanguage.Resolve(language, new[] { "ko", "en", "jp" })));
            Assert.That(task.Result.Data.Questions.Count, Is.GreaterThan(0));
            Assert.That(task.Result.Data.Questions.Get(1).Question, Is.Not.Empty);
        }
    }

    [UnityTest]
    public IEnumerator TitleFailureBlocksStartAndRetryLoadsTables()
    {
        var prefab = Addressables.LoadAssetAsync<GameObject>("TitlePage@View");
        yield return prefab;
        Assert.That(prefab.Status, Is.EqualTo(AsyncOperationStatus.Succeeded));
        var locators = Addressables.ResourceLocators.ToArray();
        var exceptionHandler = ResourceManager.ExceptionHandler;
        GameObject instance = null;
        try
        {
            // Simulate an unavailable catalog after the title prefab has already loaded.
            ResourceManager.ExceptionHandler = null;
            Addressables.ClearResourceLocators();
            instance = Object.Instantiate(prefab.Result);
            var title = instance.GetComponent<TitlePage>();
            var scene = SceneManager.GetActiveScene();
            title.EnterGame();
            var deadline = Time.realtimeSinceStartup + 15f;
            do
            {
                yield return null;
            }
            while (title.LoadException == null && Time.realtimeSinceStartup < deadline);

            Assert.That(title.LoadException, Is.Not.Null);
            Assert.That(title.IsLoading, Is.False);
            Assert.That(title.IsLoaded, Is.False);
            Assert.That(TableData.Current, Is.Null);
            Assert.That(title.transform.Find("SafeArea/StartButton").GetComponent<UIButton>().interactable, Is.False);
            var retry = title.transform.Find("SafeArea/RetryButton").GetComponent<UIButton>();
            Assert.That(retry.gameObject.activeSelf, Is.True);
            title.EnterGame();
            yield return null;
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene));

            foreach (var locator in locators)
            {
                Addressables.AddResourceLocator(locator);
            }
            ResourceManager.ExceptionHandler = exceptionHandler;
            retry.Click();
            while (title.IsLoading && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(title.LoadException, Is.Null);
            Assert.That(title.IsLoaded, Is.True);
            Assert.That(TableData.Current.Questions.Count, Is.GreaterThan(0));
            Assert.That(retry.gameObject.activeSelf, Is.False);
            Assert.That(title.transform.Find("SafeArea/StartButton").GetComponent<UIButton>().interactable, Is.True);
        }
        finally
        {
            Addressables.ClearResourceLocators();
            foreach (var locator in locators)
            {
                Addressables.AddResourceLocator(locator);
            }
            ResourceManager.ExceptionHandler = exceptionHandler;
            if (instance != null)
            {
                Object.Destroy(instance);
            }
            Addressables.Release(prefab);
        }
    }

    [UnityTearDown]
    public IEnumerator CleanUp()
    {
        var empty = SceneManager.GetSceneByName("StartupTestCleanup");
        if (!empty.IsValid())
        {
            empty = SceneManager.CreateScene("StartupTestCleanup");
        }
        SceneManager.SetActiveScene(empty);
        for (var i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (scene != empty)
            {
                yield return SceneManager.UnloadSceneAsync(scene);
            }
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

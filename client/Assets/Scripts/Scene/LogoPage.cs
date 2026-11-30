using System.Collections;
using Dakgg.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Dakgg.UI.UIAnimation))]
[ViewLoad("LogoPage")]
public class LogoPage : PageView
{
    public UIAnimation UIAnimation;

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(5f);
        yield return SceneManager.LoadSceneAsync("TitleScene");
    }
}

using System.Collections;
using Dakgg.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[ViewLoad("ConfirmModal")]
public class ConfirmModal : ModalView, IViewResult<bool>, IViewBackButtonListener
{
    [SerializeField]
    private TMP_Text _titleText;
    [SerializeField]
    private TMP_Text _bodyText;
    [SerializeField]
    private UIButton _noButton;
    [SerializeField]
    private UIButton _yesButton;
    [SerializeField]
    private TMP_Text _noLabel;
    [SerializeField]
    private TMP_Text _yesLabel;
    [SerializeField]
    private UIAnimation _openAnimation;
    [SerializeField]
    private AnimationClip _closeClip;

    private bool _isClosing;

    private void Awake()
    {
        _noButton.AddButtonEvent(() => Respond(false));
        _yesButton.AddButtonEvent(() => Respond(true));
    }

    public void Show(string title, string body, bool yesEnabled = true, string noText = "No", string yesText = "Yes")
    {
        _titleText.text = title;
        _bodyText.text = body;
        _noLabel.text = noText;
        _yesLabel.text = yesText;
        _isClosing = false;
        _noButton.interactable = true;
        _yesButton.gameObject.SetActive(true);
        _yesButton.interactable = yesEnabled;
        _openAnimation.ShowAnimation();
    }

    public void ShowNotice(string title, string body)
    {
        Show(title, body, false, "닫기");
        _yesButton.gameObject.SetActive(false);
    }

    public void Respond(bool confirmed)
    {
        if (!_isClosing && CurrentRequestBase != null && !CurrentRequestBase.IsCompleted)
        {
            _isClosing = true;
            _noButton.interactable = false;
            _yesButton.interactable = false;
            StartCoroutine(Close(confirmed));
        }
    }

    public void OnViewBackButton() => Respond(false);

    private IEnumerator Close(bool confirmed)
    {
        yield return _openAnimation.ShowAnimation(_closeClip);
        this.Success(confirmed);
    }
}

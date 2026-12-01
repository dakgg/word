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
    private Button _noButton;
    [SerializeField]
    private Button _yesButton;
    [SerializeField]
    private UIAnimation _openAnimation;
    [SerializeField]
    private AnimationClip _closeClip;

    private bool _isClosing;

    private void Awake()
    {
        _noButton.onClick.AddListener(() => Respond(false));
        _yesButton.onClick.AddListener(() => Respond(true));
    }

    public void Show(string title, string body)
    {
        _titleText.text = title;
        _bodyText.text = body;
        _isClosing = false;
        _noButton.interactable = true;
        _yesButton.interactable = true;
        _openAnimation.ShowAnimation();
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

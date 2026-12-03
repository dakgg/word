using System.Collections;
using Dakgg.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Play options window. Result: true = leave the stage, false = keep playing.</summary>
[ViewLoad("OptionModal")]
public class OptionModal : ModalView, IViewResult<bool>, IViewBackButtonListener
{
    [SerializeField]
    private UIButton _soundButton;
    [SerializeField]
    private TMP_Text _soundValue;
    [SerializeField]
    private Image _soundPill;
    [SerializeField]
    private UIButton _resumeButton;
    [SerializeField]
    private UIButton _leaveButton;
    [SerializeField]
    private UIAnimation _openAnimation;
    [SerializeField]
    private AnimationClip _closeClip;

    private bool _isClosing;

    private void Awake()
    {
        _soundButton.AddButtonEvent(ToggleSound);
        _resumeButton.AddButtonEvent(() => Respond(false));
        _leaveButton.AddButtonEvent(() => Respond(true));
    }

    public void Show()
    {
        _isClosing = false;
        RefreshSound();
        _soundButton.interactable = true;
        _resumeButton.interactable = true;
        _leaveButton.interactable = true;
        _openAnimation.ShowAnimation();
    }

    public void ToggleSound()
    {
        if (_isClosing || GameManager.Instance == null)
        {
            return;
        }

        GameManager.Instance.SetSoundEnabled(!GameManager.Instance.SoundEnabled);
        RefreshSound();
    }

    private void RefreshSound()
    {
        var on = GameManager.Instance == null || GameManager.Instance.SoundEnabled;
        _soundValue.text = on ? "켜짐" : "꺼짐";
        _soundValue.color = on ? Color.white : new Color32(99, 99, 102, 255);
        _soundPill.color = on ? new Color32(37, 99, 235, 255) : new Color32(198, 198, 200, 255);
    }

    public void Respond(bool leave)
    {
        if (!_isClosing && CurrentRequestBase != null && !CurrentRequestBase.IsCompleted)
        {
            _isClosing = true;
            _soundButton.interactable = false;
            _resumeButton.interactable = false;
            _leaveButton.interactable = false;
            StartCoroutine(Close(leave));
        }
    }

    public void OnViewBackButton() => Respond(false);

    private IEnumerator Close(bool leave)
    {
        yield return _openAnimation.ShowAnimation(_closeClip);
        this.Success(leave);
    }
}

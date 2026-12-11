using System.Collections;
using Dakgg.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sound options. The result is true when the player chooses to leave a stage.</summary>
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
    private GameObject _playBody;
    [SerializeField]
    private UIButton _closeButton;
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
        _closeButton.AddButtonEvent(() => Respond(false));
    }

    public void Show() => ShowOptions(true);

    public void ShowForStages() => ShowOptions(false);

    private void ShowOptions(bool isPlaying)
    {
        _isClosing = false;
        RefreshSound();
        _soundButton.interactable = true;
        _playBody.SetActive(isPlaying);
        _resumeButton.gameObject.SetActive(isPlaying);
        _leaveButton.gameObject.SetActive(isPlaying);
        _closeButton.gameObject.SetActive(!isPlaying);
        _resumeButton.interactable = isPlaying;
        _leaveButton.interactable = isPlaying;
        _closeButton.interactable = !isPlaying;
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
            _closeButton.interactable = false;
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

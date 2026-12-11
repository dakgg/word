using System;
using System.Threading;
using System.Threading.Tasks;
using Dakgg.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[ViewLoad("TitlePage")]
public class TitlePage : PageView
{
    private const float LoadingSweepSeconds = 1.15f;

    [SerializeField]
    private TMP_Text _statusText;
    [SerializeField]
    private UIButton _startButton;
    [SerializeField]
    private UIButton _retryButton;
    [SerializeField]
    private RectTransform _loadingTrack;
    [SerializeField]
    private RectTransform _loadingSegment;

    private CancellationTokenSource _loadCancellation;
    private bool _isEnteringGame;
    private float _loadingStartedAt;

    public bool IsLoading
    {
        get;
        private set;
    }
    public bool IsLoaded
    {
        get;
        private set;
    }
    public string Language
    {
        get;
        private set;
    }
    public Exception LoadException
    {
        get;
        private set;
    }

    private void Start()
    {
        _startButton.AddButtonEvent(EnterGame);
        _retryButton.AddButtonEvent(RetryLoad);
        RetryLoad();
    }

    private void Update()
    {
        if (!IsLoading)
        {
            return;
        }

        var anchorMin = _loadingSegment.anchorMin;
        var anchorMax = _loadingSegment.anchorMax;
        var width = anchorMax.x - anchorMin.x;
        var sweep = Mathf.PingPong((Time.unscaledTime - _loadingStartedAt) / LoadingSweepSeconds, 1f);
        anchorMin.x = sweep * (1f - width);
        anchorMax.x = anchorMin.x + width;
        _loadingSegment.anchorMin = anchorMin;
        _loadingSegment.anchorMax = anchorMax;
    }

    public void RetryLoad()
    {
        if (IsLoading || IsLoaded)
        {
            return;
        }

        _loadCancellation?.Dispose();
        _loadCancellation = new CancellationTokenSource();
        _ = LoadTablesAsync(_loadCancellation.Token);
    }

    private async Task LoadTablesAsync(CancellationToken cancellationToken)
    {
        IsLoading = true;
        IsLoaded = false;
        LoadException = null;
        TableData.SetTableData(null);
        _startButton.interactable = false;
        _startButton.gameObject.SetActive(false);
        _retryButton.gameObject.SetActive(false);
        _loadingStartedAt = Time.unscaledTime;
        _loadingTrack.gameObject.SetActive(true);
        _statusText.text = "Loading tables…";
        try
        {
            var result = await TableRuntimeLoader.LoadAsync(Application.systemLanguage, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            TableData.SetTableData(result.Data);
            Language = result.Language;
            IsLoaded = true;
            _statusText.text = "Ready";
            _loadingTrack.gameObject.SetActive(false);
            _startButton.interactable = true;
            _startButton.gameObject.SetActive(true);
        }
        catch (OperationCanceledException)
        {
            // Leaving the title must not publish a late result or touch a destroyed view.
        }
        catch (Exception exception)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                LoadException = exception;
                _statusText.text = "Unable to load tables. Please retry.";
                _loadingTrack.gameObject.SetActive(false);
                _retryButton.gameObject.SetActive(true);
                Debug.LogWarning($"Title table loading failed: {exception}");
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void EnterGame()
    {
        if (!IsLoaded || IsLoading || _isEnteringGame)
        {
            return;
        }

        _isEnteringGame = true;
        _startButton.interactable = false;
        SceneManager.LoadSceneAsync("GameScene");
    }

    private void OnDestroy()
    {
        _loadCancellation?.Cancel();
        _loadCancellation?.Dispose();
    }
}

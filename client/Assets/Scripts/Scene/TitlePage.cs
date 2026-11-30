using System;
using System.Threading;
using System.Threading.Tasks;
using Dakgg.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[ViewLoad("TitlePage")]
public class TitlePage : PageView
{
    [SerializeField]
    private TMP_Text _statusText;
    [SerializeField]
    private Button _startButton;
    [SerializeField]
    private Button _retryButton;

    private CancellationTokenSource _loadCancellation;
    private bool _isEnteringGame;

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
        _startButton.onClick.AddListener(EnterGame);
        _retryButton.onClick.AddListener(RetryLoad);
        RetryLoad();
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
        _retryButton.gameObject.SetActive(false);
        _statusText.text = "Loading tables…";
        try
        {
            var result = await TableRuntimeLoader.LoadAsync(Application.systemLanguage, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            TableData.SetTableData(result.Data);
            Language = result.Language;
            IsLoaded = true;
            _statusText.text = "Ready";
            _startButton.interactable = true;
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

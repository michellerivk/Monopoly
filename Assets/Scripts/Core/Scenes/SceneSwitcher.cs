using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SceneSwitcher : MonoBehaviour
{
    private const string GameplayScene = "Gameplay";

    [Header("Loading screen")]
    [SerializeField] private GameObject loadingScreen;
    [SerializeField] private RectTransform progressFill;
    [SerializeField] private TMP_Text progressLabel;
    [SerializeField, Min(0f)] private float minimumDisplaySeconds = 0.5f;

    internal bool IsLoading { get; private set; }

    // The current scene is about to close.
    internal event Action LoadingStarted;

    private void Awake()
    {
        if (loadingScreen == null)
        {
            throw new InvalidOperationException(
                $"{name} has no loading screen assigned.");
        }

        loadingScreen.SetActive(false);
    }

    public void LoadMainMenu()
    {
        PlayerSetupDataStore.Clear();
        LoadScene("MainMenu");
    }

    public void LoadGameplay()
    {
        LoadScene(GameplayScene);
    }

    internal void LoadCheckpoint(MatchSnapshot snapshot, string notice, Action<string> reportFailure)
    {
        if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
        if (IsLoading) return;

        StartCoroutine(LoadSceneRoutine(GameplayScene, MatchLaunch.Local(snapshot, notice, autosave: true), reportFailure));
    }

    internal void LoadMatch(MatchLaunch launch)
    {
        if (!IsLoading) StartCoroutine(LoadSceneRoutine(GameplayScene, launch));
    }

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            throw new ArgumentException("A scene name is required.", nameof(sceneName));
        }

        if (IsLoading)
        {
            return;
        }

        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName, MatchLaunch launch = null,
        Action<string> reportFailure = null)
    {
        IsLoading = true;
        loadingScreen.SetActive(true);
        SetProgress(0f);

        // Let the loading screen render before starting the expensive work.
        yield return null;

        float startedAt = Time.unscaledTime;
        AsyncOperation operation = StartSceneLoad(sceneName);
        if (operation == null)
        {
            loadingScreen.SetActive(false);
            IsLoading = false;
            reportFailure?.Invoke("The gameplay scene could not be opened.");
            yield break;
        }
        operation.allowSceneActivation = false;
        LoadingStarted?.Invoke();

        while (operation.progress < 0.9f)
        {
            SetProgress(operation.progress / 0.9f);
            yield return null;
        }

        SetProgress(1f);

        while (Time.unscaledTime - startedAt < minimumDisplaySeconds)
        {
            yield return null;
        }

        if (sceneName == GameplayScene) MatchLaunchInput.Stage(launch ?? MatchLaunch.Local(autosave: true));
        operation.allowSceneActivation = true;
    }

    private static AsyncOperation StartSceneLoad(string sceneName)
    {
        try { return SceneManager.LoadSceneAsync(sceneName); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            Debug.LogException(error);
            return null;
        }
    }

    private void SetProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);

        if (progressFill != null)
        {
            Vector2 maximumAnchor = progressFill.anchorMax;
            maximumAnchor.x = progress;
            progressFill.anchorMax = maximumAnchor;
        }

        if (progressLabel != null)
        {
            progressLabel.text = $"{Mathf.RoundToInt(progress * 100f)}%";
        }
    }
}

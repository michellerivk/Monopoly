using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SceneSwitcher : MonoBehaviour
{
    [Header("Loading screen")]
    [SerializeField] private GameObject loadingScreen;
    [SerializeField] private RectTransform progressFill;
    [SerializeField] private TMP_Text progressLabel;
    [SerializeField, Min(0f)] private float minimumDisplaySeconds = 0.5f;

    private bool isLoading;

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
        LoadScene("Gameplay");
    }

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            throw new ArgumentException("A scene name is required.", nameof(sceneName));
        }

        if (isLoading)
        {
            return;
        }

        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        isLoading = true;
        loadingScreen.SetActive(true);
        SetProgress(0f);

        // Let the loading screen render before starting the expensive work.
        yield return null;

        float startedAt = Time.unscaledTime;
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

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

        operation.allowSceneActivation = true;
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

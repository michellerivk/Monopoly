using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class PersistentSceneObject
{
    // Keeps an authored root alive across scene changes, then removes the scene it came from.
    // Fusion identifies a scene it loads by its position in the scene list, so the caller must
    // await this before Fusion is allowed to load anything.
    public static async Task<T> LoadAsync<T>(string sceneName, CancellationToken cancellation = default)
        where T : Component
    {
        cancellation.ThrowIfCancellationRequested();
        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (load == null)
            throw new InvalidOperationException($"The {sceneName} scene is missing from the build settings.");

        Scene scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
        await Awaitable.FromAsyncOperation(load);
        if (!Application.isPlaying) throw new OperationCanceledException();

        T component = FindRoot<T>(scene);
        if (component != null) Object.DontDestroyOnLoad(component.gameObject);
        if (scene.isLoaded && SceneManager.UnloadSceneAsync(scene) is AsyncOperation unload)
            await Awaitable.FromAsyncOperation(unload);

        if (component == null)
            throw new InvalidOperationException($"The {sceneName} scene has no root {typeof(T).Name}.");
        if (!cancellation.IsCancellationRequested) return component;

        Object.Destroy(component.gameObject);
        throw new OperationCanceledException(cancellation);
    }

    private static T FindRoot<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.TryGetComponent(out T component)) return component;
        return null;
    }
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NepalTrek.World.Streaming
{
    /// <summary>
    /// Abstraction over Unity SceneManager (Build Settings) and Unity Addressables
    /// so regions can transition to remote/CDN Addressables without rewriting WorldStreamingController.
    /// </summary>
    public interface ISceneStreamProvider
    {
        bool CanLoad(string sceneKey);
        IEnumerator LoadAdditiveAsync(string sceneKey, int priority, Action<bool, string> onComplete);
        IEnumerator UnloadAsync(string sceneKey, Action<bool> onComplete);
    }

    public class BuildSettingsSceneStreamProvider : ISceneStreamProvider
    {
        public bool CanLoad(string sceneKey)
        {
            return !string.IsNullOrWhiteSpace(sceneKey) && Application.CanStreamedLevelBeLoaded(sceneKey);
        }

        public IEnumerator LoadAdditiveAsync(string sceneKey, int priority, Action<bool, string> onComplete)
        {
            if (!CanLoad(sceneKey))
            {
                onComplete?.Invoke(false, $"Scene '{sceneKey}' is missing from Build Settings.");
                yield break;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneKey, LoadSceneMode.Additive);
            if (op == null)
            {
                onComplete?.Invoke(false, $"Failed to start async load for '{sceneKey}'.");
                yield break;
            }

            op.priority = priority;
            while (!op.isDone) yield return null;
            onComplete?.Invoke(true, null);
        }

        public IEnumerator UnloadAsync(string sceneKey, Action<bool> onComplete)
        {
            Scene s = SceneManager.GetSceneByName(sceneKey);
            if (!s.IsValid() || !s.isLoaded)
            {
                onComplete?.Invoke(true);
                yield break;
            }

            AsyncOperation op = SceneManager.UnloadSceneAsync(s);
            if (op != null)
            {
                while (!op.isDone) yield return null;
            }
            onComplete?.Invoke(true);
        }
    }
}

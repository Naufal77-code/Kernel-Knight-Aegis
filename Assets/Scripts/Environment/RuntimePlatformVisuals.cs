using System;
using KernelKnight.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KernelKnight.Environment
{
    /// <summary>
    /// Keeps floor/platform artwork editable in the Scene view, while hiding
    /// the black placeholder renderers during gameplay. Colliders stay enabled.
    /// </summary>
    internal static class RuntimePlatformVisuals
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            HidePlatformVisuals(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            HidePlatformVisuals(scene);
        }

        private static void HidePlatformVisuals(Scene scene)
        {
            if (!Application.isPlaying || !scene.IsValid() || !scene.isLoaded)
                return;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer != null &&
                        renderer.GetComponentInParent<EnemyBase>() == null &&
                        renderer.GetComponentInParent<CrumblingPlatform>() == null &&
                        renderer.GetComponentInParent<CorruptedSpikeHazard>() == null &&
                        renderer.GetComponentInParent<TimedLaserHazard>() == null &&
                        renderer.GetComponentInParent<ElectricArcAnimator>() == null &&
                        renderer.TryGetComponent<Collider2D>(out _) &&
                        HasPlatformName(renderer.gameObject.name))
                    {
                        renderer.enabled = false;
                    }
                }
            }
        }

        private static bool HasPlatformName(string objectName)
        {
            return objectName.IndexOf("floor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   objectName.IndexOf("plat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   objectName.IndexOf("bridge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   objectName.IndexOf("step", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   objectName.IndexOf("balcony", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   objectName.IndexOf("cliff", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   objectName.IndexOf("deck", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}

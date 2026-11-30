// Фаунария — бутстрап игрового интерфейса при старте сцены.
// Вешается на любой GameObject в стартовой сцене (или добавляется автоматически).
using Faunaria.UI;
using UnityEngine;

namespace Faunaria
{
    public class GameBootstrap : MonoBehaviour
    {
        static bool _booted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _booted = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (_booted) return;
            if (Object.FindAnyObjectByType<GameBootstrap>() != null) return;
            var go = new GameObject("FaunariaBootstrap");
            go.AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            if (_booted) { Destroy(gameObject); return; }
            _booted = true;

            if (GetComponent<SunnyEggScreen>() == null)
                gameObject.AddComponent<SunnyEggScreen>();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            RestoreWindowedDefault();
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        static void RestoreWindowedDefault()
        {
            const string key = "collectorria_windowed_default_v1";
            if (Application.isBatchMode) return;

            try
            {
                if (PlayerPrefs.HasKey(key)) return;
                // Unity can carry the old fullscreen PlayerPrefs into an updated build.
                if (Screen.fullScreenMode != FullScreenMode.Windowed)
                {
                    int height = Mathf.Clamp(Screen.currentResolution.height - 72, 360, 900);
                    int width = Mathf.RoundToInt(height * (480f / 900f));
                    Screen.SetResolution(width, height, FullScreenMode.Windowed);
                }
                PlayerPrefs.SetInt(key, 1);
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException)
            {
                Debug.LogWarning("Window settings could not be recorded. The game can continue.");
            }
        }
#endif
    }
}

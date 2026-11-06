// Фаунария — бутстрап: создаёт GameController, GameUI и EventSystem при старте сцены.
// Вешается на любой GameObject в стартовой сцене (или добавляется автоматически).
using Faunaria.Core;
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
            if (Object.FindFirstObjectByType<GameController>() != null) return;
            var go = new GameObject("FaunariaBootstrap");
            go.AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            if (_booted) { Destroy(gameObject); return; }
            _booted = true;

            if (GameController.Instance == null)
                gameObject.AddComponent<GameController>();
            if (GetComponent<GameUI>() == null)
                gameObject.AddComponent<GameUI>();
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace RunaSpire
{
    public sealed class RunaSpireBootstrap : MonoBehaviour
    {
        private static bool _sceneHookRegistered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (_sceneHookRegistered)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                _sceneHookRegistered = false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (!_sceneHookRegistered)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                _sceneHookRegistered = true;
            }
            EnsureBootstrapExists();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureBootstrapExists();
        }

        private static void EnsureBootstrapExists()
        {
#if UNITY_6000_0_OR_NEWER
            if (FindAnyObjectByType<RunaSpireBootstrap>() != null) return;
#elif UNITY_2023_1_OR_NEWER
            if (FindFirstObjectByType<RunaSpireBootstrap>() != null) return;
#else
            if (FindObjectOfType<RunaSpireBootstrap>() != null) return;
#endif
            new GameObject("RunaSpireBootstrap").AddComponent<RunaSpireBootstrap>();
        }

        private void Awake()
        {
            Time.timeScale = 1f;
            GameEvents.ClearAll();
            CombatPipeline.RegisterRelicHooks();
            ProceduralSfx.EnsureExists();
            GameStateManager.EnsureExists().SetState(GameState.ModalPaused);
            RelicGridSystem.EnsureExists().StarterLoadout();
        }

        private void Start()
        {
            EnsureEventSystem();
            EnsureDirectionalLight();
            EnsureRelicGridUI();

            var playerGo = new GameObject("Player");
            playerGo.transform.position = Vector3.zero;
            playerGo.AddComponent<CharacterController>();
            var player = playerGo.AddComponent<PlayerController>();
            VisualFactory.CreatePlayerVisual(playerGo.transform);

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            var rig = cam.GetComponent<CameraRig>() ?? cam.gameObject.AddComponent<CameraRig>();
            rig.SetTarget(playerGo.transform);
            player.BindCameraRig(rig);

            var hudGo = new GameObject("GameHUD");
            var hud = hudGo.AddComponent<GameHUD>();

            var directorGo = new GameObject("RoomDirector");
            var director = directorGo.AddComponent<RoomDirector>();

            hud.Initialize(player, director);
            director.Initialize(player, hud);

            var menuGo = new GameObject("MainMenuUI");
            var menu = menuGo.AddComponent<MainMenuUI>();
            menu.Initialize(player, director);
        }

        private static void EnsureRelicGridUI()
        {
#if UNITY_6000_0_OR_NEWER
            var existing = FindAnyObjectByType<RelicGridUI>();
#elif UNITY_2023_1_OR_NEWER
            var existing = FindFirstObjectByType<RelicGridUI>();
#else
            var existing = FindObjectOfType<RelicGridUI>();
#endif
            if (existing != null) return;
            var go = new GameObject("RelicGridUI");
            go.AddComponent<RelicGridUI>();
        }

        private static void EnsureEventSystem()
        {
#if UNITY_6000_0_OR_NEWER
            var existing = FindAnyObjectByType<EventSystem>();
#elif UNITY_2023_1_OR_NEWER
            var existing = FindFirstObjectByType<EventSystem>();
#else
            var existing = FindObjectOfType<EventSystem>();
#endif
            GameObject go = existing != null ? existing.gameObject : new GameObject("EventSystem");
            if (existing == null) go.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var legacyModule = go.GetComponent<StandaloneInputModule>();
            if (legacyModule != null) Destroy(legacyModule);
            if (go.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
            {
                go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
#else
            if (go.GetComponent<StandaloneInputModule>() == null)
            {
                go.AddComponent<StandaloneInputModule>();
            }
#endif
        }

        private static void EnsureDirectionalLight()
        {
#if UNITY_6000_0_OR_NEWER
            var lights = FindObjectsByType<Light>();
#elif UNITY_2023_1_OR_NEWER
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
            var lights = FindObjectsOfType<Light>();
#endif
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) return;
            }
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
    }
}

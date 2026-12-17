using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RunaSpire
{
    public enum GameState
    {
        Playing,
        GridPaused,
        ModalPaused,
        Ended
    }

    public static class GameEvents
    {
        public static Action<DamageResult> OnDamageDealt;
        public static Action<IDamageable, DamageResult> OnEntityKilled;
        public static Action<EnemyBase, int> OnEnemyDied;
        public static Action<float, float> OnPlayerHealthChanged;
        public static Action<int> OnCoinsChanged;
        public static Action<WeaponId> OnWeaponSwitched;
        public static Action<int, int> OnDashChargesChanged;
        public static Action<GameState> OnGameStateChanged;
        public static Action OnGridRecalculated;
        public static Action<int, int, string> OnRoomChanged;
        public static Action<int> OnEnemyCountChanged;
        public static Action<string> OnInteractPromptChanged;
        public static Action<float, float, int> OnBossHealthChanged;
        public static Action<bool> OnBossBarVisibleChanged;
        public static Action OnRunVictory;
        public static Action OnRunDefeat;

        public static void ClearAll()
        {
            OnDamageDealt = null;
            OnEntityKilled = null;
            OnEnemyDied = null;
            OnPlayerHealthChanged = null;
            OnCoinsChanged = null;
            OnWeaponSwitched = null;
            OnDashChargesChanged = null;
            OnGameStateChanged = null;
            OnGridRecalculated = null;
            OnRoomChanged = null;
            OnEnemyCountChanged = null;
            OnInteractPromptChanged = null;
            OnBossHealthChanged = null;
            OnBossBarVisibleChanged = null;
            OnRunVictory = null;
            OnRunDefeat = null;
        }
    }

    public sealed class WallMarker : MonoBehaviour
    {
    }

    public sealed class SimplePool<T> where T : Component
    {
        private readonly Queue<T> _pool = new Queue<T>();
        private readonly Func<T> _factory;
        private readonly Transform _parent;

        public SimplePool(Func<T> factory, Transform parent = null, int prewarm = 0)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _parent = parent;
            for (int i = 0; i < prewarm; i++)
            {
                var item = _factory();
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    if (_parent != null) item.transform.SetParent(_parent, false);
                    _pool.Enqueue(item);
                }
            }
        }

        public T Get()
        {
            while (_pool.Count > 0)
            {
                var item = _pool.Dequeue();
                if (item != null)
                {
                    item.gameObject.SetActive(true);
                    return item;
                }
            }
            var created = _factory();
            if (created != null && _parent != null)
            {
                created.transform.SetParent(_parent, false);
            }
            return created;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            if (_parent != null) item.transform.SetParent(_parent, false);
            _pool.Enqueue(item);
        }

        public void Clear()
        {
            while (_pool.Count > 0)
            {
                var item = _pool.Dequeue();
                if (item != null) UnityEngine.Object.Destroy(item.gameObject);
            }
        }
    }

    public sealed class GameStateManager : MonoBehaviour
    {
        public static GameStateManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public float ElapsedTime { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public float TotalDamageDealt { get; private set; }

        private Coroutine _hitstopRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            RunSelection.SkipMenuOnLoad = false;
            RunSelection.EndlessLoop = 1;
        }

        public static GameStateManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("GameStateManager");
            return go.AddComponent<GameStateManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ApplyStateTimeScale();
        }

        private void Start()
        {
            GameEvents.OnDamageDealt += HandleDamageDealt;
            GameEvents.OnEnemyDied += HandleEnemyDied;
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                ElapsedTime += Time.deltaTime;
            }
        }

        private void OnDestroy()
        {
            GameEvents.OnDamageDealt -= HandleDamageDealt;
            GameEvents.OnEnemyDied -= HandleEnemyDied;
            if (Instance == this) Instance = null;
        }

        private void HandleDamageDealt(DamageResult result)
        {
            if (result.AttackerFaction == Faction.Player)
            {
                TotalDamageDealt += result.FinalDamage;
            }
        }

        private void HandleEnemyDied(EnemyBase enemy, int coins)
        {
            EnemiesDefeated++;
        }

        public void SetState(GameState newState)
        {
            if (CurrentState == newState) return;
            if (_hitstopRoutine != null)
            {
                StopCoroutine(_hitstopRoutine);
                _hitstopRoutine = null;
            }
            CurrentState = newState;
            ApplyStateTimeScale();
            GameEvents.OnGameStateChanged?.Invoke(CurrentState);
        }

        public void TriggerHitstop(float duration)
        {
            if (CurrentState != GameState.Playing || duration <= 0f) return;
            if (!gameObject.activeInHierarchy) return;
            if (_hitstopRoutine != null) StopCoroutine(_hitstopRoutine);
            _hitstopRoutine = StartCoroutine(HitstopRoutine(duration));
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            if (CurrentState != GameState.Playing) yield break;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            _hitstopRoutine = null;
            if (CurrentState == GameState.Playing)
            {
                Time.timeScale = 1f;
            }
        }

        private void ApplyStateTimeScale()
        {
            Time.timeScale = CurrentState == GameState.Playing ? 1f : 0f;
        }

        public void ReturnToMainMenu()
        {
            RunSelection.SkipMenuOnLoad = false;
            RestartRun();
        }

        public void RestartRun()
        {
            if (_hitstopRoutine != null)
            {
                StopCoroutine(_hitstopRoutine);
                _hitstopRoutine = null;
            }
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            GameEvents.ClearAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public sealed class ProceduralSfx : MonoBehaviour
    {
        public static ProceduralSfx Instance { get; private set; }

        private const int SampleRate = 22050;
        private const int SfxPoolSize = 4;
        private AudioSource[] _sfxSources;
        private int _sfxCursor;
        private AudioSource _bgmSource;
        private AudioClip _bgmClip;
        private AudioClip _swordSwingClip;
        private AudioClip _swordHeavyClip;
        private AudioClip _staffCastClip;
        private AudioClip _staffHeavyClip;
        private AudioClip _hitClip;
        private AudioClip _critClip;
        private AudioClip _dashClip;
        private AudioClip _explosionClip;
        private AudioClip _uiClickClip;
        private AudioClip _gridSnapClip;
        private AudioClip _bossRoarClip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public static ProceduralSfx EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("ProceduralSfx");
            return go.AddComponent<ProceduralSfx>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            RunSelection.LoadPrefs();
            AudioListener.volume = RunSelection.SfxMuted ? 0f : 1f;

            _sfxSources = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.volume = 1f;
                _sfxSources[i] = src;
            }

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.volume = 0.13f;

            BuildClips();
            _bgmSource.clip = _bgmClip;
            _bgmSource.Play();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static AudioClip LoadKenneySfx(string name) => Resources.Load<AudioClip>($"Kenney/Audio/{name}");

        private void BuildClips()
        {
            _bgmClip = CreateBgmClip();
            _swordSwingClip = LoadKenneySfx("sword_swing") ?? LoadKenneySfx("swing") ?? CreateSweepClip("SfxSwordSwing", 0.12f, 620f, 180f, 0.35f, 0.75f);
            _swordHeavyClip = LoadKenneySfx("sword_heavy") ?? CreateSweepClip("SfxSwordHeavy", 0.18f, 420f, 110f, 0.45f, 0.85f);
            _staffCastClip = LoadKenneySfx("staff_cast") ?? CreateSweepClip("SfxStaffCast", 0.15f, 980f, 380f, 0.15f, 0.75f);
            _staffHeavyClip = LoadKenneySfx("staff_heavy") ?? CreateSweepClip("SfxStaffHeavy", 0.24f, 1180f, 240f, 0.25f, 0.88f);
            _hitClip = LoadKenneySfx("hit") ?? CreateSweepClip("SfxHit", 0.10f, 240f, 70f, 0.35f, 0.8f);
            _critClip = LoadKenneySfx("crit") ?? CreateCritClip();
            _dashClip = LoadKenneySfx("dash") ?? CreateSweepClip("SfxDash", 0.16f, 320f, 920f, 0.5f, 0.7f);
            _explosionClip = LoadKenneySfx("explosion") ?? CreateSweepClip("SfxExplosion", 0.36f, 160f, 38f, 0.75f, 0.9f);
            _uiClickClip = LoadKenneySfx("ui_click") ?? CreateToneClip("SfxUiClick", 0.06f, 700f, 0.6f);
            _gridSnapClip = LoadKenneySfx("grid_snap") ?? CreateGridSnapClip();
            _bossRoarClip = LoadKenneySfx("boss_roar") ?? CreateSweepClip("SfxBossRoar", 0.65f, 130f, 52f, 0.6f, 0.95f);
        }

        public void SetBossMode(bool isBoss)
        {
            if (_bgmSource == null) return;
            _bgmSource.pitch = isBoss ? 1.12f : 1.0f;
            _bgmSource.volume = isBoss ? 0.18f : 0.13f;
        }

        public void PlaySwing() => PlaySwordSwing(false);
        public void PlaySwordSwing(bool heavy = false) => Play(heavy ? _swordHeavyClip : _swordSwingClip, heavy ? 1.0f : 0.9f, true, heavy ? 0.92f : 1.05f);
        public void PlayStaffCast(bool heavy = false) => Play(heavy ? _staffHeavyClip : _staffCastClip, heavy ? 0.96f : 0.86f, true, heavy ? 0.94f : 1.06f);
        public void PlayHit(bool crit) => Play(crit ? _critClip : _hitClip, crit ? 1.0f : 0.9f, true, crit ? 1.04f : 1.0f);
        public void PlayDash() => Play(_dashClip, 0.82f, true, 1.08f);
        public void PlayExplosion() => Play(_explosionClip, 1.0f, true, 0.98f);
        public void PlayUiClick() => Play(_uiClickClip, 0.78f, false, 1.0f);
        public void PlayGridSnap() => Play(_gridSnapClip, 0.86f, false, 1.0f);
        public void PlayBossRoar() => Play(_bossRoarClip, 1.0f, false, 0.95f);

        private void Play(AudioClip clip, float volume, bool varyPitch, float basePitch = 1f)
        {
            if (_sfxSources == null || _sfxSources.Length == 0 || clip == null) return;
            var src = _sfxSources[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % _sfxSources.Length;
            if (src == null) return;
            src.pitch = basePitch * (varyPitch ? UnityEngine.Random.Range(0.95f, 1.06f) : 1f);
            src.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private static AudioClip CreateSweepClip(string name, float duration, float startHz, float endHz, float noiseMix, float gain)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[count];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float env = (1f - t) * (1f - t);
                data[i] = Mathf.Lerp(tone, noise, noiseMix) * env * gain;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateToneClip(string name, float duration, float hz, float gain)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = 1f - t;
                data[i] = Mathf.Sin(2f * Mathf.PI * hz * i / SampleRate) * env * gain;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCritClip()
        {
            float duration = 0.14f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = (1f - t) * (1f - t);
                float s = Mathf.Sin(2f * Mathf.PI * 880f * i / SampleRate) * 0.55f
                        + Mathf.Sin(2f * Mathf.PI * 1320f * i / SampleRate) * 0.45f;
                data[i] = s * env * 0.45f;
            }
            var clip = AudioClip.Create("SfxCrit", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateGridSnapClip()
        {
            float duration = 0.12f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float hz = t < 0.5f ? 520f : 780f;
                float env = 1f - t;
                data[i] = Mathf.Sin(2f * Mathf.PI * hz * i / SampleRate) * env * 0.35f;
            }
            var clip = AudioClip.Create("SfxGridSnap", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBgmClip()
        {
            const float duration = 8.0f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            // Dark D-minor dungeon synth pad + subtle 8th-note arpeggio
            float[] bassRoots = { 73.42f, 73.42f, 58.27f, 65.41f }; // D2, D2, Bb1, C2
            float[] arpNotes = { 293.66f, 349.23f, 440.00f, 523.25f, 440.00f, 349.23f, 329.63f, 440.00f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                int bar = Mathf.Min(3, Mathf.FloorToInt(t / 2.0f));
                float root = bassRoots[bar];
                float pad = Mathf.Sin(2f * Mathf.PI * root * t) * 0.42f
                          + Mathf.Sin(2f * Mathf.PI * (root * 1.5f) * t) * 0.18f
                          + Mathf.Sin(2f * Mathf.PI * (root * 2.0f) * t) * 0.10f;

                float stepPos = t * 4.0f;
                int stepIdx = Mathf.FloorToInt(stepPos) % arpNotes.Length;
                float stepFrac = stepPos - Mathf.Floor(stepPos);
                float arpEnv = Mathf.Exp(-stepFrac * 5.0f);
                float arp = Mathf.Sin(2f * Mathf.PI * arpNotes[stepIdx] * t) * arpEnv * 0.16f;

                // Smooth loop edge fade
                float edge = Mathf.Clamp01(Mathf.Min(t, duration - t) * 20f);
                data[i] = (pad + arp) * 0.45f * edge;
            }
            var clip = AudioClip.Create("BgmSpireLoop", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        public static Vector3 MousePosition
        {
            get
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse == null) return Vector3.zero;
                Vector2 p = mouse.position.ReadValue();
                return new Vector3(p.x, p.y, 0f);
            }
        }

        public static Vector2 GetMoveAxis()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return Vector2.zero;
            float h = 0f;
            float v = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            return new Vector2(h, v);
        }

        public static bool GetKeyDown(KeyCode key)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return false;
            switch (key)
            {
                case KeyCode.E: return kb.eKey.wasPressedThisFrame;
                case KeyCode.Tab: return kb.tabKey.wasPressedThisFrame;
                case KeyCode.Alpha1: return kb.digit1Key.wasPressedThisFrame;
                case KeyCode.Alpha2: return kb.digit2Key.wasPressedThisFrame;
                case KeyCode.Space: return kb.spaceKey.wasPressedThisFrame;
                case KeyCode.LeftShift: return kb.leftShiftKey.wasPressedThisFrame;
                case KeyCode.Escape: return kb.escapeKey.wasPressedThisFrame;
                default: return false;
            }
        }

        public static bool GetMouseButtonDown(int button)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return false;
            if (button == 0) return mouse.leftButton.wasPressedThisFrame;
            if (button == 1) return mouse.rightButton.wasPressedThisFrame;
            return false;
        }

        public static bool GetMouseButton(int button)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return false;
            if (button == 0) return mouse.leftButton.isPressed;
            if (button == 1) return mouse.rightButton.isPressed;
            return false;
        }
#else
        public static Vector3 MousePosition => Input.mousePosition;

        public static Vector2 GetMoveAxis() => new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

        public static bool GetKeyDown(KeyCode key) => Input.GetKeyDown(key);

        public static bool GetMouseButtonDown(int button) => Input.GetMouseButtonDown(button);

        public static bool GetMouseButton(int button) => Input.GetMouseButton(button);
#endif
    }

    public enum DifficultyMode
    {
        Normal,
        Hard,
        Endless
    }

    public static class RunSelection
    {
        private const string PrefMutedKey = "RunaSpire_Muted";
        private const string PrefRunsKey = "RunaSpire_TotalRuns";
        private const string PrefWinsKey = "RunaSpire_TotalWins";
        private const string PrefBestTimeKey = "RunaSpire_BestTime";

        public static CharacterId SelectedCharacter = CharacterId.Vanguard;
        public static WeaponId SelectedWeapon = WeaponId.TwinRuneblades;
        public static DifficultyMode SelectedDifficulty = DifficultyMode.Normal;
        public static int EndlessLoop = 1;
        public static bool SkipMenuOnLoad;
        public static bool SfxMuted;
        private static bool _prefsLoaded;

        public static void LoadPrefs()
        {
            if (_prefsLoaded) return;
            _prefsLoaded = true;
            SfxMuted = PlayerPrefs.GetInt(PrefMutedKey, 0) == 1;
        }

        public static void SetMuted(bool muted)
        {
            SfxMuted = muted;
            AudioListener.volume = muted ? 0f : 1f;
            PlayerPrefs.SetInt(PrefMutedKey, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void RecordRun(bool victory, float elapsedTime)
        {
            int runs = PlayerPrefs.GetInt(PrefRunsKey, 0) + 1;
            int wins = PlayerPrefs.GetInt(PrefWinsKey, 0) + (victory ? 1 : 0);
            PlayerPrefs.SetInt(PrefRunsKey, runs);
            PlayerPrefs.SetInt(PrefWinsKey, wins);
            if (victory && elapsedTime > 0.1f)
            {
                float best = PlayerPrefs.GetFloat(PrefBestTimeKey, 0f);
                if (best <= 0f || elapsedTime < best)
                {
                    PlayerPrefs.SetFloat(PrefBestTimeKey, elapsedTime);
                }
            }
            PlayerPrefs.Save();
        }

        public static string GetRecordSummary()
        {
            int runs = PlayerPrefs.GetInt(PrefRunsKey, 0);
            int wins = PlayerPrefs.GetInt(PrefWinsKey, 0);
            float best = PlayerPrefs.GetFloat(PrefBestTimeKey, 0f);
            if (runs <= 0) return "4 Rooms  •  3 Heroes  •  Boss: Warden of the Spire";
            string bestStr = best > 0f ? $"{Mathf.FloorToInt(best / 60f):00}:{Mathf.FloorToInt(best % 60f):00}" : "--:--";
            return $"Wins: {wins}/{runs}  •  Best Time: {bestStr}";
        }

        public static float GetEnemyHpScale()
        {
            switch (SelectedDifficulty)
            {
                case DifficultyMode.Hard: return 1.45f;
                case DifficultyMode.Endless: return 1f + Mathf.Max(0, EndlessLoop - 1) * 0.35f;
                default: return 1f;
            }
        }

        public static float GetEnemyDamageScale()
        {
            switch (SelectedDifficulty)
            {
                case DifficultyMode.Hard: return 1.35f;
                case DifficultyMode.Endless: return 1f + Mathf.Max(0, EndlessLoop - 1) * 0.25f;
                default: return 1f;
            }
        }

        public static string GetDifficultyTag()
        {
            if (SelectedDifficulty == DifficultyMode.Endless) return $"Endless L{EndlessLoop}";
            return SelectedDifficulty.ToString();
        }
    }
}

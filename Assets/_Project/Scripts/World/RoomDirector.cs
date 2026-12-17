using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunaSpire
{
    public sealed class RoomDirector : MonoBehaviour
    {
        public int CurrentRoom { get; private set; } = 1;
        public const int TotalRooms = 4;
        public int AliveEnemies => _aliveEnemies.Count;

        private PlayerController _player;
        private GameHUD _hud;
        private GameObject _arenaRoot;
        private GameObject _portalGo;
        private Renderer _portalRenderer;
        private GameObject _chestGo;
        private GameObject _shopGo;

        private readonly List<EnemyBase> _aliveEnemies = new List<EnemyBase>();
        private int _currentWave;
        private bool _chestSpawned;
        private bool _chestClaimed;
        private bool _portalActive;
        private float _arenaSize = 20f;

        public void Initialize(PlayerController player, GameHUD hud)
        {
            _player = player;
            _hud = hud;
            LoadRoom(1);
        }

        private void Update()
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }
            if (_player == null) return;

            UpdateInteractions();
        }

        private void UpdateInteractions()
        {
            string prompt = string.Empty;
            Vector3 playerPos = _player.transform.position;

            if (_chestGo != null && _chestGo.activeSelf && Vector3.Distance(playerPos, _chestGo.transform.position) <= 2.6f)
            {
                prompt = "[E] Open Reward Chest";
                if (GameInput.GetKeyDown(KeyCode.E))
                {
                    OpenRewardChest();
                }
            }
            else if (_shopGo != null && _shopGo.activeSelf && Vector3.Distance(playerPos, _shopGo.transform.position) <= 2.8f)
            {
                prompt = "[E] Open Shop";
                if (GameInput.GetKeyDown(KeyCode.E))
                {
                    _hud?.OpenShopModal();
                }
            }
            else if (_portalActive && _portalGo != null && Vector3.Distance(playerPos, _portalGo.transform.position) <= 1.9f)
            {
                AdvanceRoom();
                return;
            }

            GameEvents.OnInteractPromptChanged?.Invoke(prompt);
        }

        public void LoadRoom(int roomIndex)
        {
            CurrentRoom = Mathf.Clamp(roomIndex, 1, TotalRooms);
            CleanupRoom();

            _currentWave = 1;
            _chestSpawned = false;
            _chestClaimed = true;
            _portalActive = false;

            string roomLabel = "Combat";
            if (CurrentRoom == 1) _arenaSize = 20f;
            else if (CurrentRoom == 2) _arenaSize = 22f;
            else if (CurrentRoom == 3) { _arenaSize = 18f; roomLabel = "Shop Sanctuary"; }
            else { _arenaSize = 24f; roomLabel = "Boss Arena"; }

            _arenaRoot = VisualFactory.CreateArenaBox(_arenaSize);
            TeleportPlayerToSouthSpawn(_arenaSize);
            SpawnPortal(_arenaSize);

            if (CurrentRoom == 1)
            {
                _chestClaimed = false;
                SpawnWaveRoom1();
            }
            else if (CurrentRoom == 2)
            {
                _chestClaimed = false;
                SpawnWaveRoom2Wave1();
            }
            else if (CurrentRoom == 3)
            {
                SpawnShopPedestal();
                SetPortalActive(true);
            }
            else
            {
                SpawnBossRoom();
            }

            string diffSuffix = RunSelection.SelectedDifficulty == DifficultyMode.Normal ? string.Empty : $" [{RunSelection.GetDifficultyTag()}]";
            GameEvents.OnRoomChanged?.Invoke(CurrentRoom, TotalRooms, roomLabel + diffSuffix);
            GameEvents.OnEnemyCountChanged?.Invoke(_aliveEnemies.Count);
        }

        private void CleanupRoom()
        {
            for (int i = 0; i < _aliveEnemies.Count; i++)
            {
                if (_aliveEnemies[i] != null) Destroy(_aliveEnemies[i].gameObject);
            }
            _aliveEnemies.Clear();

            if (_arenaRoot != null) Destroy(_arenaRoot);
            if (_portalGo != null) Destroy(_portalGo);
            if (_chestGo != null) Destroy(_chestGo);
            if (_shopGo != null) Destroy(_shopGo);
        }

        private void TeleportPlayerToSouthSpawn(float size)
        {
            if (_player == null) return;
            var cc = _player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _player.transform.position = new Vector3(0f, 0f, -size * 0.5f + 2.5f);
            if (cc != null) cc.enabled = true;
        }

        private void SpawnPortal(float size)
        {
            _portalGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _portalGo.name = "RoomPortal";
            Destroy(_portalGo.GetComponent<Collider>());
            _portalGo.transform.position = new Vector3(0f, 0.08f, size * 0.5f - 2.2f);
            _portalGo.transform.localScale = new Vector3(2.2f, 0.08f, 2.2f);
            _portalRenderer = _portalGo.GetComponent<Renderer>();
            SetPortalActive(false);
        }

        private void SetPortalActive(bool active)
        {
            _portalActive = active;
            if (_portalRenderer == null) return;
            Color c = active ? new Color(0.2f, 0.95f, 1f) : new Color(0.25f, 0.28f, 0.35f);
            _portalRenderer.sharedMaterial = VisualFactory.CreateMaterial(c, active ? 2.4f : 0f);
        }

        private void SpawnWaveRoom1()
        {
            SpawnEnemy<EnemyRusher>(new Vector3(-4f, 0f, 3f));
            SpawnEnemy<EnemyRusher>(new Vector3(0f, 0f, 4.5f));
            SpawnEnemy<EnemyRusher>(new Vector3(4f, 0f, 3f));
            SpawnEnemy<EnemyArcher>(new Vector3(-5.5f, 0f, 6f));
            SpawnEnemy<EnemyArcher>(new Vector3(5.5f, 0f, 6f));
        }

        private void SpawnWaveRoom2Wave1()
        {
            SpawnEnemy<EnemyRusher>(new Vector3(-4.5f, 0f, 3.5f));
            SpawnEnemy<EnemyRusher>(new Vector3(0f, 0f, 5f));
            SpawnEnemy<EnemyRusher>(new Vector3(4.5f, 0f, 3.5f));
            SpawnEnemy<EnemyArcher>(new Vector3(-6f, 0f, 7f));
            SpawnEnemy<EnemyArcher>(new Vector3(6f, 0f, 7f));
        }

        private void SpawnWaveRoom2Wave2()
        {
            SpawnEnemy<EnemyRusher>(new Vector3(-5f, 0f, 4f));
            SpawnEnemy<EnemyRusher>(new Vector3(5f, 0f, 4f));
            SpawnEnemy<EnemyArcher>(new Vector3(-6.5f, 0f, 7.5f));
            SpawnEnemy<EnemyArcher>(new Vector3(6.5f, 0f, 7.5f));
            SpawnEnemy<EnemyGolem>(new Vector3(0f, 0f, 6.5f));
        }

        private void SpawnBossRoom()
        {
            SpawnEnemy<BossWarden>(new Vector3(0f, 0f, 5f));
            GameEvents.OnBossBarVisibleChanged?.Invoke(true);
            ProceduralSfx.Instance?.PlayBossRoar();
        }

        private T SpawnEnemy<T>(Vector3 pos, float hpScale = 1f) where T : EnemyBase
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.position = pos;
            var enemy = go.AddComponent<T>();
            enemy.Initialize(_player != null ? _player.transform : null, hpScale * RunSelection.GetEnemyHpScale());
            enemy.OnDiedEvent += HandleEnemyDied;
            _aliveEnemies.Add(enemy);
            return enemy;
        }

        private void HandleEnemyDied(EnemyBase enemy)
        {
            _aliveEnemies.Remove(enemy);
            GameEvents.OnEnemyCountChanged?.Invoke(_aliveEnemies.Count);

            if (_aliveEnemies.Count > 0) return;

            if (CurrentRoom == 2 && _currentWave == 1)
            {
                _currentWave = 2;
                SpawnWaveRoom2Wave2();
                GameEvents.OnEnemyCountChanged?.Invoke(_aliveEnemies.Count);
                return;
            }

            if ((CurrentRoom == 1 || CurrentRoom == 2) && !_chestSpawned)
            {
                SpawnRewardChest();
            }
            else if (CurrentRoom == 4)
            {
                SetPortalActive(true);
                string msg = RunSelection.SelectedDifficulty == DifficultyMode.Endless
                    ? $"LOOP {RunSelection.EndlessLoop} CLEARED! ENTER PORTAL"
                    : "SPIRE CLEARED!";
                VisualFactory.SpawnFloatingText(_player.transform.position + Vector3.up * 1.8f, msg, new Color(0.35f, 1f, 0.65f));
            }
        }

        private void SpawnRewardChest()
        {
            _chestSpawned = true;
            _chestGo = VisualFactory.CreateRewardChestVisual(Vector3.zero);
        }

        private void OpenRewardChest()
        {
            if (_chestGo != null) Destroy(_chestGo);
            _hud?.OpenRewardModal(() =>
            {
                _chestClaimed = true;
                TryUnlockPortal();
            });
        }

        private void SpawnShopPedestal()
        {
            _shopGo = VisualFactory.CreateShopPedestalVisual(Vector3.zero);
        }

        private void TryUnlockPortal()
        {
            if (_aliveEnemies.Count == 0 && _chestClaimed)
            {
                SetPortalActive(true);
            }
        }

        private void AdvanceRoom()
        {
            if (CurrentRoom < TotalRooms)
            {
                LoadRoom(CurrentRoom + 1);
            }
            else if (RunSelection.SelectedDifficulty == DifficultyMode.Endless)
            {
                RunSelection.EndlessLoop++;
                if (_player != null) _player.Heal(_player.MaxHp * 0.35f);
                LoadRoom(1);
            }
            else
            {
                GameStateManager.Instance?.RestartRun();
            }
        }
    }
}

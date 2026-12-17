using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunaSpire
{
    public sealed class GameHUD : MonoBehaviour
    {
        private PlayerController _player;
        private RoomDirector _roomDirector;

        // HUD elements
        private Image _hpFill;
        private Text _hpText;
        private readonly Image[] _dashPips = new Image[2];
        private Text _coinsText;
        private Text _roomText;
        private Text _enemiesText;
        private Text _weaponText;
        private Image _skillCdFill;
        private Text _promptText;

        // Boss Bar
        private GameObject _bossBarGo;
        private Image _bossHpFill;
        private Text _bossTitleText;
        private Text _bossHpText;

        // Modals
        private GameObject _rewardModalGo;
        private readonly Button[] _rewardButtons = new Button[3];
        private readonly Text[] _rewardLabels = new Text[3];
        private readonly Image[] _rewardIcons = new Image[3];
        private Action _onRewardClaimed;

        private GameObject _shopModalGo;
        private readonly Button[] _shopItemButtons = new Button[3];
        private readonly Text[] _shopItemLabels = new Text[3];
        private readonly Image[] _shopItemIcons = new Image[3];
        private Button _healButton;
        private Text _healLabel;
        private Text _shopCoinsText;

        private GameObject _summaryModalGo;
        private Text _summaryTitleText;
        private Text _summaryBodyText;
        private GameObject _pauseModalGo;
        private Text _pauseBuildText;

        private readonly string[] _shopItemIds = new string[3];
        private readonly int[] _shopItemCosts = new int[3];
        private readonly bool[] _shopItemBought = new bool[3];

        public void Initialize(PlayerController player, RoomDirector roomDirector)
        {
            _player = player;
            _roomDirector = roomDirector;
            BuildCanvas();
            SubscribeEvents();
            RefreshAllInitial();
        }

        private void OnDestroy()
        {
            GameEvents.OnPlayerHealthChanged -= HandleHpChanged;
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            GameEvents.OnDashChargesChanged -= HandleDashChanged;
            GameEvents.OnWeaponSwitched -= HandleWeaponSwitched;
            GameEvents.OnRoomChanged -= HandleRoomChanged;
            GameEvents.OnEnemyCountChanged -= HandleEnemyCountChanged;
            GameEvents.OnInteractPromptChanged -= HandlePromptChanged;
            GameEvents.OnBossBarVisibleChanged -= HandleBossBarVisible;
            GameEvents.OnBossHealthChanged -= HandleBossHealthChanged;
            GameEvents.OnRunVictory -= HandleRunVictory;
            GameEvents.OnRunDefeat -= HandleRunDefeat;
        }

        private void SubscribeEvents()
        {
            GameEvents.OnPlayerHealthChanged += HandleHpChanged;
            GameEvents.OnCoinsChanged += HandleCoinsChanged;
            GameEvents.OnDashChargesChanged += HandleDashChanged;
            GameEvents.OnWeaponSwitched += HandleWeaponSwitched;
            GameEvents.OnRoomChanged += HandleRoomChanged;
            GameEvents.OnEnemyCountChanged += HandleEnemyCountChanged;
            GameEvents.OnInteractPromptChanged += HandlePromptChanged;
            GameEvents.OnBossBarVisibleChanged += HandleBossBarVisible;
            GameEvents.OnBossHealthChanged += HandleBossHealthChanged;
            GameEvents.OnRunVictory += HandleRunVictory;
            GameEvents.OnRunDefeat += HandleRunDefeat;
        }

        private void RefreshAllInitial()
        {
            if (_player == null) return;
            HandleHpChanged(_player.CurrentHp, _player.MaxHp);
            HandleCoinsChanged(_player.Coins);
            HandleDashChanged(_player.DashCharges, _player.MaxDashCharges);
            HandleWeaponSwitched(_player.CurrentWeapon);
        }

        private void Update()
        {
            if (GameInput.GetKeyDown(KeyCode.Escape))
            {
                TogglePauseMenu();
            }

            if (_player != null && _skillCdFill != null)
            {
                float dur = Mathf.Max(0.01f, _player.SkillCooldownDuration);
                float rem = Mathf.Clamp(_player.SkillCooldownRemaining, 0f, dur);
                _skillCdFill.fillAmount = 1f - (rem / dur);
            }
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("GameHUDCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildTopLeft(canvasGo.transform);
            BuildTopRight(canvasGo.transform);
            BuildTopCenterBossBar(canvasGo.transform);
            BuildBottomCenter(canvasGo.transform);
            BuildRewardModal(canvasGo.transform);
            BuildShopModal(canvasGo.transform);
            BuildRunSummaryModal(canvasGo.transform);
            BuildPauseModal(canvasGo.transform);
        }

        private void BuildTopCenterBossBar(Transform parent)
        {
            var panel = CreatePanel("BossBar", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(460f, 54f));
            _bossBarGo = panel.gameObject;

            _bossTitleText = CreateText("BossTitle", panel.transform, "WARDEN OF THE SPIRE  [PHASE I]", 13, FontStyle.Bold, new Color(1f, 0.82f, 0.35f), TextAnchor.MiddleCenter);
            SetRect(_bossTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -12f), new Vector2(-16f, 20f));
            TryAddIcon("BossSkullIcon", panel.transform, "skull", new Vector2(0f, 1f), new Vector2(18f, -15f), 18f, new Color(1f, 0.45f, 0.45f));

            var hpBg = CreateImage("BossHpBg", panel.transform, new Color(0.16f, 0.06f, 0.08f, 1f));
            SetRect(hpBg.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 16f), new Vector2(-24f, 18f));

            _bossHpFill = CreateImage("BossHpFill", hpBg.transform, new Color(0.88f, 0.18f, 0.28f, 1f));
            _bossHpFill.type = Image.Type.Filled;
            _bossHpFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(_bossHpFill.rectTransform);

            _bossHpText = CreateText("BossHpText", hpBg.transform, "500 / 500", 11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(_bossHpText.rectTransform);

            _bossBarGo.SetActive(false);
        }

        private void BuildTopLeft(Transform parent)
        {
            var panel = CreatePanel("TopLeft", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(260f, 92f));

            var hpBg = CreateImage("HpBg", panel.transform, new Color(0.18f, 0.08f, 0.08f, 1f));
            SetRect(hpBg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -12f), new Vector2(-20f, 22f));

            _hpFill = CreateImage("HpFill", hpBg.transform, new Color(0.9f, 0.22f, 0.25f, 1f));
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(_hpFill.rectTransform);

            _hpText = CreateText("HpText", hpBg.transform, "100 / 100", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(_hpText.rectTransform);
            TryAddIcon("HpIcon", hpBg.transform, "heart", new Vector2(0f, 0.5f), new Vector2(12f, 0f), 16f, new Color(1f, 0.9f, 0.92f));

            for (int i = 0; i < 2; i++)
            {
                var pip = CreateImage($"DashPip_{i}", panel.transform, new Color(0.25f, 0.9f, 1f, 1f));
                pip.rectTransform.anchorMin = new Vector2(0f, 0f);
                pip.rectTransform.anchorMax = new Vector2(0f, 0f);
                pip.rectTransform.pivot = new Vector2(0f, 0f);
                pip.rectTransform.anchoredPosition = new Vector2(12f + i * 36f, 14f);
                pip.rectTransform.sizeDelta = new Vector2(28f, 14f);
                _dashPips[i] = pip;
            }

            TryAddIcon("CoinIcon", panel.transform, "diamond", new Vector2(0.45f, 0f), new Vector2(6f, 21f), 16f, new Color(1f, 0.85f, 0.25f));
            _coinsText = CreateText("CoinsText", panel.transform, "Coins: 25", 15, FontStyle.Bold, new Color(1f, 0.85f, 0.25f), TextAnchor.LowerRight);
            _coinsText.rectTransform.anchorMin = new Vector2(0.4f, 0f);
            _coinsText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _coinsText.rectTransform.offsetMin = Vector2.zero;
            _coinsText.rectTransform.offsetMax = new Vector2(-12f, -10f);
        }

        private void BuildTopRight(Transform parent)
        {
            var panel = CreatePanel("TopRight", parent, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(280f, 84f));

            _roomText = CreateText("RoomText", panel.transform, "Room 1 / 4 - Combat", 15, FontStyle.Bold, Color.white, TextAnchor.UpperRight);
            SetRect(_roomText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -10f), new Vector2(-20f, 24f));

            _enemiesText = CreateText("EnemiesText", panel.transform, "Enemies: 0", 14, FontStyle.Normal, new Color(1f, 0.55f, 0.45f), TextAnchor.MiddleRight);
            SetRect(_enemiesText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -4f), new Vector2(-20f, 22f));

            var hint = CreateText("GridHint", panel.transform, "[Tab] Relic Grid", 12, FontStyle.Bold, new Color(0.55f, 0.9f, 1f), TextAnchor.LowerRight);
            SetRect(hint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(-20f, 20f));

            var menuBtnImg = CreatePanel("PauseMenuBtn", parent, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -110f), new Vector2(126f, 30f));
            menuBtnImg.color = new Color(0.16f, 0.2f, 0.28f, 0.92f);
            var menuBtn = menuBtnImg.gameObject.AddComponent<Button>();
            menuBtn.targetGraphic = menuBtnImg;
            menuBtn.onClick.AddListener(TogglePauseMenu);
            var menuBtnTxt = CreateText("Label", menuBtnImg.transform, "  [ESC] MENU", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(menuBtnTxt.rectTransform);
            TryAddIcon("PauseIcon", menuBtnImg.transform, "pause", new Vector2(0f, 0.5f), new Vector2(14f, 0f), 14f, Color.white);
        }

        private void BuildBottomCenter(Transform parent)
        {
            _promptText = CreateText("PromptText", parent, "", 18, FontStyle.Bold, new Color(1f, 0.92f, 0.35f), TextAnchor.MiddleCenter);
            _promptText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            _promptText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            _promptText.rectTransform.anchoredPosition = new Vector2(0f, 108f);
            _promptText.rectTransform.sizeDelta = new Vector2(420f, 32f);
            _promptText.gameObject.AddComponent<Outline>().effectColor = Color.black;

            var panel = CreatePanel("BottomCenter", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(320f, 64f));

            _weaponText = CreateText("WeaponText", panel.transform, "[1] Twin Runeblades", 15, FontStyle.Bold, new Color(0.45f, 0.92f, 1f), TextAnchor.MiddleCenter);
            SetRect(_weaponText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(-16f, 24f));
            TryAddIcon("WeaponIcon", panel.transform, "sword", new Vector2(0f, 1f), new Vector2(18f, -20f), 18f, new Color(0.55f, 0.92f, 1f));

            var cdBg = CreateImage("SkillCdBg", panel.transform, new Color(0.15f, 0.18f, 0.25f, 1f));
            SetRect(cdBg.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 12f), new Vector2(-24f, 16f));

            _skillCdFill = CreateImage("SkillCdFill", cdBg.transform, new Color(0.75f, 0.45f, 1f, 1f));
            _skillCdFill.type = Image.Type.Filled;
            _skillCdFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(_skillCdFill.rectTransform);

            var cdLabel = CreateText("CdLabel", cdBg.transform, "RMB SKILL", 10, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(cdLabel.rectTransform);
            TryAddPromptIcon("RmbIcon", cdBg.transform, "Prompts/mouse_right", new Vector2(0f, 0.5f), new Vector2(10f, 0f), 16f);
        }

        private void BuildRewardModal(Transform parent)
        {
            _rewardModalGo = CreateModalOverlay("RewardModal", parent, "  CHOOSE A RELIC", out var box);
            TryAddIcon("RewardHdrIcon", box.transform, "crown", new Vector2(0f, 1f), new Vector2(20f, -24f), 22f, new Color(1f, 0.88f, 0.35f));
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btnImg = CreateImage($"RewardBtn_{i}", box.transform, new Color(0.26f, 0.34f, 0.48f, 0.96f));
                VisualFactory.ApplyKenneyUiSprite(btnImg, "UI/panelInset_blue", 14f);
                var rt = btnImg.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((i - 1) * 210f, -12f);
                rt.sizeDelta = new Vector2(190f, 220f);

                var btn = btnImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                btn.onClick.AddListener(() => OnRewardPicked(idx));
                _rewardButtons[i] = btn;

                _rewardIcons[i] = CreateCardIcon($"RewardIcon_{i}", btnImg.transform, -34f, 44f);

                var txt = CreateText("Label", btnImg.transform, "", 13, FontStyle.Normal, Color.white, TextAnchor.UpperCenter);
                txt.supportRichText = true;
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = Vector2.one;
                txt.rectTransform.offsetMin = new Vector2(10f, 10f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -64f);
                _rewardLabels[i] = txt;
            }
            _rewardModalGo.SetActive(false);
        }

        private void BuildShopModal(Transform parent)
        {
            _shopModalGo = CreateModalOverlay("ShopModal", parent, "  SANCTUARY SHOP", out var box);
            TryAddIcon("ShopHdrIcon", box.transform, "diamond", new Vector2(0f, 1f), new Vector2(20f, -24f), 20f, new Color(0.45f, 0.92f, 1f));

            _shopCoinsText = CreateText("ShopCoins", box.transform, "Coins: 0", 16, FontStyle.Bold, new Color(1f, 0.85f, 0.25f), TextAnchor.MiddleRight);
            SetRect(_shopCoinsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -24f), new Vector2(-36f, 28f));
            TryAddIcon("ShopCoinIcon", box.transform, "diamond", new Vector2(1f, 1f), new Vector2(-115f, -24f), 18f, new Color(1f, 0.85f, 0.25f));

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btnImg = CreateImage($"ShopItem_{i}", box.transform, new Color(0.26f, 0.34f, 0.48f, 0.96f));
                VisualFactory.ApplyKenneyUiSprite(btnImg, "UI/panelInset_blue", 14f);
                var rt = btnImg.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((i - 1) * 210f, 12f);
                rt.sizeDelta = new Vector2(190f, 190f);

                var btn = btnImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                btn.onClick.AddListener(() => OnShopItemClicked(idx));
                _shopItemButtons[i] = btn;

                _shopItemIcons[i] = CreateCardIcon($"ShopIcon_{i}", btnImg.transform, -28f, 38f);

                var txt = CreateText("Label", btnImg.transform, "", 13, FontStyle.Normal, Color.white, TextAnchor.UpperCenter);
                txt.supportRichText = true;
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = Vector2.one;
                txt.rectTransform.offsetMin = new Vector2(10f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -54f);
                _shopItemLabels[i] = txt;
            }

            var healImg = CreateImage("HealBtn", box.transform, new Color(0.24f, 0.58f, 0.38f, 1f));
            VisualFactory.ApplyKenneyUiSprite(healImg, "UI/buttonLong_grey", 12f);
            SetRect(healImg.rectTransform, new Vector2(0.32f, 0f), new Vector2(0.32f, 0f), new Vector2(0f, 34f), new Vector2(228f, 44f));
            _healButton = healImg.gameObject.AddComponent<Button>();
            _healButton.targetGraphic = healImg;
            _healButton.onClick.AddListener(OnShopHealClicked);
            TryAddIcon("HealIcon", healImg.transform, "heart", new Vector2(0f, 0.5f), new Vector2(20f, 0f), 18f, new Color(1f, 0.9f, 0.92f));
            _healLabel = CreateText("HealLabel", healImg.transform, "   Heal +40 HP (20g)", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(_healLabel.rectTransform);

            var closeImg = CreateImage("CloseBtn", box.transform, new Color(0.58f, 0.26f, 0.3f, 1f));
            VisualFactory.ApplyKenneyUiSprite(closeImg, "UI/buttonLong_grey", 12f);
            SetRect(closeImg.rectTransform, new Vector2(0.72f, 0f), new Vector2(0.72f, 0f), new Vector2(0f, 34f), new Vector2(160f, 44f));
            var closeBtn = closeImg.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            closeBtn.onClick.AddListener(CloseShopModal);
            var closeTxt = CreateText("CloseLabel", closeImg.transform, "Close", 15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(closeTxt.rectTransform);

            _shopModalGo.SetActive(false);
        }

        private void BuildRunSummaryModal(Transform parent)
        {
            _summaryModalGo = CreateModalOverlay("RunSummaryModal", parent, "RUN SUMMARY", out var box);
            var boxRt = box.GetComponent<RectTransform>();
            boxRt.sizeDelta = new Vector2(460f, 320f);

            _summaryTitleText = CreateText("SummaryTitle", box.transform, "VICTORY", 28, FontStyle.Bold, new Color(0.35f, 1f, 0.65f), TextAnchor.MiddleCenter);
            SetRect(_summaryTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -66f), new Vector2(-32f, 40f));

            _summaryBodyText = CreateText("SummaryBody", box.transform, "", 16, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            _summaryBodyText.supportRichText = true;
            SetRect(_summaryBodyText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -8f), new Vector2(-40f, 120f));

            var playAgainImg = CreateImage("PlayAgainBtn", box.transform, new Color(0.18f, 0.45f, 0.32f, 1f));
            SetRect(playAgainImg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-100f, 38f), new Vector2(180f, 44f));
            var btn = playAgainImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = playAgainImg;
            btn.onClick.AddListener(() =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                RunSelection.SkipMenuOnLoad = true;
                GameStateManager.Instance?.RestartRun();
            });
            var btnTxt = CreateText("PlayAgainLabel", playAgainImg.transform, "Play Again", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(btnTxt.rectTransform);

            var menuImg = CreateImage("MainMenuBtn", box.transform, new Color(0.24f, 0.28f, 0.38f, 1f));
            SetRect(menuImg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(100f, 38f), new Vector2(180f, 44f));
            var menuBtn = menuImg.gameObject.AddComponent<Button>();
            menuBtn.targetGraphic = menuImg;
            menuBtn.onClick.AddListener(() =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                GameStateManager.Instance?.ReturnToMainMenu();
            });
            var menuTxt = CreateText("MainMenuLabel", menuImg.transform, "Main Menu", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(menuTxt.rectTransform);

            _summaryModalGo.SetActive(false);
        }

        public void OpenRewardModal(Action onClaimed)
        {
            _onRewardClaimed = onClaimed;
            var picks = PickRandomUniqueItemIds(3);
            for (int i = 0; i < 3; i++)
            {
                _rewardButtons[i].name = picks[i];
                _rewardLabels[i].text = FormatItemCard(picks[i], -1);
                ApplyItemIcon(_rewardIcons[i], picks[i], false);
            }
            _rewardModalGo.SetActive(true);
            GameStateManager.Instance?.SetState(GameState.ModalPaused);
        }

        private void OnRewardPicked(int index)
        {
            ProceduralSfx.Instance?.PlayUiClick();
            string itemId = _rewardButtons[index].name;
            RelicGridSystem.Instance?.AddItemToTrayOrGrid(itemId);
            _rewardModalGo.SetActive(false);
            GameStateManager.Instance?.SetState(GameState.Playing);
            _onRewardClaimed?.Invoke();
            _onRewardClaimed = null;
        }

        public void OpenShopModal()
        {
            var picks = PickRandomUniqueItemIds(3);
            for (int i = 0; i < 3; i++)
            {
                _shopItemIds[i] = picks[i];
                _shopItemCosts[i] = UnityEngine.Random.Range(20, 31);
                _shopItemBought[i] = false;
            }
            RefreshShopModal();
            _shopModalGo.SetActive(true);
            GameStateManager.Instance?.SetState(GameState.ModalPaused);
        }

        private void RefreshShopModal()
        {
            int coins = _player != null ? _player.Coins : 0;
            _shopCoinsText.text = $"Coins: {coins}";
            for (int i = 0; i < 3; i++)
            {
                bool canBuy = !_shopItemBought[i] && coins >= _shopItemCosts[i];
                _shopItemButtons[i].interactable = canBuy;
                _shopItemLabels[i].text = _shopItemBought[i]
                    ? "<b>SOLD</b>"
                    : FormatItemCard(_shopItemIds[i], _shopItemCosts[i]);
                ApplyItemIcon(_shopItemIcons[i], _shopItemIds[i], _shopItemBought[i]);
            }
            _healButton.interactable = _player != null && coins >= 20 && _player.CurrentHp < _player.MaxHp;
        }

        private void OnShopItemClicked(int index)
        {
            if (_player == null || _shopItemBought[index]) return;
            int cost = _shopItemCosts[index];
            if (_player.Coins < cost) return;
            if (RelicGridSystem.Instance != null && RelicGridSystem.Instance.AddItemToTrayOrGrid(_shopItemIds[index]))
            {
                ProceduralSfx.Instance?.PlayUiClick();
                _player.SpendCoins(cost);
                _shopItemBought[index] = true;
                RefreshShopModal();
            }
        }

        private void OnShopHealClicked()
        {
            if (_player == null || _player.CurrentHp >= _player.MaxHp) return;
            if (_player.SpendCoins(20))
            {
                ProceduralSfx.Instance?.PlayUiClick();
                _player.Heal(40f);
                RefreshShopModal();
            }
        }

        private void CloseShopModal()
        {
            ProceduralSfx.Instance?.PlayUiClick();
            _shopModalGo.SetActive(false);
            GameStateManager.Instance?.SetState(GameState.Playing);
        }

        private static List<string> PickRandomUniqueItemIds(int count)
        {
            var pool = new List<string> { "ember", "frost", "volt", "fang", "tempo", "prism", "north", "cross", "diag" };
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            return pool.GetRange(0, Mathf.Min(count, pool.Count));
        }

        private static string FormatItemCard(string itemId, int cost)
        {
            string costLine = cost >= 0 ? $"\n\n<color=#FFD966>Cost: {cost}g</color>" : "";
            if (RelicGridSystem.TryParseTabletId(itemId, out var tId))
            {
                var t = GameCatalog.GetTablet(tId);
                return $"<b><color=#FFD966>{t.Name}</color></b>\n[Tablet]\n\n{t.Description}{costLine}";
            }
            var a = GameCatalog.GetArtifact(itemId);
            if (a != null)
            {
                return $"<b><color=#66EEFF>{a.Name}</color></b>\n[{a.TriggerType}]\n\n{a.Description}{costLine}";
            }
            return itemId;
        }

        private void HandleHpChanged(float cur, float max)
        {
            if (_hpFill != null) _hpFill.fillAmount = Mathf.Clamp01(cur / Mathf.Max(1f, max));
            if (_hpText != null) _hpText.text = $"{Mathf.CeilToInt(cur)} / {Mathf.CeilToInt(max)}";
        }

        private void HandleCoinsChanged(int coins)
        {
            if (_coinsText != null) _coinsText.text = $"Coins: {coins}";
        }

        private void HandleDashChanged(int charges, int max)
        {
            for (int i = 0; i < _dashPips.Length; i++)
            {
                if (_dashPips[i] != null)
                {
                    _dashPips[i].color = i < charges ? new Color(0.25f, 0.9f, 1f, 1f) : new Color(0.2f, 0.25f, 0.3f, 0.6f);
                }
            }
        }

        private void HandleWeaponSwitched(WeaponId id)
        {
            if (_weaponText == null) return;
            _weaponText.text = id == WeaponId.TwinRuneblades ? "[1] Twin Runeblades" : "[2] Astral Staff";
        }

        private void HandleRoomChanged(int room, int total, string label)
        {
            if (_roomText != null) _roomText.text = $"Room {room} / {total} - {label}";
        }

        private void HandleEnemyCountChanged(int count)
        {
            if (_enemiesText != null) _enemiesText.text = $"Enemies: {count}";
        }

        private void HandlePromptChanged(string prompt)
        {
            if (_promptText != null) _promptText.text = prompt ?? string.Empty;
        }

        private void HandleBossBarVisible(bool visible)
        {
            if (_bossBarGo != null) _bossBarGo.SetActive(visible);
            ProceduralSfx.Instance?.SetBossMode(visible);
        }

        private void HandleBossHealthChanged(float cur, float max, int phase)
        {
            if (_bossHpFill != null) _bossHpFill.fillAmount = Mathf.Clamp01(cur / Mathf.Max(1f, max));
            if (_bossHpText != null) _bossHpText.text = $"{Mathf.CeilToInt(cur)} / {Mathf.CeilToInt(max)}";
            if (_bossTitleText != null)
            {
                string phaseLabel = phase >= 2 ? "PHASE II" : "PHASE I";
                _bossTitleText.text = $"WARDEN OF THE SPIRE  [{phaseLabel}]";
            }
        }

        private void HandleRunVictory() => ShowRunSummary(true);
        private void HandleRunDefeat() => ShowRunSummary(false);

        private void ShowRunSummary(bool victory)
        {
            if (_summaryModalGo == null) return;
            _rewardModalGo?.SetActive(false);
            _shopModalGo?.SetActive(false);
            _pauseModalGo?.SetActive(false);
            _bossBarGo?.SetActive(false);

            _summaryTitleText.text = victory ? "VICTORY" : "DEFEAT";
            _summaryTitleText.color = victory ? new Color(0.35f, 1f, 0.65f) : new Color(1f, 0.3f, 0.3f);

            var gsm = GameStateManager.Instance;
            float elapsed = gsm != null ? gsm.ElapsedTime : 0f;
            RunSelection.RecordRun(victory, elapsed);
            int mins = Mathf.FloorToInt(elapsed / 60f);
            int secs = Mathf.FloorToInt(elapsed % 60f);
            int kills = gsm != null ? gsm.EnemiesDefeated : 0;
            int dmg = gsm != null ? Mathf.RoundToInt(gsm.TotalDamageDealt) : 0;

            _summaryBodyText.text =
                $"Run Time: <b>{mins:00}:{secs:00}</b>\n" +
                $"Enemies Defeated: <b>{kills}</b>\n" +
                $"Total Damage Dealt: <b>{dmg}</b>\n" +
                $"<size=13>{RunSelection.GetRecordSummary()}</size>";

            _summaryModalGo.SetActive(true);
        }

        private void BuildPauseModal(Transform parent)
        {
            _pauseModalGo = CreateModalOverlay("PauseModal", parent, "PAUSED", out var box);
            box.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 330f);

            CreatePauseButton("ResumeBtn", box.transform, "Resume", new Vector2(-165f, 44f), new Color(0.18f, 0.45f, 0.32f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                SetPauseOpen(false);
            });

            CreatePauseButton("RestartBtn", box.transform, "Restart Run", new Vector2(-165f, -16f), new Color(0.24f, 0.36f, 0.56f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                RunSelection.SkipMenuOnLoad = true;
                GameStateManager.Instance?.RestartRun();
            });

            CreatePauseButton("MainMenuBtn", box.transform, "Main Menu", new Vector2(-165f, -76f), new Color(0.36f, 0.2f, 0.24f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                GameStateManager.Instance?.ReturnToMainMenu();
            });

            var buildBox = CreateImage("BuildBox", box.transform, new Color(0.06f, 0.08f, 0.12f, 0.95f));
            SetRect(buildBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(125f, -14f), new Vector2(310f, 240f));
            buildBox.gameObject.AddComponent<Outline>().effectColor = new Color(0.3f, 0.42f, 0.58f, 0.8f);

            var buildHdr = CreateText("BuildHeader", buildBox.transform, "ACTIVE BUILD & RELICS", 13, FontStyle.Bold, new Color(0.35f, 0.92f, 1f), TextAnchor.MiddleLeft);
            SetRect(buildHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -16f), new Vector2(-20f, 22f));

            _pauseBuildText = CreateText("BuildBody", buildBox.transform, "", 12, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            _pauseBuildText.supportRichText = true;
            _pauseBuildText.lineSpacing = 1.18f;
            SetRect(_pauseBuildText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -14f), new Vector2(-20f, -38f));

            _pauseModalGo.SetActive(false);
        }

        private void RefreshPauseBuildSummary()
        {
            if (_pauseBuildText == null) return;
            var c = GameCatalog.GetCharacter(RunSelection.SelectedCharacter);
            var w = _player != null ? GameCatalog.GetWeapon(_player.CurrentWeapon) : GameCatalog.GetWeapon(RunSelection.SelectedWeapon);
            var sb = new System.Text.StringBuilder();
            sb.AppendFormat("Hero: <b>{0}</b>  |  Mode: <b>{1}</b>\n", c.Name, RunSelection.GetDifficultyTag());
            sb.AppendFormat("Weapon: <b>{0}</b>\n", w.Name);

            var grid = RelicGridSystem.Instance;
            if (grid != null)
            {
                int atkSpd = Mathf.RoundToInt((grid.Stats.AttackSpeedMult - 1f) * 100f);
                int cdRed = Mathf.RoundToInt((1f - grid.Stats.SkillCdMult) * 100f);
                int crit = Mathf.RoundToInt(grid.Stats.GlobalCritBonus * 100f);
                sb.AppendFormat("<color=#88DDFF>SPD +{0}%  |  CD -{1}%  |  CRIT +{2}%</color>\n\n", atkSpd, cdRed, crit);

                int shown = 0;
                for (int y = 0; y < RelicGridSystem.GridSize; y++)
                {
                    for (int x = 0; x < RelicGridSystem.GridSize; x++)
                    {
                        var item = grid.Board[x, y];
                        if (item == null) continue;
                        if (item.IsTablet)
                        {
                            if (Enum.TryParse<TabletId>(item.ItemId, true, out var tid))
                            {
                                var td = GameCatalog.GetTablet(tid);
                                sb.AppendFormat("• <color=#FFD666>[Tablet] {0}</color>\n", td.Name);
                            }
                        }
                        else
                        {
                            var ad = GameCatalog.GetArtifact(item.ItemId);
                            string buffStr = item.ActiveBuffCount > 0 ? $" (+{item.ActiveBuffCount})" : string.Empty;
                            sb.AppendFormat("• {0} <b>Lv.{1}</b>{2}\n", ad != null ? ad.Name : item.ItemId, item.Level, buffStr);
                        }
                        shown++;
                        if (shown >= 7) break;
                    }
                    if (shown >= 7) break;
                }
                if (shown == 0)
                {
                    sb.Append("<color=#99AABB>No relics active on board.\nPress [Tab] to open Relic Grid.</color>");
                }
            }
            _pauseBuildText.text = sb.ToString();
        }

        private void CreatePauseButton(string name, Transform parent, string label, Vector2 pos, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var img = CreateImage(name, parent, color);
            SetRect(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(220f, 44f));
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var txt = CreateText("Label", img.transform, label, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform);
        }

        private void TogglePauseMenu()
        {
            if (_pauseModalGo == null) return;
            if (_pauseModalGo.activeSelf)
            {
                ProceduralSfx.Instance?.PlayUiClick();
                SetPauseOpen(false);
                return;
            }
            if (GameStateManager.Instance == null || GameStateManager.Instance.CurrentState != GameState.Playing) return;
            ProceduralSfx.Instance?.PlayUiClick();
            SetPauseOpen(true);
        }

        private void SetPauseOpen(bool open)
        {
            if (_pauseModalGo == null) return;
            if (open) RefreshPauseBuildSummary();
            _pauseModalGo.SetActive(open);
            GameStateManager.Instance?.SetState(open ? GameState.ModalPaused : GameState.Playing);
        }

        private static GameObject CreateModalOverlay(string name, Transform parent, string title, out GameObject box)
        {
            var overlay = CreateImage(name, parent, new Color(0f, 0f, 0f, 0.65f)).gameObject;
            Stretch(overlay.GetComponent<RectTransform>());
            var boxImg = CreateImage("Box", overlay.transform, new Color(0.18f, 0.24f, 0.36f, 0.97f));
            VisualFactory.ApplyKenneyUiSprite(boxImg, "UI/panel_blue", 16f);
            box = boxImg.gameObject;
            var rt = boxImg.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(680f, 340f);

            var hdr = CreateText("Title", box.transform, title, 20, FontStyle.Bold, new Color(1f, 0.9f, 0.4f), TextAnchor.MiddleLeft);
            SetRect(hdr.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(20f, -24f), new Vector2(300f, 30f));
            return overlay;
        }

        private static Image CreateCardIcon(string name, Transform parent, float yOffset, float size)
        {
            var img = CreateImage(name, parent, Color.white);
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(size, size);
            return img;
        }

        private static void ApplyItemIcon(Image img, string itemId, bool dimmed)
        {
            if (img == null) return;
            string iconName = "star";
            Color tint = Color.white;
            if (RelicGridSystem.TryParseTabletId(itemId, out _))
            {
                iconName = "book";
                tint = new Color(1f, 0.85f, 0.35f);
            }
            else
            {
                var a = GameCatalog.GetArtifact(itemId);
                if (a != null) tint = a.Color;
                switch (itemId)
                {
                    case "ember": iconName = "fire"; break;
                    case "frost": iconName = "diamond"; break;
                    case "volt": iconName = "star"; break;
                    case "fang": iconName = "sword"; break;
                    case "tempo": iconName = "shield"; break;
                    case "prism": iconName = "crown"; break;
                }
            }
            var sp = VisualFactory.LoadKenneySprite(iconName);
            img.sprite = sp;
            img.enabled = sp != null;
            if (dimmed) tint = new Color(tint.r * 0.4f, tint.g * 0.4f, tint.b * 0.4f, 0.45f);
            img.color = tint;
        }

        private static Image CreatePanel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var img = CreateImage(name, parent, new Color(0.28f, 0.36f, 0.52f, 0.9f));
            VisualFactory.ApplyKenneyUiSprite(img, "UI/panel_blue", 14f);
            var rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return img;
        }

        private static void TryAddPromptIcon(string name, Transform parent, string relPath, Vector2 anchor, Vector2 pos, float size)
        {
            var sp = VisualFactory.LoadKenneySpritePath(relPath);
            if (sp == null) return;
            var img = CreateImage(name, parent, Color.white);
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static void TryAddIcon(string name, Transform parent, string iconName, Vector2 anchor, Vector2 pos, float size, Color tint)
        {
            var sp = VisualFactory.LoadKenneySprite(iconName);
            if (sp == null) return;
            var img = CreateImage(name, parent, tint);
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
        }

        private static Text CreateText(string name, Transform parent, string text, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = VisualFactory.GetBuiltinFont();
            txt.text = text;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            return txt;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2((anchorMin.x + anchorMax.x) * 0.5f, (anchorMin.y + anchorMax.y) * 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }
    }
}

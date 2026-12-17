using UnityEngine;
using UnityEngine.UI;

namespace RunaSpire
{
    public sealed class MainMenuUI : MonoBehaviour
    {
        private PlayerController _player;
        private RoomDirector _roomDirector;
        private CameraRig _cameraRig;
        private GameObject _rootCanvasGo;
        private Image _backdrop;
        private GameObject _mainPanel;
        private GameObject _charPanel;
        private GameObject _weaponPanel;
        private GameObject _controlsPanel;
        private Text _weaponSubtitle;
        private Text _sfxLabel;
        private Text _diffDescText;
        private Image[] _charCardImages;
        private Image[] _diffBtnImages;

        public void Initialize(PlayerController player, RoomDirector roomDirector = null)
        {
            _player = player;
            _roomDirector = roomDirector;
            _cameraRig = Camera.main != null ? Camera.main.GetComponent<CameraRig>() : null;
            RunSelection.LoadPrefs();
            AudioListener.volume = RunSelection.SfxMuted ? 0f : 1f;
            BuildUi();
            if (RunSelection.SkipMenuOnLoad)
            {
                RunSelection.SkipMenuOnLoad = false;
                StartRunWithSelection(RunSelection.SelectedWeapon);
                return;
            }
            ShowMainPanel();
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("MainMenuCanvas");
            canvasGo.transform.SetParent(transform, false);
            _rootCanvasGo = canvasGo;

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            canvasGo.AddComponent<GraphicRaycaster>();

            _backdrop = CreateImage("Backdrop", canvasGo.transform, new Color(0.04f, 0.05f, 0.09f, 0.94f));
            Stretch(_backdrop.rectTransform);

            BuildMainPanel(canvasGo.transform);
            BuildCharacterPanel(canvasGo.transform);
            BuildWeaponPanel(canvasGo.transform);
            BuildControlsPanel(canvasGo.transform);
        }

        private void BuildMainPanel(Transform parent)
        {
            _mainPanel = CreatePanel("MainPanel", parent, new Vector2(480f, 430f));

            var accent = CreateImage("TopAccent", _mainPanel.transform, new Color(0.35f, 0.92f, 1f, 0.9f));
            SetRect(accent.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -3f), new Vector2(0f, 6f));

            var title = CreateText("Title", _mainPanel.transform, "RUNA SPIRE", 42, FontStyle.Bold, new Color(0.35f, 0.92f, 1f), TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -62f), new Vector2(-32f, 54f));

            var sub = CreateText("Subtitle", _mainPanel.transform, "Top-Down Action Roguelite", 14, FontStyle.Normal, new Color(0.75f, 0.8f, 0.9f), TextAnchor.MiddleCenter);
            SetRect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -104f), new Vector2(-32f, 24f));

            CreateButton("PlayBtn", _mainPanel.transform, "PLAY", new Vector2(0f, 34f), new Vector2(260f, 50f), new Color(0.18f, 0.48f, 0.36f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                ShowCharacterPanel();
            });

            CreateButton("ControlsBtn", _mainPanel.transform, "HOW TO PLAY", new Vector2(0f, -26f), new Vector2(260f, 42f), new Color(0.2f, 0.28f, 0.44f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                ShowControlsPanel();
            });

            _sfxLabel = CreateButton("SfxBtn", _mainPanel.transform, GetSfxButtonLabel(), new Vector2(0f, -80f), new Vector2(260f, 42f), new Color(0.24f, 0.26f, 0.34f, 1f), () =>
            {
                RunSelection.SetMuted(!RunSelection.SfxMuted);
                if (_sfxLabel != null) _sfxLabel.text = GetSfxButtonLabel();
                ProceduralSfx.Instance?.PlayUiClick();
            });

            CreateButton("QuitBtn", _mainPanel.transform, "QUIT", new Vector2(0f, -134f), new Vector2(260f, 42f), new Color(0.36f, 0.16f, 0.2f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });

            var footer = CreateText("Footer", _mainPanel.transform, RunSelection.GetRecordSummary(), 12, FontStyle.Normal, new Color(0.62f, 0.72f, 0.85f), TextAnchor.MiddleCenter);
            SetRect(footer.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 22f), new Vector2(-24f, 22f));
        }

        private void BuildControlsPanel(Transform parent)
        {
            _controlsPanel = CreatePanel("ControlsPanel", parent, new Vector2(560f, 410f));

            var header = CreateText("Header", _controlsPanel.transform, "HOW TO PLAY", 24, FontStyle.Bold, new Color(1f, 0.86f, 0.4f), TextAnchor.MiddleCenter);
            SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -38f), new Vector2(-32f, 34f));

            (string prompt, string label)[] rows =
            {
                ("Prompts/key_w",       "<b>WASD / Arrows</b>  —  Move"),
                ("Prompts/mouse_left",  "<b>Left Click</b>  —  3-Hit Combo Attack"),
                ("Prompts/mouse_right", "<b>Right Click</b>  —  Weapon Skill"),
                ("Prompts/key_space",   "<b>Space / Shift</b>  —  Dash (Brief Invulnerability)"),
                ("Prompts/key_1",       "<b>1 / 2</b>  —  Switch Weapon"),
                ("Prompts/key_e",       "<b>E</b>  —  Interact (Portal / Shop / Reward)"),
                ("Prompts/key_tab",     "<b>Tab</b>  —  Open Relic Grid"),
                ("Prompts/key_esc",     "<b>Esc</b>  —  Pause / Restart Menu"),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 112f - i * 32f;
                var sp = VisualFactory.LoadKenneySpritePath(rows[i].prompt);
                if (sp != null)
                {
                    var icon = CreateImage($"Prompt_{i}", _controlsPanel.transform, Color.white);
                    icon.sprite = sp;
                    icon.preserveAspect = true;
                    SetRect(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-212f, y), new Vector2(28f, 28f));
                }
                var rowTxt = CreateText($"Row_{i}", _controlsPanel.transform, rows[i].label, 14, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
                rowTxt.supportRichText = true;
                SetRect(rowTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26f, y), new Vector2(420f, 26f));
            }

            CreateButton("BackBtn", _controlsPanel.transform, "BACK", new Vector2(0f, -165f), new Vector2(160f, 38f), new Color(0.24f, 0.26f, 0.34f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                ShowMainPanel();
            });
        }

        private static string GetSfxButtonLabel() => RunSelection.SfxMuted ? "AUDIO: OFF" : "AUDIO: ON";

        private void BuildCharacterPanel(Transform parent)
        {
            _charPanel = CreatePanel("CharacterPanel", parent, new Vector2(840f, 290f));
            var rt = _charPanel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 162f);

            var header = CreateText("Header", _charPanel.transform, "CHOOSE YOUR HERO  (3D LIVE PREVIEW)", 20, FontStyle.Bold, new Color(1f, 0.86f, 0.4f), TextAnchor.MiddleCenter);
            SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -24f), new Vector2(-32f, 30f));

            var chars = GameCatalog.Characters;
            _charCardImages = new Image[chars.Count];
            float cardW = 248f;
            float gap = 18f;
            float startX = -((chars.Count - 1) * (cardW + gap)) * 0.5f;

            for (int i = 0; i < chars.Count; i++)
            {
                var c = chars[i];
                float x = startX + i * (cardW + gap);
                var card = CreateImage($"CharCard_{c.Id}", _charPanel.transform, new Color(0.12f, 0.14f, 0.2f, 0.96f));
                SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 4f), new Vector2(cardW, 170f));
                _charCardImages[i] = card;

                var swatch = CreateImage("Swatch", card.transform, c.BodyColor);
                SetRect(swatch.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(34f, 34f));
                var visor = CreateImage("Visor", swatch.transform, c.VisorColor);
                SetRect(visor.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 5f), new Vector2(22f, 8f));

                int dmgPct = Mathf.RoundToInt((c.DamageMultiplier - 1f) * 100f);
                string dmgStr = dmgPct >= 0 ? $"+{dmgPct}%" : $"{dmgPct}%";
                string label =
                    $"<b>{c.Name}</b>\n" +
                    $"<size=11>{c.Description}</size>\n" +
                    $"HP: <b>{c.MaxHp:0}</b> | SPD: <b>{c.MoveSpeed:0.0}</b> | DMG: <b>{dmgStr}</b>";
                var txt = CreateText("Label", card.transform, label, 13, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
                txt.supportRichText = true;
                SetRect(txt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(-16f, -50f));

                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                CharacterId picked = c.Id;
                btn.onClick.AddListener(() =>
                {
                    ProceduralSfx.Instance?.PlayUiClick();
                    RunSelection.SelectedCharacter = picked;
                    _player?.PreviewCharacter(picked);
                    RefreshCharCardHighlights();
                });
            }

            CreateButton("BackBtn", _charPanel.transform, "BACK", new Vector2(-115f, -112f), new Vector2(170f, 38f), new Color(0.24f, 0.26f, 0.34f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                ShowMainPanel();
            });

            CreateButton("NextWeaponBtn", _charPanel.transform, "NEXT: WEAPON >", new Vector2(115f, -112f), new Vector2(200f, 38f), new Color(0.18f, 0.48f, 0.36f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                ShowWeaponPanel();
            });
        }

        private void BuildWeaponPanel(Transform parent)
        {
            _weaponPanel = CreatePanel("WeaponPanel", parent, new Vector2(680f, 475f));

            var header = CreateText("Header", _weaponPanel.transform, "DIFFICULTY & STARTING WEAPON", 22, FontStyle.Bold, new Color(0.35f, 0.92f, 1f), TextAnchor.MiddleCenter);
            SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -32f), new Vector2(-32f, 34f));

            _weaponSubtitle = CreateText("CharSub", _weaponPanel.transform, "", 14, FontStyle.Normal, new Color(1f, 0.86f, 0.4f), TextAnchor.MiddleCenter);
            SetRect(_weaponSubtitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -62f), new Vector2(-32f, 22f));

            DifficultyMode[] diffs = { DifficultyMode.Normal, DifficultyMode.Hard, DifficultyMode.Endless };
            _diffBtnImages = new Image[diffs.Length];
            for (int i = 0; i < diffs.Length; i++)
            {
                DifficultyMode mode = diffs[i];
                float x = (i - 1) * 180f;
                var dImg = CreateImage($"DiffBtn_{mode}", _weaponPanel.transform, new Color(0.16f, 0.19f, 0.27f, 1f));
                SetRect(dImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -104f), new Vector2(160f, 34f));
                _diffBtnImages[i] = dImg;
                var dBtn = dImg.gameObject.AddComponent<Button>();
                dBtn.targetGraphic = dImg;
                dBtn.onClick.AddListener(() =>
                {
                    ProceduralSfx.Instance?.PlayUiClick();
                    RunSelection.SelectedDifficulty = mode;
                    RefreshDifficultyHighlights();
                });
                var dTxt = CreateText("Label", dImg.transform, mode.ToString().ToUpperInvariant(), 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Stretch(dTxt.rectTransform);
            }

            _diffDescText = CreateText("DiffDesc", _weaponPanel.transform, "", 12, FontStyle.Normal, new Color(0.75f, 0.82f, 0.92f), TextAnchor.MiddleCenter);
            SetRect(_diffDescText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -136f), new Vector2(-32f, 22f));

            WeaponId[] weapons = { WeaponId.TwinRuneblades, WeaponId.AstralStaff };
            for (int i = 0; i < weapons.Length; i++)
            {
                var w = GameCatalog.GetWeapon(weapons[i]);
                float x = i == 0 ? -150f : 150f;
                var card = CreateImage($"WeaponCard_{w.Id}", _weaponPanel.transform, new Color(0.12f, 0.14f, 0.2f, 1f));
                SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -38f), new Vector2(270f, 200f));

                var accent = CreateImage("Accent", card.transform, w.AccentColor);
                SetRect(accent.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -4f), new Vector2(0f, 8f));

                string label =
                    $"<b>{w.Name}</b>\n\n" +
                    $"Type: <b>{w.Mode}</b>\n" +
                    $"Base DMG: <b>{w.Damage:0}</b>\n" +
                    $"Skill: <b>{w.SkillName}</b>\n\n" +
                    "<color=#66FFAA><b>CLICK TO START</b></color>";
                var txt = CreateText("Label", card.transform, label, 14, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
                txt.supportRichText = true;
                SetRect(txt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-20f, -20f));

                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                WeaponId pickedWeapon = w.Id;
                btn.onClick.AddListener(() => StartRunWithSelection(pickedWeapon));
            }

            CreateButton("BackBtn", _weaponPanel.transform, "BACK", new Vector2(0f, -196f), new Vector2(160f, 38f), new Color(0.24f, 0.26f, 0.34f, 1f), () =>
            {
                ProceduralSfx.Instance?.PlayUiClick();
                ShowCharacterPanel();
            });
        }

        private void StartRunWithSelection(WeaponId weaponId)
        {
            ProceduralSfx.Instance?.PlayUiClick();
            RunSelection.SelectedWeapon = weaponId;
            RunSelection.EndlessLoop = 1;
            _cameraRig?.SetPreviewMode(false);
            if (_player != null)
            {
                _player.ApplyLoadout(RunSelection.SelectedCharacter, RunSelection.SelectedWeapon);
            }
            _roomDirector?.LoadRoom(1);
            _rootCanvasGo.SetActive(false);
            GameStateManager.Instance?.SetState(GameState.Playing);
        }

        private void RefreshCharCardHighlights()
        {
            if (_charCardImages == null) return;
            var chars = GameCatalog.Characters;
            for (int i = 0; i < _charCardImages.Length && i < chars.Count; i++)
            {
                bool sel = chars[i].Id == RunSelection.SelectedCharacter;
                _charCardImages[i].color = sel ? new Color(0.18f, 0.32f, 0.44f, 0.98f) : new Color(0.12f, 0.14f, 0.2f, 0.94f);
            }
        }

        private void RefreshDifficultyHighlights()
        {
            if (_diffBtnImages == null) return;
            DifficultyMode[] diffs = { DifficultyMode.Normal, DifficultyMode.Hard, DifficultyMode.Endless };
            for (int i = 0; i < _diffBtnImages.Length; i++)
            {
                bool sel = diffs[i] == RunSelection.SelectedDifficulty;
                if (diffs[i] == DifficultyMode.Hard) _diffBtnImages[i].color = sel ? new Color(0.55f, 0.22f, 0.22f, 1f) : new Color(0.18f, 0.16f, 0.22f, 1f);
                else if (diffs[i] == DifficultyMode.Endless) _diffBtnImages[i].color = sel ? new Color(0.42f, 0.22f, 0.56f, 1f) : new Color(0.18f, 0.16f, 0.24f, 1f);
                else _diffBtnImages[i].color = sel ? new Color(0.18f, 0.46f, 0.34f, 1f) : new Color(0.16f, 0.19f, 0.27f, 1f);
            }
            if (_diffDescText != null)
            {
                switch (RunSelection.SelectedDifficulty)
                {
                    case DifficultyMode.Hard:
                        _diffDescText.text = "Hard: Enemies have 1.45x HP and deal 1.35x DMG.";
                        break;
                    case DifficultyMode.Endless:
                        _diffDescText.text = "Endless: Beat Boss to enter next Loop (+35% HP, +25% DMG per loop).";
                        break;
                    default:
                        _diffDescText.text = "Normal: Standard Spire balance (1.0x Enemy HP & DMG).";
                        break;
                }
            }
        }

        private void ShowMainPanel()
        {
            if (_backdrop != null) _backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.94f);
            _cameraRig?.SetPreviewMode(false);
            _mainPanel.SetActive(true);
            _charPanel.SetActive(false);
            _weaponPanel.SetActive(false);
            _controlsPanel.SetActive(false);
        }

        private void ShowControlsPanel()
        {
            if (_backdrop != null) _backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.94f);
            _cameraRig?.SetPreviewMode(false);
            _mainPanel.SetActive(false);
            _charPanel.SetActive(false);
            _weaponPanel.SetActive(false);
            _controlsPanel.SetActive(true);
        }

        private void ShowCharacterPanel()
        {
            if (_backdrop != null) _backdrop.color = new Color(0.02f, 0.03f, 0.06f, 0.22f);
            _cameraRig?.SetPreviewMode(true);
            _player?.PreviewCharacter(RunSelection.SelectedCharacter);
            RefreshCharCardHighlights();
            _mainPanel.SetActive(false);
            _charPanel.SetActive(true);
            _weaponPanel.SetActive(false);
            _controlsPanel.SetActive(false);
        }

        private void ShowWeaponPanel()
        {
            if (_backdrop != null) _backdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.94f);
            _cameraRig?.SetPreviewMode(false);
            var c = GameCatalog.GetCharacter(RunSelection.SelectedCharacter);
            _weaponSubtitle.text = $"Hero: {c.Name}  |  HP {c.MaxHp:0}  |  SPD {c.MoveSpeed:0.0}";
            RefreshDifficultyHighlights();
            _mainPanel.SetActive(false);
            _charPanel.SetActive(false);
            _weaponPanel.SetActive(true);
            _controlsPanel.SetActive(false);
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 size)
        {
            var img = CreateImage(name, parent, new Color(0.32f, 0.4f, 0.56f, 0.96f));
            VisualFactory.ApplyKenneyUiSprite(img, "UI/panel_blue", 16f);
            SetRect(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            img.gameObject.AddComponent<Outline>().effectColor = new Color(0.35f, 0.48f, 0.65f, 0.5f);
            return img.gameObject;
        }

        private static Text CreateButton(string name, Transform parent, string text, Vector2 pos, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var img = CreateImage(name, parent, color);
            VisualFactory.ApplyKenneyUiSprite(img, "UI/buttonLong_grey", 12f);
            SetRect(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var txt = CreateText("Label", img.transform, text, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform);
            return txt;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text CreateText(string name, Transform parent, string content, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = VisualFactory.GetBuiltinFont();
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            return txt;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RunaSpire
{
    public sealed class RelicGridUI : MonoBehaviour
    {
        private sealed class SlotView
        {
            public SlotRef Ref;
            public Button Button;
            public Image Background;
            public Image Border;
            public Image TagStrip;
            public Text NameText;
            public Text LevelText;
            public Text BuffText;
        }

        private sealed class SlotHoverProxy : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            [NonSerialized] public SlotRef Ref;
            public Action<SlotRef> OnEnter;
            public Action<SlotRef> OnExit;

            public void OnPointerEnter(PointerEventData eventData) => OnEnter?.Invoke(Ref);
            public void OnPointerExit(PointerEventData eventData) => OnExit?.Invoke(Ref);
        }

        private static readonly Color PanelBgColor = new Color(0.08f, 0.10f, 0.14f, 0.96f);
        private static readonly Color SubPanelColor = new Color(0.12f, 0.15f, 0.21f, 0.95f);
        private static readonly Color SlotBgColor = new Color(0.16f, 0.19f, 0.26f, 1f);
        private static readonly Color BorderDefaultColor = new Color(0.28f, 0.33f, 0.42f, 1f);
        private static readonly Color BorderSelectedColor = new Color(1f, 0.88f, 0.18f, 1f);
        private static readonly Color BorderBuffedTargetColor = new Color(0.18f, 0.92f, 0.72f, 1f);
        private static readonly Color BorderBuffSourceColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color TabletColor = new Color(0.85f, 0.72f, 0.32f, 1f);

        private GameObject _rootCanvasGo;
        private readonly SlotView[,] _boardViews = new SlotView[RelicGridSystem.GridSize, RelicGridSystem.GridSize];
        private readonly SlotView[] _trayViews = new SlotView[RelicGridSystem.TraySize];
        private Text _inspectorTitle;
        private Text _inspectorBody;
        private Text _synergySummary;

        private SlotRef? _selectedSlot;
        private SlotRef? _hoveredSlot;
        private bool _isOpen;

        private void Awake()
        {
            BuildUI();
            SetOpen(false, updateState: false);
            GameEvents.OnGridRecalculated += RefreshAll;
        }

        private void OnDestroy()
        {
            GameEvents.OnGridRecalculated -= RefreshAll;
        }

        private void Update()
        {
            if (GameInput.GetKeyDown(KeyCode.Tab))
            {
                var gsm = GameStateManager.Instance;
                if (!_isOpen)
                {
                    if (gsm == null || gsm.CurrentState == GameState.Playing)
                    {
                        SetOpen(true, updateState: true);
                    }
                }
                else
                {
                    if (gsm == null || gsm.CurrentState == GameState.GridPaused)
                    {
                        SetOpen(false, updateState: true);
                    }
                }
            }
        }

        public void SetOpen(bool open, bool updateState)
        {
            _isOpen = open;
            if (_rootCanvasGo != null) _rootCanvasGo.SetActive(open);
            if (!open)
            {
                _selectedSlot = null;
                _hoveredSlot = null;
            }
            if (updateState && GameStateManager.Instance != null)
            {
                GameStateManager.Instance.SetState(open ? GameState.GridPaused : GameState.Playing);
            }
            if (open)
            {
                RefreshAll();
            }
        }

        private void BuildUI()
        {
            _rootCanvasGo = new GameObject("RelicGridCanvas");
            var canvas = _rootCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            var scaler = _rootCanvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            _rootCanvasGo.AddComponent<GraphicRaycaster>();

            var dim = CreateImage("DimOverlay", _rootCanvasGo.transform, new Color(0f, 0f, 0f, 0.58f));
            StretchFull(dim.rectTransform);

            var window = CreateImage("Window", _rootCanvasGo.transform, new Color(0.3f, 0.38f, 0.54f, 0.97f));
            VisualFactory.ApplyKenneyUiSprite(window, "UI/panel_blue", 16f);
            var winRt = window.rectTransform;
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.sizeDelta = new Vector2(820f, 540f);
            AddOutline(window.gameObject, new Color(0.35f, 0.42f, 0.58f, 0.7f), 2f);

            var header = CreateText("Header", window.transform, "SPATIAL RELIC GRID  [TAB to Close]", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            header.rectTransform.sizeDelta = new Vector2(-36f, 32f);

            // Left Panel: 4x4 Grid + 4 Tray
            var leftPanel = CreateImage("LeftPanel", window.transform, new Color(0.24f, 0.3f, 0.44f, 0.92f));
            VisualFactory.ApplyKenneyUiSprite(leftPanel, "UI/panelInset_blue", 14f);
            var leftRt = leftPanel.rectTransform;
            leftRt.anchorMin = new Vector2(0f, 0f);
            leftRt.anchorMax = new Vector2(0f, 1f);
            leftRt.pivot = new Vector2(0f, 0.5f);
            leftRt.anchoredPosition = new Vector2(18f, -16f);
            leftRt.sizeDelta = new Vector2(410f, -72f);

            float cellSize = 84f;
            float spacing = 10f;
            float startX = 22f;
            float startY = -20f;

            for (int y = 0; y < RelicGridSystem.GridSize; y++)
            {
                for (int x = 0; x < RelicGridSystem.GridSize; x++)
                {
                    var slotRef = SlotRef.BoardSlot(x, y);
                    var pos = new Vector2(startX + x * (cellSize + spacing), startY - y * (cellSize + spacing));
                    _boardViews[x, y] = CreateSlotButton($"Grid_{x}_{y}", leftPanel.transform, slotRef, pos, cellSize);
                }
            }

            var trayLabel = CreateText("TrayLabel", leftPanel.transform, "HOLDING TRAY (Click to Select, Click Target to Place/Swap/Fuse)", 12, FontStyle.Bold, new Color(0.75f, 0.8f, 0.9f), TextAnchor.MiddleLeft);
            trayLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            trayLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            trayLabel.rectTransform.pivot = new Vector2(0f, 1f);
            trayLabel.rectTransform.anchoredPosition = new Vector2(22f, startY - 4 * (cellSize + spacing) - 2f);
            trayLabel.rectTransform.sizeDelta = new Vector2(-44f, 22f);

            float trayY = startY - 4 * (cellSize + spacing) - 26f;
            for (int i = 0; i < RelicGridSystem.TraySize; i++)
            {
                var slotRef = SlotRef.TraySlot(i);
                var pos = new Vector2(startX + i * (cellSize + spacing), trayY);
                _trayViews[i] = CreateSlotButton($"Tray_{i}", leftPanel.transform, slotRef, pos, cellSize);
            }

            // Right Panel: Live Inspector + Synergy Summary
            var rightPanel = CreateImage("RightPanel", window.transform, new Color(0.24f, 0.3f, 0.44f, 0.92f));
            VisualFactory.ApplyKenneyUiSprite(rightPanel, "UI/panelInset_blue", 14f);
            var rightRt = rightPanel.rectTransform;
            rightRt.anchorMin = new Vector2(1f, 0f);
            rightRt.anchorMax = new Vector2(1f, 1f);
            rightRt.pivot = new Vector2(1f, 0.5f);
            rightRt.anchoredPosition = new Vector2(-18f, -16f);
            rightRt.sizeDelta = new Vector2(356f, -72f);

            _inspectorTitle = CreateText("InspectorTitle", rightPanel.transform, "INSPECTOR", 17, FontStyle.Bold, new Color(1f, 0.9f, 0.4f), TextAnchor.UpperLeft);
            _inspectorTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            _inspectorTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            _inspectorTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            _inspectorTitle.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            _inspectorTitle.rectTransform.sizeDelta = new Vector2(-28f, 30f);

            _inspectorBody = CreateText("InspectorBody", rightPanel.transform, "Select or hover a Relic or Tablet.", 14, FontStyle.Normal, new Color(0.88f, 0.91f, 0.96f), TextAnchor.UpperLeft);
            _inspectorBody.supportRichText = true;
            _inspectorBody.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            _inspectorBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            _inspectorBody.rectTransform.pivot = new Vector2(0.5f, 1f);
            _inspectorBody.rectTransform.anchoredPosition = new Vector2(0f, -50f);
            _inspectorBody.rectTransform.sizeDelta = new Vector2(-28f, -56f);

            var divider = CreateImage("Divider", rightPanel.transform, new Color(0.28f, 0.34f, 0.45f, 1f));
            divider.rectTransform.anchorMin = new Vector2(0f, 0.40f);
            divider.rectTransform.anchorMax = new Vector2(1f, 0.40f);
            divider.rectTransform.sizeDelta = new Vector2(-28f, 2f);

            _synergySummary = CreateText("SynergySummary", rightPanel.transform, "", 13, FontStyle.Normal, new Color(0.82f, 0.88f, 0.95f), TextAnchor.UpperLeft);
            _synergySummary.supportRichText = true;
            _synergySummary.rectTransform.anchorMin = new Vector2(0f, 0f);
            _synergySummary.rectTransform.anchorMax = new Vector2(1f, 0.39f);
            _synergySummary.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _synergySummary.rectTransform.anchoredPosition = Vector2.zero;
            _synergySummary.rectTransform.sizeDelta = new Vector2(-28f, -16f);
        }

        private SlotView CreateSlotButton(string name, Transform parent, SlotRef slotRef, Vector2 anchoredPos, float size)
        {
            var borderImg = CreateImage(name, parent, BorderDefaultColor);
            var rt = borderImg.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(size, size);

            var bgImg = CreateImage("Inner", borderImg.transform, SlotBgColor);
            var bgRt = bgImg.rectTransform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(3f, 3f);
            bgRt.offsetMax = new Vector2(-3f, -3f);

            var btn = borderImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            btn.onClick.AddListener(() => OnSlotClicked(slotRef));

            var hover = borderImg.gameObject.AddComponent<SlotHoverProxy>();
            hover.Ref = slotRef;
            hover.OnEnter = OnSlotHoverEnter;
            hover.OnExit = OnSlotHoverExit;

            var strip = CreateImage("TagStrip", bgImg.transform, Color.clear);
            var stripRt = strip.rectTransform;
            stripRt.anchorMin = new Vector2(0f, 1f);
            stripRt.anchorMax = new Vector2(1f, 1f);
            stripRt.pivot = new Vector2(0.5f, 1f);
            stripRt.anchoredPosition = Vector2.zero;
            stripRt.sizeDelta = new Vector2(0f, 6f);

            var nameTxt = CreateText("Name", bgImg.transform, "", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            nameTxt.rectTransform.anchorMin = new Vector2(0f, 0.30f);
            nameTxt.rectTransform.anchorMax = new Vector2(1f, 0.85f);
            nameTxt.rectTransform.sizeDelta = new Vector2(-6f, 0f);

            var lvlTxt = CreateText("Level", bgImg.transform, "", 11, FontStyle.Bold, new Color(0.82f, 0.86f, 0.94f), TextAnchor.LowerLeft);
            lvlTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            lvlTxt.rectTransform.anchorMax = new Vector2(0.55f, 0.32f);
            lvlTxt.rectTransform.offsetMin = new Vector2(5f, 4f);
            lvlTxt.rectTransform.offsetMax = Vector2.zero;

            var buffTxt = CreateText("Buff", bgImg.transform, "", 11, FontStyle.Bold, new Color(0.3f, 1f, 0.65f), TextAnchor.LowerRight);
            buffTxt.rectTransform.anchorMin = new Vector2(0.45f, 0f);
            buffTxt.rectTransform.anchorMax = new Vector2(1f, 0.32f);
            buffTxt.rectTransform.offsetMin = Vector2.zero;
            buffTxt.rectTransform.offsetMax = new Vector2(-5f, 4f);

            return new SlotView
            {
                Ref = slotRef,
                Button = btn,
                Background = bgImg,
                Border = borderImg,
                TagStrip = strip,
                NameText = nameTxt,
                LevelText = lvlTxt,
                BuffText = buffTxt
            };
        }

        private void OnSlotClicked(SlotRef clicked)
        {
            var grid = RelicGridSystem.Instance;
            if (grid == null) return;

            if (_selectedSlot == null)
            {
                if (grid.GetSlot(clicked) != null)
                {
                    _selectedSlot = clicked;
                    ProceduralSfx.Instance?.PlayUiClick();
                    RefreshAll();
                }
                return;
            }

            if (_selectedSlot.Value.Equals(clicked))
            {
                _selectedSlot = null;
                ProceduralSfx.Instance?.PlayUiClick();
                RefreshAll();
                return;
            }

            grid.InteractSlots(_selectedSlot.Value, clicked);
            ProceduralSfx.Instance?.PlayGridSnap();
            _selectedSlot = null;
            RefreshAll();
        }

        private void OnSlotHoverEnter(SlotRef slot)
        {
            _hoveredSlot = slot;
            RefreshInspector();
        }

        private void OnSlotHoverExit(SlotRef slot)
        {
            if (_hoveredSlot.HasValue && _hoveredSlot.Value.Equals(slot))
            {
                _hoveredSlot = null;
                RefreshInspector();
            }
        }

        public void RefreshAll()
        {
            var grid = RelicGridSystem.Instance;
            if (grid == null) return;

            var patternTargets = new HashSet<SlotRef>();
            if (_selectedSlot.HasValue && _selectedSlot.Value.Zone == SlotZone.Board)
            {
                var selItem = grid.GetSlot(_selectedSlot.Value);
                if (selItem != null && selItem.IsTablet && RelicGridSystem.TryParseTabletId(selItem.ItemId, out var tId))
                {
                    var tDef = GameCatalog.GetTablet(tId);
                    for (int i = 0; i < tDef.Offsets.Length; i++)
                    {
                        int nx = _selectedSlot.Value.X + tDef.Offsets[i].x;
                        int ny = _selectedSlot.Value.Y + tDef.Offsets[i].y;
                        if (nx >= 0 && nx < RelicGridSystem.GridSize && ny >= 0 && ny < RelicGridSystem.GridSize)
                        {
                            patternTargets.Add(SlotRef.BoardSlot(nx, ny));
                        }
                    }
                }
            }

            for (int y = 0; y < RelicGridSystem.GridSize; y++)
            {
                for (int x = 0; x < RelicGridSystem.GridSize; x++)
                {
                    UpdateSlotView(_boardViews[x, y], grid.Board[x, y], patternTargets);
                }
            }

            for (int i = 0; i < RelicGridSystem.TraySize; i++)
            {
                UpdateSlotView(_trayViews[i], grid.Tray[i], patternTargets);
            }

            RefreshInspector();
            RefreshSynergySummary(grid);
        }

        private void UpdateSlotView(SlotView view, GridItemInstance item, HashSet<SlotRef> patternTargets)
        {
            bool isSelected = _selectedSlot.HasValue && _selectedSlot.Value.Equals(view.Ref);
            bool isPatternTarget = patternTargets.Contains(view.Ref);

            Color borderColor = BorderDefaultColor;
            if (isSelected)
            {
                borderColor = BorderSelectedColor;
            }
            else if (isPatternTarget)
            {
                borderColor = BorderBuffedTargetColor;
            }
            else if (item != null)
            {
                if (item.IsTablet && item.ActiveBuffCount > 0)
                    borderColor = BorderBuffSourceColor;
                else if (!item.IsTablet && item.ActiveBuffCount > 0)
                    borderColor = BorderBuffedTargetColor;
            }

            view.Border.color = borderColor;

            if (item == null)
            {
                view.TagStrip.color = Color.clear;
                view.NameText.text = "";
                view.LevelText.text = "";
                view.BuffText.text = "";
                view.Background.color = isPatternTarget ? new Color(0.14f, 0.25f, 0.24f, 1f) : SlotBgColor;
                return;
            }

            view.Background.color = isPatternTarget ? new Color(0.18f, 0.30f, 0.28f, 1f) : new Color(0.19f, 0.23f, 0.31f, 1f);

            if (item.IsTablet)
            {
                view.TagStrip.color = TabletColor;
                view.NameText.text = GetShortName(item);
                view.LevelText.text = "TBL";
                view.BuffText.text = item.ActiveBuffCount > 0 ? $"x{item.ActiveBuffCount}" : "";
            }
            else
            {
                var art = GameCatalog.GetArtifact(item.ItemId);
                view.TagStrip.color = art != null ? art.Color : Color.white;
                view.NameText.text = GetShortName(item);
                view.LevelText.text = $"Lv.{item.Level}";
                int totalBonusPct = Mathf.RoundToInt((item.PowerMultiplier - 1f) * 100f);
                int radBonusPct = Mathf.RoundToInt((item.RadiusMultiplier - 1f) * 100f);
                if (totalBonusPct > 0)
                    view.BuffText.text = $"+{totalBonusPct}%";
                else if (radBonusPct > 0)
                    view.BuffText.text = $"+{radBonusPct}%R";
                else
                    view.BuffText.text = "";
            }
        }

        private void RefreshInspector()
        {
            var grid = RelicGridSystem.Instance;
            if (grid == null) return;

            SlotRef? targetRef = _hoveredSlot ?? _selectedSlot;
            var item = targetRef.HasValue ? grid.GetSlot(targetRef.Value) : null;
            if (item == null)
            {
                _inspectorTitle.text = "INSPECTOR";
                _inspectorBody.text = "Click any Relic or Tablet to select.\nClick another slot to Move, Swap, or Fuse identical Lv.1/Lv.2 Artifacts.";
                return;
            }

            if (item.IsTablet && RelicGridSystem.TryParseTabletId(item.ItemId, out var tId))
            {
                var tDef = GameCatalog.GetTablet(tId);
                _inspectorTitle.text = tDef.Name.ToUpperInvariant();
                _inspectorBody.text =
                    $"Type: <color=#FFD966>Synergy Tablet</color>\n" +
                    $"Pattern: {tDef.Description}\n" +
                    $"Buffing: <color=#55FF99>{item.ActiveBuffCount} Artifact(s)</color>\n\n" +
                    "Place on the 4x4 grid so its offset cells land on Artifacts.";
                return;
            }

            var art = GameCatalog.GetArtifact(item.ItemId);
            if (art == null) return;

            float effVal = art.BaseValue * item.PowerMultiplier;
            float effRad = art.BaseRadius * item.RadiusMultiplier;
            string valColor = item.PowerMultiplier > 1.001f ? "#55FF99" : "#FFFFFF";
            string radColor = item.RadiusMultiplier > 1.001f ? "#55FF99" : "#FFFFFF";

            _inspectorTitle.text = $"{art.Name.ToUpperInvariant()} (Lv.{item.Level})";
            _inspectorBody.text =
                $"Tag: {art.ElementTag}  |  Trigger: {art.TriggerType}\n" +
                $"Power: {art.BaseValue:0.##} -> <color={valColor}>{effVal:0.##} ({item.PowerMultiplier * 100f:0}%)</color>\n" +
                (art.BaseRadius > 0f ? $"Radius: {art.BaseRadius:0.#}m -> <color={radColor}>{effRad:0.#}m</color>\n" : "") +
                (item.BonusCrit > 0f ? $"Crit Bonus: <color=#55FF99>+{item.BonusCrit * 100f:0}%</color>\n" : "") +
                $"\n{art.Description}";
        }

        private void RefreshSynergySummary(RelicGridSystem grid)
        {
            var s = grid.Stats;
            _synergySummary.text =
                $"<b>ACTIVE BUILD SYNERGY</b>\n" +
                $"Active Artifacts: <color=#55FF99>{s.ActiveArtifacts.Count}</color>\n" +
                $"Attack Speed: <color=#55FF99>{s.AttackSpeedMult * 100f:0}%</color>\n" +
                $"Skill Cooldown: <color=#55FF99>{s.SkillCdMult * 100f:0}%</color>\n" +
                $"Grid Crit Bonus: <color=#55FF99>+{s.GlobalCritBonus * 100f:0}%</color>";
        }

        private static string GetShortName(GridItemInstance item)
        {
            switch (item.ItemId.ToLowerInvariant())
            {
                case "ember": return "Ember";
                case "frost": return "Frost";
                case "volt": return "Volt";
                case "fang": return "Fang";
                case "tempo": return "Tempo";
                case "prism": return "Prism";
                case "north": return "North";
                case "cross": return "Cross";
                case "diag": return "Diag";
                default: return item.ItemId;
            }
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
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

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AddOutline(GameObject go, Color color, float dist)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(dist, -dist);
        }
    }
}

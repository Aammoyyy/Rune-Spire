using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunaSpire
{
    public enum SlotZone
    {
        Board,
        Tray
    }

    public struct SlotRef : IEquatable<SlotRef>
    {
        public SlotZone Zone;
        public int X;
        public int Y;

        public SlotRef(SlotZone zone, int x, int y)
        {
            Zone = zone;
            X = x;
            Y = y;
        }

        public static SlotRef BoardSlot(int x, int y) => new SlotRef(SlotZone.Board, x, y);
        public static SlotRef TraySlot(int index) => new SlotRef(SlotZone.Tray, index, 0);

        public bool Equals(SlotRef other)
        {
            return Zone == other.Zone && X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is SlotRef other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)Zone;
                hash = (hash * 397) ^ X;
                hash = (hash * 397) ^ Y;
                return hash;
            }
        }
    }

    [Serializable]
    public sealed class GridItemInstance
    {
        public string ItemId;
        public bool IsTablet;
        public int Level = 1;
        public float PowerMultiplier = 1f;
        public float RadiusMultiplier = 1f;
        public float BonusCrit;
        public int ActiveBuffCount;

        public GridItemInstance(string itemId, bool isTablet, int level = 1)
        {
            ItemId = itemId;
            IsTablet = isTablet;
            Level = Mathf.Clamp(level, 1, 3);
        }
    }

    public sealed class ComputedBuildStats
    {
        public float AttackSpeedMult = 1f;
        public float SkillCdMult = 1f;
        public float GlobalCritBonus = 0f;
        public readonly Dictionary<string, GridItemInstance> ActiveArtifacts =
            new Dictionary<string, GridItemInstance>(StringComparer.OrdinalIgnoreCase);

        public bool TryGetArtifact(string itemId, out GridItemInstance instance)
        {
            return ActiveArtifacts.TryGetValue(itemId, out instance);
        }
    }

    public sealed class RelicGridSystem : MonoBehaviour
    {
        public const int GridSize = 4;
        public const int TraySize = 4;
        public const int MaxArtifactLevel = 3;

        public static RelicGridSystem Instance { get; private set; }

        public readonly GridItemInstance[,] Board = new GridItemInstance[GridSize, GridSize];
        public readonly GridItemInstance[] Tray = new GridItemInstance[TraySize];
        public readonly ComputedBuildStats Stats = new ComputedBuildStats();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public static RelicGridSystem EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("RelicGridSystem");
            return go.AddComponent<RelicGridSystem>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void StarterLoadout()
        {
            Array.Clear(Board, 0, Board.Length);
            Array.Clear(Tray, 0, Tray.Length);

            Board[1, 1] = new GridItemInstance("ember", false, 1);
            Board[1, 2] = new GridItemInstance("north", true, 1);
            Tray[0] = new GridItemInstance("frost", false, 1);

            Recalculate();
        }

        public bool IsValidSlot(SlotRef slot)
        {
            if (slot.Zone == SlotZone.Board)
            {
                return slot.X >= 0 && slot.X < GridSize && slot.Y >= 0 && slot.Y < GridSize;
            }
            return slot.X >= 0 && slot.X < TraySize;
        }

        public GridItemInstance GetSlot(SlotRef slot)
        {
            if (!IsValidSlot(slot)) return null;
            return slot.Zone == SlotZone.Board ? Board[slot.X, slot.Y] : Tray[slot.X];
        }

        private void SetSlot(SlotRef slot, GridItemInstance item)
        {
            if (!IsValidSlot(slot)) return;
            if (slot.Zone == SlotZone.Board)
            {
                Board[slot.X, slot.Y] = item;
            }
            else
            {
                Tray[slot.X] = item;
            }
        }

        public bool InteractSlots(SlotRef a, SlotRef b)
        {
            if (!IsValidSlot(a) || !IsValidSlot(b) || a.Equals(b)) return false;

            var itemA = GetSlot(a);
            if (itemA == null) return false;
            var itemB = GetSlot(b);

            if (itemB == null)
            {
                SetSlot(b, itemA);
                SetSlot(a, null);
            }
            else if (!itemA.IsTablet && !itemB.IsTablet
                     && string.Equals(itemA.ItemId, itemB.ItemId, StringComparison.OrdinalIgnoreCase)
                     && itemA.Level == itemB.Level
                     && itemA.Level < MaxArtifactLevel)
            {
                itemB.Level = Mathf.Min(MaxArtifactLevel, itemB.Level + 1);
                SetSlot(a, null);
            }
            else
            {
                SetSlot(b, itemA);
                SetSlot(a, itemB);
            }

            Recalculate();
            return true;
        }

        public bool AddItemToTrayOrGrid(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            bool isTablet = TryParseTabletId(itemId, out _);
            if (!isTablet && GameCatalog.GetArtifact(itemId) == null) return false;

            var item = new GridItemInstance(itemId.ToLowerInvariant(), isTablet, 1);

            for (int i = 0; i < TraySize; i++)
            {
                if (Tray[i] == null)
                {
                    Tray[i] = item;
                    Recalculate();
                    return true;
                }
            }

            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    if (Board[x, y] == null)
                    {
                        Board[x, y] = item;
                        Recalculate();
                        return true;
                    }
                }
            }

            return false;
        }

        public void Recalculate()
        {
            Stats.AttackSpeedMult = 1f;
            Stats.SkillCdMult = 1f;
            Stats.GlobalCritBonus = 0f;
            Stats.ActiveArtifacts.Clear();

            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    ResetItemStats(Board[x, y]);
                }
            }
            for (int i = 0; i < TraySize; i++)
            {
                ResetItemStats(Tray[i]);
            }

            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    var tablet = Board[x, y];
                    if (tablet == null || !tablet.IsTablet) continue;
                    if (!TryParseTabletId(tablet.ItemId, out var tabletId)) continue;

                    var tabletDef = GameCatalog.GetTablet(tabletId);
                    for (int k = 0; k < tabletDef.Offsets.Length; k++)
                    {
                        int nx = x + tabletDef.Offsets[k].x;
                        int ny = y + tabletDef.Offsets[k].y;
                        if (nx < 0 || nx >= GridSize || ny < 0 || ny >= GridSize) continue;

                        var target = Board[nx, ny];
                        if (target == null || target.IsTablet) continue;

                        target.PowerMultiplier += tabletDef.PowerBonus;
                        target.RadiusMultiplier += tabletDef.RadiusBonus;
                        target.BonusCrit += tabletDef.CritBonus;
                        target.ActiveBuffCount += 1;
                        tablet.ActiveBuffCount += 1;
                    }
                }
            }

            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    var item = Board[x, y];
                    if (item == null || item.IsTablet) continue;

                    if (!Stats.ActiveArtifacts.TryGetValue(item.ItemId, out var existing)
                        || item.PowerMultiplier > existing.PowerMultiplier)
                    {
                        Stats.ActiveArtifacts[item.ItemId] = item;
                    }
                }
            }

            foreach (var kvp in Stats.ActiveArtifacts)
            {
                Stats.GlobalCritBonus += kvp.Value.BonusCrit;
            }

            if (Stats.ActiveArtifacts.TryGetValue("tempo", out var tempoInst))
            {
                var tempoDef = GameCatalog.GetArtifact("tempo");
                float tempoBonus = (tempoDef != null ? tempoDef.BaseValue : 0.20f) * tempoInst.PowerMultiplier;
                Stats.AttackSpeedMult = 1f + tempoBonus;
                Stats.SkillCdMult = Mathf.Max(0.35f, 1f / (1f + tempoBonus));
            }

            GameEvents.OnGridRecalculated?.Invoke();
        }

        private static void ResetItemStats(GridItemInstance item)
        {
            if (item == null) return;
            item.Level = Mathf.Clamp(item.Level, 1, MaxArtifactLevel);
            item.PowerMultiplier = item.IsTablet ? 1f : 1f + (item.Level - 1) * 0.5f;
            item.RadiusMultiplier = 1f;
            item.BonusCrit = 0f;
            item.ActiveBuffCount = 0;
        }

        public static bool TryParseTabletId(string itemId, out TabletId tabletId)
        {
            if (string.Equals(itemId, "north", StringComparison.OrdinalIgnoreCase))
            {
                tabletId = TabletId.North;
                return true;
            }
            if (string.Equals(itemId, "cross", StringComparison.OrdinalIgnoreCase))
            {
                tabletId = TabletId.Cross;
                return true;
            }
            if (string.Equals(itemId, "diag", StringComparison.OrdinalIgnoreCase))
            {
                tabletId = TabletId.Diag;
                return true;
            }
            tabletId = TabletId.North;
            return false;
        }
    }
}

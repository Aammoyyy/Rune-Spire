using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunaSpire
{
    public enum WeaponId
    {
        TwinRuneblades,
        AstralStaff
    }

    public enum CharacterId
    {
        Vanguard,
        Shadowblade,
        Arcanist
    }

    public enum WeaponAttackMode
    {
        Melee,
        Ranged
    }

    public enum ElementTag
    {
        None,
        Ember,
        Frost,
        Volt,
        Fang,
        Tempo,
        Prism
    }

    public enum TriggerType
    {
        OnHit,
        OnCrit,
        OnKill,
        OnDash,
        OnSkill,
        Passive
    }

    public enum TabletId
    {
        North,
        Cross,
        Diag
    }

    public enum EnemyId
    {
        Rusher,
        Archer,
        Golem,
        BossWarden
    }

    [Serializable]
    public sealed class WeaponDef
    {
        public readonly WeaponId Id;
        public readonly string Name;
        public readonly WeaponAttackMode Mode;
        public readonly float Damage;
        public readonly float AttackInterval;
        public readonly float Range;
        public readonly float ArcDegrees;
        public readonly float ProjectileSpeed;
        public readonly string SkillName;
        public readonly float SkillRadius;
        public readonly float SkillCooldown;
        public readonly float SkillDamageMultiplier;
        public readonly int SkillHitCount;
        public readonly float SkillDelay;
        public readonly Color AccentColor;

        public WeaponDef(
            WeaponId id,
            string name,
            WeaponAttackMode mode,
            float damage,
            float attackInterval,
            float range,
            float arcDegrees,
            float projectileSpeed,
            string skillName,
            float skillRadius,
            float skillCooldown,
            float skillDamageMultiplier,
            int skillHitCount,
            float skillDelay,
            Color accentColor)
        {
            Id = id;
            Name = name;
            Mode = mode;
            Damage = damage;
            AttackInterval = attackInterval;
            Range = range;
            ArcDegrees = arcDegrees;
            ProjectileSpeed = projectileSpeed;
            SkillName = skillName;
            SkillRadius = skillRadius;
            SkillCooldown = skillCooldown;
            SkillDamageMultiplier = skillDamageMultiplier;
            SkillHitCount = skillHitCount;
            SkillDelay = skillDelay;
            AccentColor = accentColor;
        }
    }

    [Serializable]
    public sealed class ArtifactDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly ElementTag ElementTag;
        public readonly TriggerType TriggerType;
        public readonly float BaseValue;
        public readonly float BaseRadius;
        public readonly Color Color;
        public readonly int Cost;
        public readonly string Description;

        public ArtifactDef(
            string id,
            string name,
            ElementTag elementTag,
            TriggerType triggerType,
            float baseValue,
            float baseRadius,
            Color color,
            int cost,
            string description)
        {
            Id = id;
            Name = name;
            ElementTag = elementTag;
            TriggerType = triggerType;
            BaseValue = baseValue;
            BaseRadius = baseRadius;
            Color = color;
            Cost = cost;
            Description = description;
        }
    }

    [Serializable]
    public sealed class TabletDef
    {
        public readonly TabletId Id;
        public readonly string Name;
        public readonly Vector2Int[] Offsets;
        public readonly float PowerBonus;
        public readonly float RadiusBonus;
        public readonly float CritBonus;
        public readonly string Description;

        public TabletDef(
            TabletId id,
            string name,
            Vector2Int[] offsets,
            float powerBonus,
            float radiusBonus,
            float critBonus,
            string description)
        {
            Id = id;
            Name = name;
            Offsets = offsets;
            PowerBonus = powerBonus;
            RadiusBonus = radiusBonus;
            CritBonus = critBonus;
            Description = description;
        }
    }

    [Serializable]
    public sealed class EnemyDef
    {
        public readonly EnemyId Id;
        public readonly string Name;
        public readonly float MaxHp;
        public readonly float MoveSpeed;
        public readonly float Damage;
        public readonly Color Color;

        public EnemyDef(EnemyId id, string name, float maxHp, float moveSpeed, float damage, Color color)
        {
            Id = id;
            Name = name;
            MaxHp = maxHp;
            MoveSpeed = moveSpeed;
            Damage = damage;
            Color = color;
        }
    }

    public static class GameCatalog
    {
        public static readonly WeaponDef TwinRuneblades = new WeaponDef(
            id: WeaponId.TwinRuneblades,
            name: "Twin Runeblades",
            mode: WeaponAttackMode.Melee,
            damage: 14f,
            attackInterval: 0.26f,
            range: 2.8f,
            arcDegrees: 120f,
            projectileSpeed: 0f,
            skillName: "Whirlwind",
            skillRadius: 3.5f,
            skillCooldown: 4.5f,
            skillDamageMultiplier: 0.85f,
            skillHitCount: 4,
            skillDelay: 0f,
            accentColor: new Color(0.25f, 0.9f, 1f, 1f));

        public static readonly WeaponDef AstralStaff = new WeaponDef(
            id: WeaponId.AstralStaff,
            name: "Astral Staff",
            mode: WeaponAttackMode.Ranged,
            damage: 16f,
            attackInterval: 0.40f,
            range: 18f,
            arcDegrees: 0f,
            projectileSpeed: 18f,
            skillName: "Arcane Nova",
            skillRadius: 3.8f,
            skillCooldown: 5.5f,
            skillDamageMultiplier: 2.5f,
            skillHitCount: 1,
            skillDelay: 0.35f,
            accentColor: new Color(0.75f, 0.45f, 1f, 1f));

        public static readonly IReadOnlyList<WeaponDef> Weapons = new[]
        {
            TwinRuneblades,
            AstralStaff
        };

        public static readonly IReadOnlyList<ArtifactDef> Artifacts = new[]
        {
            new ArtifactDef("ember", "Ember Core", ElementTag.Ember, TriggerType.OnHit, 6f, 2.2f, new Color(1f, 0.42f, 0.15f), 20, "Applies Burn DoT on hit."),
            new ArtifactDef("frost", "Frost Shard", ElementTag.Frost, TriggerType.OnHit, 0.35f, 2.5f, new Color(0.35f, 0.85f, 1f), 20, "Slows enemies hit by attacks."),
            new ArtifactDef("volt", "Volt Coil", ElementTag.Volt, TriggerType.OnCrit, 12f, 4.0f, new Color(1f, 0.92f, 0.25f), 25, "Chains lightning to nearby foes on crit."),
            new ArtifactDef("fang", "Crimson Fang", ElementTag.Fang, TriggerType.OnKill, 4f, 0f, new Color(0.95f, 0.2f, 0.32f), 25, "Restores HP on enemy kill."),
            new ArtifactDef("tempo", "Tempo Feather", ElementTag.Tempo, TriggerType.OnDash, 0.20f, 0f, new Color(0.45f, 1f, 0.65f), 22, "Boosts attack speed after dashing."),
            new ArtifactDef("prism", "Astral Prism", ElementTag.Prism, TriggerType.OnSkill, 18f, 3.2f, new Color(0.82f, 0.45f, 1f), 30, "Releases an arcane pulse on weapon skill.")
        };

        public static readonly IReadOnlyList<TabletDef> Tablets = new[]
        {
            new TabletDef(
                TabletId.North,
                "North Spire",
                new[] { new Vector2Int(0, -1) },
                powerBonus: 0.50f,
                radiusBonus: 0f,
                critBonus: 0f,
                description: "(0,-1): +50% Power"),
            new TabletDef(
                TabletId.Cross,
                "Cardinal Cross",
                new[] { new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(-1, 0) },
                powerBonus: 0.25f,
                radiusBonus: 0f,
                critBonus: 0.08f,
                description: "4 Cardinal: +25% Power, +8% Crit"),
            new TabletDef(
                TabletId.Diag,
                "Diagonal Star",
                new[] { new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) },
                powerBonus: 0f,
                radiusBonus: 0.30f,
                critBonus: 0.15f,
                description: "4 Diagonal: +30% Radius, +15% Crit")
        };

        public static readonly IReadOnlyList<EnemyDef> Enemies = new[]
        {
            new EnemyDef(EnemyId.Rusher, "Rusher", 45f, 4.8f, 10f, new Color(0.95f, 0.35f, 0.3f)),
            new EnemyDef(EnemyId.Archer, "Archer", 38f, 3.4f, 12f, new Color(0.95f, 0.72f, 0.25f)),
            new EnemyDef(EnemyId.Golem, "Golem", 110f, 2.2f, 20f, new Color(0.55f, 0.6f, 0.72f)),
            new EnemyDef(EnemyId.BossWarden, "Boss Warden", 500f, 3.0f, 25f, new Color(0.85f, 0.2f, 0.85f))
        };

        public static WeaponDef GetWeapon(WeaponId id)
        {
            return id == WeaponId.AstralStaff ? AstralStaff : TwinRuneblades;
        }

        public static ArtifactDef GetArtifact(string id)
        {
            for (int i = 0; i < Artifacts.Count; i++)
            {
                if (string.Equals(Artifacts[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return Artifacts[i];
            }
            return null;
        }

        public static TabletDef GetTablet(TabletId id)
        {
            for (int i = 0; i < Tablets.Count; i++)
            {
                if (Tablets[i].Id == id)
                    return Tablets[i];
            }
            return Tablets[0];
        }

        public static EnemyDef GetEnemy(EnemyId id)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].Id == id)
                    return Enemies[i];
            }
            return Enemies[0];
        }

        public static readonly IReadOnlyList<CharacterDef> Characters = new[]
        {
            new CharacterDef(
                CharacterId.Vanguard,
                "Iron Vanguard",
                "Armored frontline knight with high vitality.",
                maxHp: 130f,
                moveSpeed: 6.6f,
                damageMultiplier: 1.0f,
                bodyColor: new Color(0.22f, 0.30f, 0.44f),
                visorColor: new Color(1.0f, 0.82f, 0.28f),
                cloakColor: new Color(0.65f, 0.18f, 0.22f)),
            new CharacterDef(
                CharacterId.Shadowblade,
                "Shadowblade",
                "Agile duelist with fast movement and lethal strikes.",
                maxHp: 90f,
                moveSpeed: 8.2f,
                damageMultiplier: 1.15f,
                bodyColor: new Color(0.14f, 0.14f, 0.22f),
                visorColor: new Color(0.25f, 0.95f, 1.0f),
                cloakColor: new Color(0.10f, 0.42f, 0.65f)),
            new CharacterDef(
                CharacterId.Arcanist,
                "Rune Arcanist",
                "Glass-cannon channeler with amplified runic power.",
                maxHp: 100f,
                moveSpeed: 7.2f,
                damageMultiplier: 1.25f,
                bodyColor: new Color(0.28f, 0.16f, 0.36f),
                visorColor: new Color(1.0f, 0.42f, 0.22f),
                cloakColor: new Color(0.45f, 0.18f, 0.68f))
        };

        public static CharacterDef GetCharacter(CharacterId id)
        {
            for (int i = 0; i < Characters.Count; i++)
            {
                if (Characters[i].Id == id)
                    return Characters[i];
            }
            return Characters[0];
        }
    }

    [Serializable]
    public sealed class CharacterDef
    {
        public readonly CharacterId Id;
        public readonly string Name;
        public readonly string Description;
        public readonly float MaxHp;
        public readonly float MoveSpeed;
        public readonly float DamageMultiplier;
        public readonly Color BodyColor;
        public readonly Color VisorColor;
        public readonly Color CloakColor;

        public CharacterDef(
            CharacterId id,
            string name,
            string description,
            float maxHp,
            float moveSpeed,
            float damageMultiplier,
            Color bodyColor,
            Color visorColor,
            Color cloakColor)
        {
            Id = id;
            Name = name;
            Description = description;
            MaxHp = maxHp;
            MoveSpeed = moveSpeed;
            DamageMultiplier = damageMultiplier;
            BodyColor = bodyColor;
            VisorColor = visorColor;
            CloakColor = cloakColor;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunaSpire
{
    public enum Faction
    {
        Player,
        Enemy
    }

    public interface IDamageable
    {
        Faction Faction { get; }
        Transform Transform { get; }
        bool IsAlive { get; }
        void TakeDamage(DamageResult result);
    }

    public struct DamageContext
    {
        public GameObject Attacker;
        public Faction AttackerFaction;
        public IDamageable Target;
        public float BaseDamage;
        public Vector3 HitPoint;
        public Vector3 KnockbackDir;
        public float KnockbackForce;
        public float CritChance;
        public float CritMultiplier;
        public ElementTag Element;
        public bool IsSkill;
        public bool CanTriggerRelics;
    }

    public struct DamageResult
    {
        public GameObject Attacker;
        public Faction AttackerFaction;
        public IDamageable Target;
        public float FinalDamage;
        public bool IsCrit;
        public Vector3 HitPoint;
        public Vector3 KnockbackDir;
        public float KnockbackForce;
        public ElementTag Element;
        public bool IsSkill;
    }

    public sealed class StatusEffectHandler : MonoBehaviour
    {
        private IDamageable _damageable;
        private Renderer[] _renderers;
        private Color[] _baseColors;

        private float _burnTimer;
        private float _burnDps;
        private float _burnTickAccum;
        private GameObject _burnAttacker;

        private float _slowTimer;
        private float _slowFactor = 1f;

        public float MoveSpeedMultiplier => _slowTimer > 0f ? _slowFactor : 1f;
        public bool IsBurning => _burnTimer > 0f;
        public bool IsSlowed => _slowTimer > 0f;

        private void Awake()
        {
            _damageable = GetComponent<IDamageable>();
            CacheRenderers();
        }

        public void CacheRenderers()
        {
            _renderers = GetComponentsInChildren<Renderer>();
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].material != null)
                {
                    _baseColors[i] = _renderers[i].material.color;
                }
            }
        }

        public void ApplyBurn(float dps, float duration, GameObject attacker = null)
        {
            _burnDps = Mathf.Max(_burnDps, dps);
            _burnTimer = Mathf.Max(_burnTimer, duration);
            _burnAttacker = attacker;
            RefreshTint();
        }

        public void ApplySlow(float speedMultiplier, float duration)
        {
            _slowFactor = Mathf.Min(_slowFactor, Mathf.Clamp(speedMultiplier, 0.2f, 1f));
            _slowTimer = Mathf.Max(_slowTimer, duration);
            RefreshTint();
        }

        private void Update()
        {
            bool dirty = false;

            if (_burnTimer > 0f)
            {
                _burnTimer -= Time.deltaTime;
                _burnTickAccum += Time.deltaTime;
                if (_burnTickAccum >= 0.5f)
                {
                    _burnTickAccum -= 0.5f;
                    if (_damageable != null && _damageable.IsAlive)
                    {
                        CombatPipeline.ApplyDamage(new DamageContext
                        {
                            Attacker = _burnAttacker,
                            AttackerFaction = Faction.Player,
                            Target = _damageable,
                            BaseDamage = _burnDps * 0.5f,
                            HitPoint = transform.position + Vector3.up * 0.8f,
                            Element = ElementTag.Ember,
                            CanTriggerRelics = false
                        });
                    }
                }
                if (_burnTimer <= 0f)
                {
                    _burnDps = 0f;
                    dirty = true;
                }
            }

            if (_slowTimer > 0f)
            {
                _slowTimer -= Time.deltaTime;
                if (_slowTimer <= 0f)
                {
                    _slowFactor = 1f;
                    dirty = true;
                }
            }

            if (dirty) RefreshTint();
        }

        private void RefreshTint()
        {
            if (_renderers == null) return;
            Color tint = Color.white;
            if (_burnTimer > 0f && _slowTimer > 0f) tint = new Color(0.85f, 0.65f, 0.9f);
            else if (_burnTimer > 0f) tint = new Color(1f, 0.55f, 0.35f);
            else if (_slowTimer > 0f) tint = new Color(0.45f, 0.85f, 1f);

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null || _renderers[i].material == null) continue;
                Color target = _baseColors[i] * tint;
                _renderers[i].material.color = target;
                if (_renderers[i].material.HasProperty("_BaseColor"))
                {
                    _renderers[i].material.SetColor("_BaseColor", target);
                }
            }
        }
    }

    public sealed class Projectile : MonoBehaviour
    {
        private Faction _ownerFaction;
        private GameObject _attacker;
        private Vector3 _direction;
        private float _speed;
        private float _damage;
        private float _radius;
        private float _remainingLifetime;
        private Color _color;
        private bool _canTriggerRelics;
        private bool _initialized;

        public void Initialize(
            Faction ownerFaction,
            GameObject attacker,
            Vector3 direction,
            float speed,
            float damage,
            float radius,
            float lifetime,
            Color color,
            bool canTriggerRelics = true)
        {
            _ownerFaction = ownerFaction;
            _attacker = attacker;
            _direction = new Vector3(direction.x, 0f, direction.z).normalized;
            if (_direction.sqrMagnitude < 0.001f) _direction = Vector3.forward;
            _speed = speed;
            _damage = damage;
            _radius = radius;
            _remainingLifetime = lifetime;
            _color = color;
            _canTriggerRelics = canTriggerRelics;
            _initialized = true;
            transform.forward = _direction;
        }

        private void Update()
        {
            if (!_initialized) return;

            float step = _speed * Time.deltaTime;
            transform.position += _direction * step;
            _remainingLifetime -= Time.deltaTime;

            Collider[] hits = Physics.OverlapSphere(transform.position, _radius);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i];
                if (col == null) continue;

                if (col.GetComponentInParent<WallMarker>() != null)
                {
                    if (_ownerFaction == Faction.Player)
                        VisualFactory.SpawnStaffImpactEffect(transform.position, _color, _radius >= 0.52f);
                    else
                        VisualFactory.SpawnHitBurst(transform.position, _color, 0.45f);
                    Destroy(gameObject);
                    return;
                }

                var target = col.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive && target.Faction != _ownerFaction)
                {
                    CombatPipeline.ApplyDamage(new DamageContext
                    {
                        Attacker = _attacker,
                        AttackerFaction = _ownerFaction,
                        Target = target,
                        BaseDamage = _damage,
                        HitPoint = transform.position,
                        KnockbackDir = _direction,
                        KnockbackForce = 2.5f,
                        CritChance = 0.1f,
                        CritMultiplier = 1.6f,
                        Element = ElementTag.Prism,
                        IsSkill = false,
                        CanTriggerRelics = _canTriggerRelics
                    });
                    if (_ownerFaction == Faction.Player)
                        VisualFactory.SpawnStaffImpactEffect(transform.position, _color, _radius >= 0.52f);
                    else
                        VisualFactory.SpawnHitBurst(transform.position, _color, 0.55f);
                    Destroy(gameObject);
                    return;
                }
            }

            if (_remainingLifetime <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }

    public static class CombatPipeline
    {
        // Phase 2 Relic Grid hooks
        public static Func<DamageContext, DamageContext> OnModifyDamageContext;
        public static Action<DamageResult> OnPostDamageRelicHook;
        private static int _playerHitCounter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnModifyDamageContext = null;
            OnPostDamageRelicHook = null;
            _playerHitCounter = 0;
        }

        public static void RegisterRelicHooks()
        {
            _playerHitCounter = 0;
            OnModifyDamageContext = ModifyContextWithGrid;
            OnPostDamageRelicHook = HandlePostDamageRelics;
            GameEvents.OnEntityKilled -= HandleEntityKilled;
            GameEvents.OnEntityKilled += HandleEntityKilled;
        }

        private static DamageContext ModifyContextWithGrid(DamageContext ctx)
        {
            if (ctx.AttackerFaction == Faction.Player && RelicGridSystem.Instance != null)
            {
                ctx.CritChance += RelicGridSystem.Instance.Stats.GlobalCritBonus;
            }
            return ctx;
        }

        private static void HandlePostDamageRelics(DamageResult result)
        {
            if (result.AttackerFaction != Faction.Player || RelicGridSystem.Instance == null) return;
            var stats = RelicGridSystem.Instance.Stats;

            // Ember (OnHit3): fire AoE burst + Burn 3s
            _playerHitCounter++;
            if (_playerHitCounter % 3 == 0 && stats.TryGetArtifact("ember", out var ember))
            {
                var def = GameCatalog.GetArtifact("ember");
                float dmg = (def != null ? def.BaseValue : 6f) * ember.PowerMultiplier;
                float rad = (def != null ? def.BaseRadius : 2.2f) * ember.RadiusMultiplier;
                Vector3 center = result.Target != null && result.Target.Transform != null
                    ? result.Target.Transform.position
                    : result.HitPoint;
                Color emberColor = def != null ? def.Color : new Color(1f, 0.42f, 0.15f);
                VisualFactory.SpawnHitBurst(center + Vector3.up * 0.6f, emberColor, rad * 0.7f);

                Collider[] hits = Physics.OverlapSphere(center, rad);
                var hitTargets = new HashSet<IDamageable>();
                for (int i = 0; i < hits.Length; i++)
                {
                    var t = hits[i].GetComponentInParent<IDamageable>();
                    if (t == null || !t.IsAlive || t.Faction != Faction.Enemy) continue;
                    if (!hitTargets.Add(t)) continue;

                    ApplyDamage(new DamageContext
                    {
                        Attacker = result.Attacker,
                        AttackerFaction = Faction.Player,
                        Target = t,
                        BaseDamage = dmg,
                        HitPoint = t.Transform.position + Vector3.up * 1.1f,
                        Element = ElementTag.Ember,
                        CanTriggerRelics = false
                    });

                    var status = t.Transform.GetComponentInParent<StatusEffectHandler>();
                    if (status != null)
                    {
                        status.ApplyBurn(dmg, 3f, result.Attacker);
                    }
                }
            }

            // Volt (OnCrit): chain lightning to up to 2 nearest enemies + VFX burst
            if (result.IsCrit && stats.TryGetArtifact("volt", out var volt))
            {
                var def = GameCatalog.GetArtifact("volt");
                float dmg = (def != null ? def.BaseValue : 12f) * volt.PowerMultiplier;
                float rad = (def != null ? def.BaseRadius : 4.0f) * volt.RadiusMultiplier;
                Vector3 origin = result.Target != null && result.Target.Transform != null
                    ? result.Target.Transform.position
                    : result.HitPoint;
                Color voltColor = def != null ? def.Color : new Color(1f, 0.92f, 0.25f);

                Collider[] hits = Physics.OverlapSphere(origin, rad);
                var candidates = new List<(IDamageable target, float distSq)>();
                var seen = new HashSet<IDamageable>();
                for (int i = 0; i < hits.Length; i++)
                {
                    var t = hits[i].GetComponentInParent<IDamageable>();
                    if (t == null || !t.IsAlive || t.Faction != Faction.Enemy || t == result.Target) continue;
                    if (!seen.Add(t)) continue;
                    float dSq = (t.Transform.position - origin).sqrMagnitude;
                    candidates.Add((t, dSq));
                }
                candidates.Sort((a, b) => a.distSq.CompareTo(b.distSq));

                int count = Mathf.Min(2, candidates.Count);
                for (int i = 0; i < count; i++)
                {
                    var t = candidates[i].target;
                    VisualFactory.SpawnHitBurst(t.Transform.position + Vector3.up * 0.9f, voltColor, 0.65f);
                    ApplyDamage(new DamageContext
                    {
                        Attacker = result.Attacker,
                        AttackerFaction = Faction.Player,
                        Target = t,
                        BaseDamage = dmg,
                        HitPoint = t.Transform.position + Vector3.up * 1.1f,
                        Element = ElementTag.Volt,
                        CanTriggerRelics = false
                    });
                }
            }
        }

        private static void HandleEntityKilled(IDamageable victim, DamageResult result)
        {
            if (result.AttackerFaction != Faction.Player || RelicGridSystem.Instance == null) return;
            if (!RelicGridSystem.Instance.Stats.TryGetArtifact("fang", out var fang)) return;

            PlayerController player = result.Attacker != null ? result.Attacker.GetComponent<PlayerController>() : null;
            if (player != null && player.IsAlive)
            {
                float healAmount = 5f * fang.PowerMultiplier;
                player.Heal(healAmount);
                VisualFactory.SpawnFloatingText(player.transform.position + Vector3.up * 1.4f, $"+{Mathf.RoundToInt(healAmount)}", new Color(0.35f, 1f, 0.55f));
            }
        }

        public static DamageResult ApplyDamage(DamageContext ctx)
        {
            if (ctx.Target == null || !ctx.Target.IsAlive) return default;

            if (ctx.AttackerFaction == Faction.Enemy)
            {
                ctx.BaseDamage *= RunSelection.GetEnemyDamageScale();
            }

            if (OnModifyDamageContext != null)
            {
                ctx = OnModifyDamageContext.Invoke(ctx);
            }

            float critChance = Mathf.Clamp01(ctx.CritChance);
            float critMult = ctx.CritMultiplier > 1f ? ctx.CritMultiplier : 1.6f;
            bool isCrit = UnityEngine.Random.value < critChance;
            float rawDamage = ctx.BaseDamage * (isCrit ? critMult : 1f);
            float finalDamage = Mathf.Max(1f, Mathf.Round(rawDamage));

            var result = new DamageResult
            {
                Attacker = ctx.Attacker,
                AttackerFaction = ctx.AttackerFaction,
                Target = ctx.Target,
                FinalDamage = finalDamage,
                IsCrit = isCrit,
                HitPoint = ctx.HitPoint,
                KnockbackDir = ctx.KnockbackDir,
                KnockbackForce = ctx.KnockbackForce,
                Element = ctx.Element,
                IsSkill = ctx.IsSkill
            };

            ctx.Target.TakeDamage(result);

            if (ctx.AttackerFaction == Faction.Player)
            {
                ProceduralSfx.Instance?.PlayHit(isCrit);
                if (isCrit)
                {
                    GameStateManager.Instance?.TriggerHitstop(0.035f);
                }
            }
            else if (ctx.Target.Faction == Faction.Player)
            {
                ProceduralSfx.Instance?.PlayHit(false);
            }

            Color textColor = isCrit ? new Color(1f, 0.85f, 0.2f) : Color.white;
            if (ctx.Element == ElementTag.Ember) textColor = new Color(1f, 0.5f, 0.2f);
            else if (ctx.Element == ElementTag.Frost) textColor = new Color(0.45f, 0.9f, 1f);
            else if (ctx.Element == ElementTag.Volt) textColor = new Color(1f, 0.92f, 0.25f);
            else if (ctx.Element == ElementTag.Prism) textColor = new Color(0.85f, 0.55f, 1f);

            string label = isCrit ? $"{Mathf.RoundToInt(finalDamage)}!" : Mathf.RoundToInt(finalDamage).ToString();
            VisualFactory.SpawnFloatingText(ctx.HitPoint, label, textColor);

            GameEvents.OnDamageDealt?.Invoke(result);

            if (ctx.CanTriggerRelics)
            {
                OnPostDamageRelicHook?.Invoke(result);
            }

            if (!ctx.Target.IsAlive)
            {
                GameEvents.OnEntityKilled?.Invoke(ctx.Target, result);
            }

            return result;
        }
    }

    public sealed class CombatDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHp = 300f;

        private float _hp;
        private Renderer _renderer;
        private Material _mat;
        private Color _baseColor = new Color(0.75f, 0.3f, 0.28f);
        private float _flashTimer;

        public Faction Faction => Faction.Enemy;
        public Transform Transform => transform;
        public bool IsAlive => true;

        private void Awake()
        {
            _hp = maxHp;
            _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null)
            {
                _mat = new Material(VisualFactory.GetSafeLitShader());
                _mat.color = _baseColor;
                if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", _baseColor);
                _renderer.material = _mat;
            }
            if (GetComponent<StatusEffectHandler>() == null)
            {
                gameObject.AddComponent<StatusEffectHandler>();
            }
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && _mat != null)
                {
                    _mat.color = _baseColor;
                    if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", _baseColor);
                }
            }
        }

        public void TakeDamage(DamageResult result)
        {
            _hp -= result.FinalDamage;
            _flashTimer = 0.1f;
            if (_mat != null)
            {
                _mat.color = Color.white;
                if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", Color.white);
            }
            VisualFactory.SpawnHitBurst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.8f, 0.35f), 0.55f);

            if (_hp <= 0f)
            {
                _hp = maxHp;
                VisualFactory.SpawnFloatingText(transform.position + Vector3.up * 0.8f, "RESET", new Color(0.4f, 1f, 0.65f));
            }
        }
    }
}

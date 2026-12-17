using System;
using UnityEngine;
using UnityEngine.UI;

namespace RunaSpire
{
    public enum EnemyState
    {
        Idle,
        Chase,
        Telegraph,
        Attack,
        Stunned,
        Dead
    }

    [RequireComponent(typeof(CharacterController))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        public Faction Faction => Faction.Enemy;
        public Transform Transform => transform;
        public bool IsAlive => State != EnemyState.Dead && CurrentHp > 0f;
        public EnemyState State { get; protected set; } = EnemyState.Chase;

        public float MaxHp { get; protected set; }
        public float CurrentHp { get; protected set; }
        protected float MoveSpeed;
        protected float AttackDamage;
        protected int CoinReward = 6;

        protected CharacterController Cc;
        protected StatusEffectHandler Status;
        protected Transform PlayerTarget;
        protected PlayerController PlayerCtrl;

        protected float StateTimer;
        protected float AttackCooldownTimer;
        protected Vector3 LockedAimDir = Vector3.forward;

        private Renderer[] _renderers;
        private Color[] _origColors;
        private float _flashTimer;
        private Image _hpFill;
        private Transform _hpCanvasTransform;

        public event Action<EnemyBase> OnDiedEvent;

        public virtual void Initialize(Transform playerTarget, float hpScale = 1f)
        {
            PlayerTarget = playerTarget;
            PlayerCtrl = playerTarget != null ? playerTarget.GetComponent<PlayerController>() : null;
            Cc = GetComponent<CharacterController>();
            Status = GetComponent<StatusEffectHandler>() ?? gameObject.AddComponent<StatusEffectHandler>();

            ConfigureStats(hpScale);
            BuildVisuals();
            CacheRenderers();
            BuildHealthBar();
            State = EnemyState.Chase;
        }

        protected abstract void ConfigureStats(float hpScale);
        protected abstract void BuildVisuals();
        protected abstract void TickAI(float dt);

        private void CacheRenderers()
        {
            _renderers = GetComponentsInChildren<Renderer>();
            _origColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].material != null)
                {
                    _origColors[i] = _renderers[i].material.color;
                }
            }
            Status?.CacheRenderers();
        }

        private void BuildHealthBar()
        {
            var canvasGo = new GameObject("HpBar");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            _hpCanvasTransform = canvasGo.transform;

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(100f, 14f);
            rt.localScale = Vector3.one * 0.012f;

            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bg = bgGo.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.08f, 0.1f, 0.85f);
            var bgRt = bg.rectTransform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bgGo.transform, false);
            _hpFill = fillGo.AddComponent<Image>();
            _hpFill.color = new Color(0.95f, 0.28f, 0.28f, 1f);
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;
            _hpFill.fillOrigin = 0;
            var fillRt = _hpFill.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
        }

        protected virtual void Update()
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (_hpCanvasTransform != null && Camera.main != null)
            {
                _hpCanvasTransform.rotation = Camera.main.transform.rotation;
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    RestoreRendererColors();
                }
            }

            if (State == EnemyState.Dead) return;
            if (AttackCooldownTimer > 0f) AttackCooldownTimer -= Time.deltaTime;

            TickAI(Time.deltaTime);
        }

        public virtual void TakeDamage(DamageResult result)
        {
            if (!IsAlive) return;

            CurrentHp = Mathf.Max(0f, CurrentHp - result.FinalDamage);
            if (_hpFill != null)
            {
                _hpFill.fillAmount = Mathf.Clamp01(CurrentHp / Mathf.Max(1f, MaxHp));
            }

            _flashTimer = 0.09f;
            SetRendererColors(Color.white);

            if (result.KnockbackForce > 0.1f && result.KnockbackDir.sqrMagnitude > 0.001f && Cc != null)
            {
                Cc.Move(result.KnockbackDir.normalized * (result.KnockbackForce * 0.08f));
                ClampY();
            }

            if (CurrentHp <= 0f)
            {
                Die();
            }
        }

        protected virtual void Die()
        {
            if (State == EnemyState.Dead) return;
            State = EnemyState.Dead;
            VisualFactory.SpawnHitBurst(transform.position + Vector3.up * 0.8f, new Color(1f, 0.78f, 0.25f), 0.85f);

            if (PlayerCtrl != null)
            {
                PlayerCtrl.AddCoins(CoinReward);
                VisualFactory.SpawnFloatingText(transform.position + Vector3.up * 1.1f, $"+{CoinReward}g", new Color(1f, 0.88f, 0.25f));
            }

            GameEvents.OnEnemyDied?.Invoke(this, CoinReward);
            OnDiedEvent?.Invoke(this);
            Destroy(gameObject, 0.05f);
        }

        protected void MoveTowards(Vector3 dir, float speed, float dt)
        {
            if (Cc == null) return;
            float slow = Status != null ? Status.MoveSpeedMultiplier : 1f;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude > 0.001f)
            {
                flat.Normalize();
                Cc.Move(flat * (speed * slow * dt));
                ClampY();
            }
        }

        protected void FaceDirection(Vector3 dir, float dt)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(flat.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, dt * 14f);
            }
        }

        protected void ClampY()
        {
            if (Mathf.Abs(transform.position.y) > 0.01f)
            {
                Vector3 p = transform.position;
                p.y = 0f;
                transform.position = p;
            }
        }

        protected Vector3 FlatDirToPlayer(out float distance)
        {
            if (PlayerTarget == null)
            {
                distance = 999f;
                return Vector3.forward;
            }
            Vector3 d = PlayerTarget.position - transform.position;
            d.y = 0f;
            distance = d.magnitude;
            return distance > 0.001f ? d / distance : Vector3.forward;
        }

        protected void DealDamageToPlayer(float damage, float knockback)
        {
            if (PlayerCtrl == null || !PlayerCtrl.IsAlive) return;
            Vector3 kbDir = (PlayerTarget.position - transform.position);
            kbDir.y = 0f;
            CombatPipeline.ApplyDamage(new DamageContext
            {
                Attacker = gameObject,
                AttackerFaction = Faction.Enemy,
                Target = PlayerCtrl,
                BaseDamage = damage,
                HitPoint = PlayerTarget.position + Vector3.up * 0.9f,
                KnockbackDir = kbDir.normalized,
                KnockbackForce = knockback,
                CritChance = 0f,
                Element = ElementTag.None,
                CanTriggerRelics = false
            });
        }

        private void SetRendererColors(Color c)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null || _renderers[i].material == null) continue;
                _renderers[i].material.color = c;
                if (_renderers[i].material.HasProperty("_BaseColor")) _renderers[i].material.SetColor("_BaseColor", c);
            }
        }

        private void RestoreRendererColors()
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null || _renderers[i].material == null) continue;
                _renderers[i].material.color = _origColors[i];
                if (_renderers[i].material.HasProperty("_BaseColor")) _renderers[i].material.SetColor("_BaseColor", _origColors[i]);
            }
        }
    }

    public sealed class EnemyRusher : EnemyBase
    {
        private const float AttackRange = 2.0f;
        private const float TelegraphDuration = 0.45f;
        private const float LungeRadius = 1.9f;

        protected override void ConfigureStats(float hpScale)
        {
            MaxHp = 45f * hpScale;
            CurrentHp = MaxHp;
            MoveSpeed = 4.6f;
            AttackDamage = 10f;
            CoinReward = 5;
            Cc.height = 1.6f;
            Cc.radius = 0.4f;
            Cc.center = new Vector3(0f, 0.8f, 0f);
        }

        protected override void BuildVisuals()
        {
            if (VisualFactory.CreateEnemyVisual(EnemyId.Rusher, transform, out _) != null) return;
            var def = GameCatalog.GetEnemy(EnemyId.Rusher);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.8f, 0.7f);
            body.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(def.Color);

            var eyes = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(eyes.GetComponent<Collider>());
            eyes.transform.SetParent(transform, false);
            eyes.transform.localPosition = new Vector3(0f, 1.25f, 0.3f);
            eyes.transform.localScale = new Vector3(0.42f, 0.14f, 0.18f);
            eyes.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(new Color(1f, 0.9f, 0.2f), 2f);
        }

        protected override void TickAI(float dt)
        {
            Vector3 toPlayer = FlatDirToPlayer(out float dist);

            switch (State)
            {
                case EnemyState.Chase:
                    FaceDirection(toPlayer, dt);
                    MoveTowards(toPlayer, MoveSpeed, dt);
                    if (dist <= AttackRange && AttackCooldownTimer <= 0f)
                    {
                        LockedAimDir = toPlayer;
                        State = EnemyState.Telegraph;
                        StateTimer = TelegraphDuration;
                        Vector3 strikePos = transform.position + LockedAimDir * 1.1f;
                        VisualFactory.SpawnTelegraphDisc(strikePos, LungeRadius, TelegraphDuration, new Color(1f, 0.2f, 0.2f));
                    }
                    break;

                case EnemyState.Telegraph:
                    FaceDirection(LockedAimDir, dt);
                    StateTimer -= dt;
                    if (StateTimer <= 0f)
                    {
                        State = EnemyState.Attack;
                        StateTimer = 0.16f;
                        Vector3 strikePos = transform.position + LockedAimDir * 1.1f;
                        VisualFactory.SpawnHitBurst(strikePos + Vector3.up * 0.6f, new Color(1f, 0.35f, 0.2f), LungeRadius * 0.65f);
                        if (PlayerTarget != null && Vector3.Distance(strikePos, PlayerTarget.position) <= LungeRadius + 0.4f)
                        {
                            DealDamageToPlayer(AttackDamage, 3f);
                        }
                    }
                    break;

                case EnemyState.Attack:
                    MoveTowards(LockedAimDir, MoveSpeed * 1.8f, dt);
                    StateTimer -= dt;
                    if (StateTimer <= 0f)
                    {
                        AttackCooldownTimer = 1.0f;
                        State = EnemyState.Chase;
                    }
                    break;
            }
        }
    }

    public sealed class EnemyArcher : EnemyBase
    {
        private const float PreferredMinDist = 7.0f;
        private const float PreferredMaxDist = 9.0f;
        private const float TelegraphDuration = 0.65f;

        protected override void ConfigureStats(float hpScale)
        {
            MaxHp = 38f * hpScale;
            CurrentHp = MaxHp;
            MoveSpeed = 3.2f;
            AttackDamage = 12f;
            CoinReward = 6;
            Cc.height = 1.7f;
            Cc.radius = 0.38f;
            Cc.center = new Vector3(0f, 0.85f, 0f);
        }

        protected override void BuildVisuals()
        {
            if (VisualFactory.CreateEnemyVisual(EnemyId.Archer, transform, out _) != null) return;
            var def = GameCatalog.GetEnemy(EnemyId.Archer);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.62f, 0.9f, 0.62f);
            body.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(def.Color);

            var hood = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(hood.GetComponent<Collider>());
            hood.transform.SetParent(transform, false);
            hood.transform.localPosition = new Vector3(0f, 1.55f, 0.05f);
            hood.transform.localScale = new Vector3(0.45f, 0.35f, 0.48f);
            hood.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(new Color(0.95f, 0.85f, 0.3f), 1.4f);
        }

        protected override void TickAI(float dt)
        {
            Vector3 toPlayer = FlatDirToPlayer(out float dist);

            switch (State)
            {
                case EnemyState.Chase:
                    FaceDirection(toPlayer, dt);
                    if (dist < PreferredMinDist)
                    {
                        MoveTowards(-toPlayer, MoveSpeed, dt);
                    }
                    else if (dist > PreferredMaxDist)
                    {
                        MoveTowards(toPlayer, MoveSpeed, dt);
                    }

                    if (dist <= 13f && AttackCooldownTimer <= 0f)
                    {
                        LockedAimDir = toPlayer;
                        State = EnemyState.Telegraph;
                        StateTimer = TelegraphDuration;
                        Quaternion rot = Quaternion.LookRotation(LockedAimDir, Vector3.up);
                        Vector3 mid = transform.position + LockedAimDir * 6.5f;
                        VisualFactory.SpawnTelegraphRect(mid, rot, new Vector2(0.55f, 13f), TelegraphDuration, new Color(1f, 0.25f, 0.2f));
                    }
                    break;

                case EnemyState.Telegraph:
                    FaceDirection(LockedAimDir, dt);
                    StateTimer -= dt;
                    if (StateTimer <= 0f)
                    {
                        FireEnemyBolt();
                        AttackCooldownTimer = 1.6f;
                        State = EnemyState.Chase;
                    }
                    break;
            }
        }

        private void FireEnemyBolt()
        {
            var projGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projGo.name = "ArcherBolt";
            Destroy(projGo.GetComponent<Collider>());
            projGo.transform.position = transform.position + LockedAimDir * 0.7f + Vector3.up * 1.0f;
            projGo.transform.localScale = Vector3.one * 0.35f;
            Color c = new Color(1f, 0.35f, 0.25f);
            projGo.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(c, 2.2f);

            var proj = projGo.AddComponent<Projectile>();
            proj.Initialize(Faction.Enemy, gameObject, LockedAimDir, 15f, AttackDamage, 0.38f, 1.5f, c, false);
        }
    }

    public sealed class EnemyGolem : EnemyBase
    {
        private const float TriggerRange = 9.0f;
        private const float TelegraphDuration = 0.80f;
        private const float ChargeDuration = 0.65f;
        private const float ChargeSpeed = 14.5f;
        private const float StunDuration = 1.5f;
        private bool _hitPlayerThisCharge;

        protected override void ConfigureStats(float hpScale)
        {
            MaxHp = 110f * hpScale;
            CurrentHp = MaxHp;
            MoveSpeed = 2.6f;
            AttackDamage = 18f;
            CoinReward = 12;
            Cc.height = 2.2f;
            Cc.radius = 0.65f;
            Cc.center = new Vector3(0f, 1.1f, 0f);
        }

        protected override void BuildVisuals()
        {
            if (VisualFactory.CreateEnemyVisual(EnemyId.Golem, transform, out _) != null) return;
            var def = GameCatalog.GetEnemy(EnemyId.Golem);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            body.transform.localScale = new Vector3(1.25f, 1.85f, 1.05f);
            body.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(def.Color);

            var core = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(transform, false);
            core.transform.localPosition = new Vector3(0f, 1.35f, 0.48f);
            core.transform.localScale = new Vector3(0.55f, 0.35f, 0.18f);
            core.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(new Color(1f, 0.35f, 0.2f), 2.2f);
        }

        protected override void TickAI(float dt)
        {
            Vector3 toPlayer = FlatDirToPlayer(out float dist);

            switch (State)
            {
                case EnemyState.Chase:
                    FaceDirection(toPlayer, dt);
                    MoveTowards(toPlayer, MoveSpeed, dt);
                    if (dist <= TriggerRange && AttackCooldownTimer <= 0f)
                    {
                        LockedAimDir = toPlayer;
                        State = EnemyState.Telegraph;
                        StateTimer = TelegraphDuration;
                        Quaternion rot = Quaternion.LookRotation(LockedAimDir, Vector3.up);
                        float pathLen = ChargeSpeed * ChargeDuration;
                        Vector3 mid = transform.position + LockedAimDir * (pathLen * 0.5f);
                        VisualFactory.SpawnTelegraphRect(mid, rot, new Vector2(1.4f, pathLen), TelegraphDuration, new Color(1f, 0.18f, 0.18f));
                    }
                    break;

                case EnemyState.Telegraph:
                    FaceDirection(LockedAimDir, dt);
                    StateTimer -= dt;
                    if (StateTimer <= 0f)
                    {
                        _hitPlayerThisCharge = false;
                        State = EnemyState.Attack;
                        StateTimer = ChargeDuration;
                    }
                    break;

                case EnemyState.Attack:
                    Cc.Move(LockedAimDir * (ChargeSpeed * dt));
                    ClampY();

                    if (!_hitPlayerThisCharge && PlayerTarget != null && Vector3.Distance(transform.position, PlayerTarget.position) <= 1.55f)
                    {
                        _hitPlayerThisCharge = true;
                        DealDamageToPlayer(AttackDamage, 6f);
                    }

                    if (CheckWallImpact())
                    {
                        State = EnemyState.Stunned;
                        StateTimer = StunDuration;
                        VisualFactory.SpawnFloatingText(transform.position + Vector3.up * 1.6f, "STUNNED!", new Color(1f, 0.9f, 0.25f));
                        VisualFactory.SpawnHitBurst(transform.position + Vector3.up * 1.0f, new Color(1f, 0.8f, 0.3f), 1.1f);
                        return;
                    }

                    StateTimer -= dt;
                    if (StateTimer <= 0f)
                    {
                        AttackCooldownTimer = 2.0f;
                        State = EnemyState.Chase;
                    }
                    break;

                case EnemyState.Stunned:
                    StateTimer -= dt;
                    if (StateTimer <= 0f)
                    {
                        AttackCooldownTimer = 1.8f;
                        State = EnemyState.Chase;
                    }
                    break;
            }
        }

        private bool CheckWallImpact()
        {
            Vector3 probe = transform.position + LockedAimDir * 0.7f + Vector3.up * 0.8f;
            Collider[] hits = Physics.OverlapSphere(probe, 0.65f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].GetComponentInParent<WallMarker>() != null)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

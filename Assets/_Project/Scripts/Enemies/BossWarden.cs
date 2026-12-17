using System.Collections;
using UnityEngine;

namespace RunaSpire
{
    public sealed class BossWarden : EnemyBase
    {
        private const float TelegraphDuration = 0.7f;
        private const float BaseAttackCooldown = 1.6f;
        private const float CleaveRadius = 4.6f;
        private const float DelayedRingRadius = 2.6f;
        private const float DelayedRingDelay = 0.85f;
        private const float LaserHalfLength = 11.5f;
        private const float LaserRotateSpeed = 48f;

        private int _phase = 1;
        private int _attackIndex;
        private int _activeAttack;
        private Renderer _coreRenderer;
        private GameObject _laserRoot;
        private float _laserTouchCd;

        protected override void ConfigureStats(float hpScale)
        {
            MaxHp = 500f * hpScale;
            CurrentHp = MaxHp;
            MoveSpeed = 3.8f;
            AttackDamage = 20f;
            CoinReward = 50;
            Cc.height = 3.2f;
            Cc.radius = 1.0f;
            Cc.center = new Vector3(0f, 1.6f, 0f);
        }

        public override void Initialize(Transform playerTarget, float hpScale = 1f)
        {
            base.Initialize(playerTarget, hpScale);
            AttackCooldownTimer = 1.0f;
            GameEvents.OnBossHealthChanged?.Invoke(CurrentHp, MaxHp, _phase);
        }

        protected override void BuildVisuals()
        {
            if (VisualFactory.CreateEnemyVisual(EnemyId.BossWarden, transform, out _coreRenderer) != null) return;
            var def = GameCatalog.GetEnemy(EnemyId.BossWarden);
            Color bodyColor = def != null ? def.Color : new Color(0.32f, 0.12f, 0.2f);
            var bodyMat = VisualFactory.CreateMaterial(bodyColor);
            var trimMat = VisualFactory.CreateMaterial(new Color(0.16f, 0.14f, 0.22f));
            var coreMat = VisualFactory.CreateMaterial(new Color(1f, 0.32f, 0.15f), 2.5f);

            var torso = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(torso.GetComponent<Collider>());
            torso.transform.SetParent(transform, false);
            torso.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            torso.transform.localScale = new Vector3(1.8f, 2.4f, 1.4f);
            torso.GetComponent<Renderer>().sharedMaterial = bodyMat;

            var leftPauldron = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(leftPauldron.GetComponent<Collider>());
            leftPauldron.transform.SetParent(transform, false);
            leftPauldron.transform.localPosition = new Vector3(-1.25f, 2.35f, 0f);
            leftPauldron.transform.localScale = new Vector3(0.8f, 0.9f, 1.1f);
            leftPauldron.GetComponent<Renderer>().sharedMaterial = trimMat;

            var rightPauldron = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(rightPauldron.GetComponent<Collider>());
            rightPauldron.transform.SetParent(transform, false);
            rightPauldron.transform.localPosition = new Vector3(1.25f, 2.35f, 0f);
            rightPauldron.transform.localScale = new Vector3(0.8f, 0.9f, 1.1f);
            rightPauldron.GetComponent<Renderer>().sharedMaterial = trimMat;

            var crown = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(crown.GetComponent<Collider>());
            crown.transform.SetParent(transform, false);
            crown.transform.localPosition = new Vector3(0f, 3.05f, 0f);
            crown.transform.localScale = new Vector3(1.05f, 0.55f, 1.05f);
            crown.GetComponent<Renderer>().sharedMaterial = trimMat;

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(transform, false);
            core.transform.localPosition = new Vector3(0f, 1.75f, 0.65f);
            core.transform.localScale = Vector3.one * 0.72f;
            _coreRenderer = core.GetComponent<Renderer>();
            _coreRenderer.sharedMaterial = coreMat;
        }

        public override void TakeDamage(DamageResult result)
        {
            if (!IsAlive) return;
            base.TakeDamage(result);
            GameEvents.OnBossHealthChanged?.Invoke(CurrentHp, MaxHp, _phase);

            if (_phase == 1 && IsAlive && CurrentHp <= MaxHp * 0.5f)
            {
                EnterPhase2();
            }
        }

        private void EnterPhase2()
        {
            _phase = 2;
            if (_coreRenderer != null)
            {
                _coreRenderer.sharedMaterial = VisualFactory.CreateMaterial(new Color(1f, 0.15f, 0.55f), 3.4f);
            }
            VisualFactory.SpawnHitBurst(transform.position + Vector3.up * 1.4f, new Color(1f, 0.2f, 0.6f), 4.8f);
            VisualFactory.SpawnFloatingText(transform.position + Vector3.up * 2.6f, "PHASE II!", new Color(1f, 0.25f, 0.55f));
            ProceduralSfx.Instance?.PlayBossRoar();
            AddCameraShake(0.65f);
            SpawnRotatingLasers();
            GameEvents.OnBossHealthChanged?.Invoke(CurrentHp, MaxHp, _phase);
        }

        private void SpawnRotatingLasers()
        {
            if (_laserRoot != null) return;
            _laserRoot = new GameObject("BossRotatingLasers");
            _laserRoot.transform.position = new Vector3(0f, 0.85f, 0f);
            var laserMat = VisualFactory.CreateMaterial(new Color(1f, 0.18f, 0.45f), 3.0f);

            for (int i = 0; i < 2; i++)
            {
                var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                beam.name = $"LaserBeam_{i}";
                Destroy(beam.GetComponent<Collider>());
                beam.transform.SetParent(_laserRoot.transform, false);
                float sign = i == 0 ? 1f : -1f;
                beam.transform.localPosition = new Vector3(0f, 0f, sign * (LaserHalfLength * 0.5f));
                beam.transform.localScale = new Vector3(0.3f, 0.3f, LaserHalfLength);
                beam.GetComponent<Renderer>().sharedMaterial = laserMat;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }
            if (!IsAlive || _laserRoot == null) return;

            _laserRoot.transform.Rotate(0f, LaserRotateSpeed * Time.deltaTime, 0f);
            if (_laserTouchCd > 0f) _laserTouchCd -= Time.deltaTime;

            if (_laserTouchCd <= 0f && PlayerTarget != null)
            {
                Vector3 center = _laserRoot.transform.position;
                Vector3 playerFlat = new Vector3(PlayerTarget.position.x, center.y, PlayerTarget.position.z);
                Vector3 toPlayer = playerFlat - center;
                Vector3 axis = _laserRoot.transform.forward;
                float along = Vector3.Dot(toPlayer, axis);
                if (Mathf.Abs(along) <= LaserHalfLength)
                {
                    float perp = (toPlayer - axis * along).magnitude;
                    if (perp <= 0.65f)
                    {
                        _laserTouchCd = 0.45f;
                        DealDamageToPlayer(12f, 2f);
                    }
                }
            }
        }

        protected override void TickAI(float dt)
        {
            Vector3 toPlayer = FlatDirToPlayer(out float dist);

            switch (State)
            {
                case EnemyState.Chase:
                    FaceDirection(toPlayer, dt);
                    if (dist > 3.2f)
                    {
                        MoveTowards(toPlayer, MoveSpeed, dt);
                    }
                    if (AttackCooldownTimer <= 0f)
                    {
                        BeginNextAttack(toPlayer);
                    }
                    break;

                case EnemyState.Telegraph:
                    FaceDirection(LockedAimDir, dt);
                    StateTimer -= dt;
                    if (StateTimer <= 0f)
                    {
                        ExecuteActiveAttack();
                        float cdMult = _phase == 2 ? 0.75f : 1f;
                        AttackCooldownTimer = BaseAttackCooldown * cdMult;
                        State = EnemyState.Chase;
                    }
                    break;
            }
        }

        private void BeginNextAttack(Vector3 toPlayer)
        {
            _activeAttack = _attackIndex;
            _attackIndex = (_attackIndex + 1) % 3;
            LockedAimDir = toPlayer;
            State = EnemyState.Telegraph;
            StateTimer = TelegraphDuration;

            if (_activeAttack == 0)
            {
                VisualFactory.SpawnTelegraphDisc(transform.position, CleaveRadius, TelegraphDuration, new Color(1f, 0.15f, 0.15f));
            }
            else if (_activeAttack == 1)
            {
                Quaternion rot = Quaternion.LookRotation(LockedAimDir, Vector3.up);
                Vector3 mid = transform.position + LockedAimDir * 6.5f;
                VisualFactory.SpawnTelegraphRect(mid, rot, new Vector2(2.6f, 13f), TelegraphDuration, new Color(1f, 0.25f, 0.2f));
            }
            else
            {
                VisualFactory.SpawnTelegraphDisc(transform.position, 2.2f, TelegraphDuration, new Color(1f, 0.45f, 0.15f));
            }
        }

        private void ExecuteActiveAttack()
        {
            if (_activeAttack == 0)
            {
                VisualFactory.SpawnHitBurst(transform.position + Vector3.up * 0.8f, new Color(1f, 0.22f, 0.18f), CleaveRadius * 0.85f);
                ProceduralSfx.Instance?.PlayExplosion();
                AddCameraShake(0.32f);
                if (PlayerTarget != null && Vector3.Distance(transform.position, PlayerTarget.position) <= CleaveRadius)
                {
                    DealDamageToPlayer(20f, 6f);
                }
            }
            else if (_activeAttack == 1)
            {
                FireBulletFan();
            }
            else
            {
                SpawnDelayedRings();
            }
        }

        private void FireBulletFan()
        {
            Color c = new Color(1f, 0.35f, 0.2f);
            for (int i = -2; i <= 2; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 15f, 0f) * LockedAimDir;
                var projGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGo.name = "BossBolt";
                Destroy(projGo.GetComponent<Collider>());
                projGo.transform.position = transform.position + dir * 1.1f + Vector3.up * 1.1f;
                projGo.transform.localScale = Vector3.one * 0.42f;
                projGo.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(c, 2.4f);

                var proj = projGo.AddComponent<Projectile>();
                proj.Initialize(Faction.Enemy, gameObject, dir, 14.5f, 16f, 0.42f, 1.8f, c, false);
            }
        }

        private void SpawnDelayedRings()
        {
            Vector3 p0 = PlayerTarget != null ? PlayerTarget.position : transform.position + LockedAimDir * 5f;
            p0.y = 0f;
            Vector3 offset = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 2.6f;
            Vector3 p1 = ClampToArena(p0 + offset);
            StartCoroutine(DelayedRingRoutine(ClampToArena(p0)));
            StartCoroutine(DelayedRingRoutine(p1));
        }

        private IEnumerator DelayedRingRoutine(Vector3 pos)
        {
            VisualFactory.SpawnTelegraphDisc(pos, DelayedRingRadius, DelayedRingDelay, new Color(1f, 0.2f, 0.12f));
            yield return new WaitForSeconds(DelayedRingDelay);
            if (!IsAlive) yield break;

            VisualFactory.SpawnHitBurst(pos + Vector3.up * 0.5f, new Color(1f, 0.35f, 0.15f), DelayedRingRadius * 0.8f);
            ProceduralSfx.Instance?.PlayExplosion();
            AddCameraShake(0.28f);
            if (PlayerTarget != null && Vector3.Distance(pos, PlayerTarget.position) <= DelayedRingRadius)
            {
                DealDamageToPlayer(22f, 5f);
            }
        }

        private static Vector3 ClampToArena(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -10.5f, 10.5f);
            p.z = Mathf.Clamp(p.z, -10.5f, 10.5f);
            p.y = 0f;
            return p;
        }

        private static void AddCameraShake(float amount)
        {
            if (Camera.main != null)
            {
                Camera.main.GetComponent<CameraRig>()?.AddShake(amount);
            }
        }

        protected override void Die()
        {
            if (_laserRoot != null) Destroy(_laserRoot);
            GameEvents.OnBossBarVisibleChanged?.Invoke(false);
            ProceduralSfx.Instance?.PlayExplosion();
            AddCameraShake(0.75f);
            base.Die();
            if (RunSelection.SelectedDifficulty != DifficultyMode.Endless)
            {
                GameStateManager.Instance?.SetState(GameState.Ended);
                GameEvents.OnRunVictory?.Invoke();
            }
        }

        private void OnDestroy()
        {
            if (_laserRoot != null) Destroy(_laserRoot);
        }
    }
}

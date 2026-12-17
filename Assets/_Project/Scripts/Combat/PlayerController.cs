using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RunaSpire
{
    public sealed class CameraRig : MonoBehaviour
    {
        private Transform _target;
        private float _shakeAmount;
        private Vector3 _smoothLookAhead;
        private bool _previewMode;
        private float _previewYaw;
        private readonly Plane _groundPlane = new Plane(Vector3.up, Vector3.zero);

        private const float PitchDegrees = 50f;
        private const float Distance = 14.5f;
        private const float MaxLookAhead = 1.5f;
        private const float FollowSmooth = 12f;

        public void SetTarget(Transform target)
        {
            _target = target;
            if (_target != null)
            {
                UpdateCameraTransform(1f);
            }
        }

        public void SetPreviewMode(bool enabled)
        {
            _previewMode = enabled;
            if (enabled)
            {
                _previewYaw = 180f;
            }
            else if (_target != null)
            {
                var vis = _target.Find("PlayerVisual");
                if (vis != null) vis.localRotation = Quaternion.identity;
                UpdateCameraTransform(1f);
            }
        }

        public void AddShake(float amount)
        {
            _shakeAmount = Mathf.Clamp(_shakeAmount + amount, 0f, 1.2f);
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            if (_previewMode)
            {
                float dt = Time.unscaledDeltaTime;
                _previewYaw += dt * 38f;
                var vis = _target.Find("PlayerVisual");
                if (vis != null) vis.localRotation = Quaternion.Euler(0f, _previewYaw, 0f);
                Vector3 focus = _target.position + new Vector3(0f, 0.75f, 0f);
                Vector3 desiredPos = _target.position + new Vector3(0f, 2.0f, 4.2f);
                transform.position = Vector3.Lerp(transform.position, desiredPos, Mathf.Clamp01(dt * 8f));
                transform.LookAt(focus);
                return;
            }
            UpdateCameraTransform(Time.deltaTime * FollowSmooth);
        }

        private void UpdateCameraTransform(float lerpT)
        {
            Vector3 desiredLookAhead = Vector3.zero;
            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(GameInput.MousePosition);
                if (_groundPlane.Raycast(ray, out float enter))
                {
                    Vector3 hit = ray.GetPoint(enter);
                    Vector3 delta = hit - _target.position;
                    delta.y = 0f;
                    desiredLookAhead = Vector3.ClampMagnitude(delta * 0.25f, MaxLookAhead);
                }
            }

            _smoothLookAhead = Vector3.Lerp(_smoothLookAhead, desiredLookAhead, Mathf.Clamp01(lerpT));

            Quaternion rot = Quaternion.Euler(PitchDegrees, 0f, 0f);
            Vector3 backOffset = rot * (Vector3.back * Distance);
            Vector3 basePos = _target.position + _smoothLookAhead + backOffset;

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeAmount > 0.001f)
            {
                shakeOffset = Random.insideUnitSphere * (_shakeAmount * 0.35f);
                _shakeAmount = Mathf.Max(0f, _shakeAmount - Time.deltaTime * 4.5f);
            }

            transform.position = Vector3.Lerp(transform.position, basePos, Mathf.Clamp01(lerpT)) + shakeOffset;
            transform.rotation = rot;
        }
    }

    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour, IDamageable
    {
        private CharacterController _cc;
        private CameraRig _cameraRig;
        private readonly Plane _aimPlane = new Plane(Vector3.up, Vector3.zero);

        // Stats
        public float MaxHp { get; private set; } = 100f;
        public float CurrentHp { get; private set; } = 100f;
        public int Coins { get; private set; } = 25;
        public WeaponId CurrentWeapon { get; private set; } = WeaponId.TwinRuneblades;
        public int DashCharges { get; private set; } = 2;
        public int MaxDashCharges => 2;
        public float SkillCooldownRemaining => _skillCooldownTimer;
        public float SkillCooldownDuration => GameCatalog.GetWeapon(CurrentWeapon).SkillCooldown
            * (RelicGridSystem.Instance != null ? RelicGridSystem.Instance.Stats.SkillCdMult : 1f);

        // IDamageable
        public Faction Faction => Faction.Player;
        public Transform Transform => transform;
        public bool IsAlive => CurrentHp > 0f;

        // Movement & Dash
        private float _moveSpeed = 7.2f;
        private float _damageMultiplier = 1.0f;
        private const float DashDistance = 4.5f;
        private const float DashDuration = 0.18f;
        private const float DashIFrames = 0.22f;
        private const float DashRegenTime = 2.0f;
        private float _dashTimer;
        private float _iFrameTimer;
        private float _dashRegenTimer;
        private Vector3 _dashDir;
        private Vector3 _aimDir = Vector3.forward;

        // Combat & Combo
        private static readonly float[] ComboMultipliers = { 1.0f, 1.15f, 1.6f };
        private int _comboIndex;
        private float _comboResetTimer;
        private float _attackCooldownTimer;
        private float _attackBufferTimer;
        private float _skillCooldownTimer;
        private bool _isWhirlwinding;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _cc.height = 1.8f;
            _cc.radius = 0.4f;
            _cc.center = new Vector3(0f, 0.9f, 0f);
            CurrentHp = MaxHp;
        }

        public void BindCameraRig(CameraRig rig)
        {
            _cameraRig = rig;
        }

        public void PreviewCharacter(CharacterId characterId)
        {
            var charDef = GameCatalog.GetCharacter(characterId);
            var oldVisual = transform.Find("PlayerVisual");
            Quaternion prevRot = oldVisual != null ? oldVisual.localRotation : Quaternion.identity;
            if (oldVisual != null) Destroy(oldVisual.gameObject);
            var vis = VisualFactory.CreatePlayerVisual(transform, charDef);
            vis.transform.localRotation = prevRot;
            BindVisualComponents(vis);
        }

        public void ApplyLoadout(CharacterId characterId, WeaponId weaponId)
        {
            var charDef = GameCatalog.GetCharacter(characterId);
            MaxHp = charDef.MaxHp;
            CurrentHp = MaxHp;
            _moveSpeed = charDef.MoveSpeed;
            _damageMultiplier = charDef.DamageMultiplier;
            CurrentWeapon = weaponId;
            _comboIndex = 0;

            var oldVisual = transform.Find("PlayerVisual");
            if (oldVisual != null) Destroy(oldVisual.gameObject);
            var vis = VisualFactory.CreatePlayerVisual(transform, charDef);
            BindVisualComponents(vis);

            GameEvents.OnPlayerHealthChanged?.Invoke(CurrentHp, MaxHp);
            GameEvents.OnWeaponSwitched?.Invoke(CurrentWeapon);
        }

        private VisualFactory.CharacterMotionAnim _motionAnim;
        private GameObject _heldWeaponGo;

        private void BindVisualComponents(GameObject visualRoot)
        {
            _motionAnim = visualRoot != null ? visualRoot.GetComponentInChildren<VisualFactory.CharacterMotionAnim>() : null;
            RefreshHeldWeapon();
        }

        private void RefreshHeldWeapon()
        {
            if (_heldWeaponGo != null) Destroy(_heldWeaponGo);
            Transform parent = _motionAnim != null ? _motionAnim.transform : transform.Find("PlayerVisual");
            if (parent == null) parent = transform;
            _heldWeaponGo = VisualFactory.CreateHeldWeapon(CurrentWeapon, parent);
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Coins += amount;
            GameEvents.OnCoinsChanged?.Invoke(Coins);
        }

        public bool SpendCoins(int amount)
        {
            if (amount <= 0 || Coins < amount) return false;
            Coins -= amount;
            GameEvents.OnCoinsChanged?.Invoke(Coins);
            return true;
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || !IsAlive) return;
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
            GameEvents.OnPlayerHealthChanged?.Invoke(CurrentHp, MaxHp);
        }

        public void TakeDamage(DamageResult result)
        {
            if (!IsAlive || _iFrameTimer > 0f) return;
            CurrentHp = Mathf.Max(0f, CurrentHp - result.FinalDamage);
            GameEvents.OnPlayerHealthChanged?.Invoke(CurrentHp, MaxHp);
            _cameraRig?.AddShake(0.35f);
            if (CurrentHp <= 0f)
            {
                GameStateManager.Instance?.SetState(GameState.Ended);
                GameEvents.OnRunDefeat?.Invoke();
            }
        }

        private void Update()
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }
            if (!IsAlive) return;

            UpdateTimers();
            UpdateAim();
            HandleWeaponSwitch();
            HandleDashInput();
            HandleMovement();
            HandleCombatInput();
        }

        private void UpdateTimers()
        {
            float dt = Time.deltaTime;
            if (_attackCooldownTimer > 0f) _attackCooldownTimer -= dt;
            if (_attackBufferTimer > 0f) _attackBufferTimer -= dt;
            if (_skillCooldownTimer > 0f) _skillCooldownTimer -= dt;
            if (_iFrameTimer > 0f) _iFrameTimer -= dt;
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) _comboIndex = 0;
            }

            if (DashCharges < MaxDashCharges)
            {
                _dashRegenTimer += dt;
                if (_dashRegenTimer >= DashRegenTime)
                {
                    _dashRegenTimer -= DashRegenTime;
                    DashCharges++;
                    GameEvents.OnDashChargesChanged?.Invoke(DashCharges, MaxDashCharges);
                }
            }
            else
            {
                _dashRegenTimer = 0f;
            }
        }

        private void UpdateAim()
        {
            if (Camera.main == null) return;
            Ray ray = Camera.main.ScreenPointToRay(GameInput.MousePosition);
            if (_aimPlane.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                Vector3 dir = hit - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                {
                    _aimDir = dir.normalized;
                    Quaternion targetRot = Quaternion.LookRotation(_aimDir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 22f);
                }
            }
        }

        private void HandleWeaponSwitch()
        {
            if (GameInput.GetKeyDown(KeyCode.Alpha1) && CurrentWeapon != WeaponId.TwinRuneblades)
            {
                CurrentWeapon = WeaponId.TwinRuneblades;
                _comboIndex = 0;
                RefreshHeldWeapon();
                GameEvents.OnWeaponSwitched?.Invoke(CurrentWeapon);
            }
            else if (GameInput.GetKeyDown(KeyCode.Alpha2) && CurrentWeapon != WeaponId.AstralStaff)
            {
                CurrentWeapon = WeaponId.AstralStaff;
                _comboIndex = 0;
                RefreshHeldWeapon();
                GameEvents.OnWeaponSwitched?.Invoke(CurrentWeapon);
            }
        }

        private void HandleDashInput()
        {
            if ((GameInput.GetKeyDown(KeyCode.Space) || GameInput.GetKeyDown(KeyCode.LeftShift)) && _dashTimer <= 0f && DashCharges > 0)
            {
                Vector3 dashOrigin = transform.position;
                Vector3 moveInput = GetMoveInput();
                _dashDir = moveInput.sqrMagnitude > 0.01f ? moveInput : _aimDir;
                _dashTimer = DashDuration;
                _iFrameTimer = DashIFrames;
                DashCharges--;
                GameEvents.OnDashChargesChanged?.Invoke(DashCharges, MaxDashCharges);
                ProceduralSfx.Instance?.PlayDash();
                VisualFactory.SpawnHitBurst(dashOrigin + Vector3.up * 0.6f, new Color(0.4f, 0.9f, 1f), 0.7f);
                TriggerFrostOnDash(dashOrigin);
            }
        }

        private void HandleMovement()
        {
            Vector3 motion;
            if (_dashTimer > 0f)
            {
                _dashTimer -= Time.deltaTime;
                float speed = DashDistance / DashDuration;
                motion = _dashDir * speed * Time.deltaTime;
            }
            else
            {
                motion = GetMoveInput() * (_moveSpeed * Time.deltaTime);
            }

            _cc.Move(motion);
            if (Mathf.Abs(transform.position.y) > 0.01f)
            {
                Vector3 pos = transform.position;
                pos.y = 0f;
                transform.position = pos;
            }
        }

        private static Vector3 GetMoveInput()
        {
            Vector2 axis = GameInput.GetMoveAxis();
            Vector3 dir = new Vector3(axis.x, 0f, axis.y);
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }

        private void HandleCombatInput()
        {
            if (GameInput.GetMouseButtonDown(0) || GameInput.GetMouseButton(0))
            {
                _attackBufferTimer = 0.15f;
            }

            if (_attackBufferTimer > 0f && _attackCooldownTimer <= 0f && !_isWhirlwinding)
            {
                _attackBufferTimer = 0f;
                PerformPrimaryAttack();
            }

            if (GameInput.GetMouseButtonDown(1) && _skillCooldownTimer <= 0f && !_isWhirlwinding)
            {
                _motionAnim?.TriggerAttackAnim(true);
                PerformWeaponSkill();
            }
        }

        private void PerformPrimaryAttack()
        {
            var def = GameCatalog.GetWeapon(CurrentWeapon);
            float mult = ComboMultipliers[_comboIndex] * _damageMultiplier;
            float dmg = def.Damage * mult;
            bool isHit3 = _comboIndex == 2;
            _motionAnim?.TriggerAttackAnim(isHit3);

            if (def.Mode == WeaponAttackMode.Melee)
            {
                ProceduralSfx.Instance?.PlaySwordSwing(isHit3);
                PerformMeleeArc(def, dmg, _comboIndex);
            }
            else
            {
                ProceduralSfx.Instance?.PlayStaffCast(isHit3);
                FireStaffProjectile(def, dmg, _comboIndex);
            }

            _comboIndex = (_comboIndex + 1) % ComboMultipliers.Length;
            _comboResetTimer = 0.85f;
            float atkSpeedMult = RelicGridSystem.Instance != null ? RelicGridSystem.Instance.Stats.AttackSpeedMult : 1f;
            _attackCooldownTimer = def.AttackInterval / Mathf.Max(0.1f, atkSpeedMult);
        }

        private void PerformMeleeArc(WeaponDef def, float damage, int comboIndex)
        {
            bool isHit3 = comboIndex == 2;
            Vector3 origin = transform.position;
            VisualFactory.SpawnSlashArc(origin, _aimDir, def.Range, def.ArcDegrees, def.AccentColor, comboIndex);

            Collider[] hits = Physics.OverlapSphere(origin, def.Range);
            var hitTargets = new HashSet<IDamageable>();
            float halfArc = def.ArcDegrees * 0.5f;

            for (int i = 0; i < hits.Length; i++)
            {
                var target = hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || target.Faction == Faction) continue;
                if (!hitTargets.Add(target)) continue;

                Vector3 toTarget = target.Transform.position - origin;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.001f && Vector3.Angle(_aimDir, toTarget.normalized) > halfArc)
                {
                    continue;
                }

                Vector3 hitPoint = target.Transform.position + Vector3.up * 0.9f;
                VisualFactory.SpawnSwordHitEffect(hitPoint, def.AccentColor, isHit3);
                CombatPipeline.ApplyDamage(new DamageContext
                {
                    Attacker = gameObject,
                    AttackerFaction = Faction,
                    Target = target,
                    BaseDamage = damage,
                    HitPoint = hitPoint,
                    KnockbackDir = toTarget.normalized,
                    KnockbackForce = 3f,
                    CritChance = 0.12f,
                    CritMultiplier = 1.6f,
                    Element = ElementTag.None,
                    IsSkill = false,
                    CanTriggerRelics = true
                });
            }

            if (hitTargets.Count > 0)
            {
                _cameraRig?.AddShake(isHit3 ? 0.28f : 0.16f);
                if (isHit3)
                {
                    GameStateManager.Instance?.TriggerHitstop(0.035f);
                }
            }
        }

        private void FireStaffProjectile(WeaponDef def, float damage, int comboIndex)
        {
            bool isHit3 = comboIndex == 2;
            Vector3 spawnPos = transform.position + _aimDir * 0.95f + Vector3.up * 1.05f;
            Color boltCol = isHit3 ? Color.Lerp(def.AccentColor, Color.white, 0.38f) : def.AccentColor;
            VisualFactory.SpawnStaffCastEffect(spawnPos, _aimDir, boltCol, comboIndex);

            var projGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projGo.name = "AstralBolt";
            Destroy(projGo.GetComponent<Collider>());
            projGo.transform.position = spawnPos;
            projGo.transform.localScale = Vector3.one * (isHit3 ? 0.44f : 0.34f);
            projGo.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(boltCol, isHit3 ? 3.2f : 2.6f);
            VisualFactory.AttachStaffBoltHalo(projGo, boltCol, isHit3);
            VisualFactory.AttachProjectileTrail(projGo, boltCol, isHit3 ? 0.42f : 0.28f, isHit3 ? 0.26f : 0.18f);

            var proj = projGo.AddComponent<Projectile>();
            proj.Initialize(Faction, gameObject, _aimDir, def.ProjectileSpeed, damage, isHit3 ? 0.56f : 0.45f, 1.4f, boltCol, true);
        }

        private void PerformWeaponSkill()
        {
            var def = GameCatalog.GetWeapon(CurrentWeapon);
            _skillCooldownTimer = SkillCooldownDuration;

            TriggerPrismOnSkill();

            if (CurrentWeapon == WeaponId.TwinRuneblades)
            {
                StartCoroutine(WhirlwindRoutine(def));
            }
            else
            {
                Vector3 cursorPos = GetCursorWorldPos();
                StartCoroutine(ArcaneNovaRoutine(def, cursorPos));
            }
        }

        private Vector3 GetCursorWorldPos()
        {
            if (Camera.main == null) return transform.position + _aimDir * 4f;
            Ray ray = Camera.main.ScreenPointToRay(GameInput.MousePosition);
            if (_aimPlane.Raycast(ray, out float enter))
            {
                return ray.GetPoint(enter);
            }
            return transform.position + _aimDir * 4f;
        }

        private IEnumerator WhirlwindRoutine(WeaponDef def)
        {
            _isWhirlwinding = true;
            float hitInterval = 0.13f;
            float totalDuration = hitInterval * def.SkillHitCount;
            VisualFactory.SpawnTelegraphDisc(transform.position, def.SkillRadius, totalDuration, def.AccentColor);
            VisualFactory.SpawnWhirlwindVfx(transform, def.SkillRadius, totalDuration, def.AccentColor);

            for (int hit = 0; hit < def.SkillHitCount; hit++)
            {
                if (!IsAlive) break;
                ProceduralSfx.Instance?.PlaySwing();
                VisualFactory.SpawnShockwaveRing(transform.position + Vector3.up * 0.12f, def.SkillRadius * 1.05f, 0.18f, def.AccentColor, 0.2f);
                VisualFactory.SpawnHitBurst(transform.position + Vector3.up * 0.8f, def.AccentColor, def.SkillRadius * 0.4f);
                DealRadialDamage(transform.position, def.SkillRadius, def.Damage * def.SkillDamageMultiplier * _damageMultiplier, ElementTag.None);
                _cameraRig?.AddShake(0.14f);
                yield return new WaitForSeconds(hitInterval);
            }
            _isWhirlwinding = false;
        }

        private IEnumerator ArcaneNovaRoutine(WeaponDef def, Vector3 center)
        {
            VisualFactory.SpawnTelegraphDisc(center, def.SkillRadius, def.SkillDelay, def.AccentColor);
            yield return new WaitForSeconds(def.SkillDelay);
            VisualFactory.SpawnArcaneNovaVfx(center, def.SkillRadius, def.AccentColor);
            VisualFactory.SpawnHitBurst(center + Vector3.up * 0.5f, def.AccentColor, def.SkillRadius * 0.7f);
            ProceduralSfx.Instance?.PlayExplosion();
            DealRadialDamage(center, def.SkillRadius, def.Damage * def.SkillDamageMultiplier * _damageMultiplier, ElementTag.Prism);
            _cameraRig?.AddShake(0.35f);
            GameStateManager.Instance?.TriggerHitstop(0.04f);
        }

        private void DealRadialDamage(Vector3 center, float radius, float damage, ElementTag element)
        {
            Collider[] hits = Physics.OverlapSphere(center, radius);
            var hitTargets = new HashSet<IDamageable>();
            for (int i = 0; i < hits.Length; i++)
            {
                var target = hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || target.Faction == Faction) continue;
                if (!hitTargets.Add(target)) continue;

                Vector3 dir = target.Transform.position - center;
                dir.y = 0f;
                CombatPipeline.ApplyDamage(new DamageContext
                {
                    Attacker = gameObject,
                    AttackerFaction = Faction,
                    Target = target,
                    BaseDamage = damage,
                    HitPoint = target.Transform.position + Vector3.up * 0.9f,
                    KnockbackDir = dir.normalized,
                    KnockbackForce = 4f,
                    CritChance = 0.15f,
                    CritMultiplier = 1.6f,
                    Element = element,
                    IsSkill = true,
                    CanTriggerRelics = true
                });
            }
        }

        private void TriggerFrostOnDash(Vector3 origin)
        {
            if (RelicGridSystem.Instance == null || !RelicGridSystem.Instance.Stats.TryGetArtifact("frost", out var frost))
            {
                return;
            }

            var def = GameCatalog.GetArtifact("frost");
            float rad = (def != null ? def.BaseRadius : 2.5f) * frost.RadiusMultiplier;
            float dmg = 4f * frost.PowerMultiplier;
            Color frostColor = def != null ? def.Color : new Color(0.35f, 0.85f, 1f);
            VisualFactory.SpawnHitBurst(origin + Vector3.up * 0.4f, frostColor, rad * 0.7f);

            Collider[] hits = Physics.OverlapSphere(origin, rad);
            var hitTargets = new HashSet<IDamageable>();
            for (int i = 0; i < hits.Length; i++)
            {
                var target = hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || target.Faction == Faction) continue;
                if (!hitTargets.Add(target)) continue;

                CombatPipeline.ApplyDamage(new DamageContext
                {
                    Attacker = gameObject,
                    AttackerFaction = Faction,
                    Target = target,
                    BaseDamage = dmg,
                    HitPoint = target.Transform.position + Vector3.up * 0.9f,
                    Element = ElementTag.Frost,
                    CanTriggerRelics = false
                });

                var status = target.Transform.GetComponentInParent<StatusEffectHandler>();
                if (status != null)
                {
                    status.ApplySlow(0.6f, 2.5f);
                }
            }
        }

        private void TriggerPrismOnSkill()
        {
            if (RelicGridSystem.Instance == null || !RelicGridSystem.Instance.Stats.TryGetArtifact("prism", out var prism))
            {
                return;
            }

            var def = GameCatalog.GetArtifact("prism");
            float dmg = (def != null ? def.BaseValue : 18f) * prism.PowerMultiplier;
            Color fireColor = new Color(1f, 0.48f, 0.18f);
            const int count = 6;
            for (int i = 0; i < count; i++)
            {
                float angle = i * (360f / count) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var projGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGo.name = "PrismFireBolt";
                Destroy(projGo.GetComponent<Collider>());
                projGo.transform.position = transform.position + dir * 0.75f + Vector3.up * 1.0f;
                projGo.transform.localScale = Vector3.one * 0.34f;
                projGo.GetComponent<Renderer>().sharedMaterial = VisualFactory.CreateMaterial(fireColor, 2.2f);
                VisualFactory.AttachProjectileTrail(projGo, fireColor, 0.22f, 0.15f);

                var proj = projGo.AddComponent<Projectile>();
                proj.Initialize(Faction, gameObject, dir, 15f, dmg, 0.4f, 1.1f, fireColor, false);
            }
        }
    }
}

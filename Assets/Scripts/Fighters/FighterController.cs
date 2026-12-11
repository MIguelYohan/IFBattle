using UnityEngine;

namespace IFBattle
{
    public enum FighterState
    {
        Idle,
        Walk,
        Crouch,
        Block,
        Attack,
        Hurt,
        Dash,
        Rush,
        Victory,
        Knockout
    }

    [System.Serializable]
    public class FighterSprites
    {
        public Sprite idle;
        public Sprite idle2;
        public Sprite walk;
        public Sprite walk2;
        public Sprite block;
        public Sprite hurt;
        public Sprite dash;
        public Sprite crouch;
        public Sprite victory;
        public Sprite knockout;
    }

    /// <summary>
    /// Nucleo da jogabilidade: le input, anda, vira para o oponente, ataca
    /// com hitbox por frame de sprite, bloqueia, da dash e reage a dano.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class FighterController : MonoBehaviour
    {
        [Header("Identidade")]
        public int playerIndex = 1;

        [HideInInspector] public int setupVersion;

        [Header("Referencias")]
        public FighterInput input;
        public FighterVisuals visuals;
        public FighterHealth health;
        public AttackHitbox attackHitbox;
        public FighterSprites sprites = new FighterSprites();
        public Transform opponent;
        public ArenaCamera arenaCamera;

        [Header("Ataques")]
        public AttackDefinition punchAttack = new AttackDefinition();
        public AttackDefinition kickAttack = new AttackDefinition();

        [Header("Habilidades especiais")]
        [Tooltip("Adicionado sozinho ao Jogador 2 (tecla U).")]
        public ThrowAbility throwAbility;
        [Tooltip("Adicionado sozinho ao Jogador 1 (tecla B).")]
        public SpeedRushAbility rushAbility;

        [Header("Movimento")]
        public float moveSpeed = 4.5f;
        public float dashSpeed = 13f;
        public float dashDuration = 0.18f;
        public float dashCooldown = 0.55f;
        public float arenaMinX = -7.6f;
        public float arenaMaxX = 7.6f;

        [Header("Hurtbox / Agachar")]
        public Vector2 crouchColliderSize = new Vector2(1.7f, 1.2f);
        public Vector2 crouchColliderOffset = new Vector2(0f, 0.6f);

        [Header("Feedback")]
        public Color blockFlashColor = new Color(0.55f, 0.9f, 1f);
        public Color hurtFlashColor = new Color(1f, 0.28f, 0.22f);

        [Header("Estado (leitura)")]
        public FighterState state = FighterState.Idle;
        public int facing = 1;

        public bool HasActiveHitbox => attackHitbox != null && attackHitbox.Active;
        public Rect ActiveHitboxRect => attackHitbox != null ? attackHitbox.WorldRect : default;
        public bool IsDefeated => state == FighterState.Knockout || (health != null && health.IsDefeated);

        /// <summary>True depois que o FightManager declarou o fim da luta.</summary>
        public bool FightOver => fightOver;

        /// <summary>True durante as travessias da super velocidade (o pinguim passa direto).</summary>
        public bool IsInvulnerable => rushInvulnerable;

        Rigidbody2D rb;
        BoxCollider2D hurtbox;
        Vector2 standingColliderSize = new Vector2(1.7f, 2.3f);
        Vector2 standingColliderOffset = new Vector2(0f, 1.15f);
        FighterController opponentController;
        float poseTimer;
        int poseIndex;
        float dashTimer;
        float dashCooldownTimer;
        float hurtTimer;
        float blockStunTimer;
        float knockbackVelocity;
        float blockKnockbackVelocity;
        AttackDefinition currentAttack;
        float attackTime;
        int attackFrameIndex = -1;
        bool attackHasHit;
        bool fightOver;

        enum RushPhase
        {
            None,
            Windup,
            Forward,
            Turn,
            Return,
            Recover
        }

        RushPhase rushPhase = RushPhase.None;
        float rushX;
        float rushTimer;
        float rushTrailTimer;
        float rushStartX;
        float rushTargetX;
        int rushDirection = 1;
        bool rushHasHit;
        bool rushInvulnerable;
        AttackDefinition rushAttack;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            hurtbox = GetComponent<BoxCollider2D>();
            if (hurtbox != null)
            {
                standingColliderSize = hurtbox.size;
                standingColliderOffset = hurtbox.offset;
            }
            if (input == null) input = GetComponent<FighterInput>();
            if (visuals == null) visuals = GetComponent<FighterVisuals>();
            if (health == null) health = GetComponent<FighterHealth>();
            if (arenaCamera == null) arenaCamera = ArenaCamera.Instance;

            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 0f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionY;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            }

            if (visuals != null) visuals.SetFacing(facing);
            if (attackHitbox != null) attackHitbox.Hide();
        }

        void Start()
        {
            if (opponent == null)
            {
                var others = FindObjectsByType<FighterController>(FindObjectsSortMode.None);
                for (int i = 0; i < others.Length; i++)
                {
                    if (others[i] != this)
                    {
                        opponent = others[i].transform;
                        opponentController = others[i];
                        break;
                    }
                }
            }
            else
            {
                opponentController = opponent.GetComponent<FighterController>();
            }

            if (arenaCamera == null) arenaCamera = ArenaCamera.Instance;

            FightManager.EnsureExists();
            SetupAbilities();
            SetState(FighterState.Idle, true);
        }

        void SetupAbilities()
        {
            if (playerIndex == 1)
            {
                if (rushAbility == null) rushAbility = GetComponent<SpeedRushAbility>();
                if (rushAbility == null) rushAbility = gameObject.AddComponent<SpeedRushAbility>();
            }
            else if (playerIndex == 2)
            {
                if (throwAbility == null) throwAbility = GetComponent<ThrowAbility>();
                if (throwAbility == null) throwAbility = gameObject.AddComponent<ThrowAbility>();
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            if (dashCooldownTimer > 0f) dashCooldownTimer -= dt;
            if (blockStunTimer > 0f) blockStunTimer -= dt;

            switch (state)
            {
                case FighterState.Idle:
                case FighterState.Walk:
                case FighterState.Crouch:
                case FighterState.Block:
                    UpdateGroundActions(dt);
                    break;
                case FighterState.Attack:
                    UpdateAttack(dt);
                    break;
                case FighterState.Hurt:
                    UpdateHurt(dt);
                    break;
                case FighterState.Dash:
                    UpdateDash(dt);
                    break;
                case FighterState.Rush:
                    UpdateRush(dt);
                    break;
                case FighterState.Victory:
                    SetVelocityX(0f);
                    break;
                case FighterState.Knockout:
                    knockbackVelocity = Mathf.MoveTowards(knockbackVelocity, 0f, 26f * dt);
                    SetVelocityX(knockbackVelocity);
                    break;
            }

            ClampToArena();
        }

        void UpdateGroundActions(float dt)
        {
            if (fightOver)
            {
                SetVelocityX(0f);
                return;
            }

            if (IsDefeated)
            {
                EnterKnockout(0f);
                return;
            }

            if (opponentController != null && opponentController.IsDefeated)
            {
                EnterVictory();
                return;
            }

            FaceOpponent();

            if (blockStunTimer > 0f)
            {
                blockKnockbackVelocity = Mathf.MoveTowards(blockKnockbackVelocity, 0f, 24f * dt);
                SetVelocityX(blockKnockbackVelocity);
                return;
            }

            if (input == null)
            {
                SetState(FighterState.Idle);
                SetVelocityX(0f);
                return;
            }

            // Prioridade: ataque > especiais > dash > bloqueio > agachar > andar
            if (input.ConsumePunch())
            {
                StartAttack(punchAttack);
                return;
            }

            if (input.ConsumeKick())
            {
                StartAttack(kickAttack);
                return;
            }

            // Habilidades especiais (P1 = super velocidade, P2 = arremesso).
            if (rushAbility != null && rushAbility.TryBegin())
            {
                StartRush();
                return;
            }

            if (throwAbility != null && throwAbility.TryBeginThrow())
            {
                StartThrow();
                return;
            }

            if (input.ConsumeDash() && dashCooldownTimer <= 0f)
            {
                StartDash();
                return;
            }

            if (input.BlockHeld)
            {
                if (state != FighterState.Block) SetState(FighterState.Block);
                SetVelocityX(0f);
                return;
            }

            if (input.DownHeld)
            {
                if (state != FighterState.Crouch) SetState(FighterState.Crouch);
                SetVelocityX(0f);
                return;
            }

            int moveX = input.MoveX;
            if (moveX != 0)
            {
                if (state != FighterState.Walk) SetState(FighterState.Walk);
                SetVelocityX(moveX * moveSpeed);

                poseTimer += dt;
                if (poseTimer >= 0.13f)
                {
                    poseTimer = 0f;
                    poseIndex ^= 1;
                    if (visuals != null)
                        visuals.SetPose(poseIndex == 0 ? sprites.walk : sprites.walk2);
                }
            }
            else
            {
                if (state != FighterState.Idle) SetState(FighterState.Idle);
                SetVelocityX(0f);

                poseTimer += dt;
                if (poseTimer >= 0.5f)
                {
                    poseTimer = 0f;
                    poseIndex ^= 1;
                    if (visuals != null)
                        visuals.SetPose(poseIndex == 0 ? sprites.idle : sprites.idle2);
                }
            }
        }

        void FaceOpponent()
        {
            if (opponent == null) return;

            float dx = opponent.position.x - transform.position.x;
            if (Mathf.Abs(dx) < 0.05f) return;

            int dir = dx > 0f ? 1 : -1;
            if (dir == facing) return;

            facing = dir;
            if (visuals != null) visuals.SetFacing(facing);
        }

        void SetState(FighterState newState, bool force = false)
        {
            if (!force && state == newState) return;

            state = newState;
            poseTimer = 0f;
            poseIndex = 0;
            UpdateHurtbox();

            if (visuals == null) return;

            switch (newState)
            {
                case FighterState.Idle: visuals.SetPose(sprites.idle); break;
                case FighterState.Walk: visuals.SetPose(sprites.walk); break;
                case FighterState.Crouch: visuals.SetPose(sprites.crouch); break;
                case FighterState.Block: visuals.SetPose(sprites.block); break;
                case FighterState.Hurt: visuals.SetPose(sprites.hurt); break;
                case FighterState.Dash: visuals.SetPose(sprites.dash); break;
                case FighterState.Rush: visuals.SetPose(sprites.dash != null ? sprites.dash : sprites.crouch); break;
                case FighterState.Victory: visuals.SetPose(sprites.victory != null ? sprites.victory : sprites.idle); break;
                case FighterState.Knockout: visuals.SetPose(sprites.knockout != null ? sprites.knockout : sprites.hurt); break;
            }
        }

        void UpdateHurtbox()
        {
            if (hurtbox == null) return;

            if (state == FighterState.Crouch)
            {
                hurtbox.size = crouchColliderSize;
                hurtbox.offset = crouchColliderOffset;
            }
            else
            {
                hurtbox.size = standingColliderSize;
                hurtbox.offset = standingColliderOffset;
            }
        }

        void SetVelocityX(float x)
        {
            if (rb != null)
                rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
        }

        void StartAttack(AttackDefinition attack)
        {
            if (attack == null || attack.frames == null || attack.frames.Length == 0) return;

            FaceOpponent();
            currentAttack = attack;
            state = FighterState.Attack;
            UpdateHurtbox();
            attackTime = 0f;
            attackFrameIndex = -1;
            attackHasHit = false;
            SetVelocityX(0f);
            if (attackHitbox != null) attackHitbox.Hide();
            ApplyAttackFrame(0);
        }

        void StartThrow()
        {
            if (throwAbility == null || throwAbility.Definition == null) return;
            StartAttack(throwAbility.Definition);
        }

        void ApplyAttackFrame(int index)
        {
            if (currentAttack == null || index < 0 || index >= currentAttack.frames.Length) return;

            attackFrameIndex = index;
            AttackFrame frame = currentAttack.frames[index];

            if (visuals != null) visuals.SetPose(frame.sprite);
            if (attackHitbox != null)
                attackHitbox.SetShape(frame.hitboxOffset, frame.hitboxSize, facing, frame.active);

            if (frame.spawnProjectile && throwAbility != null)
                throwAbility.SpawnProjectile();
        }

        void UpdateAttack(float dt)
        {
            SetVelocityX(0f);
            attackTime += dt;

            if (currentAttack == null || currentAttack.frames == null || currentAttack.frames.Length == 0)
            {
                EndAttack();
                return;
            }

            float acc = 0f;
            int index = -1;
            for (int i = 0; i < currentAttack.frames.Length; i++)
            {
                float duration = Mathf.Max(0.0001f, currentAttack.frames[i].duration);
                if (attackTime < acc + duration)
                {
                    index = i;
                    break;
                }
                acc += duration;
            }

            if (index < 0)
            {
                EndAttack();
                return;
            }

            if (index != attackFrameIndex) ApplyAttackFrame(index);

            AttackFrame frame = currentAttack.frames[index];
            if (frame.active && !attackHasHit) TryHit(frame);
        }

        void TryHit(AttackFrame frame)
        {
            float scale = Mathf.Abs(transform.lossyScale.x);
            Vector2 size = new Vector2(frame.hitboxSize.x * scale, frame.hitboxSize.y * scale);
            Vector2 center = (Vector2)transform.position + new Vector2(
                frame.hitboxOffset.x * facing * scale,
                frame.hitboxOffset.y * scale);

            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].isTrigger) continue;

                FighterHealth otherHealth = hits[i].GetComponentInParent<FighterHealth>();
                if (otherHealth == null || otherHealth == health) continue;

                FighterController defender = otherHealth.GetComponent<FighterController>();
                if (defender == null || defender.IsDefeated || defender.FightOver || defender.IsInvulnerable) continue;

                attackHasHit = true;
                defender.ReceiveHit(currentAttack, this, center);
                break;
            }
        }

        void EndAttack()
        {
            currentAttack = null;
            attackFrameIndex = -1;
            if (attackHitbox != null) attackHitbox.Hide();

            bool wantBlock = input != null && input.BlockHeld;
            SetState(wantBlock ? FighterState.Block : FighterState.Idle);
            SetVelocityX(0f);
        }

        void StartDash()
        {
            dashTimer = dashDuration;
            dashCooldownTimer = dashCooldown;
            state = FighterState.Dash;
            UpdateHurtbox();
            SetVelocityX(facing * dashSpeed);

            if (visuals != null) visuals.SetPose(sprites.dash);
            if (attackHitbox != null) attackHitbox.Hide();
        }

        void UpdateDash(float dt)
        {
            dashTimer -= dt;
            SetVelocityX(facing * dashSpeed);

            if (dashTimer <= 0f)
            {
                bool wantBlock = input != null && input.BlockHeld;
                SetState(wantBlock ? FighterState.Block : FighterState.Idle);
                SetVelocityX(0f);
            }
        }

        void StartRush()
        {
            if (rushAbility == null) return;

            currentAttack = null;
            attackFrameIndex = -1;
            if (attackHitbox != null) attackHitbox.Hide();

            rushStartX = transform.position.x;
            rushX = rushStartX;
            rushDirection = facing;
            if (opponent != null)
            {
                float dx = opponent.position.x - transform.position.x;
                if (Mathf.Abs(dx) >= 0.05f) rushDirection = dx > 0f ? 1 : -1;
            }

            facing = rushDirection;
            if (visuals != null) visuals.SetFacing(facing);

            rushPhase = RushPhase.Windup;
            rushTimer = rushAbility.windupTime;
            rushHasHit = false;
            rushInvulnerable = false;
            rushAttack = null;
            state = FighterState.Rush;
            UpdateHurtbox();
            SetRushX(rushX);

            if (visuals != null) visuals.SetPose(sprites.crouch != null ? sprites.crouch : sprites.dash);
        }

        void UpdateRush(float dt)
        {
            if (rushAbility == null || fightOver)
            {
                StopRush();
                return;
            }

            switch (rushPhase)
            {
                case RushPhase.Windup:
                    SetVelocityX(0f);
                    rushTimer -= dt;
                    if (rushTimer <= 0f) BeginRushForward();
                    break;
                case RushPhase.Forward:
                    UpdateRushPass(dt, rushDirection, true);
                    break;
                case RushPhase.Turn:
                    SetVelocityX(0f);
                    rushTimer -= dt;
                    if (rushTimer <= 0f) BeginRushReturn();
                    break;
                case RushPhase.Return:
                    UpdateRushPass(dt, -rushDirection, false);
                    break;
                case RushPhase.Recover:
                    SetVelocityX(0f);
                    rushTimer -= dt;
                    if (rushTimer <= 0f) FinishRush();
                    break;
            }
        }

        void BeginRushForward()
        {
            rushPhase = RushPhase.Forward;
            rushAttack = rushAbility.ForwardAttack;
            rushHasHit = false;
            rushInvulnerable = true;
            rushTimer = rushAbility.maxPassTime;
            rushTrailTimer = 0f;
            rushTargetX = rushDirection > 0 ? arenaMaxX : arenaMinX;

            if (visuals != null) visuals.SetPose(sprites.dash != null ? sprites.dash : sprites.crouch);
        }

        void UpdateRushPass(float dt, int direction, bool forwardPass)
        {
            rushTimer -= dt;

            rushX += direction * rushAbility.rushSpeed * dt;
            SetRushX(rushX);
            SpawnRushTrail(dt);

            if (!rushHasHit) rushHasHit = TryRushHit(rushAttack);

            bool reached = direction > 0 ? rushX >= rushTargetX : rushX <= rushTargetX;
            if (!reached && rushTimer > 0f) return;

            if (reached) SetRushX(rushTargetX);

            if (forwardPass) BeginRushTurn();
            else BeginRushRecover();
        }

        void BeginRushTurn()
        {
            rushPhase = RushPhase.Turn;
            rushTimer = rushAbility.turnTime;
            rushInvulnerable = false;
            SetVelocityX(0f);

            facing = -rushDirection;
            if (visuals != null)
            {
                visuals.SetFacing(facing);
                visuals.SetPose(sprites.crouch != null ? sprites.crouch : sprites.dash);
            }
        }

        void BeginRushReturn()
        {
            rushPhase = RushPhase.Return;
            rushAttack = rushAbility.ReturnAttack;
            rushHasHit = false;
            rushInvulnerable = true;
            rushTimer = rushAbility.maxPassTime;
            rushTrailTimer = 0f;
            rushTargetX = rushStartX;

            if (visuals != null) visuals.SetPose(sprites.dash != null ? sprites.dash : sprites.crouch);
        }

        void BeginRushRecover()
        {
            rushPhase = RushPhase.Recover;
            rushTimer = rushAbility.recoverTime;
            rushInvulnerable = false;
            SetVelocityX(0f);

            if (visuals != null) visuals.SetPose(sprites.crouch != null ? sprites.crouch : sprites.idle);
        }

        void FinishRush()
        {
            StopRush();

            bool wantBlock = input != null && input.BlockHeld;
            SetState(wantBlock ? FighterState.Block : FighterState.Idle);
            SetVelocityX(0f);
        }

        void StopRush()
        {
            rushPhase = RushPhase.None;
            rushAttack = null;
            rushInvulnerable = false;
            SetVelocityX(0f);
        }

        void SetRushX(float x)
        {
            rushX = x;

            if (rb != null)
            {
                rb.position = new Vector2(x, rb.position.y);
                rb.linearVelocity = Vector2.zero;
            }
            else
            {
                Vector3 p = transform.position;
                p.x = x;
                transform.position = p;
            }
        }

        void SpawnRushTrail(float dt)
        {
            if (visuals == null || visuals.spriteRenderer == null) return;

            rushTrailTimer -= dt;
            if (rushTrailTimer > 0f) return;

            rushTrailTimer = Mathf.Max(0.01f, rushAbility.trailInterval);
            AfterImage.Spawn(visuals.spriteRenderer, rushAbility.trailColor, rushAbility.trailLifetime);
        }

        bool TryRushHit(AttackDefinition attack)
        {
            if (attack == null) return false;

            Vector2 size = hurtbox != null ? hurtbox.size : standingColliderSize;
            Vector2 offset = hurtbox != null ? hurtbox.offset : standingColliderOffset;
            Vector2 center = new Vector2(rushX, transform.position.y) + offset;

            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].isTrigger) continue;

                FighterHealth otherHealth = hits[i].GetComponentInParent<FighterHealth>();
                if (otherHealth == null || otherHealth == health) continue;

                FighterController defender = otherHealth.GetComponent<FighterController>();
                if (defender == null || defender == this || defender.IsDefeated || defender.FightOver) continue;
                if (defender.IsInvulnerable) continue;
                if (!attack.hitsCrouching && defender.state == FighterState.Crouch) continue;

                defender.ReceiveHit(attack, this, center);
                return true;
            }

            return false;
        }

        void UpdateHurt(float dt)
        {
            hurtTimer -= dt;
            knockbackVelocity = Mathf.MoveTowards(knockbackVelocity, 0f, 26f * dt);
            SetVelocityX(knockbackVelocity);

            if (hurtTimer <= 0f)
            {
                knockbackVelocity = 0f;
                bool wantBlock = input != null && input.BlockHeld;
                SetState(wantBlock ? FighterState.Block : FighterState.Idle);
                SetVelocityX(0f);
            }
        }

        /// <summary>Chamado pelo atacante quando a hitbox acerta.</summary>
        public void ReceiveHit(AttackDefinition attack, FighterController attacker, Vector2 hitPoint)
        {
            if (attack == null) return;
            if (IsInvulnerable || fightOver || state == FighterState.Hurt || state == FighterState.Knockout || state == FighterState.Victory || IsDefeated)
                return; // i-frames curtos durante o hurt e protecao apos fim da luta

            float dir = Mathf.Sign(transform.position.x - attacker.transform.position.x);
            if (dir == 0f) dir = -attacker.facing;

            bool facingAttacker = Mathf.Sign(attacker.transform.position.x - transform.position.x) == facing;
            bool blocking = state == FighterState.Block && facingAttacker;

            var hit = new HitEvent
            {
                worldPoint = hitPoint,
                damage = attack.damage,
                blocked = blocking,
                attackName = attack.displayName,
                attackerPlayer = attacker.playerIndex
            };

            if (blocking)
            {
                if (health != null) health.RegisterBlock(hit);
                if (visuals != null) visuals.Flash(blockFlashColor, 0.10f);

                blockKnockbackVelocity = dir * attack.blockKnockback;
                blockStunTimer = attack.blockStun;
                SetVelocityX(blockKnockbackVelocity);

                if (arenaCamera != null) arenaCamera.Shake(0.08f, 0.10f);
                return;
            }

            if (health != null) health.RegisterDamage(hit);

            if (health != null && health.IsDefeated)
            {
                EnterKnockout(dir * attack.knockback);
                if (attacker != null) attacker.EnterVictory();
                if (arenaCamera != null) arenaCamera.Shake(0.42f, 0.25f);
                return;
            }

            if (rushPhase != RushPhase.None) StopRush();

            state = FighterState.Hurt;
            UpdateHurtbox();
            hurtTimer = attack.hitStun;
            knockbackVelocity = dir * attack.knockback;
            SetVelocityX(knockbackVelocity);

            if (visuals != null)
            {
                visuals.SetPose(sprites.hurt);
                visuals.Flash(hurtFlashColor, 0.14f);
            }

            if (attackHitbox != null) attackHitbox.Hide();
            currentAttack = null;
            attackFrameIndex = -1;

            if (arenaCamera != null)
                arenaCamera.Shake(attack.damage >= 10f ? 0.30f : 0.18f, 0.16f);
        }

        public void EnterKnockout(float initialKnockback)
        {
            StopRush();
            currentAttack = null;
            attackFrameIndex = -1;
            if (attackHitbox != null) attackHitbox.Hide();

            knockbackVelocity = initialKnockback;
            SetVelocityX(knockbackVelocity);
            SetState(FighterState.Knockout, true);

            if (visuals != null) visuals.Flash(hurtFlashColor, 0.20f);
        }

        public void EnterVictory()
        {
            if (state == FighterState.Knockout || IsDefeated) return;

            StopRush();
            currentAttack = null;
            attackFrameIndex = -1;
            if (attackHitbox != null) attackHitbox.Hide();

            SetVelocityX(0f);
            SetState(FighterState.Victory, true);
        }

        /// <summary>
        /// Chamado pelo FightManager quando a luta acaba, para congelar as
        /// habilidades e fixar a pose de vitoria/derrota.
        /// </summary>
        public void EndFight(bool won)
        {
            if (fightOver) return;

            fightOver = true;
            StopRush();

            if (won)
                EnterVictory();
            else if (state != FighterState.Knockout)
                EnterKnockout(0f);
        }

        void ClampToArena()
        {
            Vector3 p = transform.position;
            float clampedX = Mathf.Clamp(p.x, arenaMinX, arenaMaxX);
            if (Mathf.Approximately(p.x, clampedX)) return;

            if (rb != null)
            {
                rb.position = new Vector2(clampedX, rb.position.y);
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
            else
            {
                transform.position = new Vector3(clampedX, p.y, p.z);
            }
        }

        void OnDrawGizmosSelected()
        {
            if (attackHitbox == null || !attackHitbox.Active) return;

            Gizmos.color = Color.red;
            Rect r = attackHitbox.WorldRect;
            Gizmos.DrawWireCube(new Vector3(r.center.x, r.center.y, 0f), new Vector3(r.width, r.height, 0f));
        }
    }
}

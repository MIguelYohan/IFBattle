using UnityEngine;

namespace IFBattle
{
    /// <summary>
    /// Pinguim arremessado. Voa em arco; se errar, cai e escorrega pelo chao
    /// (ainda acerta quem esta no caminho, inclusive agachado); ao acertar,
    /// e rebatido para tras e some. O teste de acerto e o mesmo dos golpes
    /// corporais: OverlapBox contra o colisor do oponente, chamando ReceiveHit.
    /// </summary>
    public class ThrownProjectile : MonoBehaviour
    {
        enum Phase
        {
            Flying,
            Sliding,
            Down
        }

        const float FrameTime = 0.07f;
        const float SlideFriction = 7f;
        const float RestTime = 0.9f;
        const float FadeTime = 0.35f;
        const float MaxDistance = 18f;

        static readonly Vector2 HitSize = new Vector2(1.3f, 1.1f);

        FighterController owner;
        AttackDefinition attack;
        Sprite[] flightFrames;
        Sprite slideSprite;
        Sprite downSprite;
        SpriteRenderer spriteRenderer;

        Phase phase;
        int facing = 1;
        Vector2 velocity;
        float gravity;
        float groundY;
        float scale = 1f;
        bool crouchDodges = true;
        float animTimer;
        int animIndex;
        float restTimer;

        public void Launch(
            FighterController owner,
            AttackDefinition attack,
            int facing,
            float speed,
            float gravity,
            bool crouchDodges,
            Sprite[] flightFrames,
            Sprite slideSprite,
            Sprite downSprite,
            int sortingLayerId,
            int sortingOrder)
        {
            this.owner = owner;
            this.attack = attack;
            this.facing = facing >= 0 ? 1 : -1;
            this.gravity = gravity;
            this.crouchDodges = crouchDodges;
            this.flightFrames = flightFrames;
            this.slideSprite = slideSprite;
            this.downSprite = downSprite;

            scale = Mathf.Abs(transform.localScale.x);
            groundY = owner != null ? owner.transform.position.y : 0f;
            velocity = new Vector2(speed * this.facing, 0f);

            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = flightFrames[0];
            spriteRenderer.flipX = this.facing < 0;
            spriteRenderer.sortingLayerID = sortingLayerId;
            spriteRenderer.sortingOrder = sortingOrder;

            phase = Phase.Flying;
        }

        void Update()
        {
            if (owner == null || spriteRenderer == null)
            {
                Destroy(gameObject);
                return;
            }

            float dt = Time.deltaTime;

            switch (phase)
            {
                case Phase.Flying: UpdateFlying(dt); break;
                case Phase.Sliding: UpdateSliding(dt); break;
                case Phase.Down: UpdateDown(dt); break;
            }
        }

        void UpdateFlying(float dt)
        {
            velocity.y -= gravity * dt;
            Move(dt);
            Animate(dt);

            if (CheckHit(false)) return;

            if (transform.position.y <= groundY + HalfHeight(slideSprite))
            {
                Land();
                return;
            }

            if (Mathf.Abs(transform.position.x) > MaxDistance) Destroy(gameObject);
        }

        void UpdateSliding(float dt)
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0f, SlideFriction * dt);
            velocity.y = 0f;
            Move(dt);

            if (CheckHit(true)) return;

            if (Mathf.Abs(velocity.x) < 0.4f)
            {
                velocity = Vector2.zero;
                BecomeDown();
                return;
            }

            if (Mathf.Abs(transform.position.x) > MaxDistance) Destroy(gameObject);
        }

        void UpdateDown(float dt)
        {
            float floor = groundY + HalfHeight(downSprite);

            // Ainda no ar (rebatido): cai ate o chao.
            if (velocity.y > 0f || transform.position.y > floor + 0.01f)
            {
                velocity.y -= gravity * dt;
                Move(dt);

                Vector3 p = transform.position;
                if (p.y <= floor)
                {
                    p.y = floor;
                    transform.position = p;
                    velocity = Vector2.zero;
                }
                return;
            }

            restTimer -= dt;

            if (restTimer < FadeTime)
            {
                Color c = spriteRenderer.color;
                c.a = Mathf.Clamp01(restTimer / FadeTime);
                spriteRenderer.color = c;
            }

            if (restTimer <= 0f) Destroy(gameObject);
        }

        void Move(float dt)
        {
            Vector3 p = transform.position;
            p.x += velocity.x * dt;
            p.y += velocity.y * dt;
            p.z = 0f;
            transform.position = p;
        }

        void Animate(float dt)
        {
            if (flightFrames == null || flightFrames.Length < 2) return;

            animTimer += dt;
            if (animTimer < FrameTime) return;

            animTimer = 0f;
            animIndex = (animIndex + 1) % flightFrames.Length;
            spriteRenderer.sprite = flightFrames[animIndex];
        }

        void Land()
        {
            phase = Phase.Sliding;
            spriteRenderer.sprite = slideSprite;

            Vector3 p = transform.position;
            p.y = groundY + HalfHeight(slideSprite);
            transform.position = p;

            velocity = new Vector2(velocity.x * 0.8f, 0f);
        }

        void BecomeDown()
        {
            phase = Phase.Down;
            spriteRenderer.sprite = downSprite;
            restTimer = RestTime;

            Vector3 p = transform.position;
            p.y = groundY + HalfHeight(downSprite);
            transform.position = p;
        }

        void BreakOnImpact()
        {
            // Rebatido para tras e para cima; UpdateDown cuida da queda.
            phase = Phase.Down;
            spriteRenderer.sprite = downSprite;
            restTimer = RestTime;
            velocity = new Vector2(-facing * 2.5f, 3f);
        }

        float HalfHeight(Sprite sprite)
        {
            return sprite != null ? sprite.bounds.extents.y * scale : 0.5f;
        }

        bool CheckHit(bool sliding)
        {
            Vector2 center = transform.position;
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, HitSize, 0f);

            for (int i = 0; i < hits.Length; i++)
            {
                FighterHealth health = hits[i].GetComponentInParent<FighterHealth>();
                if (health == null || health == owner.health) continue;

                FighterController defender = health.GetComponent<FighterController>();
                if (defender == null || defender == owner) continue;

                // Sem acerto em quem ja esta em hitstun ou depois do fim da luta.
                if (defender.FightOver || defender.state == FighterState.Hurt) continue;

                // Super velocidade: o pinguim passa direto por quem esta correndo.
                if (defender.IsInvulnerable) continue;

                // Pinguim no ar passa por cima de quem esta agachado.
                if (!sliding && crouchDodges && defender.state == FighterState.Crouch) continue;

                defender.ReceiveHit(attack, owner, center);
                BreakOnImpact();
                return true;
            }

            return false;
        }
    }
}

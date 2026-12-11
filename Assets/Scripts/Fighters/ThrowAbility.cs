using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IFBattle
{
    /// <summary>
    /// Arremesso do Jogador 2: pega o pinguim, levanta e lanca para frente.
    /// O pinguim voa em arco, escorrega no chao se errar e causa dano/knockback
    /// se acertar (pode ser bloqueado; agachar desvia enquanto ele esta no ar).
    ///
    /// Os sprites ficam em Assets/Resources/Lutador2Throw (um PNG por frame) e
    /// sao carregados por Resources.LoadAll, entao nao ha referencia de cena
    /// para configurar. Este componente e adicionado sozinho ao Jogador 2 pelo
    /// FighterController.
    /// </summary>
    [DisallowMultipleComponent]
    public class ThrowAbility : MonoBehaviour
    {
        const string ResourceFolder = "Lutador2Throw";

        struct SpriteAnchor
        {
            public readonly string name;
            public readonly float localX;
            public readonly float footY;

            public SpriteAnchor(string name, float localX, float footY)
            {
                this.name = name;
                this.localX = localX;
                this.footY = footY;
            }
        }

        // Medidas pixel a pixel (mesmo metodo do FighterSpriteMetrics): sola do
        // tenis na linha do chao e pernas alinhadas com o idle do lutador 2.
        static readonly SpriteAnchor[] FighterAnchors =
        {
            new SpriteAnchor("arremesso_01", 0.367f, 0.985f),
            new SpriteAnchor("arremesso_02", 0.393f, 0.960f),
            new SpriteAnchor("arremesso_03", 0.349f, 0.995f),
            new SpriteAnchor("arremesso_04", 0.275f, 1.050f),
            new SpriteAnchor("arremesso_05", 0.423f, 0.890f),
            new SpriteAnchor("arremesso_06", 0.629f, 1.085f),
            new SpriteAnchor("arremesso_07", 0.371f, 1.040f),
            new SpriteAnchor("arremesso_08", 0.396f, 1.015f),
            new SpriteAnchor("arremesso_09", 0.388f, 1.045f),
        };

        [Header("Controle")]
        public Key throwKey = Key.U;
        [Min(0f)] public float cooldown = 2.5f;
        [Min(0f)] public float bufferTime = 0.16f;

        [Header("Dano")]
        public float damage = 14f;
        public float hitStun = 0.38f;
        public float knockback = 7f;
        public float blockStun = 0.16f;
        public float blockKnockback = 3f;

        [Header("Projetil")]
        [Tooltip("Onde o pinguim sai, em relacao aos pes (X positivo = frente do lutador).")]
        public Vector2 releaseOffset = new Vector2(0.9f, 2.0f);
        public float projectileSpeed = 9f;
        public float projectileGravity = 9f;
        [Tooltip("Se ligado, quem esta agachado desvia do pinguim enquanto ele esta no ar.")]
        public bool crouchDodges = true;

        public AttackDefinition Definition { get; private set; }

        /// <summary>False se os sprites nao foram encontrados (arremesso desligado).</summary>
        public bool Available => Definition != null;

        public float CooldownRemaining => Mathf.Max(0f, cooldownTimer);

        FighterController controller;
        FighterVisuals visuals;
        readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        Sprite[] flightFrames;
        Sprite slideSprite;
        Sprite downSprite;
        float cooldownTimer;
        float buffer;

        void Awake()
        {
            controller = GetComponent<FighterController>();
            visuals = GetComponent<FighterVisuals>();

            LoadSprites();
            if (!BuildDefinition()) return;

            if (visuals != null)
            {
                for (int i = 0; i < FighterAnchors.Length; i++)
                    visuals.RegisterAnchor(FighterAnchors[i].name, FighterAnchors[i].localX, FighterAnchors[i].footY);
            }
        }

        void LoadSprites()
        {
            sprites.Clear();
            Sprite[] loaded = Resources.LoadAll<Sprite>(ResourceFolder);
            for (int i = 0; i < loaded.Length; i++)
                sprites[loaded[i].name] = loaded[i];
        }

        bool BuildDefinition()
        {
            float[] durations = { 0.07f, 0.08f, 0.10f, 0.10f, 0.09f, 0.09f, 0.08f, 0.07f, 0.07f };
            var frames = new AttackFrame[durations.Length];

            for (int i = 0; i < frames.Length; i++)
            {
                string spriteName = "arremesso_0" + (i + 1);
                if (!sprites.TryGetValue(spriteName, out Sprite sprite))
                {
                    Debug.LogWarning("[IFBattle] Arremesso desligado: sprite '" + spriteName +
                                     "' nao encontrado em Assets/Resources/" + ResourceFolder + ".");
                    Definition = null;
                    return false;
                }

                frames[i] = new AttackFrame
                {
                    sprite = sprite,
                    duration = durations[i],
                    active = false,                 // o dano vem do pinguim, nao de uma hitbox corporal
                    spawnProjectile = i == 4        // arremesso_05 = solta o pinguim
                };
            }

            var flight = new List<Sprite>();
            string[] flightNames = { "pinguim_01", "pinguim_02", "pinguim_03", "pinguim_04" };
            for (int i = 0; i < flightNames.Length; i++)
                if (sprites.TryGetValue(flightNames[i], out Sprite s)) flight.Add(s);

            sprites.TryGetValue("pinguim_slide", out slideSprite);
            sprites.TryGetValue("pinguim_down", out downSprite);

            if (flight.Count == 0)
            {
                Debug.LogWarning("[IFBattle] Arremesso desligado: sprites do pinguim nao encontrados.");
                Definition = null;
                return false;
            }

            flightFrames = flight.ToArray();
            if (slideSprite == null) slideSprite = flightFrames[flightFrames.Length - 1];
            if (downSprite == null) downSprite = slideSprite;

            Definition = new AttackDefinition
            {
                displayName = "Arremesso",
                frames = frames,
                damage = damage,
                hitStun = hitStun,
                knockback = knockback,
                blockStun = blockStun,
                blockKnockback = blockKnockback,
                hitsCrouching = !crouchDodges
            };
            return true;
        }

        void Update()
        {
            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                var control = kb[throwKey];
                if (control != null && control.wasPressedThisFrame) buffer = bufferTime;
            }

            buffer = Mathf.Max(0f, buffer - Time.unscaledDeltaTime);

            if (controller != null && controller.FightOver) buffer = 0f;
        }

        /// <summary>
        /// Chamado pelo FighterController no estado livre. Retorna true (e
        /// inicia o recarregamento) se o jogador pediu o arremesso e ele esta pronto.
        /// </summary>
        public bool TryBeginThrow()
        {
            if (Definition == null || buffer <= 0f || cooldownTimer > 0f) return false;

            buffer = 0f;
            cooldownTimer = cooldown;
            return true;
        }

        /// <summary>Chamado pelo frame de ataque marcado com spawnProjectile.</summary>
        public void SpawnProjectile()
        {
            if (Definition == null || controller == null) return;

            float scale = Mathf.Abs(transform.lossyScale.x);
            int facing = controller.facing >= 0 ? 1 : -1;
            Vector3 root = transform.position;
            var position = new Vector3(
                root.x + releaseOffset.x * facing * scale,
                root.y + releaseOffset.y * scale,
                0f);

            int layerId = 0;
            int order = 0;
            if (visuals != null && visuals.spriteRenderer != null)
            {
                layerId = visuals.spriteRenderer.sortingLayerID;
                order = visuals.spriteRenderer.sortingOrder + 1;
            }

            var go = new GameObject("Pinguim");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;

            var projectile = go.AddComponent<ThrownProjectile>();
            projectile.Launch(
                controller, Definition, facing,
                projectileSpeed, projectileGravity, crouchDodges,
                flightFrames, slideSprite, downSprite,
                layerId, order);
        }
    }
}

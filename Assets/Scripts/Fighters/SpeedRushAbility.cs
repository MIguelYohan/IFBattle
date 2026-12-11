using UnityEngine;
using UnityEngine.InputSystem;

namespace IFBattle
{
    /// <summary>
    /// Super velocidade do Jogador 1: ele se abaixa, dispara ate a parede do
    /// outro lado da arena atravessando o oponente, vira e volta ao ponto de
    /// partida. Durante as duas travessias fica invulneravel e deixa um rastro;
    /// cada travessia acerta o oponente no maximo uma vez.
    ///
    /// Os dados ficam aqui; a execucao e feita pelo FighterController (estado
    /// Rush). O componente e adicionado sozinho ao Jogador 1.
    /// </summary>
    [DisallowMultipleComponent]
    public class SpeedRushAbility : MonoBehaviour
    {
        [Header("Controle")]
        public Key rushKey = Key.B;
        [Min(0f)] public float cooldown = 4f;
        [Min(0f)] public float bufferTime = 0.16f;

        [Header("Velocidade (arena inteira ida e volta em ~1 s)")]
        [Tooltip("Unidades por segundo em cada travessia.")]
        public float rushSpeed = 36f;
        public float windupTime = 0.10f;
        public float turnTime = 0.05f;
        public float recoverTime = 0.12f;
        [Tooltip("Limite de seguranca de cada travessia (segundos).")]
        public float maxPassTime = 0.5f;

        [Header("Dano")]
        public float forwardDamage = 12f;
        public float returnDamage = 8f;
        public float hitStun = 0.35f;
        public float knockback = 8f;
        public float blockStun = 0.14f;
        public float blockKnockback = 3f;

        [Header("Rastro")]
        public Color trailColor = new Color(0.45f, 0.9f, 1f, 0.6f);
        public float trailInterval = 0.02f;
        public float trailLifetime = 0.22f;

        public AttackDefinition ForwardAttack { get; private set; }
        public AttackDefinition ReturnAttack { get; private set; }

        public float CooldownRemaining => Mathf.Max(0f, cooldownTimer);

        float cooldownTimer;
        float buffer;
        FighterController controller;

        void Awake()
        {
            controller = GetComponent<FighterController>();

            ForwardAttack = MakeAttack("Super velocidade (ida)", forwardDamage);
            ReturnAttack = MakeAttack("Super velocidade (volta)", returnDamage);
        }

        AttackDefinition MakeAttack(string attackName, float damage)
        {
            return new AttackDefinition
            {
                displayName = attackName,
                damage = damage,
                hitStun = hitStun,
                knockback = knockback,
                blockStun = blockStun,
                blockKnockback = blockKnockback,
                hitsCrouching = true
            };
        }

        void Update()
        {
            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                var control = kb[rushKey];
                if (control != null && control.wasPressedThisFrame) buffer = bufferTime;
            }

            buffer = Mathf.Max(0f, buffer - Time.unscaledDeltaTime);

            if (controller != null && controller.FightOver) buffer = 0f;
        }

        /// <summary>
        /// Chamado pelo FighterController no estado livre. Retorna true (e inicia
        /// o recarregamento) se o jogador pediu a super velocidade e ela esta pronta.
        /// </summary>
        public bool TryBegin()
        {
            if (buffer <= 0f || cooldownTimer > 0f) return false;

            buffer = 0f;
            cooldownTimer = cooldown;
            return true;
        }
    }
}

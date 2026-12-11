using System;
using UnityEngine;

namespace IFBattle
{
    /// <summary>
    /// Um frame de ataque. Cada sprite de ataque tem a SUA propria hitbox,
    /// o que permite ajustar o alcance golpe a golpe no Inspector.
    /// </summary>
    [Serializable]
    public class AttackFrame
    {
        [Tooltip("Sprite exibido neste frame.")]
        public Sprite sprite;

        [Tooltip("Quanto tempo este frame fica na tela (segundos).")]
        public float duration = 0.1f;

        [Tooltip("Se ligado, este frame pode acertar o oponente.")]
        public bool active = true;

        [Tooltip("Centro da hitbox em relacao aos pes. X positivo = lado para o qual o lutador olha.")]
        public Vector2 hitboxOffset;

        [Tooltip("Tamanho da hitbox em unidades locais do sprite.")]
        public Vector2 hitboxSize = new Vector2(0.7f, 0.5f);

        [Tooltip("Se ligado, este frame solta um projetil (ex.: arremesso do Jogador 2).")]
        public bool spawnProjectile;
    }

    [Serializable]
    public class AttackDefinition
    {
        public string displayName = "Ataque";
        public AttackFrame[] frames = Array.Empty<AttackFrame>();

        [Header("Dano / reacao")]
        public float damage = 6f;
        public float hitStun = 0.22f;
        public float knockback = 5f;
        public float blockStun = 0.10f;
        public float blockKnockback = 2f;

        [Tooltip("Se ligado, este ataque tambem acerta quem esta agachado.")]
        public bool hitsCrouching;

        public float TotalDuration
        {
            get
            {
                float total = 0f;
                if (frames == null) return total;
                for (int i = 0; i < frames.Length; i++)
                    total += Mathf.Max(0f, frames[i].duration);
                return total;
            }
        }
    }
}

using System;
using UnityEngine;

namespace IFBattle
{
    public struct HitEvent
    {
        public Vector2 worldPoint;
        public float damage;
        public bool blocked;
        public string attackName;
        public int attackerPlayer;
    }

    /// <summary>
    /// Vida do lutador. No prototipo infiniteHealth fica ligado: a barra
    /// nunca esvazia, mas todo dano e contabilizado e marcado visualmente.
    /// </summary>
    public class FighterHealth : MonoBehaviour
    {
        public bool infiniteHealth = true;
        public float maxHealth = 100f;
        public float health = 100f;

        [Header("Contadores (leitura)")]
        public float totalDamage;
        public int hitsTaken;
        public int hitsBlocked;
        public int lastDamage;

        public event Action<HitEvent> Damaged;
        public event Action<HitEvent> Blocked;

        public bool IsDefeated => !infiniteHealth && health <= 0f;

        void Awake()
        {
            if (maxHealth <= 0f) maxHealth = 100f;
            health = maxHealth;
        }

        public void RegisterDamage(HitEvent hit)
        {
            totalDamage += hit.damage;
            lastDamage = Mathf.RoundToInt(hit.damage);
            hitsTaken++;

            if (!infiniteHealth)
                health = Mathf.Max(0f, health - hit.damage);

            Damaged?.Invoke(hit);
        }

        public void RegisterBlock(HitEvent hit)
        {
            hitsBlocked++;
            Blocked?.Invoke(hit);
        }
    }
}

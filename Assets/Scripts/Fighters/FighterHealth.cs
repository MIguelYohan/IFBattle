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
    /// Vida do lutador. Contabiliza dano, bloqueios e dispara o evento
    /// de derrota quando a vida chega a zero.
    /// </summary>
    public class FighterHealth : MonoBehaviour
    {
        public bool infiniteHealth = false;
        public float maxHealth = 100f;
        public float health = 100f;

        [Header("Contadores (leitura)")]
        public float totalDamage;
        public int hitsTaken;
        public int hitsBlocked;
        public int lastDamage;

        public event Action<HitEvent> Damaged;
        public event Action<HitEvent> Blocked;
        public event Action Defeated;

        public bool IsDefeated => !infiniteHealth && health <= 0f;

        void Awake()
        {
            if (maxHealth <= 0f) maxHealth = 100f;
            health = maxHealth;
        }

        public void ResetHealth()
        {
            if (maxHealth <= 0f) maxHealth = 100f;
            health = maxHealth;
            totalDamage = 0f;
            hitsTaken = 0;
            hitsBlocked = 0;
            lastDamage = 0;
        }

        public void RegisterDamage(HitEvent hit)
        {
            totalDamage += hit.damage;
            lastDamage = Mathf.RoundToInt(hit.damage);
            hitsTaken++;

            bool justDefeated = false;
            if (!infiniteHealth)
            {
                bool wasDefeated = health <= 0f;
                health = Mathf.Max(0f, health - hit.damage);
                justDefeated = !wasDefeated && health <= 0f;
            }

            Damaged?.Invoke(hit);

            if (justDefeated)
                Defeated?.Invoke();
        }

        public void RegisterBlock(HitEvent hit)
        {
            hitsBlocked++;
            Blocked?.Invoke(hit);
        }
    }
}

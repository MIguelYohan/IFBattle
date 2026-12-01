using UnityEngine;

namespace IFBattle
{
    /// <summary>
    /// Camera fixa do prototipo (a arena inteira cabe na tela) com shake
    /// quando um golpe conecta.
    /// </summary>
    public class ArenaCamera : MonoBehaviour
    {
        public static ArenaCamera Instance { get; private set; }

        Vector3 basePosition;
        float shakeTimer;
        float shakeDuration;
        float shakeStrength;

        void Awake()
        {
            Instance = this;
            basePosition = transform.position;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Shake(float strength, float duration)
        {
            if (strength <= 0f || duration <= 0f) return;

            shakeStrength = Mathf.Max(shakeStrength, strength);
            shakeDuration = Mathf.Max(duration, 0.001f);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        void LateUpdate()
        {
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                float k = Mathf.Clamp01(shakeTimer / shakeDuration);
                Vector2 offset = Random.insideUnitCircle * (shakeStrength * k);
                transform.position = basePosition + new Vector3(offset.x, offset.y, 0f);

                if (shakeTimer <= 0f)
                {
                    shakeStrength = 0f;
                    shakeDuration = 0f;
                }
            }
            else
            {
                transform.position = basePosition;
            }
        }
    }
}

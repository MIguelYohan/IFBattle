using UnityEngine;

namespace IFBattle
{
    /// <summary>
    /// Copia translucida do sprite atual que vai sumindo. Varias copias em
    /// sequencia formam o rastro da super velocidade.
    /// </summary>
    public class AfterImage : MonoBehaviour
    {
        SpriteRenderer spriteRenderer;
        Color startColor;
        float lifetime = 0.2f;
        float age;

        public static void Spawn(SpriteRenderer source, Color tint, float lifetime)
        {
            if (source == null || source.sprite == null) return;

            Transform t = source.transform;

            var go = new GameObject("AfterImage");
            go.transform.SetPositionAndRotation(t.position, t.rotation);
            go.transform.localScale = t.lossyScale; // inclui o espelhamento (facing)

            var copy = go.AddComponent<SpriteRenderer>();
            copy.sprite = source.sprite;
            copy.flipX = source.flipX;
            copy.flipY = source.flipY;
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = source.sortingOrder - 1;
            copy.color = tint;

            var image = go.AddComponent<AfterImage>();
            image.spriteRenderer = copy;
            image.startColor = tint;
            image.lifetime = Mathf.Max(0.02f, lifetime);
        }

        void Update()
        {
            age += Time.deltaTime;
            float k = 1f - age / lifetime;

            if (k <= 0f || spriteRenderer == null)
            {
                Destroy(gameObject);
                return;
            }

            Color c = startColor;
            c.a *= k;
            spriteRenderer.color = c;
        }
    }
}

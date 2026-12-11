using System;
using System.Collections.Generic;
using UnityEngine;

namespace IFBattle
{
    /// <summary>
    /// Ajuste por frame: mantem os pes no chao e o corpo em cima do pivô,
    /// mesmo com sprites de tamanhos diferentes.
    /// </summary>
    [Serializable]
    public struct FrameAnchor
    {
        public string spriteName;
        public float localX;
        public float footY;
    }

    /// <summary>
    /// Troca de sprite, vira o personagem e faz o flash de dano/bloqueio.
    /// O SpriteRenderer fica num filho ("Sprite"); o root nunca e espelhado
    /// para nao inverter o BoxCollider2D.
    /// </summary>
    public class FighterVisuals : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public FrameAnchor[] anchors = Array.Empty<FrameAnchor>();

        [Header("Flash de dano")]
        public Color flashColor = Color.white;
        [Range(0f, 1f)] public float flashStrength = 0.85f;

        readonly Dictionary<string, FrameAnchor> anchorMap = new Dictionary<string, FrameAnchor>();
        Sprite currentSprite;
        int facing = 1;
        Color baseColor = Color.white;
        float flashTimer;
        float flashDuration = 0.1f;

        public int Facing => facing;

        void Awake()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            BuildMap();

            if (spriteRenderer != null)
            {
                baseColor = spriteRenderer.color;
                currentSprite = spriteRenderer.sprite;
                ApplyTransform();
            }
        }

        void BuildMap()
        {
            anchorMap.Clear();
            if (anchors == null) return;
            for (int i = 0; i < anchors.Length; i++)
            {
                if (!string.IsNullOrEmpty(anchors[i].spriteName))
                    anchorMap[anchors[i].spriteName] = anchors[i];
            }
        }

        /// <summary>
        /// Registra/atualiza o ajuste de um sprite em tempo de execucao. Usado
        /// pelas habilidades que carregam sprites proprios (ex.: arremesso).
        /// </summary>
        public void RegisterAnchor(string spriteName, float localX, float footY)
        {
            if (string.IsNullOrEmpty(spriteName)) return;

            var anchor = new FrameAnchor { spriteName = spriteName, localX = localX, footY = footY };

            if (anchors == null) anchors = Array.Empty<FrameAnchor>();
            for (int i = 0; i < anchors.Length; i++)
            {
                if (anchors[i].spriteName != spriteName) continue;
                anchors[i] = anchor;
                anchorMap[spriteName] = anchor;
                if (currentSprite != null && currentSprite.name == spriteName) ApplyTransform();
                return;
            }

            Array.Resize(ref anchors, anchors.Length + 1);
            anchors[anchors.Length - 1] = anchor;
            anchorMap[spriteName] = anchor;

            if (currentSprite != null && currentSprite.name == spriteName) ApplyTransform();
        }

        FrameAnchor GetAnchor(Sprite sprite)
        {
            if (anchorMap.Count == 0) BuildMap();
            if (sprite != null && anchorMap.TryGetValue(sprite.name, out var anchor))
                return anchor;
            return new FrameAnchor { localX = 0f, footY = 1f };
        }

        public void SetFacing(int direction)
        {
            if (direction == 0) return;
            facing = direction > 0 ? 1 : -1;
            ApplyTransform();
        }

        public void SetPose(Sprite sprite)
        {
            if (sprite == null || sprite == currentSprite) return;
            currentSprite = sprite;
            if (spriteRenderer != null) spriteRenderer.sprite = sprite;
            ApplyTransform();
        }

        void ApplyTransform()
        {
            if (spriteRenderer == null) return;

            FrameAnchor anchor = GetAnchor(currentSprite);
            Transform t = spriteRenderer.transform;
            t.localPosition = new Vector3(anchor.localX * facing, anchor.footY, 0f);

            Vector3 scale = t.localScale;
            scale.x = facing;
            t.localScale = scale;
        }

        public void Flash(Color color, float duration)
        {
            flashColor = color;
            flashDuration = Mathf.Max(0.01f, duration);
            flashTimer = flashDuration;
        }

        void Update()
        {
            if (spriteRenderer == null) return;

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                float k = Mathf.Clamp01(flashTimer / flashDuration) * flashStrength;
                spriteRenderer.color = Color.Lerp(baseColor, flashColor, k);
            }
            else if (spriteRenderer.color != baseColor)
            {
                spriteRenderer.color = baseColor;
            }
        }
    }
}

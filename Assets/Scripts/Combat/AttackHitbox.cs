using UnityEngine;

namespace IFBattle
{
    /// <summary>
    /// Hitbox de ataque. O controller reposiciona e redimensiona este box
    /// a cada frame do ataque (cada sprite tem sua hitbox). O BoxCollider2D
    /// e trigger e so serve para visualizacao/gizmos; o teste real e feito
    /// por OverlapBox no FighterController.
    /// </summary>
    public class AttackHitbox : MonoBehaviour
    {
        public BoxCollider2D box;

        public bool Active { get; private set; }
        public Rect WorldRect { get; private set; }

        void Reset()
        {
            box = GetComponent<BoxCollider2D>();
        }

        public void SetShape(Vector2 offset, Vector2 size, int facing, bool active)
        {
            if (box == null) box = GetComponent<BoxCollider2D>();

            transform.localPosition = new Vector3(offset.x * facing, offset.y, 0f);

            if (box != null)
            {
                box.size = size;
                box.enabled = active;
            }

            Active = active;

            Vector3 lossy = transform.lossyScale;
            Vector2 worldSize = new Vector2(
                Mathf.Abs(size.x * lossy.x),
                Mathf.Abs(size.y * lossy.y));
            Vector2 center = transform.position;

            WorldRect = new Rect(
                center.x - worldSize.x * 0.5f,
                center.y - worldSize.y * 0.5f,
                worldSize.x,
                worldSize.y);
        }

        public void Hide()
        {
            Active = false;
            if (box != null) box.enabled = false;
        }

        void OnDrawGizmos()
        {
            if (!Active) return;
            Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.9f);
            Gizmos.DrawWireCube(
                new Vector3(WorldRect.center.x, WorldRect.center.y, 0f),
                new Vector3(WorldRect.width, WorldRect.height, 0f));
        }
    }
}

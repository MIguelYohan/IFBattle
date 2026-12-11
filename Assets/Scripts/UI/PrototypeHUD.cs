using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace IFBattle
{
    /// <summary>
    /// HUD do prototipo em IMGUI (sem dependencia de Canvas/fontes):
    /// barras com vida infinita, contadores de dano/bloqueio, numeros
    /// flutuantes, impacto e visualizacao de hitboxes com F1.
    /// </summary>
    public class PrototypeHUD : MonoBehaviour
    {
        public FighterController player1;
        public FighterController player2;
        public bool showHitboxes;

        struct Popup
        {
            public Vector2 world;
            public string text;
            public Color color;
            public float age;
        }

        struct Spark
        {
            public Vector2 world;
            public Color color;
            public float age;
            public float size;
        }

        readonly List<Popup> popups = new List<Popup>();
        readonly List<Spark> sparks = new List<Spark>();

        Texture2D white;
        Texture2D glow;
        GUIStyle nameStyle;
        GUIStyle barStyle;
        GUIStyle smallStyle;
        GUIStyle popupStyle;
        GUIStyle centerStyle;
        GUIStyle koStyle;
        GUIStyle buttonStyle;

        float flash1;
        float flash2;

        static readonly Color Color1 = new Color(0.22f, 0.82f, 1f);
        static readonly Color Color2 = new Color(1f, 0.62f, 0.24f);

        void Start()
        {
            Subscribe(player1, true);
            Subscribe(player2, false);
        }

        void OnDestroy()
        {
            Unsubscribe(player1, true);
            Unsubscribe(player2, false);
        }

        void Subscribe(FighterController fighter, bool first)
        {
            if (fighter == null || fighter.health == null) return;
            if (first)
            {
                fighter.health.Damaged += OnDamaged1;
                fighter.health.Blocked += OnBlocked1;
            }
            else
            {
                fighter.health.Damaged += OnDamaged2;
                fighter.health.Blocked += OnBlocked2;
            }
        }

        void Unsubscribe(FighterController fighter, bool first)
        {
            if (fighter == null || fighter.health == null) return;
            if (first)
            {
                fighter.health.Damaged -= OnDamaged1;
                fighter.health.Blocked -= OnBlocked1;
            }
            else
            {
                fighter.health.Damaged -= OnDamaged2;
                fighter.health.Blocked -= OnBlocked2;
            }
        }

        void OnDamaged1(HitEvent hit) => AddHit(hit, Color1, ref flash1, false);
        void OnBlocked1(HitEvent hit) => AddHit(hit, Color1, ref flash1, true);
        void OnDamaged2(HitEvent hit) => AddHit(hit, Color2, ref flash2, false);
        void OnBlocked2(HitEvent hit) => AddHit(hit, Color2, ref flash2, true);

        void AddHit(HitEvent hit, Color playerColor, ref float flash, bool blocked)
        {
            flash = 1f;
            popups.Add(new Popup
            {
                world = hit.worldPoint + Vector2.up * 0.5f,
                text = blocked ? "BLOQ" : Mathf.RoundToInt(hit.damage).ToString(),
                color = blocked ? new Color(0.6f, 0.95f, 1f) : new Color(1f, 0.9f, 0.35f),
                age = 0f
            });

            sparks.Add(new Spark
            {
                world = hit.worldPoint,
                color = blocked ? new Color(0.6f, 0.95f, 1f) : playerColor,
                age = 0f,
                size = blocked ? 70f : 130f
            });
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            for (int i = popups.Count - 1; i >= 0; i--)
            {
                Popup p = popups[i];
                p.age += dt;
                if (p.age >= 0.9f) popups.RemoveAt(i);
                else popups[i] = p;
            }

            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark s = sparks[i];
                s.age += dt;
                if (s.age >= 0.32f) sparks.RemoveAt(i);
                else sparks[i] = s;
            }

            flash1 = Mathf.Max(0f, flash1 - dt * 4f);
            flash2 = Mathf.Max(0f, flash2 - dt * 4f);

            if (Keyboard.current != null && Keyboard.current[Key.F1].wasPressedThisFrame)
                showHitboxes = !showHitboxes;

            if (IsMatchEnded() && Keyboard.current != null &&
                (Keyboard.current[Key.R].wasPressedThisFrame || Keyboard.current[Key.Enter].wasPressedThisFrame))
            {
                RestartMatch();
            }
        }

        bool IsMatchEnded()
        {
            bool p1Dead = player1 != null && player1.IsDefeated;
            bool p2Dead = player2 != null && player2.IsDefeated;
            return p1Dead || p2Dead;
        }

        void RestartMatch()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void OnGUI()
        {
            EnsureAssets();

            float scale = Screen.height / 1080f;
            if (scale <= 0f) return;

            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            float width = Screen.width / scale;
            const float height = 1080f;

            DrawTopBar(player1, 40f, width, true, flash1);
            DrawTopBar(player2, width - 40f - PanelWidth(width), width, false, flash2);

            if (width >= 1500f)
            {
                bool anyInfinite = (player1 != null && player1.health != null && player1.health.infiniteHealth) ||
                                   (player2 != null && player2.health != null && player2.health.infiniteHealth);
                ShadowLabel(new Rect(width * 0.5f - 220f, 34f, 440f, 40f), "IF BATTLE", centerStyle, Color.white);
                ShadowLabel(new Rect(width * 0.5f - 220f, 74f, 440f, 26f),
                    anyInfinite ? "PROTOTIPO  -  VIDA INFINITA" : "1v1  -  VERSUS",
                    smallStyle, new Color(0.8f, 0.85f, 0.95f));
            }

            DrawLegend(width, height);
            DrawPopups(scale);
            DrawSparks(scale);

            if (showHitboxes) DrawHitboxes(scale, width);
            if (IsMatchEnded()) DrawMatchOver(width, height);
        }

        float PanelWidth(float width) => Mathf.Min(760f, (width - 160f) * 0.5f);

        void DrawTopBar(FighterController fighter, float x, float width, bool first, float flash)
        {
            float w = PanelWidth(width);
            var panel = new Rect(x, 34f, w, 120f);

            GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.66f);
            GUI.DrawTexture(panel, white);

            Color accent = first ? Color1 : Color2;

            GUI.color = accent;
            GUI.DrawTexture(new Rect(panel.x, panel.y, 6f, panel.height), white);

            string name = first ? "JOGADOR 1" : "JOGADOR 2";
            string keys = first ? "WASD  +  Z X C V" : "SETAS  +  H J K L";
            ShadowLabel(new Rect(panel.x + 22f, panel.y + 10f, 320f, 28f), name, nameStyle, Color.white);
            ShadowLabel(new Rect(panel.x + 22f, panel.y + 12f, panel.width - 44f, 26f), keys, smallStyle, new Color(0.7f, 0.75f, 0.85f), TextAnchor.MiddleRight);

            var bar = new Rect(panel.x + 22f, panel.y + 46f, panel.width - 44f, 34f);

            GUI.color = new Color(0.08f, 0.09f, 0.12f, 1f);
            GUI.DrawTexture(bar, white);

            float fill = 1f;
            if (fighter != null && fighter.health != null && !fighter.health.infiniteHealth && fighter.health.maxHealth > 0f)
                fill = Mathf.Clamp01(fighter.health.health / fighter.health.maxHealth);

            GUI.color = accent;
            GUI.DrawTexture(new Rect(bar.x + 3f, bar.y + 3f, (bar.width - 6f) * fill, bar.height - 6f), white);

            if (flash > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, flash * 0.45f);
                GUI.DrawTexture(new Rect(bar.x + 3f, bar.y + 3f, bar.width - 6f, bar.height - 6f), white);
            }

            DrawOutline(bar, new Color(1f, 1f, 1f, 0.25f), 2f);

            bool infinite = fighter == null || fighter.health == null || fighter.health.infiniteHealth;
            ShadowLabel(bar, infinite ? "INFINITO" : $"{fighter.health.health:0} / {fighter.health.maxHealth:0}", barStyle, new Color(0.02f, 0.03f, 0.05f));

            FighterHealth hp = fighter != null ? fighter.health : null;
            string info = hp != null
                ? $"DANO {hp.totalDamage:0}     GOLPES {hp.hitsTaken}     BLOQUEIOS {hp.hitsBlocked}"
                : "DANO 0     GOLPES 0     BLOQUEIOS 0";

            ShadowLabel(new Rect(panel.x + 22f, panel.y + 86f, panel.width - 44f, 24f), info, smallStyle, new Color(0.82f, 0.86f, 0.94f));
        }

        void DrawLegend(float width, float height)
        {
            float w = Mathf.Min(1000f, width - 80f);
            var panel = new Rect(width * 0.5f - w * 0.5f, height - 126f, w, 96f);

            GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.6f);
            GUI.DrawTexture(panel, white);
            DrawOutline(panel, new Color(1f, 1f, 1f, 0.12f), 2f);

            ShadowLabel(new Rect(panel.x + 18f, panel.y + 8f, panel.width - 36f, 26f),
                "P1   WASD mover   Z soco   X chute   C bloquear   V dash   B super", smallStyle, Color1, TextAnchor.MiddleLeft);
            ShadowLabel(new Rect(panel.x + 18f, panel.y + 36f, panel.width - 36f, 26f),
                "P2   SETAS mover   H soco   J chute   K bloquear   L dash   U arremesso", smallStyle, Color2, TextAnchor.MiddleLeft);
            ShadowLabel(new Rect(panel.x + 18f, panel.y + 64f, panel.width - 36f, 24f),
                "F1 mostra hitboxes (verde = hurtbox, vermelho = hitbox ativa)", smallStyle,
                new Color(0.7f, 0.75f, 0.85f), TextAnchor.MiddleLeft);
        }

        void DrawMatchOver(float width, float height)
        {
            bool p1Dead = player1 != null && player1.IsDefeated;
            bool p2Dead = player2 != null && player2.IsDefeated;

            string title = "K.O.!";
            string subtitle;
            Color accent;

            if (p1Dead && p2Dead)
            {
                subtitle = "EMPATE!";
                accent = Color.white;
            }
            else if (p2Dead)
            {
                subtitle = "JOGADOR 1 VENCEU!";
                accent = Color1;
            }
            else
            {
                subtitle = "JOGADOR 2 VENCEU!";
                accent = Color2;
            }

            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), white);

            float boxW = 620f;
            float boxH = 260f;
            var box = new Rect(width * 0.5f - boxW * 0.5f, height * 0.5f - boxH * 0.5f, boxW, boxH);

            GUI.color = new Color(0.05f, 0.06f, 0.1f, 0.92f);
            GUI.DrawTexture(box, white);
            DrawOutline(box, accent, 4f);

            ShadowLabel(new Rect(box.x, box.y + 24f, box.width, 76f), title, koStyle, new Color(1f, 0.85f, 0.25f));
            ShadowLabel(new Rect(box.x, box.y + 102f, box.width, 44f), subtitle, centerStyle, accent);

            GUI.color = Color.white;
            var restartRect = new Rect(box.x + box.width * 0.5f - 170f, box.y + 168f, 340f, 48f);
            GUI.color = accent;
            GUI.DrawTexture(restartRect, white);
            GUI.color = Color.white;
            if (GUI.Button(restartRect, "JOGAR NOVAMENTE (R)", buttonStyle))
                RestartMatch();

            if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                var menuRect = new Rect(box.x + box.width * 0.5f - 130f, box.y + 224f, 260f, 28f);
                if (GUI.Button(menuRect, "MENU PRINCIPAL", smallStyle))
                    SceneManager.LoadScene("MainMenu");
            }
        }

        void DrawPopups(float scale)
        {
            for (int i = 0; i < popups.Count; i++)
            {
                Popup p = popups[i];
                if (!TryWorldToGui(p.world, scale, out Vector2 gui)) continue;

                float t = Mathf.Clamp01(p.age / 0.9f);
                float alpha = 1f - t * t;
                float y = gui.y - 90f * t;

                var rect = new Rect(gui.x - 120f, y - 28f, 240f, 56f);
                Color c = p.color;
                c.a = alpha;
                ShadowLabel(rect, p.text, popupStyle, c);
            }
        }

        void DrawSparks(float scale)
        {
            for (int i = 0; i < sparks.Count; i++)
            {
                Spark s = sparks[i];
                if (!TryWorldToGui(s.world, scale, out Vector2 gui)) continue;

                float t = Mathf.Clamp01(s.age / 0.32f);
                float size = Mathf.Lerp(30f, s.size, t);
                float alpha = (1f - t) * 0.9f;

                Color c = s.color;
                c.a = alpha;
                GUI.color = c;
                GUI.DrawTexture(new Rect(gui.x - size * 0.5f, gui.y - size * 0.5f, size, size), glow);
            }
        }

        void DrawHitboxes(float scale, float width)
        {
            DrawFighterHitbox(player1, scale, new Color(0.25f, 1f, 0.45f), new Color(1f, 0.2f, 0.2f));
            DrawFighterHitbox(player2, scale, new Color(0.25f, 1f, 0.45f), new Color(1f, 0.2f, 0.2f));

            ShadowLabel(new Rect(width * 0.5f - 260f, 104f, 520f, 26f), "HITBOXES: ON (F1)", smallStyle, new Color(1f, 0.9f, 0.4f));
        }

        void DrawFighterHitbox(FighterController fighter, float scale, Color hurtColor, Color hitColor)
        {
            if (fighter == null) return;

            var collider = fighter.GetComponent<BoxCollider2D>();
            if (collider != null)
            {
                Bounds b = collider.bounds;
                if (TryWorldRectToGui(new Rect(b.min.x, b.min.y, b.size.x, b.size.y), scale, out Rect hurt))
                    DrawOutline(hurt, hurtColor, 2f);
            }

            if (fighter.HasActiveHitbox && TryWorldRectToGui(fighter.ActiveHitboxRect, scale, out Rect hit))
                DrawOutline(hit, hitColor, 3f);
        }

        bool TryWorldToGui(Vector2 world, float scale, out Vector2 gui)
        {
            gui = default;
            Camera cam = Camera.main;
            if (cam == null) return false;

            Vector3 screen = cam.WorldToScreenPoint(new Vector3(world.x, world.y, 0f));
            if (screen.z < 0f) return false;

            gui = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
            return true;
        }

        bool TryWorldRectToGui(Rect worldRect, float scale, out Rect gui)
        {
            gui = default;
            Camera cam = Camera.main;
            if (cam == null) return false;

            Vector3 min = cam.WorldToScreenPoint(new Vector3(worldRect.xMin, worldRect.yMin, 0f));
            Vector3 max = cam.WorldToScreenPoint(new Vector3(worldRect.xMax, worldRect.yMax, 0f));
            if (min.z < 0f || max.z < 0f) return false;

            float xMin = min.x / scale;
            float xMax = max.x / scale;
            float yTop = (Screen.height - max.y) / scale;
            float yBottom = (Screen.height - min.y) / scale;

            gui = new Rect(xMin, yTop, xMax - xMin, yBottom - yTop);
            return true;
        }

        void DrawOutline(Rect rect, Color color, float thickness)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), white);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), white);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), white);
            GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), white);
        }

        void ShadowLabel(Rect rect, string text, GUIStyle style, Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            style.alignment = alignment;

            Color previous = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);

            style.normal.textColor = color;
            GUI.Label(rect, text, style);

            style.normal.textColor = previous;
        }

        void EnsureAssets()
        {
            if (white == null) white = Texture2D.whiteTexture;
            if (glow == null) glow = MakeGlowTexture(64);

            if (nameStyle == null)
            {
                nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
                barStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
                smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
                popupStyle = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold };
                centerStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
                koStyle = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold };
                buttonStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 22,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                buttonStyle.normal.textColor = new Color(0.03f, 0.04f, 0.07f);
            }
        }

        static Texture2D MakeGlowTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace IFBattle
{
    /// <summary>
    /// Controla o fluxo da luta: desliga a vida infinita, detecta o K.O., faz a
    /// camera lenta, mostra a tela de resultado (revanche / menu principal) e
    /// o menu de pausa (Esc). Tudo em IMGUI, como o PrototypeHUD, entao nao
    /// depende de Canvas nem de fontes na cena.
    ///
    /// E criado sozinho pelo FighterController (FightManager.EnsureExists).
    /// </summary>
    public class FightManager : MonoBehaviour
    {
        public const string MenuSceneName = "MainMenu";

        const float KnockOutSlowMotion = 0.3f;
        const float KnockOutDuration = 1.1f; // segundos reais antes do resultado

        enum Phase
        {
            Fighting,
            Paused,
            KnockOut,
            Result
        }

        public static FightManager Instance { get; private set; }

        FighterController player1;
        FighterController player2;
        FighterController winner;
        bool draw;

        Phase phase = Phase.Fighting;
        float phaseTimer;

        GUIStyle titleStyle;
        GUIStyle bigStyle;
        GUIStyle textStyle;
        GUIStyle buttonStyle;

        static readonly Color Color1 = new Color(0.22f, 0.82f, 1f);
        static readonly Color Color2 = new Color(1f, 0.62f, 0.24f);

        public static void EnsureExists()
        {
            if (Instance != null) return;

            FightManager existing = FindFirstObjectByType<FightManager>();
            if (existing != null)
            {
                Instance = existing;
                return;
            }

            var go = new GameObject("FightManager");
            go.AddComponent<FightManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        void Start()
        {
            Time.timeScale = 1f;

            FighterController[] all = FindObjectsByType<FighterController>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].playerIndex == 1) player1 = all[i];
                else if (all[i].playerIndex == 2) player2 = all[i];
            }

            // Fim da vida infinita do prototipo.
            PrepareHealth(player1);
            PrepareHealth(player2);
        }

        static void PrepareHealth(FighterController fighter)
        {
            if (fighter == null || fighter.health == null) return;

            fighter.health.infiniteHealth = false;
            if (fighter.health.maxHealth <= 0f) fighter.health.maxHealth = 100f;
            fighter.health.health = fighter.health.maxHealth;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;

            switch (phase)
            {
                case Phase.Fighting:
                    CheckKnockOut();
                    if (Pressed(kb, Key.Escape)) SetPaused(true);
                    break;

                case Phase.Paused:
                    if (Pressed(kb, Key.Escape) || Pressed(kb, Key.Enter) || Pressed(kb, Key.NumpadEnter))
                        SetPaused(false);
                    else if (Pressed(kb, Key.M))
                        GoToMenu();
                    break;

                case Phase.KnockOut:
                    phaseTimer += Time.unscaledDeltaTime;
                    if (phaseTimer >= KnockOutDuration)
                    {
                        Time.timeScale = 1f;
                        phase = Phase.Result;
                    }
                    break;

                case Phase.Result:
                    if (Pressed(kb, Key.Enter) || Pressed(kb, Key.NumpadEnter) || Pressed(kb, Key.R))
                        Rematch();
                    else if (Pressed(kb, Key.Escape) || Pressed(kb, Key.M))
                        GoToMenu();
                    break;
            }
        }

        static bool Pressed(Keyboard kb, Key key)
        {
            if (kb == null) return false;
            var control = kb[key];
            return control != null && control.wasPressedThisFrame;
        }

        void CheckKnockOut()
        {
            bool defeated1 = IsDefeated(player1);
            bool defeated2 = IsDefeated(player2);
            if (!defeated1 && !defeated2) return;

            if (defeated1 && defeated2)
            {
                draw = true;
                winner = null;
                player1.EndFight(false);
                player2.EndFight(false);
            }
            else
            {
                winner = defeated1 ? player2 : player1;
                FighterController loser = defeated1 ? player1 : player2;
                winner.EndFight(true);
                loser.EndFight(false);
            }

            phase = Phase.KnockOut;
            phaseTimer = 0f;
            Time.timeScale = KnockOutSlowMotion;
        }

        static bool IsDefeated(FighterController fighter)
        {
            return fighter != null && fighter.health != null && fighter.health.IsDefeated;
        }

        void SetPaused(bool paused)
        {
            phase = paused ? Phase.Paused : Phase.Fighting;
            Time.timeScale = paused ? 0f : 1f;
        }

        void Rematch()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void GoToMenu()
        {
            Time.timeScale = 1f;

            if (Application.CanStreamedLevelBeLoaded(MenuSceneName))
                SceneManager.LoadScene(MenuSceneName);
            else
                Debug.LogError("[IFBattle] Cena '" + MenuSceneName + "' nao esta nos Build Settings (File > Build Profiles > Scene List).");
        }

        // ---------------------------------------------------------------- IMGUI

        void OnGUI()
        {
            if (phase == Phase.Fighting) return;

            EnsureStyles();
            GUI.depth = -1000;

            float scale = Screen.height / 1080f;
            if (scale <= 0f) return;

            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            const float height = 1080f;

            switch (phase)
            {
                case Phase.KnockOut: DrawKnockOut(width, height); break;
                case Phase.Paused: DrawPause(width, height); break;
                case Phase.Result: DrawResult(width, height); break;
            }

            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;
        }

        void DrawKnockOut(float width, float height)
        {
            float t = Mathf.Clamp01(phaseTimer / 0.25f);
            Dim(width, height, 0.25f * t);

            float size = Mathf.Lerp(1.6f, 1f, t);
            var rect = new Rect(width * 0.5f - 600f * size, height * 0.38f - 120f * size, 1200f * size, 240f * size);
            Label(rect, "K.O.!", bigStyle, new Color(1f, 0.9f, 0.3f, t));
        }

        void DrawPause(float width, float height)
        {
            Dim(width, height, 0.7f);

            Label(new Rect(width * 0.5f - 500f, 250f, 1000f, 120f), "PAUSADO", titleStyle, Color.white);

            if (Button(new Rect(width * 0.5f - 260f, 430f, 520f, 90f), "CONTINUAR  (Esc)", Color1))
                SetPaused(false);

            if (Button(new Rect(width * 0.5f - 260f, 550f, 520f, 90f), "MENU PRINCIPAL  (M)", Color2))
                GoToMenu();
        }

        void DrawResult(float width, float height)
        {
            Dim(width, height, 0.78f);

            var panel = new Rect(width * 0.5f - 640f, 130f, 1280f, 820f);
            Fill(panel, new Color(0.03f, 0.04f, 0.08f, 0.92f));
            Outline(panel, new Color(1f, 1f, 1f, 0.18f), 3f);

            string title;
            Color titleColor;
            if (draw || winner == null)
            {
                title = "EMPATE!";
                titleColor = Color.white;
            }
            else
            {
                title = "JOGADOR " + winner.playerIndex + " VENCEU!";
                titleColor = winner.playerIndex == 1 ? Color1 : Color2;
            }

            Label(new Rect(panel.x, panel.y + 30f, panel.width, 120f), title, titleStyle, titleColor);

            DrawStats(new Rect(panel.x + 60f, panel.y + 190f, 540f, 330f), player1, player2, Color1);
            DrawStats(new Rect(panel.xMax - 600f, panel.y + 190f, 540f, 330f), player2, player1, Color2);

            if (Button(new Rect(panel.center.x - 260f, panel.y + 560f, 520f, 90f), "REVANCHE  (Enter)", Color1))
                Rematch();

            if (Button(new Rect(panel.center.x - 260f, panel.y + 670f, 520f, 90f), "MENU PRINCIPAL  (Esc)", Color2))
                GoToMenu();
        }

        void DrawStats(Rect rect, FighterController self, FighterController other, Color accent)
        {
            Fill(rect, new Color(1f, 1f, 1f, 0.05f));
            Fill(new Rect(rect.x, rect.y, 8f, rect.height), accent);

            string name = self != null ? "JOGADOR " + self.playerIndex : "JOGADOR";
            Label(new Rect(rect.x + 30f, rect.y + 12f, rect.width - 40f, 50f), name, textStyle, accent, TextAnchor.MiddleLeft, 38);

            FighterHealth mine = self != null ? self.health : null;
            FighterHealth theirs = other != null ? other.health : null;

            string[] lines =
            {
                "Vida restante:   " + (mine != null ? Mathf.CeilToInt(mine.health) + " / " + Mathf.CeilToInt(mine.maxHealth) : "-"),
                "Dano causado:   " + (theirs != null ? Mathf.RoundToInt(theirs.totalDamage).ToString() : "-"),
                "Golpes acertados:   " + (theirs != null ? theirs.hitsTaken.ToString() : "-"),
                "Defesas:   " + (mine != null ? mine.hitsBlocked.ToString() : "-"),
            };

            for (int i = 0; i < lines.Length; i++)
            {
                Label(new Rect(rect.x + 30f, rect.y + 80f + i * 58f, rect.width - 40f, 50f),
                    lines[i], textStyle, new Color(0.88f, 0.92f, 1f), TextAnchor.MiddleLeft, 30);
            }
        }

        // ------------------------------------------------------------- helpers

        bool Button(Rect rect, string text, Color accent)
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = accent;
            bool clicked = GUI.Button(rect, text, buttonStyle);
            GUI.backgroundColor = previous;
            return clicked;
        }

        static void Dim(float width, float height, float alpha)
        {
            Fill(new Rect(0f, 0f, width, height), new Color(0f, 0f, 0f, alpha));
        }

        static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void Outline(Rect rect, Color color, float thickness)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void Label(Rect rect, string text, GUIStyle style, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, int fontSize = 0)
        {
            int previousSize = style.fontSize;
            if (fontSize > 0) style.fontSize = fontSize;
            style.alignment = alignment;

            Color previous = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.75f * color.a);
            GUI.Label(new Rect(rect.x + 3f, rect.y + 3f, rect.width, rect.height), text, style);

            style.normal.textColor = color;
            GUI.Label(rect, text, style);

            style.normal.textColor = previous;
            style.fontSize = previousSize;
        }

        void EnsureStyles()
        {
            if (titleStyle != null) return;

            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 84, fontStyle = FontStyle.Bold };
            bigStyle = new GUIStyle(GUI.skin.label) { fontSize = 220, fontStyle = FontStyle.Bold };
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 36, fontStyle = FontStyle.Bold };
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.white;
        }
    }
}

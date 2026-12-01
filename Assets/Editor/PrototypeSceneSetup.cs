using System;
using System.Collections.Generic;
using IFBattle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace IFBattle.EditorTools
{
    /// <summary>
    /// Monta o prototipo na cena aberta: componentes, sprites, hitboxes por
    /// frame, camera, HUD e layers de render. Pode ser rodado pelo menu ou
    /// automaticamente quando a cena ainda nao foi configurada.
    /// </summary>
    public static class PrototypeSceneSetup
    {
        const string Fighter1Sheet = "Assets/Sprites/Lutadores/lutador1.png";
        const string Fighter2Sheet = "Assets/Sprites/Lutadores/lutador2.png";
        const string PhysicsMaterialPath = "Assets/Settings/FighterFriction.physicsMaterial2D";

        public const int CurrentSetupVersion = 2;

        [MenuItem("IFBattle/Configurar Prototipo na Cena Aberta")]
        public static void SetupFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[IFBattle] Saia do Play Mode para configurar a cena.");
                return;
            }

            Setup(true);
        }

        public static void Setup(bool force)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[IFBattle] Nenhuma cena aberta.");
                return;
            }

            Dictionary<string, Sprite> p1Sprites = LoadSprites(Fighter1Sheet);
            Dictionary<string, Sprite> p2Sprites = LoadSprites(Fighter2Sheet);

            if (p1Sprites.Count == 0 || p2Sprites.Count == 0)
            {
                Debug.LogError("[IFBattle] Sprites nao encontrados. Confira se os sheets estao em Assets/Sprites/Lutadores.");
                return;
            }

            GameObject playersRoot = GameObject.Find("Jogadores");
            if (playersRoot == null) playersRoot = new GameObject("Jogadores");

            GameObject p1 = GameObject.Find("Jogador1");
            if (p1 == null) p1 = CreateFighter("Jogador1", playersRoot.transform);

            GameObject p2 = GameObject.Find("Jogador2");
            if (p2 == null) p2 = CreateFighter("Jogador2", playersRoot.transform);

            GameObject ground = GameObject.Find("Chao");
            float groundTop = GetGroundTop(ground);

            ConfigureCamera();
            ConfigureGround(ground);
            ConfigureFighter(p1, p1Sprites, 1, p2.transform, groundTop, -4f, 1);
            ConfigureFighter(p2, p2Sprites, 2, p1.transform, groundTop, 4f, -1);
            ConfigureHud(p1, p2);

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[IFBattle] Prototipo configurado (force={force}). Pressione Play. Salve a cena com Ctrl+S para manter as referencias.");
        }

        static Dictionary<string, Sprite> LoadSprites(string path)
        {
            var result = new Dictionary<string, Sprite>();
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite sprite)
                    result[sprite.name] = sprite;
            }
            return result;
        }

        static GameObject CreateFighter(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(go.transform, false);
            visual.AddComponent<SpriteRenderer>();

            go.AddComponent<Rigidbody2D>();
            go.AddComponent<BoxCollider2D>();
            return go;
        }

        static void ConfigureFighter(
            GameObject go,
            Dictionary<string, Sprite> sprites,
            int playerIndex,
            Transform opponent,
            float groundTop,
            float startX,
            int facing)
        {
            go.transform.position = new Vector3(startX, groundTop, 0f);
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 1.5f;

            SpriteRenderer rootRenderer = go.GetComponent<SpriteRenderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;

            Transform visual = go.transform.Find("Sprite");
            if (visual == null)
            {
                var child = new GameObject("Sprite");
                child.transform.SetParent(go.transform, false);
                visual = child.transform;
            }

            SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
            renderer.sprite = GetSprite(sprites, "idle");
            renderer.color = Color.white;
            renderer.flipX = false;
            renderer.sortingLayerName = HasSortingLayer("Characters") ? "Characters" : "Default";
            renderer.sortingOrder = 0;

            Rigidbody2D rb = GetOrAdd<Rigidbody2D>(go);
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionY;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            rb.linearDamping = 0f;
            rb.angularDamping = 0f;

            BoxCollider2D collider = GetOrAdd<BoxCollider2D>(go);
            collider.isTrigger = false;
            collider.enabled = true;
            collider.size = new Vector2(1.7f, 2.3f);
            collider.offset = new Vector2(0f, 1.15f);
            collider.sharedMaterial = GetFrictionMaterial();

            FighterInput input = GetOrAdd<FighterInput>(go);
            if (playerIndex == 1)
            {
                input.left = Key.A;
                input.right = Key.D;
                input.up = Key.W;
                input.down = Key.S;
                input.punch = Key.Z;
                input.kick = Key.X;
                input.block = Key.C;
                input.dash = Key.V;
            }
            else
            {
                input.left = Key.LeftArrow;
                input.right = Key.RightArrow;
                input.up = Key.UpArrow;
                input.down = Key.DownArrow;
                input.punch = Key.H;
                input.kick = Key.J;
                input.block = Key.K;
                input.dash = Key.L;
            }

            FighterVisuals visuals = GetOrAdd<FighterVisuals>(go);
            visuals.spriteRenderer = renderer;
            visuals.anchors = BuildAnchors(playerIndex == 1 ? FighterSpriteMetrics.Player1 : FighterSpriteMetrics.Player2, sprites);

            FighterHealth health = GetOrAdd<FighterHealth>(go);
            health.infiniteHealth = true;
            health.maxHealth = 100f;
            health.health = 100f;

            Transform hitboxTransform = go.transform.Find("Hitbox");
            if (hitboxTransform == null)
            {
                var hitboxObject = new GameObject("Hitbox");
                hitboxObject.transform.SetParent(go.transform, false);
                hitboxTransform = hitboxObject.transform;
            }

            BoxCollider2D hitboxBox = GetOrAdd<BoxCollider2D>(hitboxTransform.gameObject);
            hitboxBox.isTrigger = true;
            hitboxBox.enabled = false;
            hitboxBox.size = new Vector2(0.8f, 0.5f);

            AttackHitbox hitbox = GetOrAdd<AttackHitbox>(hitboxTransform.gameObject);
            hitbox.box = hitboxBox;

            FighterController controller = GetOrAdd<FighterController>(go);
            controller.setupVersion = CurrentSetupVersion;
            controller.hurtFlashColor = new Color(1f, 0.28f, 0.22f);
            controller.blockFlashColor = new Color(0.55f, 0.9f, 1f);
            controller.playerIndex = playerIndex;
            controller.input = input;
            controller.visuals = visuals;
            controller.health = health;
            controller.attackHitbox = hitbox;
            controller.opponent = opponent;
            controller.sprites = new FighterSprites
            {
                idle = GetSprite(sprites, "idle"),
                idle2 = GetSprite(sprites, "idle2"),
                walk = GetSprite(sprites, "walk"),
                walk2 = GetSprite(sprites, "walk2"),
                block = GetSprite(sprites, "block"),
                hurt = GetSprite(sprites, "hurt"),
                dash = GetSprite(sprites, "dash"),
                crouch = GetSprite(sprites, "crouch"),
            };
            controller.punchAttack = MakePunch(playerIndex, sprites);
            controller.kickAttack = MakeKick(playerIndex, sprites);
            controller.facing = facing;
            controller.arenaMinX = -7.6f;
            controller.arenaMaxX = 7.6f;
            controller.arenaCamera = UnityEngine.Object.FindFirstObjectByType<ArenaCamera>();

            // Preview do idle ja alinhado no chao, mesmo antes de dar Play.
            FighterSpriteMetrics.Anchor idleAnchor =
                (playerIndex == 1 ? FighterSpriteMetrics.Player1 : FighterSpriteMetrics.Player2)["idle"];
            visual.localPosition = new Vector3(idleAnchor.LocalX * facing, idleAnchor.FootY, 0f);
            visual.localRotation = Quaternion.identity;
            visual.localScale = new Vector3(facing, 1f, 1f);
        }

        static AttackDefinition MakePunch(int playerIndex, Dictionary<string, Sprite> sprites)
        {
            bool p1 = playerIndex == 1;

            return new AttackDefinition
            {
                displayName = "Soco",
                damage = 6f,
                hitStun = 0.20f,
                knockback = 5f,
                blockStun = 0.10f,
                blockKnockback = 1.8f,
                frames = new[]
                {
                    new AttackFrame
                    {
                        sprite = GetSprite(sprites, "punch"),
                        duration = 0.09f,
                        active = true,
                        hitboxOffset = p1 ? new Vector2(0.73f, 1.07f) : new Vector2(0.78f, 1.08f),
                        hitboxSize = new Vector2(p1 ? 0.78f : 0.80f, 0.52f),
                    },
                    new AttackFrame
                    {
                        sprite = GetSprite(sprites, "punch2"),
                        duration = 0.10f,
                        active = true,
                        hitboxOffset = p1 ? new Vector2(0.60f, 1.03f) : new Vector2(0.63f, 1.10f),
                        hitboxSize = new Vector2(0.55f, 0.50f),
                    },
                    new AttackFrame
                    {
                        sprite = GetSprite(sprites, "punch2"),
                        duration = 0.11f,
                        active = false,
                        hitboxOffset = p1 ? new Vector2(0.60f, 1.03f) : new Vector2(0.63f, 1.10f),
                        hitboxSize = new Vector2(0.55f, 0.50f),
                    },
                }
            };
        }

        static AttackDefinition MakeKick(int playerIndex, Dictionary<string, Sprite> sprites)
        {
            bool p1 = playerIndex == 1;

            return new AttackDefinition
            {
                displayName = "Chute",
                damage = 10f,
                hitStun = 0.30f,
                knockback = 7f,
                blockStun = 0.14f,
                blockKnockback = 2.6f,
                frames = new[]
                {
                    new AttackFrame
                    {
                        sprite = GetSprite(sprites, "kick"),
                        duration = 0.11f,
                        active = true,
                        hitboxOffset = p1 ? new Vector2(0.58f, 0.85f) : new Vector2(0.60f, 0.95f),
                        hitboxSize = new Vector2(0.62f, p1 ? 0.78f : 0.65f),
                    },
                    new AttackFrame
                    {
                        sprite = GetSprite(sprites, "kick2"),
                        duration = 0.12f,
                        active = true,
                        hitboxOffset = p1 ? new Vector2(0.73f, 0.60f) : new Vector2(0.75f, 0.62f),
                        hitboxSize = new Vector2(0.70f, p1 ? 0.68f : 0.62f),
                    },
                    new AttackFrame
                    {
                        sprite = GetSprite(sprites, "kick2"),
                        duration = 0.15f,
                        active = false,
                        hitboxOffset = p1 ? new Vector2(0.73f, 0.60f) : new Vector2(0.75f, 0.62f),
                        hitboxSize = new Vector2(0.70f, p1 ? 0.68f : 0.62f),
                    },
                }
            };
        }

        static FrameAnchor[] BuildAnchors(
            Dictionary<string, FighterSpriteMetrics.Anchor> metrics,
            Dictionary<string, Sprite> sprites)
        {
            var result = new List<FrameAnchor>();
            foreach (KeyValuePair<string, FighterSpriteMetrics.Anchor> entry in metrics)
            {
                if (!sprites.ContainsKey(entry.Key)) continue;
                result.Add(new FrameAnchor
                {
                    spriteName = entry.Key,
                    localX = entry.Value.LocalX,
                    footY = entry.Value.FootY,
                });
            }
            return result.ToArray();
        }

        static void ConfigureGround(GameObject ground)
        {
            if (ground == null) return;

            SpriteRenderer renderer = ground.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.sortingLayerName = HasSortingLayer("Ground") ? "Ground" : "Default";
                renderer.sortingOrder = 0;
            }

            ground.layer = 0;
        }

        static void ConfigureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                Debug.LogWarning("[IFBattle] Camera.main nao encontrada. Marque a camera com a tag MainCamera.");
                return;
            }

            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            GetOrAdd<ArenaCamera>(camera.gameObject);
        }

        static void ConfigureHud(GameObject p1, GameObject p2)
        {
            GameObject hudObject = GameObject.Find("HUD");
            if (hudObject == null) hudObject = new GameObject("HUD");

            PrototypeHUD hud = GetOrAdd<PrototypeHUD>(hudObject);
            hud.player1 = p1.GetComponent<FighterController>();
            hud.player2 = p2.GetComponent<FighterController>();
        }

        static float GetGroundTop(GameObject ground)
        {
            if (ground == null) return 0f;

            var collider = ground.GetComponent<Collider2D>();
            if (collider != null) return collider.bounds.max.y;

            var renderer = ground.GetComponent<SpriteRenderer>();
            if (renderer != null) return renderer.bounds.max.y;

            return ground.transform.position.y;
        }

        static PhysicsMaterial2D GetFrictionMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(PhysicsMaterialPath);
            if (material != null) return material;

            material = new PhysicsMaterial2D("FighterFriction")
            {
                friction = 0f,
                bounciness = 0f,
            };

            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");

            AssetDatabase.CreateAsset(material, PhysicsMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        static bool HasSortingLayer(string name)
        {
            SortingLayer[] layers = SortingLayer.layers;
            for (int i = 0; i < layers.Length; i++)
                if (layers[i].name == name) return true;
            return false;
        }

        static Sprite GetSprite(Dictionary<string, Sprite> sprites, string name)
        {
            return sprites.TryGetValue(name, out Sprite sprite) ? sprite : null;
        }

        static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }
    }

    /// <summary>Roda o setup uma vez quando a cena SampleScene ainda nao tem o prototipo.</summary>
    [InitializeOnLoad]
    static class PrototypeAutoSetup
    {
        static PrototypeAutoSetup()
        {
            EditorApplication.delayCall += TryRun;
        }

        static void TryRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "SampleScene") return;

            GameObject p1 = GameObject.Find("Jogador1");
            if (p1 == null) return;

            FighterController controller = p1.GetComponent<FighterController>();
            if (controller != null && controller.setupVersion >= PrototypeSceneSetup.CurrentSetupVersion)
                return;

            try
            {
                PrototypeSceneSetup.Setup(false);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}

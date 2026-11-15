using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CookWorld.EditorTools
{
    /// <summary>
    /// Menu: Cook World > Build Game (Menu + Level 1)
    /// Generates Assets/CookWorld/Scenes/MainMenu.unity and Level1_Kleja.unity from the art in
    /// Assets/CookWorld/Art and adds both to Build Settings. Safe to run again (overwrites the scenes).
    /// </summary>
    public static class CookWorldBuilder
    {
        const string Root = "Assets/CookWorld";
        const string Art = Root + "/Art";
        const string ScenesDir = Root + "/Scenes";
        const string MenuScenePath = ScenesDir + "/MainMenu.unity";
        const string LevelScenePath = ScenesDir + "/Level1_Kleja.unity";
        const string AnimDir = Root + "/Animations";
        const string KlejaControllerPath = AnimDir + "/Kleja.controller";

        const float Floor = -3f;          // top of the normal counters
        const float CounterBottom = -9f;  // counters extend below the screen
        const float TopStrip = 20f / 64f; // height of the counter-top tile in units

        static Material spriteMat;
        static Font font;

        // ------------------------------------------------------------------ entry point

        [MenuItem("Cook World/Build Game (Menu + Level 1)", priority = 0)]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Make sure the importer settings (PPU, pivots, point filtering) are applied.
            AssetDatabase.ImportAsset(Art, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

            spriteMat = FindSpriteMaterial();
            font = AssetDatabase.LoadAssetAtPath<Font>(Art + "/Fonts/PressStart2P-Regular.ttf");
            if (!AssetDatabase.IsValidFolder(ScenesDir)) AssetDatabase.CreateFolder(Root, "Scenes");

            BuildMenuScene();
            BuildLevel1();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(LevelScenePath, true)
            };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MenuScenePath);

            EditorUtility.DisplayDialog("Cook World",
                "Built MainMenu and Level1_Kleja and added them to Build Settings.\n\nPress Play to start from the title screen.",
                "Let's cook!");
        }

        [MenuItem("Cook World/Reset Kleja Animations", priority = 40)]
        static void ResetAnimations()
        {
            if (!EditorUtility.DisplayDialog("Cook World",
                "This deletes your edited Kleja animation clips and recreates the defaults. Continue?", "Reset", "Cancel")) return;
            AssetDatabase.DeleteAsset(AnimDir);
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Cook World", "Done. Run Cook World > Build Game to regenerate the clips and scenes.", "OK");
        }

        [MenuItem("Cook World/Open Level 1", priority = 20)]
        static void OpenLevel()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(LevelScenePath);
        }

        [MenuItem("Cook World/Open Main Menu", priority = 21)]
        static void OpenMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(MenuScenePath);
        }

        // ------------------------------------------------------------------ helpers

        static Material FindSpriteMaterial()
        {
            // Unlit so sprites render correctly in Built-in, URP and URP 2D (no 2D lights needed).
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                var urp = AssetDatabase.LoadAssetAtPath<Material>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
                if (urp) return urp;
            }
            return AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        }

        static Sprite S(string relPath)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/" + relPath + ".png");
            if (!s) Debug.LogError("Cook World: missing sprite " + relPath);
            return s;
        }

        static GameObject GO(string name, Transform parent, Vector3 worldPos)
        {
            var g = new GameObject(name);
            if (parent) g.transform.SetParent(parent, false);
            g.transform.position = worldPos;
            return g;
        }

        static SpriteRenderer AddSprite(GameObject g, Sprite s, int order)
        {
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            if (spriteMat) sr.sharedMaterial = spriteMat;
            return sr;
        }

        static Camera MakeCamera(float size)
        {
            var g = new GameObject("Main Camera");
            g.tag = "MainCamera";
            g.transform.position = new Vector3(0f, 0f, -10f);
            var c = g.AddComponent<Camera>();
            c.orthographic = true;
            c.orthographicSize = size;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color32(58, 34, 24, 255);
            c.nearClipPlane = 0.3f;
            c.farClipPlane = 100f;
            g.AddComponent<AudioListener>();
            return c;
        }

        static Sprite[] Kleja(params int[] idx)
        {
            var arr = new Sprite[idx.Length];
            for (int i = 0; i < idx.Length; i++) arr[i] = S("Characters/kleja_" + idx[i]);
            return arr;
        }

        // ------------------------------------------------------------------ Kleja animations

        struct ClipDef
        {
            public string name; public bool loop; public string[] frames; public float[] times;
            public ClipDef(string n, bool l, string[] f, float[] t) { name = n; loop = l; frames = f; times = t; }
        }

        // Frames: kleja_0 smile, kleja_1 eyes closed, kleja_2 / kleja_3 walk steps, kleja_4 hop,
        //         kleja_5 big laugh, kleja_6 ouch, kleja_7 cheer with sparkles, kleja_burnt oven burn.
        static readonly ClipDef[] KlejaClips =
        {
            new ClipDef("Idle", true,      new[]{"0","1","0","1","0","1"},          new[]{2.0f,0.15f,1.6f,0.12f,0.12f,0.12f}),
            new ClipDef("IdleFun", true,   new[]{"5","7","5","7","1"},              new[]{0.3f,0.35f,0.3f,0.45f,0.3f}),
            new ClipDef("Walk", true,      new[]{"2","0","3","0"},                  new[]{0.12f,0.08f,0.12f,0.08f}),
            new ClipDef("JumpUp", true,    new[]{"4"},                              new[]{0.2f}),
            new ClipDef("Fall", true,      new[]{"5"},                              new[]{0.2f}),
            new ClipDef("Land", false,     new[]{"1"},                              new[]{0.14f}),
            new ClipDef("Collect", false,  new[]{"7","5"},                          new[]{0.3f,0.25f}),
            new ClipDef("Hello", false,    new[]{"7","0","7","1"},                  new[]{0.3f,0.2f,0.3f,0.3f}),
            new ClipDef("Hurt", true,      new[]{"6"},                              new[]{0.2f}),
            new ClipDef("Burnt", true,     new[]{"burnt"},                          new[]{0.2f}),
            new ClipDef("Celebrate", true, new[]{"7","5","7","2","7","3"},          new[]{0.25f,0.2f,0.25f,0.15f,0.25f,0.15f}),
        };

        /// <summary>
        /// Creates Assets/CookWorld/Animations (Kleja.controller + one .anim per state) the first time.
        /// If it already exists it is reused, so edits made in the Animation window survive rebuilding.
        /// </summary>
        static RuntimeAnimatorController GetOrCreateKlejaAnimator()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(KlejaControllerPath);
            if (existing) return existing;

            if (!AssetDatabase.IsValidFolder(AnimDir)) AssetDatabase.CreateFolder(Root, "Animations");
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(KlejaControllerPath);
            var sm = ctrl.layers[0].stateMachine;

            for (int c = 0; c < KlejaClips.Length; c++)
            {
                var def = KlejaClips[c];
                var clip = new AnimationClip { name = "Kleja_" + def.name, frameRate = 60f };
                var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                var keys = new ObjectReferenceKeyframe[def.frames.Length + 1];
                float t = 0f;
                for (int i = 0; i < def.frames.Length; i++)
                {
                    keys[i] = new ObjectReferenceKeyframe { time = t, value = S("Characters/kleja_" + def.frames[i]) };
                    t += def.times[i];
                }
                // Hold the last frame until the end of the clip.
                keys[def.frames.Length] = new ObjectReferenceKeyframe { time = t, value = keys[def.frames.Length - 1].value };
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = def.loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                AssetDatabase.CreateAsset(clip, AnimDir + "/Kleja_" + def.name + ".anim");
                var state = sm.AddState(def.name);
                state.motion = clip;
                if (def.name == "Idle") sm.defaultState = state;
            }
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        // ------------------------------------------------------------------ main menu

        static void BuildMenuScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = MakeCamera(4.5f);

            var bg = GO("Background", null, new Vector3(0, 0, 10));
            AddSprite(bg, S("Backgrounds/menu_bg"), -100);
            var p = bg.AddComponent<ParallaxBackground>();
            p.cam = cam; p.followFactor = 1f; p.levelMinX = 0f; p.levelMaxX = 0f;

            // Kleja hops on the terrace wall, blinking and smiling.
            var k = GO("Kleja", null, new Vector3(4.3f, -2.75f, 0));
            k.transform.localScale = Vector3.one * 1.35f;
            AddSprite(k, S("Characters/kleja_0"), 10);
            var anim = k.AddComponent<SimpleFrameAnimator>();
            anim.frames = Kleja(0, 1, 0, 5, 7, 5, 0, 2, 3, 2, 3, 4, 0, 6, 1);
            anim.durations = new[] { 1.4f, 0.15f, 0.8f, 0.3f, 0.4f, 0.3f, 0.5f, 0.15f, 0.15f, 0.15f, 0.15f, 0.4f, 0.6f, 0.35f, 0.3f };
            anim.hopHeight = 0.15f;
            anim.hopSpeed = 3f;

            var menu = new GameObject("MainMenu").AddComponent<MainMenu>();
            menu.font = font;
            menu.firstLevelScene = "Level1_Kleja";

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), MenuScenePath);
        }

        // ------------------------------------------------------------------ level 1

        static Transform geometry, items, hazards;
        static Sprite counterTop, cabinet, shelf, glow;

        static void BuildLevel1()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            counterTop = S("Tiles/counter_top");
            cabinet = S("Tiles/cabinet_tile");
            shelf = S("Tiles/shelf_tile");
            glow = S("FX/glow");

            const float levelMinX = -9f, levelMaxX = 57f;

            var cam = MakeCamera(3.8f); // zoomed in so Kleja reads nicely on screen
            var follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.minX = levelMinX; follow.maxX = levelMaxX; follow.minY = -6f; follow.maxY = 4f;

            var bg = GO("Kitchen Background", null, new Vector3(0, 0, 10));
            AddSprite(bg, S("Backgrounds/kitchen_bg"), -100);
            var par = bg.AddComponent<ParallaxBackground>();
            par.cam = cam; par.followFactor = 0.85f; par.levelMinX = levelMinX; par.levelMaxX = levelMaxX;

            geometry = new GameObject("Level Geometry").transform;
            items = new GameObject("Ingredients").transform;
            hazards = new GameObject("Hazards").transform;

            // ---- Layout (x ranges in world units) --------------------------------------
            // [start]  flour ........ gap  | oven + sugar shelf, patrolling cutter | raised counter: cinnamon shelf, cutter
            //          | two ovens with black lime between | pit with ghee shelf | patrolling cutter -> MIXING BOWL
            Counter("Counter A", -9f, 8f, Floor);
            Counter("Counter B", 10.5f, 22f, Floor);
            Counter("Counter C (raised)", 22f, 30f, Floor + 1.5f);
            Counter("Counter D", 30f, 40f, Floor);
            Counter("Counter E", 43.5f, 57f, Floor);

            Shelf("Shelf (sugar)", 15f, Floor + 2.2f, 3.2f);
            Shelf("Shelf (cinnamon)", 26f, Floor + 1.5f + 2.1f, 3f);
            Shelf("Shelf (over pit)", 41.75f, Floor + 0.6f, 1.8f);

            Wall("Left Wall", levelMinX - 0.5f);
            Wall("Right Wall", levelMaxX + 0.5f);

            // ---- Ingredients (Kleja recipe from the deck) ------------------------------
            var flour = MakeIngredient("Wheat Flour", "Ingredients/wheat_flour", new Vector2(3f, Floor + 0.75f));
            var sugar = MakeIngredient("Sugar", "Ingredients/sugar", new Vector2(15f, Floor + 2.2f + 0.7f));
            var cinnamon = MakeIngredient("Cinnamon", "Ingredients/cinnamon", new Vector2(26f, Floor + 3.6f + 0.7f));
            var lime = MakeIngredient("Black Lime", "Ingredients/black_lime", new Vector2(35f, Floor + 0.75f));
            var ghee = MakeIngredient("Ghee", "Ingredients/ghee", new Vector2(41.75f, Floor + 0.6f + 0.75f));

            // ---- Hazards ----------------------------------------------------------------
            Oven("Hot Oven 1", 15f, Floor, 0f);
            Oven("Hot Oven 2", 32.9f, Floor, 0f);
            Oven("Hot Oven 3", 37.1f, Floor, 1.9f);

            Cutter("Rotating Cutter 1 (patrol)", 18.6f, Floor, true, 21.2f);
            Cutter("Rotating Cutter 2", 28.6f, Floor + 1.5f, false, 0f);
            Cutter("Rotating Cutter 3 (patrol)", 46.5f, Floor, true, 50.5f);

            // ---- Checkpoints ------------------------------------------------------------
            AddCheckpoint(-6f, Floor);
            AddCheckpoint(11.5f, Floor);
            AddCheckpoint(23f, Floor + 1.5f);
            AddCheckpoint(30.6f, Floor);
            AddCheckpoint(44.5f, Floor);

            // ---- Goal -------------------------------------------------------------------
            var bowl = MakeBowl(53.5f, Floor);

            // ---- Player -----------------------------------------------------------------
            var player = MakePlayer(new Vector2(-6f, Floor + 0.05f));
            follow.target = player.transform;

            // ---- Managers ---------------------------------------------------------------
            var gmGo = new GameObject("Game Manager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.player = player;
            gm.ingredients = new[] { flour, ghee, sugar, lime, cinnamon }; // order of the deck's list
            gm.bowl = bowl;
            gm.spriteMaterial = spriteMat;
            gm.killY = -8f;
            gm.levelTitle = "LEVEL 1";
            gm.dessertName = "KLEJA";
            gm.greeting = "SAY HI TO KLEJA!";

            var hud = gmGo.AddComponent<CookWorldHUD>();
            hud.font = font;
            hud.heartFull = S("UI/heart_full");
            hud.heartEmpty = S("UI/heart_empty");
            hud.portraitIdle = S("Characters/kleja_0");
            hud.portraitBlink = S("Characters/kleja_1");
            hud.portraitCelebrate = S("Characters/kleja_7");
            hud.portraitHurt = S("Characters/kleja_6");
            hud.portraitBurnt = S("Characters/kleja_burnt");

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), LevelScenePath);
        }

        // ------------------------------------------------------------------ level pieces

        static void Counter(string name, float x0, float x1, float top)
        {
            float w = x1 - x0;
            float h = top - CounterBottom;
            var root = GO(name, geometry, new Vector3((x0 + x1) * 0.5f, top - h * 0.5f, 0));

            var col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(w, h);

            // The counter-top strip can be any height (drips, tassels, bumpy crusts hang below / poke above),
            // so read it from the sprite. The cabinet body starts a little under the top and fills behind it.
            float stripH = counterTop ? counterTop.bounds.size.y : TopStrip;
            float bodyTop = top - 0.25f;
            var body = GO("Cabinets", root.transform, new Vector3((x0 + x1) * 0.5f, (bodyTop + CounterBottom) * 0.5f, 0));
            var bsr = AddSprite(body, cabinet, 0);
            bsr.drawMode = SpriteDrawMode.Tiled;
            bsr.size = new Vector2(w, bodyTop - CounterBottom);

            var strip = GO("Counter Top", root.transform, new Vector3((x0 + x1) * 0.5f, top - stripH * 0.5f, 0));
            var tsr = AddSprite(strip, counterTop, 1);
            tsr.drawMode = SpriteDrawMode.Tiled;
            tsr.size = new Vector2(w, stripH);
        }

        static void Shelf(string name, float cx, float top, float w)
        {
            var g = GO(name, geometry, new Vector3(cx, top - TopStrip * 0.5f, 0));
            var sr = AddSprite(g, shelf, 2);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, TopStrip);

            // One-way platform: jump up through it, land on top.
            var col = g.AddComponent<BoxCollider2D>();
            col.size = new Vector2(w, TopStrip);
            col.usedByEffector = true;
            var eff = g.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 170f;
        }

        static void Wall(string name, float x)
        {
            var g = GO(name, geometry, new Vector3(x, 0f, 0f));
            g.AddComponent<BoxCollider2D>().size = new Vector2(1f, 40f);
        }

        static Ingredient MakeIngredient(string display, string spritePath, Vector2 pos)
        {
            var g = GO(display, items, pos);
            var sprite = S(spritePath);

            var gl = GO("Glow", g.transform, pos);
            var gsr = AddSprite(gl, glow, 5);
            gsr.color = new Color(1f, 0.95f, 0.6f, 0.8f);
            gl.transform.localScale = Vector3.one * 1.15f;

            var sr = AddSprite(g, sprite, 6);
            var col = g.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.38f;

            var ing = g.AddComponent<Ingredient>();
            ing.displayName = display;
            ing.icon = sprite;
            ing.body = sr;
            ing.glow = gsr;
            return ing;
        }

        static void Oven(string name, float x, float groundTop, float phase)
        {
            var root = GO(name, hazards, new Vector3(x, groundTop, 0));
            root.transform.localScale = Vector3.one * 1.4f;
            AddSprite(root, S("Hazards/stove_base"), 4);

            // Solid stove body (Kleja can stand on it while the flame is off).
            var body = root.AddComponent<BoxCollider2D>();
            body.size = new Vector2(1.5f, 0.44f);
            body.offset = new Vector2(0f, 0.27f);

            var flame = GO("Flame", root.transform, Vector3.zero);
            flame.transform.localPosition = new Vector3(0.01f, 0.36f, 0f);
            flame.transform.localScale = Vector3.one;
            var fsr = AddSprite(flame, S("Hazards/stove_flame"), 7);

            var trig = flame.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(0.7f, 0.42f);
            trig.offset = new Vector2(0f, 0.2f);
            flame.AddComponent<HazardDamage>().burns = true;

            var oven = root.AddComponent<HotOven>();
            oven.flame = fsr;
            oven.flameTrigger = trig;
            oven.phaseOffset = phase;
        }

        static void Cutter(string name, float x, float groundTop, bool patrol, float patrolToX)
        {
            const float scale = 1.15f;
            float hubY = groundTop + 0.72f * scale; // stand's base sits on the counter
            var root = GO(name, hazards, new Vector3(x, hubY, 0));
            root.transform.localScale = Vector3.one * scale;

            var blade = GO("Blade", root.transform, root.transform.position);
            AddSprite(blade, S("Hazards/cutter_blade"), 4);
            AddSprite(root, S("Hazards/cutter_stand"), 5);

            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;
            root.AddComponent<HazardDamage>().burns = false;

            var cut = root.AddComponent<RotatingCutter>();
            cut.blade = blade.transform;
            cut.patrol = patrol;
            cut.pointA = new Vector2(x, hubY);
            cut.pointB = new Vector2(patrol ? patrolToX : x, hubY);
            cut.moveSpeed = 2.2f;
        }

        static void AddCheckpoint(float x, float groundTop)
        {
            var g = GO("Checkpoint", geometry, new Vector3(x, groundTop + 3f, 0));
            var col = g.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 7f);
            g.AddComponent<Checkpoint>().spawnPoint = new Vector2(x, groundTop + 0.3f);
        }

        static RecipeBowl MakeBowl(float x, float groundTop)
        {
            var g = GO("Mixing Bowl (Goal)", items, new Vector3(x, groundTop, 0));
            g.transform.localScale = Vector3.one * 1.2f;

            var gl = GO("Ready Glow", g.transform, new Vector3(x, groundTop + 0.7f, 0));
            var gsr = AddSprite(gl, glow, 3);
            gsr.color = new Color(1f, 0.9f, 0.5f, 0.9f);

            var sr = AddSprite(g, S("Props/mixing_bowl"), 4);
            var col = g.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.8f, 1.5f);
            col.offset = new Vector2(0f, 0.75f);

            var bowl = g.AddComponent<RecipeBowl>();
            bowl.bowlSprite = sr;
            bowl.readyGlow = gsr;
            return bowl;
        }

        static PlayerController MakePlayer(Vector2 pos)
        {
            var g = GO("Kleja (Player)", null, pos);
            g.tag = "Player";

            var rb = g.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.2f;
            rb.freezeRotation = true;

            var col = g.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.78f, 0.8f);
            col.offset = new Vector2(0f, 0.47f);
            col.edgeRadius = 0.04f;

            var vis = GO("Visual", g.transform, pos);
            var sr = AddSprite(vis, S("Characters/kleja_0"), 10);

            var animator = vis.AddComponent<Animator>();
            animator.runtimeAnimatorController = GetOrCreateKlejaAnimator();

            var pc = g.AddComponent<PlayerController>();
            pc.visual = sr;
            pc.animator = animator;
            pc.idleFrames = Kleja(0, 1);
            pc.walkFrames = Kleja(2, 0, 3, 0);
            pc.jumpFrame = S("Characters/kleja_4");
            pc.happyFrame = S("Characters/kleja_5");
            pc.hurtFrame = S("Characters/kleja_6");
            pc.burntFrame = S("Characters/kleja_burnt");
            pc.celebrateFrame = S("Characters/kleja_7");
            return pc;
        }
    }
}

using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Generates the reel prefab and game scene from the art in Assets/UI, and makes the WebGL build.
    /// Re-running "Build Scene" overwrites both, so change layout here rather than in the scene.
    /// </summary>
    public static class SlotProjectBuilder
    {
        private const string ScenePath = "Assets/Scenes/SlotMachine.unity";
        private const string ReelPrefabPath = "Assets/Prefabs/Reel.prefab";
        private const string BuildPath = "Build/WebGL";
        private const bool UseHdArt = true;  // false = the originally supplied machine and symbol art

        private static readonly Vector2 ScreenSize = new Vector2(1280, 720);
        private static readonly Vector2 MachineSize = new Vector2(816, 624);  // size of the machine art layers
        private static readonly float[] ReelX = { -125f, 5f, 135f };
        private const float ReelY = -39f;

        [MenuItem("Slot Game/Build Scene")]
        public static void BuildScene()
        {
            // Don't silently discard the user's unsaved scene.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ImportSprites();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Created after NewScene, which can unload assets referenced only from code.
            GameObject reelPrefab = BuildReelPrefab();

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            // Stops SPACE from also "submitting" the last clicked button.
            events.GetComponent<EventSystem>().sendNavigationEvents = false;

            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Transform root = canvas.transform;

            var background = AddImage(root, "Background", "background", Vector2.zero, Vector2.zero);
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;

            // Machine layers, back to front: backdrop, reels, glass, frame, lamps, lever.
            var machine = AddRect(root, "Machine", new Vector2(0, 48), MachineSize);
            AddImage(machine, "ReelBackdrop", "reel_backdrop", Vector2.zero, MachineSize);
            var reels = new Object[ReelX.Length];
            for (int i = 0; i < ReelX.Length; i++)
            {
                var reel = (GameObject)PrefabUtility.InstantiatePrefab(reelPrefab, machine);
                reel.name = "Reel " + (i + 1);
                reel.GetComponent<RectTransform>().anchoredPosition = new Vector2(ReelX[i], ReelY);
                reels[i] = reel.GetComponent<Reel>();
            }
            if (UseHdArt) AddImage(machine, "Glass", "glass", Vector2.zero, MachineSize);
            AddImage(machine, "Frame", "machine_frame", Vector2.zero, MachineSize);
            // Lamps sit on the elliptical rim of the marquee arch.
            var lamps = new Object[13];
            for (int i = 0; i < lamps.Length; i++)
            {
                float angle = Mathf.PI * (1f - (i + 0.5f) / lamps.Length);
                var at = new Vector2(5f + 256f * Mathf.Cos(angle), 155f + 137f * Mathf.Sin(angle));
                lamps[i] = AddImage(machine, "Lamp " + i, "lamp", at, new Vector2(28, 28));
            }
            Image leverImage = AddImage(machine, "Lever", "lever_up", Vector2.zero, MachineSize);

            // Invisible click area over the lever.
            Image leverHit = AddImage(machine, "LeverHitArea", null, new Vector2(311, -130), new Vector2(100, 310));
            leverHit.color = Color.clear;
            leverHit.raycastTarget = true;
            var lever = leverHit.gameObject.AddComponent<LeverInput>();

            // Bottom HUD.
            Text credits = AddPanel(root, "Credits", "CREDITS", new Vector2(-390, -308));
            Text win = AddPanel(root, "Win", "WIN", new Vector2(390, -308));
            AddImage(root, "BetPanel", "panel", new Vector2(0, -308), new Vector2(260, 96));
            Text bet = AddText(root, "BetText", new Vector2(0, -308), new Vector2(240, 60), 36);
            Button lower = AddButton(root, "LowerBet", "prev", new Vector2(-175, -308), new Vector2(62, 64));
            Button raise = AddButton(root, "RaiseBet", "next", new Vector2(175, -308), new Vector2(62, 64));

            // Paytable on the left, status messages on the right.
            AddImage(root, "Paytable", "popup", new Vector2(-455, 40), new Vector2(300, 440));
            AddText(root, "PaytableTitle", new Vector2(-455, 225), new Vector2(280, 40), 28).text = "MATCH ALL 3";
            foreach (SlotSymbol symbol in new[] { SlotSymbol.Seven, SlotSymbol.Bar, SlotSymbol.Bell, SlotSymbol.Cherry })
            {
                int row = symbol == SlotSymbol.Seven ? 0 : symbol == SlotSymbol.Bar ? 1 : symbol == SlotSymbol.Bell ? 2 : 3;
                float y = 165 - row * 80;
                AddImage(root, symbol + "Icon", SpriteName(symbol), new Vector2(-520, y), new Vector2(64, 64));
                AddText(root, symbol + "Pays", new Vector2(-415, y), new Vector2(150, 40), 30).text =
                    "bet x" + SlotMachine.MultiplierFor(symbol);
            }
            AddText(root, "BonusRule", new Vector2(-455, -135), new Vector2(280, 60), 20).text =
                $"3 x BAR also gives\n{SlotMachine.FreeSpinsPerBarWin} FREE SPINS";
            Text message = AddText(root, "Message", new Vector2(490, 90), new Vector2(280, 120), 32);

            var coins = new Object[60];
            for (int i = 0; i < coins.Length; i++)
                coins[i] = AddImage(root, "Coin " + i, "coin", Vector2.zero, new Vector2(46, 46));

            // Popup: a dimmer that blocks clicks, with the dialog on top.
            Image dimmer = AddImage(root, "Popup", null, Vector2.zero, Vector2.zero);
            dimmer.color = new Color(0, 0, 0, 0.7f);
            dimmer.raycastTarget = true;
            dimmer.rectTransform.anchorMin = Vector2.zero;
            dimmer.rectTransform.anchorMax = Vector2.one;
            AddImage(dimmer.transform, "Dialog", "popup", Vector2.zero, new Vector2(620, 320));
            AddText(dimmer.transform, "Question", new Vector2(0, 60), new Vector2(560, 100), 36).text =
                "Out of credits!\nPlay again?";
            Button yes = AddButton(dimmer.transform, "Yes", "yes", new Vector2(-130, -70), new Vector2(200, 76));
            Button no = AddButton(dimmer.transform, "No", "no", new Vector2(130, -70), new Vector2(200, 76));

            var controller = new GameObject("SlotGameController").AddComponent<SlotGameController>();
            var effects = controller.gameObject.AddComponent<WinEffects>();
            Wire(effects, "lamps", lamps);
            Wire(effects, "coins", coins);
            Wire(controller, "effects", effects);
            Wire(controller, "sfx", AddAudio(controller.gameObject, null));
            Wire(controller, "spinLoop", AddAudio(controller.gameObject, LoadClip("spin")));
            foreach (string clip in new[] { "lever", "stop", "win", "jackpot" })
                Wire(controller, clip + "Clip", LoadClip(clip));
            Wire(controller, "reels", reels);
            Wire(controller, "lever", lever);
            Wire(controller, "leverImage", leverImage);
            Wire(controller, "leverUp", LoadSprite("lever_up"));
            Wire(controller, "leverDown", LoadSprite("lever_down"));
            Wire(controller, "creditsText", credits);
            Wire(controller, "betText", bet);
            Wire(controller, "winText", win);
            Wire(controller, "messageText", message);
            Wire(controller, "lowerBetButton", lower);
            Wire(controller, "raiseBetButton", raise);
            Wire(controller, "popup", dimmer.gameObject);
            Wire(controller, "yesButton", yes);
            Wire(controller, "noButton", no);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Slot scene built: " + ScenePath);
        }

        [MenuItem("Slot Game/Build WebGL")]
        public static void BuildWebGL()
        {
            BuildScene();
            if (!System.IO.File.Exists(ScenePath)) return;
            // Uncompressed so any static host can serve it without special headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.defaultWebScreenWidth = (int)ScreenSize.x;
            PlayerSettings.defaultWebScreenHeight = (int)ScreenSize.y;

            BuildReport report = BuildPipeline.BuildPlayer(
                new[] { ScenePath }, BuildPath, BuildTarget.WebGL, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("WebGL build failed, see the Console.");
            Debug.Log("WebGL build written to " + BuildPath);
        }

        private static void ImportSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI" }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static GameObject BuildReelPrefab()
        {
            var window = new GameObject("Reel", typeof(RectTransform), typeof(RectMask2D));
            window.GetComponent<RectTransform>().sizeDelta = new Vector2(108, 210);

            // Five cells cover the window plus one spare above and below for wrapping.
            var cells = new Object[5];
            for (int i = 0; i < cells.Length; i++)
                cells[i] = AddImage(window.transform, "Cell " + i, "symbol_seven",
                    new Vector2(0, (i - 2) * 105), new Vector2(96, 96));

            var reel = window.AddComponent<Reel>();
            Wire(reel, "cells", cells);
            Wire(reel, "symbolSprites", System.Enum.GetValues(typeof(SlotSymbol)).Cast<SlotSymbol>()
                .Select(s => (Object)LoadSprite(SpriteName(s))).ToArray());
            Wire(reel, "blurSprites", System.Enum.GetValues(typeof(SlotSymbol)).Cast<SlotSymbol>()
                .Select(s => (Object)LoadSprite(SpriteName(s) + (UseHdArt ? "_blur" : ""))).ToArray());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(window, ReelPrefabPath);
            Object.DestroyImmediate(window);
            return prefab;
        }

        private static string SpriteName(SlotSymbol symbol) => "symbol_" + symbol.ToString().ToLowerInvariant();

        /// <summary>Loads from the preferred art set, falling back to the other one.</summary>
        private static Sprite LoadSprite(string name)
        {
            string first = UseHdArt ? "Assets/UI/HD" : "Assets/UI";
            string second = UseHdArt ? "Assets/UI" : "Assets/UI/HD";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{first}/{name}.png");
            if (sprite == null) sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{second}/{name}.png");
            if (sprite == null) throw new System.Exception("Missing sprite: " + name);
            return sprite;
        }

        private static AudioClip LoadClip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{name}.wav");
            if (clip == null) throw new System.Exception("Missing sound: " + name);
            return clip;
        }

        /// <summary>A silent-until-asked source; with a clip it is set up to loop.</summary>
        private static AudioSource AddAudio(GameObject owner, AudioClip loop)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = loop;
            source.loop = loop != null;
            return source;
        }

        private static RectTransform AddRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image AddImage(Transform parent, string name, string sprite, Vector2 position, Vector2 size)
        {
            var image = AddRect(parent, name, position, size).gameObject.AddComponent<Image>();
            if (sprite != null) image.sprite = LoadSprite(sprite);
            image.raycastTarget = false;
            return image;
        }

        private static Text AddText(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
        {
            var text = AddRect(parent, name, position, size).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static Text AddPanel(Transform parent, string name, string label, Vector2 position)
        {
            AddImage(parent, name + "Panel", "panel", position, new Vector2(260, 96));
            AddText(parent, name + "Label", position + new Vector2(0, 22), new Vector2(240, 30), 20).text = label;
            return AddText(parent, name + "Value", position + new Vector2(0, -14), new Vector2(240, 44), 36);
        }

        private static Button AddButton(Transform parent, string name, string spriteSet, Vector2 position, Vector2 size)
        {
            Image image = AddImage(parent, name, $"Buttons/{spriteSet}_normal", position, size);
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.SpriteSwap;

            var states = new SpriteState
            {
                highlightedSprite = LoadSprite($"Buttons/{spriteSet}_hover"),
                pressedSprite = LoadSprite($"Buttons/{spriteSet}_pressed"),
            };
            // Only the arrow sheets include a disabled state.
            if (spriteSet == "prev" || spriteSet == "next")
                states.disabledSprite = LoadSprite($"Buttons/{spriteSet}_disabled");
            button.spriteState = states;
            return button;
        }

        /// <summary>Assigns a private [SerializeField] so that it is saved with the scene or prefab.</summary>
        private static void Wire(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property.isArray)
            {
                property.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            else
            {
                property.objectReferenceValue = values[0];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

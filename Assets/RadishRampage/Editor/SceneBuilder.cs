using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;

namespace RadishRampage.EditorTools
{
    /// <summary>Builds the milestone scenes from code, so they can be rebuilt after any change.</summary>
    public static class SceneBuilder
    {
        public const string FeelScene = "Assets/RadishRampage/Scenes/Feel.unity";
        public const string SwarmScene = "Assets/RadishRampage/Scenes/Swarm.unity";
        public const string RunScene = "Assets/RadishRampage/Scenes/Run.unity";
        private const string ArtFolder = GardenArt.Folder;
        private const string UiFolder = "Assets/RadishRampage/UI";

        [MenuItem("Radish Rampage/Rebuild Feel scene")]
        public static void BuildFeel()
        {
            Build<RabbitController>(GridMaterial(), Colour("Rock", new Color(0.45f, 0.45f, 0.48f)));
            Save(FeelScene);
        }

        [MenuItem("Radish Rampage/Rebuild Swarm scene")]
        public static void BuildSwarm()
        {
            Build<RabbitController>(GridMaterial(), Colour("Rock", new Color(0.45f, 0.45f, 0.48f)));
            var swarm = new GameObject("Swarm").AddComponent<SwarmSystem>();
            Wire(swarm,
                ("_world", Object.FindAnyObjectByType<HillWorld>()),
                ("_rabbit", Object.FindAnyObjectByType<RabbitController>()),
                ("_mesh", GardenArt.Pea()),
                ("_material", GardenArt.GardenMaterial()));
            Save(SwarmScene);
        }

        [MenuItem("Radish Rampage/Rebuild Run scene")]
        public static void BuildRun()
        {
            RunDriver driver = Build<RunDriver>(LandArt.Lawn(), LandArt.Soil());
            // Loaded after the new scene opens: Unity lets go of unused assets when a scene closes.
            RunContent content = ContentBuilder.Build();
            Material garden = GardenArt.GardenMaterial();
            Wire(driver, ("_content", content));

            var input = Object.FindAnyObjectByType<PlayerInput>();
            var overlay = Object.FindAnyObjectByType<TouchOverlay>();
            var thumpSwitch = new SerializedObject(input);
            thumpSwitch.FindProperty("_hasThump").boolValue = true;
            thumpSwitch.ApplyModifiedPropertiesWithoutUndo();
            Canvas canvas = overlay.GetComponent<Canvas>();
            Image fill = Disc("Thump charge", canvas, DiscSprite(), new Color(1f, 0.79f, 0.24f, 0.75f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            Wire(overlay, ("_thump", Disc("Thump button", canvas, DiscSprite(), new Color(1f, 1f, 1f, 0.25f))), ("_thumpFill", fill));
            Image key = Disc("Thump key", canvas, DiscSprite(), new Color32(40, 60, 40, 255));
            Wire(overlay, ("_key", key), ("_letter", Letter(key.transform, "F")));

            Picture(canvas.transform.Find("Binky button"), GardenArt.Arrow(), 0.55f);
            Picture(fill.transform, GardenArt.Icon("Muddy Paws", garden), 0.7f);

            var view = new GameObject("Run view").AddComponent<RunView>();
            Wire(view,
                ("_driver", driver),
                ("_world", Object.FindAnyObjectByType<HillWorld>()),
                ("_camera", Object.FindAnyObjectByType<FollowCamera>()),
                ("_overlay", overlay),
                ("_material", garden),
                ("_crumbMesh", GardenArt.CrumbShape()),
                ("_crumbMaterial", GardenArt.CrumbMaterial()),
                ("_dropping", GardenArt.Dropping()),
                ("_hole", GardenArt.Hole()),
                ("_molehill", GardenArt.Molehill()),
                ("_chest", GardenArt.Crate()),
                ("_openChest", GardenArt.OpenCrate()),
                ("_shrine", GardenArt.Scarecrow()),
                ("_shrineRing", Ring("Shrine ring", 0.25f)),
                ("_gate", Model("Boss gate", GardenArt.Gate(), garden)),
                ("_boss", Model("Boss", content.Map.Bosses[0].Mesh, GardenArt.BossMaterial())),
                ("_bossRing", Ring("Boss ring", 0.45f)),
                ("_zed", AnimalArt.Zed()),
                ("_heart", AnimalArt.Heart()),
                ("_moveRing", Ring("Move ring", 0.25f)),
                ("_salad", Bits("Salad", GardenArt.SaladBit(), PlainMaterial("Salad", "Universal Render Pipeline/Particles/Unlit"), 2.2f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f))),
                // All of one flat colour, so that several of them make one cloud.
                ("_dust", Bits("Dust", GardenArt.Puff(), PlainMaterial("Dust", "Universal Render Pipeline/Particles/Unlit"), 0f, new AnimationCurve(new Keyframe(0f, 0.4f, 0f, 5f), new Keyframe(0.3f, 1f, 0f, 0f), new Keyframe(1f, 0f, -1.8f, 0f)))));

            var barrow = new GameObject("Way home").AddComponent<Wheelbarrow>();
            Wire(barrow, ("_driver", driver), ("_radish", Object.FindAnyObjectByType<RabbitView>()), ("_camera", Object.FindAnyObjectByType<Camera>()),
                ("_model", Model("Wheelbarrow", GardenArt.Wheelbarrow(), garden)));

            var scenery = new GameObject("Scenery").AddComponent<Scenery>();
            Wire(scenery, ("_driver", driver), ("_world", Object.FindAnyObjectByType<HillWorld>()), ("_camera", Object.FindAnyObjectByType<Camera>()));

            BuildScreens(driver);
            Save(RunScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RunScene, true) };
        }

        /// <summary>Puts a picture on a touch button, so it says what it does.</summary>
        private static void Picture(Transform button, Texture2D picture, float share)
        {
            var image = new GameObject("Picture", typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(button, false);
            image.texture = picture;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = Vector2.one * (1f - share) * 0.5f;
            image.rectTransform.anchorMax = Vector2.one * (1f + share) * 0.5f;
            image.rectTransform.sizeDelta = Vector2.zero;
        }

        private static Transform Model(string name, Mesh mesh, Material material)
        {
            var model = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            model.GetComponent<MeshRenderer>().sharedMaterial = material;
            return model.transform;
        }

        private static GroundRing Ring(string name, float width)
        {
            var ring = new GameObject(name).AddComponent<GroundRing>();
            var painted = ring.GetComponent<MeshRenderer>();
            painted.sharedMaterial = PlainMaterial("Ring", "Sprites/Default");
            painted.shadowCastingMode = ShadowCastingMode.Off;
            painted.receiveShadows = false;
            ring.Width = width;
            return ring;
        }

        /// <summary>Little solid bits that are thrown about by code.</summary>
        private static ParticleSystem Bits(string name, Mesh mesh, Material material, float gravity, AnimationCurve grows)
        {
            var bits = new GameObject(name).AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = bits.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 1500;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = bits.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = bits.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = bits.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, grows);

            var renderer = bits.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return bits;
        }

        private static Material PlainMaterial(string name, string shader)
        {
            string path = $"{ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>
        /// Every letter the game uses, drawn once here. A font that draws letters as they are needed
        /// lost some of them after a reload, and would do that work in the middle of a run.
        /// </summary>
        [MenuItem("Radish Rampage/Rebuild fonts")]
        public static void BuildFonts()
        {
            BuildFont("TitleFont", "LilitaOne");
            BuildFont("GameFont", "Nunito-SemiBold");
            BuildFont("BoldFont", "Nunito-Black");
            AssetDatabase.ImportAsset($"{UiFolder}/Run.uss");
        }

        private static void BuildFont(string name, string file)
        {
            string path = $"{UiFolder}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            var source = AssetDatabase.LoadAssetAtPath<Font>($"{UiFolder}/Fonts/{file}.ttf");
            FontAsset font = FontAsset.CreateFontAsset(source, 80, 10, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            // The default forgets the letters whenever the editor reloads, and never saves them.
            var settings = new SerializedObject(font);
            settings.FindProperty("m_DynamicDataPersistence").enumValueIndex = 1;
            // Outlined words are bold, to give back the half of the outline that lies inside a letter. They need no more room for it.
            settings.FindProperty("m_BoldStyleSpacing").floatValue = 0f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var letters = new System.Text.StringBuilder("·");
            for (char c = ' '; c <= '~'; c++) letters.Append(c);
            if (!font.TryAddCharacters(letters.ToString(), out string missing)) throw new System.InvalidOperationException($"The font has no room for {missing}");
            font.name = name;
            AssetDatabase.CreateAsset(font, path);
            font.atlasTexture.name = "Letters";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            AssetDatabase.SaveAssets();
        }

        private static void BuildScreens(RunDriver driver)
        {
            // Used by the style sheet.
            GardenArt.Clover();
            if (new[] { "TitleFont", "GameFont", "BoldFont" }.Any(name => AssetDatabase.LoadAssetAtPath<FontAsset>($"{UiFolder}/{name}.asset") == null)) BuildFonts();
            string path = $"{UiFolder}/Run panel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, path);
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>($"{UiFolder}/Theme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            // Always 720 high, except in a window narrower than any phone. There it is 1280 wide, and higher. RunScreens makes
            // it bigger for a computer.
            panel.referenceResolution = new Vector2Int(1280, 720);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.sortingOrder = 10;
            EditorUtility.SetDirty(panel);
            if (panel.themeStyleSheet == null) throw new System.InvalidOperationException("The UI theme did not import");

            var document = new GameObject("Screens").AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{UiFolder}/Run.uxml");
            var screens = document.gameObject.AddComponent<RunScreens>();
            Wire(screens, ("_driver", driver), ("_camera", Object.FindAnyObjectByType<Camera>()), ("_heart", GardenArt.Heart()), ("_arrow", GardenArt.Arrow()));

            GardenSounds.Build();
            Wire(new GameObject("Sounds").AddComponent<RunSounds>(), ("_driver", driver), ("_screens", document));
            Wire(new GameObject("Music").AddComponent<RunMusic>(), ("_driver", driver));
        }

        private static T Build<T>(Material ground, Material walls) where T : RabbitSource
        {
            Directory.CreateDirectory(ArtFolder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 175f;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            LandArt.Canyon();
            LandArt.Greenhouse();
            LandArt.Allotment().Light();

            var world = new GameObject("Hill").AddComponent<HillWorld>();
            Wire(world, ("_lawn", ground), ("_walls", walls));

            var input = new GameObject("Input").AddComponent<PlayerInput>();
            var radish = new GameObject("Radish").AddComponent<T>();
            var cameraObject = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 160f;
            var follow = cameraObject.AddComponent<FollowCamera>();

            Wire(follow, ("_world", world), ("_rabbit", radish), ("_input", input));
            Wire(radish, ("_world", world), ("_input", input), ("_camera", follow));
            Wire(radish.gameObject.AddComponent<RabbitView>(), ("_rabbit", radish), ("_content", ContentBuilder.Build()));
            BuildOverlay(input);
            return radish;
        }

        private static void BuildOverlay(PlayerInput input)
        {
            var canvas = new GameObject("Touch overlay", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Sprite disc = DiscSprite();

            var overlay = canvas.gameObject.AddComponent<TouchOverlay>();
            Wire(overlay, ("_input", input),
                ("_stickBase", Disc("Stick base", canvas, disc, new Color(1f, 1f, 1f, 0.22f))),
                ("_stickKnob", Disc("Stick knob", canvas, disc, new Color(1f, 1f, 1f, 0.6f))),
                ("_button", Disc("Binky button", canvas, disc, new Color(0.95f, 0.45f, 0.55f, 0.6f))));
        }

        private static Image Disc(string name, Canvas canvas, Sprite sprite, Color colour)
        {
            var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(canvas.transform, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.zero;
            image.sprite = sprite;
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        private static Text Letter(Transform on, string letter)
        {
            var text = new GameObject("Letter", typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(on, false);
            (text.rectTransform.anchorMin, text.rectTransform.anchorMax) = (Vector2.zero, Vector2.one);
            text.rectTransform.sizeDelta = Vector2.zero;
            text.font = AssetDatabase.LoadAssetAtPath<Font>($"{UiFolder}/Fonts/Nunito-Black.ttf");
            text.text = letter;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Material Colour(string name, Color colour) => GardenArt.SaveMaterial(name, m => m.SetColor("_BaseColor", colour));

        private static Material GridMaterial()
        {
            Texture2D grid = SaveTexture("Grid", 128, (x, y) =>
                x < 3 || y < 3 ? new Color(0.45f, 0.47f, 0.48f)
                : (x < 64) == (y < 64) ? new Color(0.62f, 0.64f, 0.64f) : new Color(0.68f, 0.70f, 0.70f), false);
            return GardenArt.SaveMaterial("GreyHill", m => m.SetTexture("_BaseMap", grid));
        }

        private static Sprite DiscSprite()
        {
            const int size = 128;
            SaveTexture("Disc", size, (x, y) =>
            {
                float edge = size * 0.5f - 1f;
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size * 0.5f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(edge - distance));
            }, true);
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/Disc.png");
        }

        private static Texture2D SaveTexture(string name, int size, System.Func<int, int, Color> pixel, bool sprite)
        {
            string path = $"{ArtFolder}/{name}.png";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, pixel(x, y));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = !sprite;
            importer.alphaIsTransparency = sprite;
            importer.wrapMode = sprite ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Wire(Object target, params (string field, Object value)[] links)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, Object value) in links)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (property == null || value == null) throw new System.InvalidOperationException($"{target.GetType().Name}.{field} cannot be wired");
                property.objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
            AssetDatabase.SaveAssets();
        }
    }
}

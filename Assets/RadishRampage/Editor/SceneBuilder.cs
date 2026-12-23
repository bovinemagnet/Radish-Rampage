using System.IO;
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
            RunDriver driver = Build<RunDriver>(GardenArt.GrassMaterial(), Colour("Soil", new Color(0.50f, 0.35f, 0.24f)));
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
                ("_dropping", GardenArt.Dropping()),
                ("_chest", GardenArt.Crate()),
                ("_openChest", GardenArt.OpenCrate()),
                ("_shrine", GardenArt.Scarecrow()),
                ("_shrineRing", Ring("Shrine ring", 0.25f)),
                ("_gate", Model("Boss gate", GardenArt.Gate(), garden)),
                ("_boss", Model("Boss", content.Boss.Mesh, garden)),
                ("_bossRing", Ring("Boss ring", 0.45f)),
                ("_moveRing", Ring("Move ring", 0.25f)),
                ("_salad", Salad()));

            var scenery = new GameObject("Scenery").AddComponent<Scenery>();
            Wire(scenery, ("_driver", driver), ("_camera", Object.FindAnyObjectByType<Camera>()), ("_material", garden), ("_tuft", GardenArt.Tuft()), ("_daisy", GardenArt.Daisy()), ("_fence", GardenArt.FencePanel()));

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
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.sharedMaterial = PlainMaterial("Ring", "Sprites/Default");
            line.loop = true;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line.gameObject.AddComponent<GroundRing>();
        }

        private static ParticleSystem Salad()
        {
            var salad = new GameObject("Salad").AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = salad.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 1500;
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = salad.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = salad.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = salad.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var renderer = salad.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = GardenArt.SaladBit();
            renderer.sharedMaterial = PlainMaterial("Salad", "Universal Render Pipeline/Particles/Unlit");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return salad;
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
        [MenuItem("Radish Rampage/Rebuild font")]
        public static void BuildFont()
        {
            string path = $"{UiFolder}/GameFont.asset";
            AssetDatabase.DeleteAsset(path);
            var source = AssetDatabase.LoadAssetAtPath<Font>($"{UiFolder}/Fonts/LiberationSans.ttf");
            FontAsset font = FontAsset.CreateFontAsset(source, 80, 10, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            // The default forgets the letters whenever the editor reloads, and never saves them.
            var settings = new SerializedObject(font);
            settings.FindProperty("m_DynamicDataPersistence").enumValueIndex = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var letters = new System.Text.StringBuilder("·");
            for (char c = ' '; c <= '~'; c++) letters.Append(c);
            if (!font.TryAddCharacters(letters.ToString(), out string missing)) throw new System.InvalidOperationException($"The font has no room for {missing}");
            font.name = "GameFont";
            AssetDatabase.CreateAsset(font, path);
            font.atlasTexture.name = "Letters";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset($"{UiFolder}/Run.uss");
        }

        private static void BuildScreens(RunDriver driver)
        {
            if (AssetDatabase.LoadAssetAtPath<FontAsset>($"{UiFolder}/GameFont.asset") == null) BuildFont();
            string path = $"{UiFolder}/Run panel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, path);
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>($"{UiFolder}/Theme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1480, 720);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1f;
            panel.sortingOrder = 10;
            EditorUtility.SetDirty(panel);
            if (panel.themeStyleSheet == null) throw new System.InvalidOperationException("The UI theme did not import");

            var document = new GameObject("Screens").AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{UiFolder}/Run.uxml");
            var screens = document.gameObject.AddComponent<RunScreens>();
            Wire(screens, ("_driver", driver), ("_camera", Object.FindAnyObjectByType<Camera>()), ("_heart", GardenArt.Heart()), ("_arrow", GardenArt.Arrow()));
        }

        private static T Build<T>(Material ground, Material walls) where T : RabbitSource
        {
            Directory.CreateDirectory(ArtFolder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Color sky = new Color(0.62f, 0.80f, 0.90f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.52f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.29f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = sky;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 140f;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Hard;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            var hill = new GameObject("Hill", typeof(MeshFilter), typeof(MeshRenderer));
            var world = hill.AddComponent<HillWorld>();
            var hillRenderer = hill.GetComponent<MeshRenderer>();
            hillRenderer.sharedMaterials = new[] { ground, walls };
            hillRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var input = new GameObject("Input").AddComponent<PlayerInput>();
            var radish = new GameObject("Radish").AddComponent<T>();
            var cameraObject = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = sky;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 160f;
            var follow = cameraObject.AddComponent<FollowCamera>();

            Wire(follow, ("_world", world), ("_rabbit", radish), ("_input", input));
            Wire(radish, ("_world", world), ("_input", input), ("_camera", follow));
            BuildRadishBody(radish);
            BuildOverlay(input);
            return radish;
        }

        private static void BuildRadishBody(RabbitSource radish)
        {
            Material fur = Colour("Fur", new Color(0.93f, 0.90f, 0.86f));
            Material pink = Colour("EarPink", new Color(0.95f, 0.45f, 0.55f));
            Material dark = Colour("Eye", new Color(0.12f, 0.10f, 0.12f));

            Transform body = new GameObject("Body").transform;
            body.SetParent(radish.transform, false);
            Part(PrimitiveType.Capsule, "Torso", body, new Vector3(0f, 0.6f, 0f), new Vector3(0.75f, 0.6f, 0.75f), fur);
            Part(PrimitiveType.Sphere, "Tail", body, new Vector3(0f, 0.35f, -0.4f), Vector3.one * 0.28f, fur);
            Part(PrimitiveType.Sphere, "Nose", body, new Vector3(0f, 0.8f, 0.37f), Vector3.one * 0.1f, pink);
            Part(PrimitiveType.Sphere, "Eye L", body, new Vector3(-0.17f, 0.92f, 0.3f), Vector3.one * 0.11f, dark);
            Part(PrimitiveType.Sphere, "Eye R", body, new Vector3(0.17f, 0.92f, 0.3f), Vector3.one * 0.11f, dark);

            foreach (float side in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Sphere, "Foot", body, new Vector3(side * 0.22f, 0.08f, 0.14f), new Vector3(0.24f, 0.16f, 0.46f), fur);
                Part(PrimitiveType.Sphere, "Paw", body, new Vector3(side * 0.27f, 0.56f, 0.3f), new Vector3(0.16f, 0.16f, 0.2f), fur);
            }

            Transform upright = Ear("Upright ear", body, new Vector3(-0.17f, 1.1f, 0f), Quaternion.Euler(0f, 0f, 8f), fur, pink);
            Transform floppy = Ear("Floppy ear", body, new Vector3(0.2f, 1.08f, 0f), Quaternion.Euler(0f, 0f, -115f), fur, pink);

            var view = radish.gameObject.AddComponent<RabbitView>();
            Wire(view, ("_rabbit", radish), ("_body", body), ("_uprightEar", upright), ("_floppyEar", floppy));
        }

        private static Transform Ear(string name, Transform body, Vector3 position, Quaternion rotation, Material fur, Material pink)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(body, false);
            pivot.localPosition = position;
            pivot.localRotation = rotation;
            Part(PrimitiveType.Capsule, "Fur", pivot, new Vector3(0f, 0.3f, 0f), new Vector3(0.2f, 0.36f, 0.12f), fur);
            Part(PrimitiveType.Capsule, "Inside", pivot, new Vector3(0f, 0.3f, 0.035f), new Vector3(0.12f, 0.28f, 0.1f), pink);
            return pivot;
        }

        private static void Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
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

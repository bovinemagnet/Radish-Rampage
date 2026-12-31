using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RadishRampage.EditorTools
{
    /// <summary>The picture on a phone's home screen, or in a Mac's Dock: Radish herself, in front of pink rays.</summary>
    public static class AppIcon
    {
        // What the shops see. Android's layers are half as wide again, because a phone slides them about and cuts its own shape out of the middle.
        private const int Size = 1024;
        private const int LayerSize = Size * 3 / 2;
        // A Mac's icon has its shape drawn in already, with room around it. These are from Apple's template.
        private const float MacShare = 824f / 1024f, MacCorner = 185f / 1024f;
        private const int Rays = 12;
        private static readonly Color Dark = new Color32(224, 69, 123, 255);
        private static readonly Color Light = new Color32(240, 113, 155, 255);

        [MenuItem("Radish Rampage/Draw the app icon")]
        public static void Draw()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Color[] radish = Photograph();
            var rays = new Color[radish.Length];
            var oneColour = new Color[radish.Length];
            var whole = new Color[Size * Size];
            const int margin = (LayerSize - Size) / 2;
            for (int i = 0; i < radish.Length; i++)
            {
                int x = i % LayerSize, y = i / LayerSize;
                rays[i] = Ray(x - LayerSize / 2f, y - LayerSize / 2f);
                // Some phones paint every icon in a colour of their own. The ink and her eyes are left out, so that she still has a face.
                oneColour[i] = new Color(1f, 1f, 1f, radish[i].a * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.25f, radish[i].grayscale)));

                if (x < margin || y < margin || x >= margin + Size || y >= margin + Size) continue;
                // The photograph was taken against black, so its edges are already as dark as they should be.
                Color both = radish[i] + rays[i] * (1f - radish[i].a);
                both.a = 1f;
                whole[(y - margin) * Size + x - margin] = both;
            }

            Use(Save("App Icon", Size, whole, TextureFormat.RGB24),
                Save("App Icon Mac", Size, ForMac(whole), TextureFormat.RGBA32),
                Save("App Icon Back", LayerSize, rays, TextureFormat.RGB24),
                Save("App Icon Front", LayerSize, radish, TextureFormat.RGBA32),
                Save("App Icon One Colour", LayerSize, oneColour, TextureFormat.RGBA32));
        }

        private static Color[] ForMac(Color[] whole)
        {
            var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            picture.SetPixels(whole);
            var mac = new Color[whole.Length];
            for (int i = 0; i < mac.Length; i++)
            {
                var fromMiddle = new Vector2(i % Size + 0.5f - Size / 2f, i / Size + 0.5f - Size / 2f);
                Vector2 at = fromMiddle / (Size * MacShare) + Vector2.one * 0.5f;
                mac[i] = picture.GetPixelBilinear(at.x, at.y);
                // How far it is past the edge of the shape, in dots.
                Vector2 past = new Vector2(Mathf.Abs(fromMiddle.x), Mathf.Abs(fromMiddle.y)) - Vector2.one * (Size * (MacShare / 2f - MacCorner));
                float outside = Vector2.Max(past, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(past.x, past.y), 0f) - Size * MacCorner;
                mac[i].a = Mathf.Clamp01(0.5f - outside);
            }
            Object.DestroyImmediate(picture);
            return mac;
        }

        private static Color Ray(float x, float y)
        {
            float turn = Mathf.Repeat(Mathf.Atan2(y, x) / (Mathf.PI * 2f) * Rays + 0.25f, 1f);
            // How far it is to the nearest edge of a ray, in dots, to keep the edges smooth.
            float edge = (Mathf.Abs(turn - 0.5f) - 0.25f) * Mathf.PI * 2f / Rays * Mathf.Sqrt(x * x + y * y);
            return Color.Lerp(Dark, Light, Mathf.Clamp01(edge + 0.5f));
        }

        private static Color[] Photograph()
        {
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            (lamp.type, lamp.intensity, lamp.transform.rotation) = (LightType.Directional, 1.25f, Quaternion.Euler(42f, 28f, 0f));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.7f);

            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            BunnyBody radish = Object.Instantiate(content.Bunnies[0].Body, Vector3.zero, Quaternion.Euler(0f, 194f, 7f));
            radish.SwingEars(4f);
            var bounds = new Bounds(radish.Hat.transform.position, Vector3.zero);
            foreach (MeshRenderer part in radish.GetComponentsInChildren<MeshRenderer>())
                if (part.GetComponent<MeshFilter>().sharedMesh != null) bounds.Encapsulate(part.bounds);

            // Her face is a little above the middle, and the ear that stands up is clear of the edge of a round icon.
            float height = bounds.size.y, shown = height * 1.04f;
            var middle = new Vector3(bounds.center.x + height * 0.06f, bounds.max.y - height * 0.42f, 0f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            float half = Mathf.Tan(12f * Mathf.Deg2Rad);
            camera.transform.position = middle + new Vector3(0f, shown * 0.12f, -shown / 2f / half);
            camera.transform.LookAt(middle);
            camera.fieldOfView = Mathf.Atan(half * LayerSize / Size) * Mathf.Rad2Deg * 2f;

            var target = new RenderTexture(LayerSize, LayerSize, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(LayerSize, LayerSize, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, LayerSize, LayerSize), 0, 0);
            RenderTexture.active = null;
            Color[] pixels = picture.GetPixels();
            Object.DestroyImmediate(picture);
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            return pixels;
        }

        private static Texture2D Save(string name, int size, Color[] pixels, TextureFormat format)
        {
            string path = $"{GardenArt.Folder}/{name}.png";
            var picture = new Texture2D(size, size, format, false);
            picture.SetPixels(pixels);
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Use(Texture2D whole, Texture2D mac, params Texture2D[] layers)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Select(_ => mac).ToArray(), IconKind.Application);
            foreach (NamedBuildTarget phone in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(phone))
                {
                    PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(phone, kind);
                    foreach (PlatformIcon icon in icons)
                    {
                        // A wide one is a banner for a television.
                        if (icon.width != icon.height) continue;
                        if (icon.minLayerCount > 1) icon.SetTextures(layers);
                        else icon.SetTexture(whole);
                    }
                    PlayerSettings.SetPlatformIcons(phone, kind, icons);
                }
            }
            AssetDatabase.SaveAssets();
        }
    }
}

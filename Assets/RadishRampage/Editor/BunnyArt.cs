using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.EditorTools
{
    /// <summary>Makes each bunny's prefab. Radish is built from simple shapes, and the others from their models.</summary>
    internal static class BunnyArt
    {
        private const string Folder = GardenArt.Folder + "/Bunnies";

        // The models are the size of real rabbits. This makes their bodies as big as Radish's.
        private const float ModelScale = 3.4f;

        public static BunnyBody Radish()
        {
            Material fur = GardenArt.SaveMaterial("Fur", m => m.SetColor("_BaseColor", new Color(0.93f, 0.90f, 0.86f)));
            Material pink = GardenArt.SaveMaterial("EarPink", m => m.SetColor("_BaseColor", new Color(0.95f, 0.45f, 0.55f)));
            Material dark = GardenArt.SaveMaterial("Eye", m => m.SetColor("_BaseColor", new Color(0.12f, 0.10f, 0.12f)));

            Transform body = new GameObject("Radish").transform;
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

            return Save(body.gameObject,
                RadishEar("Upright ear", body, new Vector3(-0.17f, 1.1f, 0f), 8f, 0.6f, fur, pink),
                RadishEar("Floppy ear", body, new Vector3(0.2f, 1.08f, 0f), -115f, 1f, fur, pink));
        }

        /// <summary>A bunny from <c>Art/Bunnies</c>: a model and the picture that wraps round it.</summary>
        public static BunnyBody FromModel(string name)
        {
            string path = $"{Folder}/{name}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();

            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");
            // The shading is painted on, so the picture glows instead of being lit. The unlit shader would do that too, but casts no shadow.
            Material coat = GardenArt.SaveMaterial($"Bunnies/{name}", m =>
            {
                m.SetColor("_BaseColor", Color.black);
                m.SetTexture("_EmissionMap", picture);
                m.SetColor("_EmissionColor", Color.white);
                // Without this Unity turns the glow off again whenever it checks the material.
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
                m.EnableKeyword("_EMISSION");
            });

            var body = new GameObject(name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), body.transform);
            model.transform.localScale *= ModelScale;
            // It has bones to bend, but no animations to play.
            Object.DestroyImmediate(model.GetComponent<Animator>());
            model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial = coat;

            Transform[] bones = model.GetComponentsInChildren<Transform>();
            return Save(body, Bend("Ear_L_01", "Ear_L_02"), Bend("Ear_L_02", "Ear_L_03"), Bend("Ear_R_01", "Ear_R_02"), Bend("Ear_R_02", "Ear_R_03"));

            BunnyBody.Ear Bend(string bone, string next)
            {
                Transform pivot = bones.Single(b => b.name == bone);
                Vector3 along = bones.Single(b => b.name == next).position - pivot.position;
                return new BunnyBody.Ear
                {
                    Pivot = pivot, Share = 0.4f,
                    Axis = pivot.InverseTransformDirection(Vector3.Cross(along, Vector3.forward)).normalized
                };
            }
        }

        private static BunnyBody Save(GameObject made, params BunnyBody.Ear[] ears)
        {
            Directory.CreateDirectory(Folder);
            made.AddComponent<BunnyBody>().Ears = ears;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(made, $"{Folder}/{made.name}.prefab");
            Object.DestroyImmediate(made);
            return prefab.GetComponent<BunnyBody>();
        }

        private static BunnyBody.Ear RadishEar(string name, Transform body, Vector3 position, float tilt, float share, Material fur, Material pink)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(body, false);
            pivot.localPosition = position;
            pivot.localRotation = Quaternion.Euler(0f, 0f, tilt);
            Part(PrimitiveType.Capsule, "Fur", pivot, new Vector3(0f, 0.3f, 0f), new Vector3(0.2f, 0.36f, 0.12f), fur);
            Part(PrimitiveType.Capsule, "Inside", pivot, new Vector3(0f, 0.3f, 0.035f), new Vector3(0.12f, 0.28f, 0.1f), pink);
            return new BunnyBody.Ear { Pivot = pivot, Axis = Vector3.right, Share = share };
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
    }
}

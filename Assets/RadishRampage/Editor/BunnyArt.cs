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
            Transform body = new GameObject("Radish").transform;
            Part("Body", body, Vector3.zero, GardenArt.RadishBody());
            return Save(body.gameObject, HatStand(body, new Vector3(0.02f, 1.17f, 0.12f), 12f),
                RadishEar("Upright ear", body, new Vector3(-0.17f, 1.13f, 0f), 8f, 0.6f),
                RadishEar("Floppy ear", body, new Vector3(0.2f, 1.11f, 0f), -115f, 1f));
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
            return Save(body, HatStand(bones.Single(b => b.name == "Head"), new Vector3(0f, 1.08f, 0.13f), 10f), Bend("Ear_L_01", "Ear_L_02"), Bend("Ear_L_02", "Ear_L_03"), Bend("Ear_R_01", "Ear_R_02"), Bend("Ear_R_02", "Ear_R_03"));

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

        private static BunnyBody Save(GameObject made, MeshFilter hat, params BunnyBody.Ear[] ears)
        {
            Directory.CreateDirectory(Folder);
            BunnyBody bunny = made.AddComponent<BunnyBody>();
            (bunny.Ears, bunny.Hat) = (ears, hat);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(made, $"{Folder}/{made.name}.prefab");
            Object.DestroyImmediate(made);
            return prefab.GetComponent<BunnyBody>();
        }

        private static BunnyBody.Ear RadishEar(string name, Transform body, Vector3 position, float tilt, float share)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(body, false);
            pivot.localPosition = position;
            pivot.localRotation = Quaternion.Euler(0f, 0f, tilt);
            Part("Ear", pivot, new Vector3(0f, 0.31f, 0f), GardenArt.RadishEar());
            return new BunnyBody.Ear { Pivot = pivot, Axis = Vector3.right, Share = share };
        }

        /// <summary>In front of the ears, tipped forward a little. The place is measured from between the feet.</summary>
        private static MeshFilter HatStand(Transform head, Vector3 place, float tip)
        {
            var stand = new GameObject("Hat", typeof(MeshFilter), typeof(MeshRenderer));
            stand.transform.SetPositionAndRotation(place, Quaternion.Euler(tip, 0f, 0f));
            stand.transform.SetParent(head, true);
            stand.GetComponent<MeshRenderer>().sharedMaterial = GardenArt.GardenMaterial();
            return stand.GetComponent<MeshFilter>();
        }

        private static void Part(string name, Transform parent, Vector3 position, Mesh mesh)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = GardenArt.GardenMaterial();
        }
    }
}

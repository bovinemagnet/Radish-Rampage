using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    /// <summary>Draws each map's own ground and walls as a slab, and looks for the bright sky behind it.</summary>
    public class SeeThroughTests
    {
        private const int Size = 65;
        private static readonly Vector3 Radish = new Vector3(0f, 0f, 8f);
        private static readonly Color Behind = Color.magenta;

        private static IEnumerable<Material> Land() =>
            AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath).Maps.SelectMany(map => new[] { map.Look.Ground, map.Look.Walls });

        private Camera _eye;

        [SetUp]
        public void OpenAnEye() => _eye = new GameObject("Eye").AddComponent<Camera>();

        [TearDown]
        public void CloseTheHole()
        {
            FollowCamera.SeeThroughTo(Vector3.zero, 0f);
            Object.DestroyImmediate(_eye.gameObject);
        }

        [TestCaseSource(nameof(Land))]
        public void AWallBetweenTheCameraAndRadishFadesOut(Material land)
        {
            Texture2D picture = Draw(land, 4f, FollowCamera.HoleRadius);

            Assert.IsTrue(ShowsBehind(picture, 0f, 0.7f), "she can be seen");
            Assert.IsFalse(ShowsBehind(picture, 2.5f, 0.7f), "the rest of the wall is still there");
            Assert.IsFalse(ShowsBehind(picture, 0f, -0.5f), "so is the ground under her feet");
        }

        [TestCaseSource(nameof(Land))]
        public void AllOfHerShowsWhenTheCameraLooksDown(Material land)
        {
            Texture2D picture = Draw(land, 6f, FollowCamera.HoleRadius, 8f);

            Assert.IsTrue(ShowsBehind(picture, 0f, 1.2f), "her ears");
            Assert.IsTrue(ShowsBehind(picture, 0f, 0.15f, 0.35f), "her paws, on the side towards the camera");
            Assert.IsFalse(ShowsBehind(picture, 0f, 0f, 0.8f), "but not the ground in front of them");
        }

        [TestCaseSource(nameof(Land))]
        public void TheHoleIsAsWideAcrossHerWhereverTheWallIs(Material land)
        {
            int close = Clear(Draw(land, 1.5f, FollowCamera.HoleRadius)), far = Clear(Draw(land, 7f, FollowCamera.HoleRadius));

            Assert.Greater(close, 20);
            Assert.AreEqual(close, far, close * 0.1f);
        }

        [TestCaseSource(nameof(Land))]
        public void NothingFadesBehindHerOrWithoutHer(Material land)
        {
            Assert.AreEqual(0, Clear(Draw(land, 9f, FollowCamera.HoleRadius)), "a wall behind her");
            Assert.AreEqual(0, Clear(Draw(land, 4f, 0f)), "no hole at all");
        }

        [TestCaseSource(nameof(Land))]
        public void TheGroundIsOnlySlowToDrawWhileSomethingFades(Material land)
        {
            Assert.IsTrue(land.shader.keywordSpace.FindKeyword(FollowCamera.SeeThroughKeyword).isValid);
            FollowCamera.SeeThroughTo(Radish, 0.1f);
            Assert.IsTrue(Shader.IsKeywordEnabled(FollowCamera.SeeThroughKeyword));
            FollowCamera.SeeThroughTo(Radish, 0f);
            Assert.IsFalse(Shader.IsKeywordEnabled(FollowCamera.SeeThroughKeyword));
        }

        [Test]
        public void ATreeInFrontOfRadishIsGoneAndOneFarBehindHerIsWhole()
        {
            const float toRadish = 8f;
            Assert.AreEqual(0f, Scenery.TreeSize(3f, toRadish), "in the way");
            Assert.AreEqual(0f, Scenery.TreeSize(9f, toRadish), "right behind her");
            Assert.AreEqual(1f, Scenery.TreeSize(14f, toRadish));
            float part = Scenery.TreeSize(11f, toRadish);
            Assert.IsTrue(part > 0f && part < 1f, "it does not pop");
        }

        [Test]
        public void ASolidWallIsNamedByTheContentCheck()
        {
            RunContent content = Object.Instantiate(AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath));
            MapData kept = content.Map;
            MapData map = content.Map = Object.Instantiate(kept);
            map.name = kept.name;
            map.Look.Walls = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));

            StringAssert.Contains("cannot fade", string.Join("\n", ContentCheck.Problems(content)));
        }

        private static int Clear(Texture2D picture) => picture.GetPixels().Count(IsBehind);

        private static bool IsBehind(Color colour) => colour.r > 0.8f && colour.b > 0.8f && colour.g < 0.2f;

        // A place right beside Radish, in metres from her feet.
        private bool ShowsBehind(Texture2D picture, float across, float up, float nearer = 0f)
        {
            Vector3 at = _eye.WorldToViewportPoint(Radish + new Vector3(across, up, -nearer)) * Size;
            return IsBehind(picture.GetPixel((int)at.x, (int)at.y));
        }

        private Texture2D Draw(Material land, float away, float radius, float height = 0.7f)
        {
            const int layer = 31;
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.layer = layer;
            slab.transform.position = new Vector3(0f, 0f, away + 0.05f);
            slab.transform.localScale = new Vector3(60f, 60f, 0.1f);
            slab.GetComponent<MeshRenderer>().sharedMaterial = land;
            _eye.transform.position = new Vector3(0f, height, 0f);
            _eye.transform.LookAt(Radish + new Vector3(0f, 0.7f, 0f));
            _eye.cullingMask = 1 << layer;
            _eye.nearClipPlane = 0.1f;
            _eye.fieldOfView = 53f;
            _eye.aspect = 1f;
            _eye.clearFlags = CameraClearFlags.SolidColor;
            _eye.backgroundColor = Behind;
            var target = new RenderTexture(Size, Size, 24);
            var picture = new Texture2D(Size, Size);
            try
            {
                FollowCamera.SeeThroughTo(Radish, radius);
                _eye.targetTexture = target;
                _eye.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                return picture;
            }
            finally
            {
                RenderTexture.active = null;
                _eye.targetTexture = null;
                Object.DestroyImmediate(slab);
                Object.DestroyImmediate(target);
            }
        }
    }
}

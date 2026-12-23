using NUnit.Framework;
using RadishRampage.EditorTools;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class SculptorTests
    {
        private static readonly Vector3 Middle = new Vector3(0f, 0.5f, 0f);

        // A shape that is inside out shows its far wall instead of its near one, and is lit from the wrong side.
        [TestCase("ball")]
        [TestCase("cone")]
        [TestCase("tube")]
        [TestCase("box")]
        public void EveryShapeFacesOutwards(string shape)
        {
            foreach ((Vector3 centre, Vector3 normal) in Faces(Make(shape))) Assert.Greater(Vector3.Dot(centre - Middle, normal), 0f);
        }

        [Test]
        public void AnOutlineIsBiggerDarkAndInsideOut([Values("ball", "cone", "tube", "box")] string shape)
        {
            var plain = Faces(Make(shape));
            var outlined = Faces(Make(shape).Outline(0.1f));
            Assert.AreEqual(plain.Length * 2, outlined.Length);
            for (int i = plain.Length; i < outlined.Length; i++)
            {
                Assert.Less(Vector3.Dot(outlined[i].centre - Middle, outlined[i].normal), 0f);
                Assert.Greater((outlined[i].centre - Middle).magnitude, (plain[i - plain.Length].centre - Middle).magnitude);
            }
        }

        private static Sculptor Make(string shape) => shape switch
        {
            "ball" => new Sculptor().Ball(Middle, 0.5f, Swatch.Pea),
            "cone" => new Sculptor().Cone(Vector3.zero, 0.5f, 0f, 2f, Swatch.Pea),
            "tube" => new Sculptor().Cone(Vector3.zero, 0.5f, 0.4f, 1f, Swatch.Pea),
            _ => new Sculptor().Box(Middle, Vector3.one, Swatch.Pea)
        };

        private static (Vector3 centre, Vector3 normal)[] Faces(Sculptor sculptor)
        {
            var mesh = new Mesh();
            sculptor.Fill(mesh);
            Vector3[] corners = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Object.DestroyImmediate(mesh);
            var faces = new (Vector3, Vector3)[corners.Length / 3];
            for (int i = 0; i < faces.Length; i++) faces[i] = ((corners[i * 3] + corners[i * 3 + 1] + corners[i * 3 + 2]) / 3f, normals[i * 3]);
            return faces;
        }
    }
}

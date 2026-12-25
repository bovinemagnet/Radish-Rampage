using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RadishRampage.EditorTools
{
    /// <summary>Placeholder meshes, textures and icons, all made in code until the family makes its own.</summary>
    internal static class GardenArt
    {
        public const string Folder = "Assets/RadishRampage/Art";

        // Everyone with a face has a dark edge round them, and nothing else does.
        private const float CrowdOutline = 0.035f;
        private const float HatOutline = 0.025f;

        public static Mesh Pea() => new Sculptor()
            .Ball(new Vector3(0f, 0.45f, 0f), 0.45f, Swatch.Pea, 2)
            .Cone(new Vector3(0f, 0.86f, 0f), 0.05f, 0.03f, 0.18f, Swatch.Leaf, 4)
            .Outline(CrowdOutline)
            .AngryFace(new Vector3(0f, 0.55f, 0.36f), 0.42f)
            .Save($"{Folder}/Pea.asset");

        public static Mesh Leek() => new Sculptor()
            .Ball(new Vector3(0f, 0.3f, 0f), new Vector3(0.3f, 0.3f, 0.3f), Swatch.LeekWhite)
            .Cone(new Vector3(0f, 0.3f, 0f), 0.28f, 0.24f, 0.75f, Swatch.LeekWhite, 8)
            .Cone(new Vector3(0f, 1.05f, 0f), 0.24f, 0.3f, 0.35f, Swatch.Pea, 8)
            .At(new Vector3(0f, 1.3f, 0f), new Vector3(28f, 0f, 0f)).Cone(Vector3.zero, 0.16f, 0f, 0.75f, Swatch.LeekGreen, 4)
            .At(new Vector3(0f, 1.3f, 0f), new Vector3(-28f, 40f, 0f)).Cone(Vector3.zero, 0.16f, 0f, 0.7f, Swatch.Leaf, 4)
            .At(new Vector3(0f, 1.3f, 0f), new Vector3(0f, 0f, 32f)).Cone(Vector3.zero, 0.16f, 0f, 0.7f, Swatch.LeekGreen, 4)
            .At(new Vector3(0f, 1.3f, 0f), new Vector3(0f, 0f, -32f)).Cone(Vector3.zero, 0.16f, 0f, 0.75f, Swatch.Leaf, 4)
            .Outline(CrowdOutline)
            .AngryFace(new Vector3(0f, 0.85f, 0.25f), 0.38f)
            .Save($"{Folder}/Leek.asset");

        /// <summary>A ball of leaves with its middle 0.45 up, because it rolls.</summary>
        public static Mesh Sprout()
        {
            var sprout = new Sculptor().Ball(new Vector3(0f, 0.45f, 0f), 0.4f, Swatch.LeekGreen, 2);
            for (int i = 0; i < 5; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 36f + i * 72f, 0f);
                sprout.At(new Vector3(0f, 0.45f, 0f) + turn * new Vector3(0f, -0.04f, 0.2f), turn.eulerAngles)
                    .Ball(Vector3.zero, new Vector3(0.24f, 0.34f, 0.26f), i % 2 == 0 ? Swatch.Leaf : Swatch.Pea);
            }
            return sprout
                .At(Vector3.zero, Vector3.zero).Cone(new Vector3(0f, -0.02f, 0f), 0.13f, 0.1f, 0.12f, Swatch.LeekWhite, 6)
                .Outline(CrowdOutline)
                .AngryFace(new Vector3(0f, 0.6f, 0.4f), 0.4f)
                .Save($"{Folder}/Sprout.asset");
        }

        /// <summary>Lumpy, with a sprout on top and eyes in all the wrong places.</summary>
        public static Mesh Spud() => new Sculptor()
            .Ball(new Vector3(0f, 0.5f, 0f), new Vector3(0.44f, 0.5f, 0.38f), Swatch.Spud, 2)
            .Ball(new Vector3(0.22f, 0.3f, 0.02f), new Vector3(0.3f, 0.27f, 0.32f), Swatch.Spud)
            .Ball(new Vector3(-0.16f, 0.76f, -0.02f), new Vector3(0.27f, 0.25f, 0.28f), Swatch.Spud)
            .Cone(new Vector3(-0.12f, 0.98f, 0f), 0.05f, 0f, 0.24f, Swatch.Pea, 4)
            .Outline(CrowdOutline)
            .Ball(new Vector3(0.3f, 0.72f, 0.16f), 0.05f, Swatch.Mud, 0)
            .Ball(new Vector3(-0.28f, 0.3f, 0.24f), 0.055f, Swatch.Mud, 0)
            .Ball(new Vector3(0.1f, 0.24f, 0.35f), 0.05f, Swatch.Mud, 0)
            .Ball(new Vector3(0.1f, 0.66f, -0.37f), 0.06f, Swatch.Mud, 0)
            .Ball(new Vector3(-0.14f, 0.36f, -0.35f), 0.05f, Swatch.Mud, 0)
            .AngryFace(new Vector3(-0.02f, 0.58f, 0.34f), 0.42f)
            .Save($"{Folder}/Spud.asset");

        /// <summary>Cut down the middle, with the pale side showing.</summary>
        public static Mesh HalfSpud() => new Sculptor()
            .Ball(new Vector3(-0.1f, 0.46f, 0f), new Vector3(0.28f, 0.46f, 0.4f), Swatch.Spud, 2)
            .At(new Vector3(0.1f, 0.46f, 0f), new Vector3(0f, 0f, -90f)).Cone(Vector3.zero, 0.42f, 0.4f, 0.1f, Swatch.Cream, 10)
            .At(Vector3.zero).Outline(CrowdOutline)
            .Ball(new Vector3(-0.3f, 0.6f, 0.12f), 0.06f, Swatch.Mud, 0)
            .Ball(new Vector3(-0.2f, 0.3f, -0.28f), 0.06f, Swatch.Mud, 0)
            .AngryFace(new Vector3(-0.04f, 0.56f, 0.36f), 0.42f)
            .Save($"{Folder}/Half a Spud.asset");

        /// <summary>A teardrop with a tuft, and tears of its own. Greener than a real one, to stand out on compost.</summary>
        public static Mesh Onion()
        {
            var onion = new Sculptor()
                .Ball(new Vector3(0f, 0.44f, 0f), new Vector3(0.47f, 0.42f, 0.45f), Swatch.MarrowStripe, 2)
                .Cone(new Vector3(0f, 0.72f, 0f), 0.27f, 0.09f, 0.26f, Swatch.MarrowStripe, 8);
            for (int i = 0; i < 3; i++)
                onion.At(new Vector3(0f, 0.94f, 0f), new Vector3(24f, i * 120f, 0f)).Cone(Vector3.zero, 0.06f, 0.02f, 0.36f, Swatch.Leaf, 5);
            onion.At(Vector3.zero).Outline(CrowdOutline);
            // After the edge, and coarse, because there can be 300 of these.
            for (int i = 0; i < 5; i++)
                onion.At(new Vector3(0f, 0.44f, 0f), new Vector3(0f, 90f + i * 45f, 0f)).Ball(new Vector3(0f, 0f, 0.05f), new Vector3(0.09f, 0.43f, 0.45f), Swatch.LeekWhite);
            return onion.At(Vector3.zero)
                .Ball(new Vector3(-0.27f, 0.36f, 0.4f), new Vector3(0.06f, 0.1f, 0.05f), Swatch.Water)
                .Ball(new Vector3(0.27f, 0.3f, 0.4f), new Vector3(0.06f, 0.1f, 0.05f), Swatch.Water)
                .AngryFace(new Vector3(0f, 0.56f, 0.38f), 0.44f)
                .Save($"{Folder}/Onion.asset");
        }

        /// <summary>One metre in radius and knee high, with the fattest puffs round the edge to show how far it reaches.</summary>
        public static Mesh OnionCloud()
        {
            var cloud = new Sculptor().Cone(new Vector3(0f, 0.01f, 0f), 0.9f, 0.8f, 0.04f, Swatch.LeekWhite, 11);
            for (int i = 0; i < 11; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 360f / 11f, 0f);
                float size = 0.25f + i % 3 * 0.035f;
                cloud.Ball(turn * new Vector3(0f, 0.04f, 0.74f), new Vector3(size, size * 0.62f, size), i % 4 == 0 ? Swatch.MarrowStripe : Swatch.LeekWhite);
            }
            for (int i = 0; i < 4; i++)
                cloud.Ball(Quaternion.Euler(0f, 20f + i * 90f, 0f) * new Vector3(0f, 0.02f, 0.36f), new Vector3(0.22f, 0.09f, 0.22f), i % 2 == 0 ? Swatch.MarrowStripe : Swatch.LeekWhite);
            return cloud.Save($"{Folder}/Onion cloud.asset");
        }

        /// <summary>Standing on its stalk, with its tail in the air.</summary>
        public static Mesh Chilli() => new Sculptor()
            .Ball(new Vector3(0f, 0.42f, 0f), new Vector3(0.33f, 0.4f, 0.32f), Swatch.Red, 2)
            .Ball(new Vector3(0f, 0.8f, -0.05f), new Vector3(0.25f, 0.28f, 0.24f), Swatch.Red, 2)
            .At(new Vector3(0f, 0.98f, -0.09f), new Vector3(-24f, 0f, 0f)).Cone(Vector3.zero, 0.17f, 0.09f, 0.26f, Swatch.Red, 7)
            .At(new Vector3(0f, 1.2f, -0.2f), new Vector3(-62f, 0f, 0f)).Cone(Vector3.zero, 0.09f, 0f, 0.26f, Swatch.Red, 6)
            .At(Vector3.zero).Cone(new Vector3(0f, 0f, 0f), 0.2f, 0.3f, 0.14f, Swatch.Leaf, 7)
            .Outline(CrowdOutline)
            .Ball(new Vector3(0.12f, 0.86f, 0.13f), new Vector3(0.05f, 0.12f, 0.06f), Swatch.Blossom, 0)
            .AngryFace(new Vector3(0f, 0.56f, 0.3f), 0.42f)
            .Save($"{Folder}/Chilli.asset");

        /// <summary>One metre in radius. Red and white and never gold, because gold is for picking up.</summary>
        public static Mesh Fire()
        {
            var fire = new Sculptor().Cone(new Vector3(0f, 0.01f, 0f), 1f, 0.9f, 0.03f, Swatch.Black, 9);
            for (int i = 0; i < 6; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 60f, 0f);
                fire.At(turn * new Vector3(0f, 0f, 0.58f), new Vector3(0f, i * 60f, 0f)).Cone(Vector3.zero, 0.27f, 0f, i % 2 == 0 ? 0.75f : 0.55f, Swatch.Red, 5);
            }
            return fire.At(Vector3.zero)
                .Cone(Vector3.zero, 0.42f, 0f, 1f, Swatch.Carrot, 6)
                .At(new Vector3(0.12f, 0f, 0.3f)).Cone(Vector3.zero, 0.2f, 0f, 0.62f, Swatch.Cream, 5)
                .At(new Vector3(-0.16f, 0f, -0.28f)).Cone(Vector3.zero, 0.2f, 0f, 0.56f, Swatch.Cream, 5)
                .Save($"{Folder}/Fire.asset");
        }

        /// <summary>As wide as it is tall, with its next splat ready.</summary>
        public static Mesh Tomato()
        {
            var tomato = new Sculptor()
                .Ball(new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.5f, 0.57f), Swatch.Red, 2)
                .Ball(new Vector3(-0.22f, 0.06f, 0.1f), new Vector3(0.15f, 0.08f, 0.2f), Swatch.Mud, 0)
                .Ball(new Vector3(0.22f, 0.06f, 0.1f), new Vector3(0.15f, 0.08f, 0.2f), Swatch.Mud, 0)
                .Cone(new Vector3(0f, 0.95f, 0f), 0.06f, 0.05f, 0.18f, Swatch.LeekGreen, 5)
                .Ball(new Vector3(0.66f, 0.86f, 0.1f), 0.2f, Swatch.Red, 1);
            for (int i = 0; i < 5; i++) tomato.At(new Vector3(0f, 0.98f, 0f), new Vector3(102f, i * 72f, 0f)).Cone(Vector3.zero, 0.12f, 0f, 0.42f, Swatch.LeekGreen, 3);
            return tomato.At(Vector3.zero).Outline(CrowdOutline)
                .AngryFace(new Vector3(0f, 0.56f, 0.48f), 0.5f)
                .Save($"{Folder}/Tomato.asset");
        }

        /// <summary>What it throws: a smaller one, with nobody at home.</summary>
        public static Mesh TomatoThrown() => new Sculptor()
            .Ball(Vector3.zero, new Vector3(0.36f, 0.32f, 0.36f), Swatch.Red, 1)
            .Cone(new Vector3(0f, 0.28f, 0f), 0.2f, 0f, 0.12f, Swatch.LeekGreen, 5)
            .Outline(CrowdOutline)
            .Save($"{Folder}/Tomato thrown.asset");

        /// <summary>The stalk stays on top, so that nobody can take it for anything but a tomato.</summary>
        public static Mesh TomatoSplat()
        {
            var splat = new Sculptor().Cone(new Vector3(0f, 0.01f, 0f), 0.8f, 0.7f, 0.05f, Swatch.Red, 11);
            for (int i = 0; i < 8; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 45f, 0f);
                splat.Ball(turn * new Vector3(0f, 0.02f, 0.76f), new Vector3(0.12f + i % 3 * 0.05f, 0.05f, 0.24f), Swatch.Red, 0);
                splat.Ball(turn * new Vector3(0.1f, 0.06f, 0.3f + i % 3 * 0.14f), new Vector3(0.05f, 0.03f, 0.08f), Swatch.Cream, 0);
            }
            for (int i = 0; i < 5; i++) splat.At(new Vector3(0f, 0.09f, 0f), new Vector3(84f, i * 72f, 0f)).Cone(Vector3.zero, 0.13f, 0f, 0.4f, Swatch.LeekGreen, 3);
            splat.At(Vector3.zero).Cone(new Vector3(0f, 0.08f, 0f), 0.05f, 0.04f, 0.16f, Swatch.LeekGreen, 5);
            return splat.Save($"{Folder}/Tomato splat.asset");
        }

        /// <summary>A flat red ring: do not stand here.</summary>
        public static Mesh LandingMark()
        {
            var ring = new Sculptor();
            for (int i = 0; i < 16; i++)
                ring.At(Quaternion.Euler(0f, i * 22.5f, 0f) * new Vector3(0f, 0.05f, 0.95f), new Vector3(0f, i * 22.5f, 0f)).Box(Vector3.zero, new Vector3(0.4f, 0.06f, 0.1f), Swatch.Red);
            return ring.Save($"{Folder}/Landing mark.asset");
        }

        /// <summary>A colander for a helmet, a saucepan lid for a shield, and a wooden spoon.</summary>
        public static Mesh AubergineKnight()
        {
            var knight = new Sculptor()
                .Ball(new Vector3(0f, 0.46f, 0f), new Vector3(0.46f, 0.46f, 0.42f), Swatch.Aubergine, 2)
                .Ball(new Vector3(0f, 0.92f, 0f), new Vector3(0.33f, 0.36f, 0.31f), Swatch.Aubergine)
                .Ball(new Vector3(-0.19f, 0.05f, 0.08f), new Vector3(0.14f, 0.08f, 0.19f), Swatch.Black, 0)
                .Ball(new Vector3(0.19f, 0.05f, 0.08f), new Vector3(0.14f, 0.08f, 0.19f), Swatch.Black, 0)
                .Cone(new Vector3(0f, 1.1f, 0f), 0.38f, 0.22f, 0.22f, Swatch.Grey, 8)
                .Cone(new Vector3(0f, 1.07f, 0f), 0.43f, 0.43f, 0.06f, Swatch.Grey, 8)
                .Cone(new Vector3(0f, 1.3f, 0f), 0.07f, 0.05f, 0.18f, Swatch.LeekGreen, 5)
                .At(new Vector3(-0.08f, 0.41f, 0.44f), new Vector3(84f, 0f, 0f)).Cone(Vector3.zero, 0.42f, 0.38f, 0.08f, Swatch.Gold, 12)
                .At(new Vector3(0.52f, 0.36f, 0.12f), new Vector3(12f, 0f, -14f)).Cone(Vector3.zero, 0.05f, 0.05f, 0.72f, Swatch.Wood, 5).Ball(new Vector3(0f, 0.8f, 0f), new Vector3(0.13f, 0.18f, 0.06f), Swatch.Wood, 1);
            for (int i = 0; i < 4; i++) knight.At(new Vector3(0f, 1.3f, 0f), new Vector3(118f, i * 90f + 45f, 0f)).Cone(Vector3.zero, 0.1f, 0f, 0.3f, Swatch.LeekGreen, 3);
            return knight.At(Vector3.zero).Outline(CrowdOutline)
                // The lid has a bar for a handle. A round knob made it look like one enormous eye.
                .At(new Vector3(-0.08f, 0.41f, 0.51f), new Vector3(84f, 0f, 0f)).Cone(Vector3.zero, 0.33f, 0.26f, 0.06f, Swatch.Grey, 12).Box(new Vector3(0f, 0.1f, 0f), new Vector3(0.34f, 0.07f, 0.08f), Swatch.Black)
                .At(Vector3.zero).AngryFace(new Vector3(0f, 0.93f, 0.27f), 0.38f)
                .Save($"{Folder}/Aubergine Knight.asset");
        }

        /// <summary>All legs and headband, and leaning into it.</summary>
        public static Mesh RunnerBean()
        {
            Vector3 body = new Vector3(0f, 0.34f, -0.06f), lean = new Vector3(13f, 0f, 0f);
            var bean = new Sculptor().At(body, lean)
                .Ball(new Vector3(0f, 0.2f, 0f), new Vector3(0.24f, 0.28f, 0.22f), Swatch.Pea)
                .Ball(new Vector3(0f, 0.54f, 0.02f), new Vector3(0.27f, 0.31f, 0.25f), Swatch.Pea, 2)
                .Ball(new Vector3(0f, 0.92f, 0f), new Vector3(0.22f, 0.27f, 0.2f), Swatch.Pea)
                .Cone(new Vector3(0f, 1.1f, -0.02f), 0.08f, 0f, 0.26f, Swatch.Leaf, 5);
            Leg(-0.12f, -42f);
            Leg(0.12f, 46f);
            return bean.At(Vector3.zero).Outline(CrowdOutline)
                .At(body, lean).Cone(new Vector3(0f, 0.75f, 0.01f), 0.275f, 0.255f, 0.1f, Swatch.Red, 8)
                .AngryFace(new Vector3(0f, 0.52f, 0.22f), 0.4f)
                .Save($"{Folder}/Runner Bean.asset");

            void Leg(float side, float swing) => bean.At(new Vector3(side, 0.4f, 0f), new Vector3(swing, 0f, 0f))
                .Cone(new Vector3(0f, -0.38f, 0f), 0.06f, 0.08f, 0.4f, Swatch.Leaf, 5).Ball(new Vector3(0f, -0.38f, 0.06f), new Vector3(0.1f, 0.07f, 0.16f), Swatch.White, 0);
        }

        /// <summary>One metre in radius, so the boss's radius scales it.</summary>
        public static Mesh Marrow()
        {
            var marrow = new Sculptor()
                .Ball(new Vector3(0f, 1.25f, 0f), new Vector3(0.95f, 1.25f, 0.95f), Swatch.Marrow, 3)
                .Cone(new Vector3(0f, 2.4f, 0f), 0.16f, 0.1f, 0.4f, Swatch.Wood, 6)
                .Outline(0.03f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f + 22.5f;
                Vector3 outwards = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                marrow.At(Vector3.zero, new Vector3(0f, angle, 0f)).Ball(new Vector3(0f, 1.25f, 0.06f), new Vector3(0.1f, 1.2f, 0.93f), Swatch.MarrowStripe, 2);
            }
            return marrow.At(Vector3.zero)
                .AngryFace(new Vector3(0f, 1.6f, 0.86f), 0.75f)
                .Box(new Vector3(0f, 1.05f, 0.95f), new Vector3(0.5f, 0.09f, 0.12f), Swatch.Black)
                .Save($"{Folder}/Marrow.asset");
        }

        /// <summary>Radish without her ears, which swing. The scarf is what a player sees most of, from behind.</summary>
        public static Mesh RadishBody()
        {
            var radish = new Sculptor()
                .Ball(new Vector3(0f, 0.4f, -0.02f), new Vector3(0.4f, 0.38f, 0.37f), Swatch.White, 2)
                .Ball(new Vector3(0f, 0.93f, 0.04f), new Vector3(0.38f, 0.32f, 0.35f), Swatch.White, 2)
                .Ball(new Vector3(0f, 0.36f, -0.42f), 0.15f, Swatch.White)
                .Cone(new Vector3(0f, 0.6f, 0f), 0.36f, 0.33f, 0.12f, Swatch.Radish, 12)
                .At(new Vector3(-0.1f, 0.66f, -0.33f), new Vector3(20f, 0f, -16f)).Box(new Vector3(0f, -0.14f, 0f), new Vector3(0.13f, 0.28f, 0.05f), Swatch.Radish)
                .At(new Vector3(0.1f, 0.66f, -0.33f), new Vector3(24f, 0f, 20f)).Box(new Vector3(0f, -0.11f, 0f), new Vector3(0.13f, 0.22f, 0.05f), Swatch.Radish)
                .At(Vector3.zero);
            foreach (float side in new[] { -1f, 1f })
                radish.Ball(new Vector3(side * 0.21f, 0.09f, 0.14f), new Vector3(0.14f, 0.09f, 0.25f), Swatch.White)
                    .Ball(new Vector3(side * 0.31f, 0.5f, 0.22f), new Vector3(0.1f, 0.09f, 0.13f), Swatch.White);
            radish.Outline(0.035f);
            foreach (float side in new[] { -1f, 1f })
                radish.Ball(new Vector3(side * 0.075f, 0.82f, 0.36f), new Vector3(0.1f, 0.08f, 0.07f), Swatch.White)
                    .Ball(new Vector3(side * 0.17f, 0.98f, 0.33f), new Vector3(0.065f, 0.095f, 0.05f), Swatch.Black)
                    .Ball(new Vector3(side * 0.15f, 1.02f, 0.375f), 0.024f, Swatch.White, 0)
                    .Ball(new Vector3(side * 0.27f, 0.85f, 0.26f), new Vector3(0.075f, 0.05f, 0.05f), Swatch.Pink);
            return radish
                .Ball(new Vector3(0f, 0.89f, 0.41f), new Vector3(0.06f, 0.045f, 0.05f), Swatch.Pink)
                .Box(new Vector3(0f, 0.74f, 0.38f), new Vector3(0.1f, 0.09f, 0.03f), Swatch.Cream)
                .Save($"{Folder}/RadishBody.asset");
        }

        /// <summary>Its middle is at the origin.</summary>
        public static Mesh RadishEar() => new Sculptor()
            .Ball(Vector3.zero, new Vector3(0.12f, 0.37f, 0.07f), Swatch.White, 2)
            .Outline(0.03f)
            .Ball(new Vector3(0f, -0.01f, 0.03f), new Vector3(0.07f, 0.29f, 0.055f), Swatch.Pink)
            .Save($"{Folder}/RadishEar.asset");

        public static Mesh Carrot() => new Sculptor()
            .At(new Vector3(0f, 0f, -0.9f), new Vector3(90f, 0f, 0f)).Cone(Vector3.zero, 0.42f, 0f, 1.9f, Swatch.Carrot, 7)
            .At(new Vector3(0f, 0f, -0.85f), new Vector3(-65f, 0f, 0f)).Cone(Vector3.zero, 0.12f, 0f, 0.7f, Swatch.Leaf, 4)
            .At(new Vector3(0f, 0f, -0.85f), new Vector3(-90f, 25f, 0f)).Cone(Vector3.zero, 0.12f, 0f, 0.7f, Swatch.Pea, 4)
            .At(new Vector3(0f, 0f, -0.85f), new Vector3(-90f, -25f, 0f)).Cone(Vector3.zero, 0.12f, 0f, 0.7f, Swatch.Leaf, 4)
            .Save($"{Folder}/Carrot.asset");

        public static Mesh Splash() => new Sculptor()
            .Ball(new Vector3(0f, 0f, 0.1f), 0.42f, Swatch.Water)
            .Ball(new Vector3(-0.55f, 0.1f, -0.1f), 0.28f, Swatch.Water)
            .Ball(new Vector3(0.55f, 0.05f, 0f), 0.3f, Swatch.Water)
            .Ball(new Vector3(-0.25f, 0.3f, 0.5f), 0.18f, Swatch.White, 0)
            .Ball(new Vector3(0.3f, 0.3f, 0.45f), 0.2f, Swatch.White, 0)
            .Ball(new Vector3(0.05f, 0.25f, -0.55f), 0.22f, Swatch.Water, 0)
            .Save($"{Folder}/Splash.asset");

        /// <summary>Carrot soup, with peas in it.</summary>
        public static Mesh Soup() => new Sculptor()
            .Ball(new Vector3(0f, 0f, 0.1f), new Vector3(0.55f, 0.45f, 0.6f), Swatch.Carrot)
            .Ball(new Vector3(-0.6f, 0.1f, -0.15f), 0.3f, Swatch.Gold)
            .Ball(new Vector3(0.6f, 0.05f, -0.05f), 0.32f, Swatch.Carrot)
            .Ball(new Vector3(0.05f, 0.2f, -0.65f), 0.24f, Swatch.Gold, 0)
            .Ball(new Vector3(-0.2f, 0.42f, 0.25f), 0.15f, Swatch.Pea)
            .Ball(new Vector3(0.28f, 0.38f, 0.05f), 0.15f, Swatch.Pea)
            .Ball(new Vector3(0.02f, 0.4f, -0.2f), 0.13f, Swatch.Pea)
            .Save($"{Folder}/Soup.asset");

        public static Mesh Puddle()
        {
            Sculptor puddle = new Sculptor()
                .Ball(Vector3.zero, new Vector3(0.96f, 0.05f, 0.9f), Swatch.Mud, 2)
                .Ball(new Vector3(0.12f, 0.03f, 0.1f), new Vector3(0.6f, 0.04f, 0.5f), Swatch.Wood, 2);
            for (int i = 0; i < 7; i++)
            {
                Vector3 rim = Quaternion.Euler(0f, i * 51.4f, 0f) * new Vector3(0f, 0f, 0.86f);
                puddle.Ball(rim, new Vector3(0.24f, 0.07f, 0.24f), Swatch.Mud);
                if (i % 2 == 0) puddle.Ball(rim * 0.75f + Vector3.up * 0.16f, 0.055f, Swatch.Mud, 0);
            }
            return puddle.Save($"{Folder}/Puddle.asset");
        }

        public static Mesh PawPrint() => new Sculptor()
            .Ball(new Vector3(0f, 0f, -0.2f), new Vector3(0.6f, 0.07f, 0.5f), Swatch.Mud)
            .Ball(new Vector3(-0.55f, 0f, 0.4f), new Vector3(0.22f, 0.07f, 0.28f), Swatch.Mud)
            .Ball(new Vector3(0f, 0f, 0.62f), new Vector3(0.24f, 0.07f, 0.3f), Swatch.Mud)
            .Ball(new Vector3(0.55f, 0f, 0.4f), new Vector3(0.22f, 0.07f, 0.28f), Swatch.Mud)
            .Save($"{Folder}/PawPrint.asset");

        public static Mesh Acorn() => new Sculptor()
            .Ball(new Vector3(0f, -0.1f, 0f), new Vector3(0.68f, 0.85f, 0.68f), Swatch.Wood)
            .Ball(new Vector3(0f, 0.35f, 0f), new Vector3(0.82f, 0.42f, 0.82f), Swatch.Mud)
            .Cone(new Vector3(0f, 0.7f, 0f), 0.12f, 0.08f, 0.32f, Swatch.Mud, 5)
            .Save($"{Folder}/Acorn.asset");

        /// <summary>Half out of its spiky shell.</summary>
        public static Mesh Conker()
        {
            Sculptor conker = new Sculptor()
                .Ball(new Vector3(0f, 0.15f, 0f), new Vector3(0.72f, 0.66f, 0.72f), Swatch.Wood, 2)
                .Ball(new Vector3(0f, 0.74f, 0f), new Vector3(0.36f, 0.12f, 0.36f), Swatch.Cream)
                .Ball(new Vector3(0f, -0.25f, 0f), new Vector3(0.84f, 0.6f, 0.84f), Swatch.Pea);
            for (int i = 0; i < 9; i++)
                conker.At(new Vector3(0f, -0.25f, 0f), new Vector3(i % 3 == 0 ? 95f : 130f, i * 40f, 0f)).Cone(Vector3.up * 0.6f, 0.13f, 0f, 0.42f, Swatch.Leaf, 4);
            return conker.Save($"{Folder}/Conker.asset");
        }

        public static Mesh DandelionSeed()
        {
            Sculptor seed = new Sculptor()
                .Ball(new Vector3(0f, -0.95f, 0f), new Vector3(0.14f, 0.25f, 0.14f), Swatch.Mud, 0)
                .Cone(new Vector3(0f, -0.8f, 0f), 0.05f, 0.05f, 0.95f, Swatch.Cream, 3);
            for (int i = 0; i < 8; i++)
                seed.At(new Vector3(0f, 0.1f, 0f), new Vector3(58f, i * 45f, 0f)).Cone(Vector3.zero, 0.04f, 0.2f, 0.95f, Swatch.White, 4);
            return seed.Save($"{Folder}/DandelionSeed.asset");
        }

        public static Mesh Bee() => new Sculptor()
            .Ball(new Vector3(0f, 0f, -0.05f), new Vector3(0.5f, 0.48f, 0.66f), Swatch.Gold)
            .Ball(new Vector3(0f, 0f, -0.32f), new Vector3(0.52f, 0.5f, 0.12f), Swatch.Black)
            .Ball(new Vector3(0f, 0f, 0.06f), new Vector3(0.55f, 0.53f, 0.12f), Swatch.Black)
            .Ball(new Vector3(-0.5f, 0.5f, -0.1f), new Vector3(0.45f, 0.08f, 0.28f), Swatch.White)
            .Ball(new Vector3(0.5f, 0.5f, -0.1f), new Vector3(0.45f, 0.08f, 0.28f), Swatch.White)
            .AngryFace(new Vector3(0f, 0.1f, 0.5f), 0.55f)
            .At(new Vector3(0f, 0f, -0.65f), new Vector3(-90f, 0f, 0f)).Cone(Vector3.zero, 0.08f, 0f, 0.3f, Swatch.Black, 4)
            .Save($"{Folder}/Bee.asset");

        /// <summary>Life size, because it is planted and not thrown.</summary>
        public static Mesh Hive() => new Sculptor()
            .Ball(new Vector3(0f, 0.17f, 0f), new Vector3(0.37f, 0.18f, 0.37f), Swatch.Gold)
            .Ball(new Vector3(0f, 0.37f, 0f), new Vector3(0.4f, 0.18f, 0.4f), Swatch.Gold)
            .Ball(new Vector3(0f, 0.57f, 0f), new Vector3(0.32f, 0.17f, 0.32f), Swatch.Gold)
            .Ball(new Vector3(0f, 0.74f, 0f), new Vector3(0.2f, 0.13f, 0.2f), Swatch.Gold)
            .Ball(new Vector3(0f, 0.18f, 0.31f), new Vector3(0.12f, 0.12f, 0.08f), Swatch.Black)
            .AngryFace(new Vector3(0f, 0.52f, 0.3f), 0.45f)
            .Save($"{Folder}/Hive.asset");

        public static Mesh Gnome() => new Sculptor()
            .Cone(Vector3.zero, 0.36f, 0.26f, 0.5f, Swatch.Water, 8)
            .Ball(new Vector3(0f, 0.6f, 0f), 0.23f, Swatch.Cream)
            .Ball(new Vector3(0f, 0.48f, 0.15f), new Vector3(0.21f, 0.25f, 0.13f), Swatch.White)
            .Ball(new Vector3(0f, 0.62f, 0.24f), 0.07f, Swatch.Pink, 0)
            .Ball(new Vector3(-0.1f, 0.7f, 0.2f), 0.04f, Swatch.Black, 0)
            .Ball(new Vector3(0.1f, 0.7f, 0.2f), 0.04f, Swatch.Black, 0)
            .Cone(new Vector3(0f, 0.72f, 0f), 0.29f, 0f, 0.65f, Swatch.Red, 8)
            .Ball(new Vector3(-0.16f, 0.05f, 0.24f), new Vector3(0.12f, 0.09f, 0.2f), Swatch.Mud, 0)
            .Ball(new Vector3(0.16f, 0.05f, 0.24f), new Vector3(0.12f, 0.09f, 0.2f), Swatch.Mud, 0)
            .Ball(new Vector3(0.32f, 0.36f, 0.12f), 0.09f, Swatch.Cream, 0)
            .At(new Vector3(0.32f, 0.36f, 0.12f), new Vector3(42f, 0f, 0f)).Cone(Vector3.zero, 0.03f, 0.015f, 1f, Swatch.Wood, 4)
            .Save($"{Folder}/Gnome.asset");

        public static Mesh Fish() => new Sculptor()
            .Ball(new Vector3(0f, 0f, 0.15f), new Vector3(0.34f, 0.5f, 0.8f), Swatch.Carrot)
            .Ball(new Vector3(-0.27f, 0.12f, 0.55f), 0.13f, Swatch.White, 0)
            .Ball(new Vector3(0.27f, 0.12f, 0.55f), 0.13f, Swatch.White, 0)
            .Ball(new Vector3(-0.34f, 0.12f, 0.6f), 0.07f, Swatch.Black, 0)
            .Ball(new Vector3(0.34f, 0.12f, 0.6f), 0.07f, Swatch.Black, 0)
            .At(new Vector3(0f, 0f, -0.5f), new Vector3(-90f, 0f, 0f)).Cone(Vector3.zero, 0.1f, 0.5f, 0.5f, Swatch.Gold, 4)
            .Save($"{Folder}/Fish.asset");

        public static Mesh Mower() => new Sculptor()
            .Box(new Vector3(0f, 0.1f, 0.15f), new Vector3(1.25f, 0.4f, 1.4f), Swatch.Red)
            .Ball(new Vector3(0f, 0.4f, 0.1f), new Vector3(0.4f, 0.28f, 0.4f), Swatch.Grey)
            .Ball(new Vector3(-0.68f, -0.12f, 0.65f), new Vector3(0.12f, 0.28f, 0.28f), Swatch.Black)
            .Ball(new Vector3(0.68f, -0.12f, 0.65f), new Vector3(0.12f, 0.28f, 0.28f), Swatch.Black)
            .Ball(new Vector3(-0.68f, -0.12f, -0.4f), new Vector3(0.12f, 0.28f, 0.28f), Swatch.Black)
            .Ball(new Vector3(0.68f, -0.12f, -0.4f), new Vector3(0.12f, 0.28f, 0.28f), Swatch.Black)
            .AngryFace(new Vector3(0f, 0.2f, 0.86f), 0.7f)
            .Box(new Vector3(0f, 1f, -1.15f), new Vector3(1f, 0.11f, 0.11f), Swatch.Black)
            .At(new Vector3(-0.42f, 0.2f, -0.45f), new Vector3(-41f, 0f, 0f)).Cone(Vector3.zero, 0.05f, 0.05f, 1.06f, Swatch.Grey, 4)
            .At(new Vector3(0.42f, 0.2f, -0.45f), new Vector3(-41f, 0f, 0f)).Cone(Vector3.zero, 0.05f, 0.05f, 1.06f, Swatch.Grey, 4)
            .Save($"{Folder}/Mower.asset");

        /// <summary>The little mower's enormous relation, as it trundles along: two pictures, with the wheels turned and the bonnet rattling.</summary>
        public static Mesh RideOnMower(int step) => RideOnMower(step == 0 ? "Ride-On Mower" : "Ride-On Mower trundling", step * 22f, step * 0.03f, 0f, true);

        /// <summary>Nose down and lights on. Get out of the way.</summary>
        public static Mesh RideOnMowerRevving() => RideOnMower("Ride-On Mower revving", 10f, 0.05f, -7f, true);
        public static Mesh RideOnMowerMowing() => RideOnMower("Ride-On Mower mowing", 33f, 0f, 5f, true);

        /// <summary>Out of petrol, with its lights off.</summary>
        public static Mesh RideOnMowerAsleep() => RideOnMower("Ride-On Mower asleep", 0f, -0.1f, 9f, false);

        private static Mesh RideOnMower(string name, float wheels, float up, float nose, bool awake)
        {
            var mower = new Sculptor();
            Quaternion tip = Quaternion.Euler(nose, 0f, 0f);
            Vector3 On(float x, float y, float z) => tip * new Vector3(x, y, z) + Vector3.up * up;
            void Part(float x, float y, float z) => mower.At(On(x, y, z), new Vector3(nose, 0f, 0f));

            Part(0f, 0.62f, 0.42f);
            mower.Box(Vector3.zero, new Vector3(0.84f, 0.5f, 0.98f), Swatch.Red).Box(new Vector3(0f, 0.28f, -0.04f), new Vector3(0.7f, 0.1f, 0.86f), Swatch.Red);
            Part(0f, 0.52f, -0.46f);
            mower.Box(Vector3.zero, new Vector3(0.96f, 0.3f, 0.86f), Swatch.Red);
            // The seat, with nobody in it.
            Part(0f, 0.8f, -0.56f);
            mower.Box(Vector3.zero, new Vector3(0.56f, 0.14f, 0.5f), Swatch.Black).Box(new Vector3(0f, 0.3f, -0.24f), new Vector3(0.56f, 0.56f, 0.14f), Swatch.Black);
            mower.At(On(0f, 0.86f, -0.04f), new Vector3(nose - 30f, 0f, 0f)).Cone(Vector3.zero, 0.05f, 0.05f, 0.42f, Swatch.Grey, 5).Cone(new Vector3(0f, 0.42f, 0f), 0.27f, 0.27f, 0.06f, Swatch.Black, 9);
            mower.At(On(0.3f, 0.88f, 0.62f)).Cone(Vector3.zero, 0.06f, 0.08f, 0.4f, Swatch.Grey, 6);
            // The cutting deck sticks out on both sides.
            Part(0f, 0.2f, 0.12f);
            mower.Cone(new Vector3(0f, -0.06f, 0f), 0.86f, 0.74f, 0.2f, Swatch.Gold, 10);
            foreach (float side in new[] { -1f, 1f })
            {
                Wheel(new Vector3(side * 0.62f, 0.46f, -0.6f), 0.46f, 0.3f, side);
                Wheel(new Vector3(side * 0.52f, 0.27f, 0.78f), 0.27f, 0.2f, side);
            }
            mower.At(Vector3.zero).Outline(CrowdOutline);

            Part(0f, 0.7f, 0.92f);
            if (awake) mower.AngryFace(new Vector3(0f, 0f, 0f), 0.82f);
            else foreach (float side in new[] { -1f, 1f }) mower.Box(new Vector3(side * 0.26f, 0f, 0.02f), new Vector3(0.3f, 0.06f, 0.06f), Swatch.Black);
            Part(0f, 0.46f, 0.93f);
            for (int i = 0; i < 5; i++) mower.Box(new Vector3(-0.24f + i * 0.12f, 0f, 0f), new Vector3(0.06f, 0.16f, 0.05f), Swatch.White);
            return mower.Save($"{Folder}/{name}.asset");

            void Wheel(Vector3 hub, float radius, float wide, float side)
            {
                mower.At(hub + new Vector3(-side * wide * 0.5f, 0f, 0f), new Vector3(0f, 0f, -side * 90f)).Cone(Vector3.zero, radius, radius, wide, Swatch.Black, 12);
                for (int i = 0; i < 2; i++) mower.At(hub + new Vector3(side * wide * 0.52f, 0f, 0f), new Vector3(wheels + i * 90f, 0f, 0f)).Box(Vector3.zero, new Vector3(0.05f, radius * 1.3f, radius * 0.32f), Swatch.Gold);
            }
        }

        /// <summary>Stands on its wheels, which touch the ground 0.98 below its middle.</summary>
        public static Mesh WheelieBin() => new Sculptor()
            .Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.95f, 1.4f, 0.95f), Swatch.Leaf)
            .Box(new Vector3(0f, 0.68f, 0.04f), new Vector3(1.1f, 0.16f, 1.12f), Swatch.LeekGreen)
            .Box(new Vector3(0f, 0.6f, -0.62f), new Vector3(0.8f, 0.1f, 0.12f), Swatch.Black)
            .Ball(new Vector3(-0.54f, -0.7f, -0.3f), new Vector3(0.12f, 0.28f, 0.28f), Swatch.Black)
            .Ball(new Vector3(0.54f, -0.7f, -0.3f), new Vector3(0.12f, 0.28f, 0.28f), Swatch.Black)
            .AngryFace(new Vector3(0f, 0.15f, 0.5f), 0.75f)
            .Save($"{Folder}/WheelieBin.asset");

        /// <summary>The bolt touches the ground, and the cloud hangs over it.</summary>
        public static Mesh Thundercloud() => new Sculptor()
            .Ball(new Vector3(0f, 2f, 0f), new Vector3(0.46f, 0.34f, 0.38f), Swatch.Grey)
            .Ball(new Vector3(-0.4f, 1.92f, 0f), new Vector3(0.3f, 0.25f, 0.28f), Swatch.Grey)
            .Ball(new Vector3(0.4f, 1.94f, 0f), new Vector3(0.31f, 0.26f, 0.28f), Swatch.Grey)
            .AngryFace(new Vector3(0f, 1.98f, 0.35f), 0.42f)
            .At(new Vector3(0.16f, 1.45f, 0f), new Vector3(0f, 0f, -22f)).Box(Vector3.zero, new Vector3(0.24f, 0.9f, 0.14f), Swatch.Gold)
            .At(new Vector3(0.05f, 1.02f, 0f), new Vector3(0f, 0f, 68f)).Box(Vector3.zero, new Vector3(0.2f, 0.5f, 0.14f), Swatch.Gold)
            .At(new Vector3(0.2f, 1f, 0f), new Vector3(0f, 0f, 168f)).Cone(Vector3.zero, 0.17f, 0f, 1f, Swatch.Gold, 4)
            .Save($"{Folder}/Thundercloud.asset");

        /// <summary>Three friends round a bucket. Life size, because they are planted and not thrown.</summary>
        public static Mesh FishingClub()
        {
            Sculptor club = new Sculptor()
                .Cone(Vector3.zero, 0.2f, 0.27f, 0.36f, Swatch.Grey, 8)
                .Ball(new Vector3(0f, 0.36f, 0f), new Vector3(0.23f, 0.05f, 0.23f), Swatch.Water);
            for (int i = 0; i < 3; i++)
            {
                float turn = i * 120f;
                Vector3 place = Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, 0f, 0.5f);
                club.At(place, new Vector3(0f, turn, 0f))
                    .Cone(Vector3.zero, 0.3f, 0.22f, 0.42f, i == 0 ? Swatch.Water : i == 1 ? Swatch.Leaf : Swatch.Lilac, 8)
                    .Ball(new Vector3(0f, 0.5f, 0f), 0.19f, Swatch.Cream)
                    .Ball(new Vector3(0f, 0.4f, 0.12f), new Vector3(0.18f, 0.21f, 0.11f), Swatch.White)
                    .Ball(new Vector3(0f, 0.52f, 0.2f), 0.06f, Swatch.Pink, 0)
                    .Ball(new Vector3(-0.08f, 0.59f, 0.16f), 0.035f, Swatch.Black, 0)
                    .Ball(new Vector3(0.08f, 0.59f, 0.16f), 0.035f, Swatch.Black, 0)
                    .Cone(new Vector3(0f, 0.6f, 0f), 0.24f, 0f, 0.55f, i == 0 ? Swatch.Gold : Swatch.Red, 8);
                club.At(place + Quaternion.Euler(0f, turn, 0f) * new Vector3(0.26f, 0.3f, 0.1f), new Vector3(42f, turn, 0f)).Cone(Vector3.zero, 0.03f, 0.015f, 0.95f, Swatch.Wood, 4);
            }
            return club.Save($"{Folder}/FishingClub.asset");
        }

        /// <summary>Radish's mower after somebody put soap in the tank.</summary>
        public static Mesh CleanSweep()
        {
            Sculptor mower = new Sculptor()
                .Box(new Vector3(0f, 0.05f, 0.1f), new Vector3(1.4f, 0.4f, 1.3f), Swatch.Water)
                .Ball(new Vector3(0f, 0.36f, 0f), new Vector3(0.45f, 0.3f, 0.45f), Swatch.Pink)
                .AngryFace(new Vector3(0f, 0.14f, 0.78f), 0.75f)
                .Box(new Vector3(0f, 0.95f, -1.1f), new Vector3(1.1f, 0.11f, 0.11f), Swatch.Black);
            for (int i = 0; i < 9; i++)
            {
                float across = (i - 4) * 0.19f;
                mower.Ball(new Vector3(across, -0.16f + i % 2 * 0.1f, 0.72f - Mathf.Abs(across) * 0.3f), 0.17f + i % 3 * 0.03f, Swatch.White);
            }
            mower.Ball(new Vector3(-0.5f, 0.62f, -0.3f), 0.17f, Swatch.White).Ball(new Vector3(0.45f, 0.8f, -0.45f), 0.13f, Swatch.White).Ball(new Vector3(0.1f, 0.85f, 0.1f), 0.11f, Swatch.White);
            foreach (float side in new[] { -1f, 1f })
                mower.At(new Vector3(side * 0.46f, 0.15f, -0.4f), new Vector3(-41f, 0f, 0f)).Cone(Vector3.zero, 0.05f, 0.05f, 1.06f, Swatch.Grey, 4);
            return mower.Save($"{Folder}/CleanSweep.asset");
        }

        /// <summary>The sort that sits outside a house for a month. It touches the ground 0.6 below its middle.</summary>
        public static Mesh BigSkip()
        {
            Sculptor skip = new Sculptor()
                .Box(new Vector3(0f, -0.2f, 0f), new Vector3(1.1f, 0.6f, 1.3f), Swatch.Gold)
                .Box(new Vector3(0f, 0.18f, 0f), new Vector3(1.4f, 0.3f, 1.7f), Swatch.Gold)
                .Box(new Vector3(0f, 0.36f, 0f), new Vector3(1.55f, 0.1f, 1.85f), Swatch.Black)
                .AngryFace(new Vector3(0f, 0.02f, 0.9f), 0.8f)
                .Ball(new Vector3(-0.3f, 0.45f, 0.3f), 0.34f, Swatch.Pea)
                .Ball(new Vector3(0.32f, 0.46f, -0.1f), 0.38f, Swatch.Mud)
                .Ball(new Vector3(-0.2f, 0.46f, -0.5f), 0.32f, Swatch.Carrot);
            foreach (float side in new[] { -1f, 1f })
                foreach (float end in new[] { -0.4f, 0.4f })
                    skip.Ball(new Vector3(side * 0.58f, -0.4f, end), new Vector3(0.1f, 0.2f, 0.2f), Swatch.Black);
            return skip.At(new Vector3(0.45f, 0.4f, 0.4f), new Vector3(20f, 0f, -25f)).Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.12f, 0.8f, 0.12f), Swatch.Wood)
                .Save($"{Folder}/BigSkip.asset");
        }

        /// <summary>A cloud with an alarm clock's bells. The bolts touch the ground.</summary>
        public static Mesh RudeAwakening()
        {
            Sculptor cloud = new Sculptor()
                .Ball(new Vector3(0f, 2f, 0f), new Vector3(0.6f, 0.42f, 0.46f), Swatch.Lilac)
                .Ball(new Vector3(-0.52f, 1.9f, 0f), new Vector3(0.36f, 0.3f, 0.34f), Swatch.Lilac)
                .Ball(new Vector3(0.52f, 1.92f, 0f), new Vector3(0.37f, 0.31f, 0.34f), Swatch.Lilac)
                .AngryFace(new Vector3(0f, 1.98f, 0.43f), 0.5f)
                .At(new Vector3(-0.32f, 2.36f, 0f), new Vector3(0f, 0f, 28f)).Ball(Vector3.zero, new Vector3(0.24f, 0.17f, 0.24f), Swatch.Red)
                .At(new Vector3(0.32f, 2.36f, 0f), new Vector3(0f, 0f, -28f)).Ball(Vector3.zero, new Vector3(0.24f, 0.17f, 0.24f), Swatch.Red);
            foreach (float side in new[] { -0.3f, 0.3f })
                cloud
                    .At(new Vector3(side + 0.08f, 1.45f, 0f), new Vector3(0f, 0f, -22f)).Box(Vector3.zero, new Vector3(0.2f, 0.85f, 0.14f), Swatch.Gold)
                    .At(new Vector3(side - 0.02f, 1.04f, 0f), new Vector3(0f, 0f, 68f)).Box(Vector3.zero, new Vector3(0.17f, 0.44f, 0.14f), Swatch.Gold)
                    .At(new Vector3(side + 0.12f, 1f, 0f), new Vector3(0f, 0f, 168f)).Cone(Vector3.zero, 0.15f, 0f, 1f, Swatch.Gold, 4);
            return cloud.Save($"{Folder}/RudeAwakening.asset");
        }

        public static Mesh CrumbShape() => new Sculptor().Ball(Vector3.zero, new Vector3(0.16f, 0.2f, 0.16f), Swatch.Gold, 0).Save($"{Folder}/Crumb.asset");

        /// <summary>One scrap of salad. The particle system colours it.</summary>
        public static Mesh SaladBit() => new Sculptor().Ball(Vector3.zero, new Vector3(0.5f, 0.3f, 0.5f), Swatch.White, 0).Save($"{Folder}/SaladBit.asset");

        public static Mesh Gate() => new Sculptor()
            .Box(new Vector3(-1.7f, 1.5f, 0f), new Vector3(0.4f, 3f, 0.4f), Swatch.Wood)
            .Box(new Vector3(1.7f, 1.5f, 0f), new Vector3(0.4f, 3f, 0.4f), Swatch.Wood)
            .Box(new Vector3(0f, 3.1f, 0f), new Vector3(4.4f, 0.4f, 0.5f), Swatch.Wood)
            .Ball(new Vector3(-1.7f, 3.5f, 0f), 0.35f, Swatch.Gold)
            .Ball(new Vector3(1.7f, 3.5f, 0f), 0.35f, Swatch.Gold)
            .AngryFace(new Vector3(0f, 3.5f, 0.1f), 0.9f)
            .Box(new Vector3(-0.85f, 1.2f, 0f), new Vector3(0.35f, 2.2f, 0.12f), Swatch.Cream)
            .Box(new Vector3(-0.3f, 1.2f, 0f), new Vector3(0.35f, 2.4f, 0.12f), Swatch.Cream)
            .Box(new Vector3(0.3f, 1.2f, 0f), new Vector3(0.35f, 2.4f, 0.12f), Swatch.Cream)
            .Box(new Vector3(0.85f, 1.2f, 0f), new Vector3(0.35f, 2.2f, 0.12f), Swatch.Cream)
            .Save($"{Folder}/Gate.asset");

        public static Mesh Dropping() => new Sculptor()
            .Ball(new Vector3(-0.15f, 0.13f, 0.02f), 0.16f, Swatch.Mud, 1)
            .Ball(new Vector3(0.15f, 0.12f, 0.06f), 0.15f, Swatch.Mud, 1)
            .Ball(new Vector3(0.01f, 0.13f, -0.16f), 0.15f, Swatch.Mud, 1)
            .Ball(new Vector3(0f, 0.32f, 0f), 0.14f, Swatch.Mud, 1)
            .Save($"{Folder}/Dropping.asset");

        /// <summary>Where Radish went in: a dark hole with a rim of clods.</summary>
        public static Mesh Hole()
        {
            var hole = new Sculptor().Ball(new Vector3(0f, 0.02f, 0f), new Vector3(0.62f, 0.05f, 0.62f), Swatch.Black);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * Mathf.PI * 2f / 9f;
                hole.Ball(new Vector3(Mathf.Cos(angle) * 0.68f, 0.07f, Mathf.Sin(angle) * 0.68f), new Vector3(0.24f, 0.13f + i % 3 * 0.04f, 0.24f), Swatch.Mud);
            }
            return hole.Save($"{Folder}/Hole.asset");
        }

        /// <summary>The earth that Radish pushes up as she tunnels.</summary>
        public static Mesh Molehill() => new Sculptor()
            .Ball(new Vector3(0f, 0.05f, 0f), new Vector3(0.62f, 0.42f, 0.62f), Swatch.Mud)
            .Ball(new Vector3(0.4f, 0.16f, 0.26f), 0.2f, Swatch.Mud)
            .Ball(new Vector3(-0.4f, 0.2f, 0.18f), 0.17f, Swatch.Wood)
            .Ball(new Vector3(0.1f, 0.42f, -0.1f), 0.17f, Swatch.Mud)
            .Ball(new Vector3(-0.22f, 0.16f, -0.44f), 0.19f, Swatch.Wood)
            .Ball(new Vector3(0.36f, 0.1f, -0.42f), 0.15f, Swatch.Mud)
            .Save($"{Folder}/Molehill.asset");

        /// <summary>Big enough for a flopped rabbit, and full of straw. The wheel is in front, along +Z.</summary>
        public static Mesh Wheelbarrow()
        {
            var barrow = new Sculptor()
                .Box(new Vector3(0f, 0.5f, 0f), new Vector3(0.95f, 0.08f, 1.4f), Swatch.Red)
                .At(new Vector3(0f, 0.7f, 0.8f), new Vector3(24f, 0f, 0f)).Box(Vector3.zero, new Vector3(1.2f, 0.46f, 0.08f), Swatch.Red)
                .At(new Vector3(0f, 0.68f, -0.76f), new Vector3(-24f, 0f, 0f)).Box(Vector3.zero, new Vector3(1.2f, 0.4f, 0.08f), Swatch.Red)
                .At(new Vector3(-0.1f, 0.3f, 1.12f), new Vector3(0f, 0f, -90f)).Cone(Vector3.zero, 0.3f, 0.3f, 0.2f, Swatch.Black, 12)
                .At(Vector3.zero).Box(new Vector3(0f, 0.3f, 1.12f), new Vector3(0.24f, 0.16f, 0.16f), Swatch.Gold);
            foreach (float side in new[] { -1f, 1f })
                barrow.At(new Vector3(side * 0.56f, 0.7f, 0.02f), new Vector3(0f, 0f, side * -18f)).Box(Vector3.zero, new Vector3(0.08f, 0.46f, 1.6f), Swatch.Red)
                    .At(new Vector3(side * 0.34f, 0.45f, -0.2f), new Vector3(7f, 0f, 0f)).Box(Vector3.zero, new Vector3(0.09f, 0.09f, 2.8f), Swatch.Wood)
                    .Box(new Vector3(0f, 0f, -1.4f), new Vector3(0.13f, 0.13f, 0.36f), Swatch.Black)
                    .At(Vector3.zero).Box(new Vector3(side * 0.34f, 0.24f, -0.55f), new Vector3(0.09f, 0.48f, 0.09f), Swatch.Wood);
            return barrow
                .Outline(0.03f)
                .Ball(new Vector3(0f, 0.55f, -0.1f), new Vector3(0.5f, 0.13f, 0.66f), Swatch.Gold)
                .Ball(new Vector3(0.2f, 0.62f, 0.4f), new Vector3(0.24f, 0.1f, 0.2f), Swatch.Gold)
                .Ball(new Vector3(-0.2f, 0.62f, -0.5f), new Vector3(0.24f, 0.12f, 0.2f), Swatch.Gold)
                .Save($"{Folder}/Wheelbarrow.asset");
        }

        public static Mesh Crate() => Box(new Sculptor())
            .Box(new Vector3(0f, 0.95f, 0f), new Vector3(1.5f, 0.2f, 1.1f), Swatch.Gold)
            .Box(new Vector3(0f, 0.6f, 0.56f), new Vector3(0.3f, 0.3f, 0.1f), Swatch.Gold)
            .Save($"{Folder}/Crate.asset");

        public static Mesh OpenCrate() => Box(new Sculptor())
            .At(new Vector3(0f, 0.9f, -0.5f), new Vector3(-70f, 0f, 0f)).Box(new Vector3(0f, 0.05f, 0.5f), new Vector3(1.5f, 0.2f, 1.1f), Swatch.Wood)
            .Save($"{Folder}/OpenCrate.asset");

        private static Sculptor Box(Sculptor crate) => crate
            .Box(new Vector3(0f, 0.45f, 0f), new Vector3(1.4f, 0.9f, 1f), Swatch.Wood)
            .Box(new Vector3(-0.55f, 0.45f, 0f), new Vector3(0.16f, 0.94f, 1.06f), Swatch.Cream)
            .Box(new Vector3(0.55f, 0.45f, 0f), new Vector3(0.16f, 0.94f, 1.06f), Swatch.Cream);

        /// <summary>Stands in for a shrine.</summary>
        public static Mesh Scarecrow() => new Sculptor()
            .Box(new Vector3(0f, 1.2f, 0f), new Vector3(0.18f, 2.4f, 0.18f), Swatch.Wood)
            .Box(new Vector3(0f, 1.75f, 0f), new Vector3(2.4f, 0.16f, 0.16f), Swatch.Wood)
            .Cone(new Vector3(0f, 0.75f, 0f), 0.55f, 0.35f, 1.15f, Swatch.Red, 8)
            .Box(new Vector3(-0.7f, 1.75f, 0f), new Vector3(0.8f, 0.42f, 0.4f), Swatch.Red)
            .Box(new Vector3(0.7f, 1.75f, 0f), new Vector3(0.8f, 0.42f, 0.4f), Swatch.Red)
            .Ball(new Vector3(0f, 2.4f, 0f), 0.42f, Swatch.Cream, 2)
            .Ball(new Vector3(-0.15f, 2.45f, 0.37f), 0.07f, Swatch.Black).Ball(new Vector3(0.15f, 2.45f, 0.37f), 0.07f, Swatch.Black)
            .Cone(new Vector3(0f, 2.65f, 0f), 0.75f, 0.7f, 0.08f, Swatch.Gold, 10)
            .Cone(new Vector3(0f, 2.7f, 0f), 0.42f, 0.2f, 0.5f, Swatch.Gold, 8)
            .Save($"{Folder}/Scarecrow.asset");

        public static Mesh Tuft() => new Sculptor()
            .At(Vector3.zero, new Vector3(18f, 0f, 0f)).Cone(Vector3.zero, 0.09f, 0f, 0.5f, Swatch.Leaf, 3)
            .At(Vector3.zero, new Vector3(-12f, 60f, 14f)).Cone(Vector3.zero, 0.09f, 0f, 0.42f, Swatch.LeekGreen, 3)
            .At(Vector3.zero, new Vector3(10f, 0f, -24f)).Cone(Vector3.zero, 0.09f, 0f, 0.38f, Swatch.Leaf, 3)
            .Save($"{Folder}/Tuft.asset");

        public static Mesh Daisy() => Flower("Daisy", Swatch.White);
        public static Mesh PinkFlower() => Flower("PinkFlower", Swatch.Pink);
        public static Mesh LilacFlower() => Flower("LilacFlower", Swatch.Lilac);

        private static Mesh Flower(string name, Swatch petals) => new Sculptor()
            .Cone(Vector3.zero, 0.03f, 0.03f, 0.3f, Swatch.Leaf, 3)
            .Ball(new Vector3(0f, 0.31f, 0f), new Vector3(0.2f, 0.04f, 0.2f), petals)
            .Ball(new Vector3(0f, 0.34f, 0f), new Vector3(0.07f, 0.05f, 0.07f), Swatch.Gold, 0)
            .Save($"{Folder}/{name}.asset");

        public static Mesh Tree() => Tree("Tree", Swatch.LeekGreen, Swatch.Pea);
        public static Mesh BlossomTree() => Tree("BlossomTree", Swatch.Blossom, Swatch.White);

        /// <summary>A round fruit tree, about 5 metres tall. Only ever seen from a way off.</summary>
        private static Mesh Tree(string name, Swatch leaves, Swatch top) => new Sculptor()
            .Cone(new Vector3(0f, -0.4f, 0f), 0.32f, 0.2f, 2.2f, Swatch.Mud, 5)
            .Ball(new Vector3(0f, 2.8f, 0f), new Vector3(1.7f, 1.4f, 1.7f), leaves)
            .Ball(new Vector3(0.7f, 3.7f, 0.3f), new Vector3(1.1f, 1f, 1.1f), leaves)
            .Ball(new Vector3(-0.5f, 4f, -0.2f), new Vector3(1.1f, 0.9f, 1.1f), top)
            .Save($"{Folder}/{name}.asset");

        public static Mesh FencePanel()
        {
            var fence = new Sculptor()
                .Box(new Vector3(0f, 0.6f, 0f), new Vector3(3f, 0.14f, 0.08f), Swatch.Wood)
                .Box(new Vector3(0f, 1.3f, 0f), new Vector3(3f, 0.14f, 0.08f), Swatch.Wood);
            for (int i = 0; i < 5; i++) fence.Box(new Vector3(-1.2f + i * 0.6f, 0.9f, 0.06f), new Vector3(0.36f, i % 2 == 0 ? 1.9f : 1.75f, 0.08f), Swatch.Cream);
            return fence.Save($"{Folder}/FencePanel.asset");
        }

        public static Mesh Straw() => new Sculptor()
            .At(Vector3.zero, new Vector3(28f, 0f, 0f)).Cone(Vector3.zero, 0.05f, 0.04f, 0.5f, Swatch.Cream, 3)
            .At(Vector3.zero, new Vector3(-20f, 60f, 24f)).Cone(Vector3.zero, 0.05f, 0.04f, 0.42f, Swatch.Wood, 3)
            .At(Vector3.zero, new Vector3(14f, 0f, -42f)).Cone(Vector3.zero, 0.05f, 0.04f, 0.4f, Swatch.Cream, 3)
            .Save($"{Folder}/Straw.asset");

        /// <summary>The bottom half of a boiled egg, finished.</summary>
        public static Mesh EggShell() => new Sculptor()
            .At(Vector3.zero, new Vector3(16f, 0f, 9f)).Cone(Vector3.zero, 0.1f, 0.24f, 0.2f, Swatch.Water, 7)
            .Cone(new Vector3(0f, 0.19f, 0f), 0.2f, 0.17f, 0.02f, Swatch.Cream, 7)
            .Save($"{Folder}/EggShell.asset");

        public static Mesh Mushroom() => new Sculptor()
            .Cone(Vector3.zero, 0.07f, 0.05f, 0.24f, Swatch.Cream, 5)
            .Cone(new Vector3(0f, 0.2f, 0f), 0.21f, 0.05f, 0.16f, Swatch.Lilac, 7)
            .Save($"{Folder}/Mushroom.asset");

        public static Mesh AppleCore() => new Sculptor()
            .At(new Vector3(0f, 0.1f, 0f), new Vector3(70f, 0f, 0f))
            .Cone(new Vector3(0f, -0.2f, 0f), 0.15f, 0.06f, 0.14f, Swatch.Pea, 6)
            .Cone(new Vector3(0f, -0.08f, 0f), 0.055f, 0.055f, 0.2f, Swatch.Cream, 6)
            .Cone(new Vector3(0f, 0.1f, 0f), 0.06f, 0.16f, 0.14f, Swatch.Pea, 6)
            .Cone(new Vector3(0f, 0.22f, 0f), 0.02f, 0.02f, 0.12f, Swatch.Mud, 3)
            .Save($"{Folder}/AppleCore.asset");

        /// <summary>A garden fork left standing in the heap. To a rabbit it is as tall as a tree.</summary>
        public static Mesh GiantFork()
        {
            Sculptor fork = Handle(Swatch.Red).Box(new Vector3(0f, 0.75f, 0f), new Vector3(1.7f, 0.22f, 0.18f), Swatch.Grey);
            for (int i = 0; i < 4; i++) fork.Box(new Vector3(-0.72f + i * 0.48f, 0.1f, 0f), new Vector3(0.15f, 1.2f, 0.14f), Swatch.Grey);
            return fork.Save($"{Folder}/GiantFork.asset");
        }

        public static Mesh GiantSpade() => Handle(Swatch.Water)
            .Box(new Vector3(0f, 0.35f, 0f), new Vector3(1.5f, 1.7f, 0.16f), Swatch.Grey)
            .Save($"{Folder}/GiantSpade.asset");

        private static Sculptor Handle(Swatch grip) => new Sculptor()
            .Cone(new Vector3(0f, 0.8f, 0f), 0.17f, 0.14f, 3.7f, Swatch.Wood, 6)
            .Box(new Vector3(-0.4f, 4.8f, 0f), new Vector3(0.18f, 0.8f, 0.2f), Swatch.Wood)
            .Box(new Vector3(0.4f, 4.8f, 0f), new Vector3(0.18f, 0.8f, 0.2f), Swatch.Wood)
            .Box(new Vector3(0f, 4.42f, 0f), new Vector3(0.98f, 0.18f, 0.22f), Swatch.Wood)
            .Box(new Vector3(0f, 5.24f, 0f), new Vector3(1.1f, 0.26f, 0.26f), grip);

        /// <summary>The slatted side of the bin.</summary>
        public static Mesh BinSlats() => new Sculptor()
            .Box(new Vector3(0f, 0.45f, 0f), new Vector3(3f, 0.52f, 0.1f), Swatch.Wood)
            .Box(new Vector3(0f, 1.2f, 0f), new Vector3(3f, 0.52f, 0.1f), Swatch.Cream)
            .Box(new Vector3(0f, 1.95f, 0f), new Vector3(3f, 0.52f, 0.1f), Swatch.Wood)
            .Box(new Vector3(0f, 1.1f, 0.12f), new Vector3(0.3f, 2.5f, 0.14f), Swatch.Mud)
            .Save($"{Folder}/BinSlats.asset");

        /// <summary>Two leaves in a pot that is much too big for them.</summary>
        public static Mesh SeedlingPot() => Pot(new Sculptor(), 0.24f)
            .Cone(new Vector3(0f, 0.2f, 0f), 0.025f, 0.02f, 0.2f, Swatch.Leaf, 3)
            .Ball(new Vector3(-0.09f, 0.42f, 0f), new Vector3(0.1f, 0.03f, 0.06f), Swatch.Pea, 0)
            .Ball(new Vector3(0.09f, 0.4f, 0.02f), new Vector3(0.1f, 0.03f, 0.06f), Swatch.Pea, 0)
            .Save($"{Folder}/SeedlingPot.asset");

        /// <summary>The white sort that says what is meant to be growing there.</summary>
        public static Mesh PlantLabel() => new Sculptor()
            .At(Vector3.zero, new Vector3(-10f, 0f, 7f))
            .Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.05f, 0.5f, 0.03f), Swatch.White)
            .Box(new Vector3(0f, 0.46f, 0f), new Vector3(0.34f, 0.2f, 0.03f), Swatch.White)
            .Box(new Vector3(0f, 0.49f, 0.02f), new Vector3(0.24f, 0.03f, 0.01f), Swatch.Mud)
            .Box(new Vector3(-0.03f, 0.43f, 0.02f), new Vector3(0.18f, 0.03f, 0.01f), Swatch.Mud)
            .Save($"{Folder}/PlantLabel.asset");

        public static Mesh Snail() => new Sculptor()
            .Ball(new Vector3(0f, 0.05f, 0.03f), new Vector3(0.09f, 0.06f, 0.26f), Swatch.Cream, 1)
            .Ball(new Vector3(0f, 0.17f, -0.03f), new Vector3(0.09f, 0.16f, 0.16f), Swatch.Lilac, 1)
            .Cone(new Vector3(-0.04f, 0.08f, 0.24f), 0.012f, 0.02f, 0.14f, Swatch.Cream, 3)
            .Cone(new Vector3(0.04f, 0.08f, 0.24f), 0.012f, 0.02f, 0.14f, Swatch.Cream, 3)
            .Save($"{Folder}/Snail.asset");

        public static Mesh Fern() => new Sculptor()
            .At(Vector3.zero, new Vector3(38f, 0f, 0f)).Cone(Vector3.zero, 0.1f, 0f, 0.46f, Swatch.LeekGreen, 3)
            .At(Vector3.zero, new Vector3(34f, 120f, 0f)).Cone(Vector3.zero, 0.1f, 0f, 0.42f, Swatch.Leaf, 3)
            .At(Vector3.zero, new Vector3(42f, 240f, 0f)).Cone(Vector3.zero, 0.1f, 0f, 0.44f, Swatch.LeekGreen, 3)
            .Save($"{Folder}/Fern.asset");

        /// <summary>A flowerpot as tall as a tree, with something spiky in it.</summary>
        public static Mesh GiantPot()
        {
            Sculptor pot = Pot(new Sculptor(), 1.5f);
            for (int i = 0; i < 6; i++) pot.At(new Vector3(0f, 1.7f, 0f), new Vector3(24f + i % 2 * 16f, i * 60f, 0f)).Cone(Vector3.zero, 0.34f, 0f, 2.9f - i % 2 * 0.7f, i % 2 == 0 ? Swatch.LeekGreen : Swatch.Pea, 4);
            return pot.Save($"{Folder}/GiantPot.asset");
        }

        public static Mesh GiantWateringCan() => new Sculptor()
            .Cone(new Vector3(0f, -0.1f, 0f), 1.25f, 1.1f, 2.3f, Swatch.Water, 9)
            .Cone(new Vector3(0f, 2.2f, 0f), 1.16f, 1.16f, 0.16f, Swatch.White, 9)
            .At(new Vector3(0f, 0.6f, 1f), new Vector3(46f, 0f, 0f)).Cone(Vector3.zero, 0.3f, 0.2f, 2.4f, Swatch.Water, 6).Cone(new Vector3(0f, 2.3f, 0f), 0.22f, 0.6f, 0.36f, Swatch.White, 8)
            .At(Vector3.zero).Box(new Vector3(0f, 1.9f, -1.6f), new Vector3(0.24f, 0.24f, 1.2f), Swatch.White)
            .Box(new Vector3(0f, 1.2f, -2.1f), new Vector3(0.24f, 1.6f, 0.24f), Swatch.White)
            .Box(new Vector3(0f, 0.5f, -1.6f), new Vector3(0.24f, 0.24f, 1.2f), Swatch.White)
            .Save($"{Folder}/GiantWateringCan.asset");

        private static Sculptor Pot(Sculptor into, float size) => into
            .Cone(Vector3.zero, size * 0.62f, size * 0.86f, size * 0.95f, Swatch.Terracotta, 9)
            .Cone(new Vector3(0f, size * 0.85f, 0f), size, size, size * 0.26f, Swatch.Terracotta, 9);

        /// <summary>The side of the greenhouse. The glass is so clean that nobody can see it.</summary>
        public static Mesh GlassFrame()
        {
            var frame = new Sculptor()
                .Box(new Vector3(0f, 0.5f, 0f), new Vector3(3f, 1.3f, 0.3f), Swatch.Terracotta)
                .Box(new Vector3(0f, 1.2f, 0f), new Vector3(3f, 0.14f, 0.42f), Swatch.White)
                .Box(new Vector3(0f, 3.1f, 0f), new Vector3(3f, 0.1f, 0.12f), Swatch.White)
                .Box(new Vector3(0f, 5f, 0f), new Vector3(3f, 0.18f, 0.2f), Swatch.White);
            for (int i = 0; i < 3; i++) frame.Box(new Vector3(-1.4f + i, 3.1f, 0f), new Vector3(i == 0 ? 0.2f : 0.09f, 3.8f, i == 0 ? 0.2f : 0.1f), Swatch.White);
            return frame.Save($"{Folder}/GlassFrame.asset");
        }

        private static Mesh AlarmClock() => new Sculptor()
            .At(new Vector3(0f, 0f, -0.2f), new Vector3(90f, 0f, 0f)).Cone(Vector3.zero, 0.8f, 0.8f, 0.4f, Swatch.Red, 16)
            .At(new Vector3(0f, 0f, 0.15f), new Vector3(90f, 0f, 0f)).Cone(Vector3.zero, 0.66f, 0.66f, 0.1f, Swatch.White, 16)
            .At(Vector3.zero)
            .Box(new Vector3(0f, 0.22f, 0.28f), new Vector3(0.09f, 0.45f, 0.06f), Swatch.Black)
            .Box(new Vector3(0.17f, 0f, 0.28f), new Vector3(0.36f, 0.09f, 0.06f), Swatch.Black)
            .Ball(new Vector3(-0.5f, 0.85f, 0f), 0.3f, Swatch.Gold).Ball(new Vector3(0.5f, 0.85f, 0f), 0.3f, Swatch.Gold)
            .Save($"{Folder}/IconAlarmClock.asset");

        private static Mesh SpringBoots()
        {
            var boots = new Sculptor()
                .Ball(new Vector3(0f, 0.15f, 0.3f), new Vector3(0.4f, 0.32f, 0.65f), Swatch.Red)
                .Cone(new Vector3(0f, 0.15f, -0.05f), 0.36f, 0.4f, 0.75f, Swatch.Red, 9)
                .Cone(new Vector3(0f, 0.85f, -0.05f), 0.46f, 0.46f, 0.18f, Swatch.White, 9);
            for (int i = 0; i < 4; i++) boots.Cone(new Vector3(0f, -0.95f + i * 0.23f, 0.15f), i % 2 == 0 ? 0.42f : 0.28f, i % 2 == 0 ? 0.28f : 0.42f, 0.2f, Swatch.Grey, 9);
            return boots.Save($"{Folder}/IconSpringBoots.asset");
        }

        private static Mesh SecondBreakfast() => new Sculptor()
            .Cone(new Vector3(0f, -0.45f, 0f), 0.35f, 0.95f, 0.45f, Swatch.Water, 14)
            .Ball(new Vector3(0f, 0f, 0f), new Vector3(0.85f, 0.2f, 0.85f), Swatch.Cream, 2)
            .Ball(new Vector3(-0.25f, 0.22f, 0.2f), 0.2f, Swatch.Red).Ball(new Vector3(0.3f, 0.2f, 0.05f), 0.2f, Swatch.Red)
            .Ball(new Vector3(0f, 0.22f, -0.3f), 0.18f, Swatch.Gold)
            .Save($"{Folder}/IconSecondBreakfast.asset");

        private static Mesh Bunch()
        {
            var bunch = new Sculptor();
            for (int i = 0; i < 5; i++)
            {
                float turn = (i - 2) * 24f;
                bunch.At(new Vector3(0f, 0.35f, i % 2 * 0.12f), new Vector3(0f, 0f, 180f + turn)).Cone(Vector3.zero, 0.24f, 0f, 1.2f, Swatch.Carrot, 7);
                bunch.At(new Vector3(0f, 0.3f, 0f), new Vector3(0f, 0f, turn * 0.8f)).Cone(Vector3.zero, 0.1f, 0f, 0.65f, i % 2 == 0 ? Swatch.Leaf : Swatch.Pea, 4);
            }
            return bunch.At(Vector3.zero).Ball(new Vector3(0f, 0.32f, 0.05f), new Vector3(0.36f, 0.1f, 0.24f), Swatch.Red).Save($"{Folder}/IconBunch.asset");
        }

        private static Mesh DandelionClock()
        {
            Sculptor clock = new Sculptor().Cone(new Vector3(0f, -1f, 0f), 0.06f, 0.05f, 1f, Swatch.Pea, 5).Ball(new Vector3(0f, 0.25f, 0f), 0.62f, Swatch.White, 2);
            for (int i = 0; i < 12; i++)
                clock.At(new Vector3(0f, 0.25f, 0f), new Vector3(0f, 0f, i * 30f)).Cone(Vector3.up * 0.55f, 0.03f, 0.13f, 0.24f, Swatch.White, 4);
            return clock
                .At(new Vector3(0f, 0.25f, 0.64f), new Vector3(0f, 0f, 0f)).Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.08f, 0.42f, 0.05f), Swatch.Black)
                .At(new Vector3(0f, 0.25f, 0.64f), new Vector3(0f, 0f, 100f)).Box(new Vector3(0f, 0.14f, 0f), new Vector3(0.08f, 0.3f, 0.05f), Swatch.Black)
                .Save($"{Folder}/IconDandelionClock.asset");
        }

        private static Mesh SlipperySoap() => new Sculptor()
            .Ball(Vector3.zero, new Vector3(0.95f, 0.3f, 0.6f), Swatch.Pink, 2)
            .Ball(new Vector3(0f, 0.2f, 0f), new Vector3(0.55f, 0.16f, 0.32f), Swatch.White, 2)
            .Ball(new Vector3(-0.7f, 0.45f, 0.1f), 0.24f, Swatch.Water).Ball(new Vector3(-0.35f, 0.72f, 0f), 0.16f, Swatch.White)
            .Ball(new Vector3(0.65f, 0.5f, 0f), 0.19f, Swatch.White).Ball(new Vector3(0.9f, 0.75f, 0.1f), 0.13f, Swatch.Water)
            .Save($"{Folder}/IconSlipperySoap.asset");

        private static Mesh AngryCompost() => new Sculptor()
            .Ball(new Vector3(0f, -0.35f, 0f), new Vector3(1f, 0.4f, 0.7f), Swatch.Mud, 2)
            .Ball(new Vector3(0f, 0.05f, 0f), new Vector3(0.68f, 0.45f, 0.5f), Swatch.Mud, 2)
            .Ball(new Vector3(-0.75f, -0.15f, 0.35f), 0.16f, Swatch.Leaf, 0).Ball(new Vector3(0.7f, -0.1f, 0.3f), 0.15f, Swatch.Carrot, 0)
            .Ball(new Vector3(0.2f, 0.5f, 0.1f), 0.13f, Swatch.Red, 0)
            .AngryFace(new Vector3(0f, 0.08f, 0.5f), 0.62f)
            .At(new Vector3(-0.15f, 0.4f, 0f), new Vector3(0f, 0f, 18f)).Cone(Vector3.zero, 0.12f, 0f, 0.55f, Swatch.Pea, 4)
            .Save($"{Folder}/IconAngryCompost.asset");

        private static Mesh GiantSeeds() => new Sculptor()
            .At(Vector3.zero, new Vector3(0f, 0f, 20f))
            .Ball(new Vector3(0f, 0f, 0f), new Vector3(0.52f, 0.95f, 0.3f), Swatch.Cream, 2)
            .Ball(new Vector3(0f, 0f, 0.13f), new Vector3(0.1f, 0.82f, 0.22f), Swatch.Black, 2)
            .Ball(new Vector3(-0.27f, 0f, 0.08f), new Vector3(0.08f, 0.66f, 0.21f), Swatch.Black, 2)
            .Ball(new Vector3(0.27f, 0f, 0.08f), new Vector3(0.08f, 0.66f, 0.21f), Swatch.Black, 2)
            .Save($"{Folder}/IconGiantSeeds.asset");

        /// <summary>Two carrots where there should be one.</summary>
        private static Mesh ExtraHelping() => new Sculptor()
            .Cone(new Vector3(0f, -0.75f, 0f), 0.6f, 0.95f, 0.3f, Swatch.White, 14)
            .At(new Vector3(-0.3f, 0.6f, 0f), new Vector3(180f, 0f, 14f)).Cone(Vector3.zero, 0.27f, 0f, 1.2f, Swatch.Carrot, 7)
            .At(new Vector3(0.3f, 0.6f, 0f), new Vector3(180f, 0f, -14f)).Cone(Vector3.zero, 0.27f, 0f, 1.2f, Swatch.Carrot, 7)
            .At(new Vector3(-0.33f, 0.55f, 0f), new Vector3(0f, 0f, 14f)).Cone(Vector3.zero, 0.12f, 0f, 0.5f, Swatch.Leaf, 4)
            .At(new Vector3(0.33f, 0.55f, 0f), new Vector3(0f, 0f, -14f)).Cone(Vector3.zero, 0.12f, 0f, 0.5f, Swatch.Leaf, 4)
            .Save($"{Folder}/IconExtraHelping.asset");

        private static Mesh SnoozeButton() => new Sculptor()
            .Cone(new Vector3(0f, -0.4f, 0f), 0.95f, 0.8f, 0.4f, Swatch.Grey, 14)
            .Cone(Vector3.zero, 0.6f, 0.6f, 0.14f, Swatch.Black, 14)
            .Ball(new Vector3(0f, 0.12f, 0f), new Vector3(0.56f, 0.4f, 0.56f), Swatch.Red, 2)
            .Save($"{Folder}/IconSnoozeButton.asset");

        /// <summary>The sole of a long rabbit's foot, toes up.</summary>
        private static Mesh LuckyFoot()
        {
            Sculptor foot = new Sculptor()
                .Ball(new Vector3(0f, -0.2f, 0f), new Vector3(0.5f, 0.85f, 0.35f), Swatch.White, 2)
                .Ball(new Vector3(0f, -0.35f, 0.3f), new Vector3(0.27f, 0.42f, 0.1f), Swatch.Pink, 2);
            for (int toe = -1; toe <= 1; toe++)
            {
                float up = toe == 0 ? 0.72f : 0.55f;
                foot.Ball(new Vector3(toe * 0.36f, up, 0f), new Vector3(0.23f, 0.34f, 0.28f), Swatch.White, 2)
                    .Ball(new Vector3(toe * 0.36f, up + 0.04f, 0.25f), new Vector3(0.11f, 0.16f, 0.07f), Swatch.Pink);
            }
            return foot.Save($"{Folder}/IconLuckyFoot.asset");
        }

        private static Mesh BigEars() => new Sculptor()
            .Ball(new Vector3(0f, -0.75f, 0f), new Vector3(0.6f, 0.45f, 0.5f), Swatch.White, 2)
            .At(new Vector3(-0.25f, -0.5f, 0f), new Vector3(0f, 0f, 14f))
            .Ball(new Vector3(0f, 0.75f, 0f), new Vector3(0.28f, 0.85f, 0.16f), Swatch.White, 2).Ball(new Vector3(0f, 0.75f, 0.1f), new Vector3(0.16f, 0.66f, 0.1f), Swatch.Pink, 2)
            .At(new Vector3(0.25f, -0.5f, 0f), new Vector3(0f, 0f, -14f))
            .Ball(new Vector3(0f, 0.75f, 0f), new Vector3(0.28f, 0.85f, 0.16f), Swatch.White, 2).Ball(new Vector3(0f, 0.75f, 0.1f), new Vector3(0.16f, 0.66f, 0.1f), Swatch.Pink, 2)
            .Save($"{Folder}/IconBigEars.asset");

        // Hats stand on the origin, and look along +Z.

        /// <summary>Upside down, with somebody's daisy still in it.</summary>
        public static Mesh FlowerpotHat()
        {
            var pot = new Sculptor()
                .Cone(Vector3.zero, 0.34f, 0.34f, 0.11f, Swatch.Terracotta, 10)
                .Cone(new Vector3(0f, 0.11f, 0f), 0.29f, 0.21f, 0.28f, Swatch.Terracotta, 10)
                .At(new Vector3(0.03f, 0.38f, 0f), new Vector3(0f, 0f, -12f)).Cone(Vector3.zero, 0.025f, 0.02f, 0.26f, Swatch.Leaf, 4);
            for (int i = 0; i < 6; i++) pot.At(new Vector3(0.09f, 0.66f, 0f), new Vector3(20f, 0f, i * 60f)).Ball(new Vector3(0f, 0.09f, 0f), new Vector3(0.045f, 0.08f, 0.025f), Swatch.White);
            return pot.At(new Vector3(0.09f, 0.66f, 0f)).Ball(new Vector3(0f, 0f, 0.02f), 0.055f, Swatch.Gold).At(Vector3.zero).Outline(HatOutline).Save($"{Folder}/HatFlowerpot.asset");
        }

        public static Mesh PooHat() => new Sculptor()
            .Ball(new Vector3(0f, 0.08f, 0f), new Vector3(0.33f, 0.14f, 0.31f), Swatch.Mud, 2)
            .Ball(new Vector3(0.02f, 0.25f, 0f), new Vector3(0.25f, 0.12f, 0.23f), Swatch.Mud, 2)
            .Ball(new Vector3(-0.01f, 0.39f, 0f), new Vector3(0.16f, 0.1f, 0.15f), Swatch.Mud, 2)
            .At(new Vector3(-0.01f, 0.44f, 0f), new Vector3(0f, 0f, -18f)).Cone(Vector3.zero, 0.09f, 0f, 0.17f, Swatch.Mud, 7)
            .At(Vector3.zero).Outline(HatOutline).Save($"{Folder}/HatPoo.asset");

        /// <summary>The mole is at home, and has noticed.</summary>
        public static Mesh MolehillHat() => new Sculptor()
            .Ball(new Vector3(0f, 0.04f, 0f), new Vector3(0.38f, 0.2f, 0.36f), Swatch.Mud)
            .Ball(new Vector3(0.05f, 0.16f, -0.05f), new Vector3(0.25f, 0.17f, 0.24f), Swatch.Mud)
            .Ball(new Vector3(-0.27f, 0.05f, 0.14f), 0.1f, Swatch.Mud).Ball(new Vector3(0.28f, 0.04f, 0.12f), 0.09f, Swatch.Mud)
            .Ball(new Vector3(0f, 0.36f, 0.06f), new Vector3(0.13f, 0.14f, 0.14f), Swatch.Black, 2)
            .Ball(new Vector3(-0.13f, 0.27f, 0.15f), new Vector3(0.06f, 0.04f, 0.07f), Swatch.Pink).Ball(new Vector3(0.13f, 0.27f, 0.15f), new Vector3(0.06f, 0.04f, 0.07f), Swatch.Pink)
            .Outline(HatOutline)
            .Ball(new Vector3(0f, 0.36f, 0.21f), 0.05f, Swatch.Pink)
            .Ball(new Vector3(-0.055f, 0.42f, 0.17f), 0.022f, Swatch.White, 0).Ball(new Vector3(0.055f, 0.42f, 0.17f), 0.022f, Swatch.White, 0)
            .Save($"{Folder}/HatMolehill.asset");

        /// <summary>A round of the prize marrow, worn like a beret.</summary>
        public static Mesh MarrowHat()
        {
            Vector3 place = new Vector3(0.03f, 0.05f, -0.03f), tilt = new Vector3(-10f, 0f, -22f);
            var slice = new Sculptor().At(place, tilt).Cone(Vector3.zero, 0.4f, 0.44f, 0.13f, Swatch.Marrow, 14);
            // The outline stands everything upright again.
            slice.Outline(HatOutline).At(place, tilt).Cone(new Vector3(0f, 0.13f, 0f), 0.37f, 0.36f, 0.015f, Swatch.LeekWhite, 14);
            for (int i = 0; i < 7; i++) slice.Ball(Quaternion.Euler(0f, i * 360f / 7f, 0f) * new Vector3(0f, 0.15f, 0.2f), new Vector3(0.03f, 0.012f, 0.055f), Swatch.Cream);
            return slice.Save($"{Folder}/HatMarrow.asset");
        }

        public static Mesh SaucepanHat() => new Sculptor()
            .Cone(Vector3.zero, 0.36f, 0.36f, 0.05f, Swatch.Grey, 14)
            .Cone(new Vector3(0f, 0.05f, 0f), 0.32f, 0.3f, 0.26f, Swatch.Grey, 14)
            .Box(new Vector3(0.52f, 0.12f, 0f), new Vector3(0.44f, 0.05f, 0.09f), Swatch.Black)
            .Outline(HatOutline).Save($"{Folder}/HatSaucepan.asset");

        public static Mesh PartyHat() => new Sculptor()
            .Cone(Vector3.zero, 0.28f, 0.187f, 0.2f, Swatch.Radish, 10)
            .Cone(new Vector3(0f, 0.2f, 0f), 0.187f, 0.093f, 0.2f, Swatch.Gold, 10)
            .Cone(new Vector3(0f, 0.4f, 0f), 0.093f, 0f, 0.2f, Swatch.Water, 10)
            .Ball(new Vector3(0f, 0.6f, 0f), 0.09f, Swatch.White)
            .Outline(HatOutline).Save($"{Folder}/HatParty.asset");

        /// <summary>Draws every mesh again.</summary>
        public static void DrawMeshes()
        {
            foreach (Type artist in new[] { typeof(GardenArt), typeof(AnimalArt) })
                foreach (MethodInfo method in artist.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                    if (method.ReturnType == typeof(Mesh) && method.GetParameters().Length == 0) method.Invoke(null, null);
        }

        public static Texture2D Icon(string name, Material material)
        {
            (Mesh mesh, Vector3 turn) = name switch
            {
                "Carrot Boomerang" => (Carrot(), new Vector3(-35f, 125f, 0f)),
                "Watering Can" => (Splash(), new Vector3(20f, 20f, 0f)),
                "Muddy Paws" => (PawPrint(), new Vector3(-75f, 0f, 0f)),
                "Acorn Sling" => (Acorn(), new Vector3(-20f, 0f, 25f)),
                "Dandelion Puff" => (DandelionSeed(), new Vector3(-20f, 10f, 20f)),
                "Bee Escort" => (Bee(), new Vector3(-15f, 215f, 0f)),
                "Garden Gnome" => (Gnome(), new Vector3(0f, 205f, 0f)),
                "Runaway Mower" => (Mower(), new Vector3(-18f, 218f, 0f)),
                "Wheelie Bin" => (WheelieBin(), new Vector3(-10f, 210f, 0f)),
                "Grumpy Cloud" => (Thundercloud(), new Vector3(0f, 195f, 0f)),
                "The Whole Bunch" => (Bunch(), new Vector3(0f, 180f, 0f)),
                "Soup of the Day" => (Soup(), new Vector3(-40f, 20f, 0f)),
                "Muddy Puddles" => (Puddle(), new Vector3(-55f, 0f, 0f)),
                "Lucky Conker" => (Conker(), new Vector3(-15f, 0f, 20f)),
                "Dandelion Clock" => (DandelionClock(), new Vector3(0f, 180f, 0f)),
                "Angry Hive" => (Hive(), new Vector3(0f, 200f, 0f)),
                "The Fishing Club" => (FishingClub(), new Vector3(-12f, 180f, 0f)),
                "Clean Sweep" => (CleanSweep(), new Vector3(-18f, 215f, 0f)),
                "The Big Skip" => (BigSkip(), new Vector3(-14f, 212f, 0f)),
                "Rude Awakening" => (RudeAwakening(), new Vector3(0f, 188f, 0f)),
                "Lucky Foot" => (LuckyFoot(), new Vector3(0f, 200f, 0f)),
                "Big Ears" => (BigEars(), new Vector3(0f, 180f, 0f)),
                "Alarm Clock" => (AlarmClock(), new Vector3(0f, 200f, 0f)),
                "Spring Boots" => (SpringBoots(), new Vector3(5f, 115f, 0f)),
                "Second Breakfast" => (SecondBreakfast(), new Vector3(-38f, 0f, 0f)),
                "Slippery Soap" => (SlipperySoap(), new Vector3(-25f, 180f, 0f)),
                "Angry Compost" => (AngryCompost(), new Vector3(-10f, 180f, 0f)),
                "Giant Seeds" => (GiantSeeds(), new Vector3(0f, 195f, 0f)),
                "Extra Helping" => (ExtraHelping(), new Vector3(15f, 180f, 0f)),
                "Snooze Button" => (SnoozeButton(), new Vector3(30f, 180f, 0f)),
                "Flowerpot" => (FlowerpotHat(), new Vector3(-12f, 180f, 0f)),
                "The Poo Hat" => (PooHat(), new Vector3(-10f, 180f, 0f)),
                "Molehill" => (MolehillHat(), new Vector3(-12f, 195f, 0f)),
                "Slice of Marrow" => (MarrowHat(), new Vector3(40f, 180f, 0f)),
                "Saucepan" => (SaucepanHat(), new Vector3(-14f, 200f, 0f)),
                "Party Hat" => (PartyHat(), new Vector3(-8f, 180f, 0f)),
                _ => throw new ArgumentException($"No icon is drawn for {name}")
            };
            return Photograph(name, mesh, material, turn);
        }

        /// <summary>Takes a picture of a mesh against nothing.</summary>
        private static Texture2D Photograph(string name, Mesh mesh, Material material, Vector3 turn)
        {
            var model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            model.GetComponent<MeshRenderer>().sharedMaterial = material;
            model.transform.rotation = Quaternion.Euler(turn);
            return Photograph(name, model, model.GetComponent<MeshRenderer>().bounds);
        }

        /// <summary>Takes a picture of a bunny's head and shoulders, ears and all.</summary>
        public static Texture2D Portrait(string name, BunnyBody body)
        {
            BunnyBody bunny = Object.Instantiate(body, Vector3.zero, Quaternion.Euler(0f, 200f, 0f));
            var bounds = new Bounds(bunny.Hat.transform.position, Vector3.zero);
            foreach (MeshRenderer part in bunny.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(part.bounds);
            foreach (SkinnedMeshRenderer part in bunny.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // Its own bounds leave room for every pose, which would make the picture small.
                var shape = new Mesh();
                part.BakeMesh(shape, true);
                foreach (Vector3 point in shape.vertices) bounds.Encapsulate(part.transform.TransformPoint(point));
                Object.DestroyImmediate(shape);
            }
            bounds.SetMinMax(new Vector3(bounds.min.x, bunny.Hat.transform.position.y - 0.7f, bounds.min.z), bounds.max);
            return Photograph(name, bunny.gameObject, bounds, true);
        }

        /// <param name="shrinks">Drawn much smaller than it is, so it needs smaller copies to stay smooth.</param>
        private static Texture2D Photograph(string name, GameObject model, Bounds bounds, bool shrinks = false)
        {
            const int size = 256;
            const int studioLayer = 31;
            foreach (Transform part in model.GetComponentsInChildren<Transform>()) part.gameObject.layer = studioLayer;
            // A scene with a sun in it does without.
            Light lamp = Object.FindAnyObjectByType<Light>() == null ? new GameObject("Studio lamp").AddComponent<Light>() : null;
            if (lamp != null) (lamp.type, lamp.transform.rotation) = (LightType.Directional, Quaternion.Euler(50f, 30f, 0f));

            var camera = new GameObject("Studio camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << studioLayer;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.08f;
            camera.transform.position = bounds.center + Vector3.back * 10f;

            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            // The first bunny whose coat glows comes out black when one that does not was drawn before. The second try is right.
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            picture.Apply();
            RenderTexture.active = null;

            string path = $"{Folder}/Icon {name}.png";
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(camera.gameObject);
            if (lamp != null) Object.DestroyImmediate(lamp.gameObject);
            Object.DestroyImmediate(model);
            Object.DestroyImmediate(target);
            return ImportTexture(path, true, TextureWrapMode.Clamp, shrinks);
        }

        public static Material GardenMaterial()
        {
            Texture2D palette = Draw("GardenPalette", Sculptor.PaletteSlots * 4, 4, (x, _) => x / 4 < Sculptor.Palette.Length ? Sculptor.Palette[x / 4] : Color.black, false);
            return SaveMaterial("Garden", m =>
            {
                m.SetTexture("_BaseMap", palette);
                m.enableInstancing = true;
            });
        }

        public static Texture2D Heart() => Draw("Heart", 96, 96, (x, y) =>
        {
            const float size = 37.5f;
            float u = (x - 47.5f) / size, v = (y - 41f) / size;
            float a = u * u + v * v - 1f;
            // How steep it is there turns the answer into pixels from the edge, so the edge is sharp all the way round.
            float outside = a * a * a - u * u * v * v * v;
            var slope = new Vector2(6f * u * a * a - 2f * u * v * v * v, 6f * v * a * a - 3f * u * u * v * v);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - outside * size / Mathf.Max(slope.magnitude, 0.01f)));
        }, true);

        /// <summary>Four round leaves and a stalk. White, so the screens can tint it.</summary>
        public static Texture2D Clover() => Draw("Clover", 64, 64, (x, y) =>
        {
            float across = Mathf.Abs(x - 31.5f) - 12f, up = Mathf.Abs(y - 35.5f) - 12f;
            float leaf = 13.5f - Mathf.Sqrt(across * across + up * up);
            float stalk = y < 36 && y > 3 ? 3f - Mathf.Abs(x - 31.5f - (36 - y) * 0.3f) : 0f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(leaf, stalk)));
        }, true);

        public static Texture2D Arrow() => Draw("Arrow", 64, 64, (x, y) =>
            new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min((60f - y) * 0.45f - Mathf.Abs(x - 31.5f), y - 6f))), true);

        public static Texture2D Draw(string name, int width, int height, Func<int, int, Color> pixel, bool transparent, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            string path = $"{Folder}/{name}.png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    texture.SetPixel(x, y, pixel(x, y));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            return ImportTexture(path, transparent, wrap);
        }

        private static Texture2D ImportTexture(string path, bool transparent, TextureWrapMode wrap, bool shrinks = false)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = transparent;
            importer.mipmapEnabled = shrinks || wrap == TextureWrapMode.Repeat;
            importer.wrapMode = wrap;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Material SaveMaterial(string name, Action<Material> set)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            // In Simple Lit 1 means none. With 0 Unity turns the shine back on whenever it checks the material.
            material.SetFloat("_SpecularHighlights", 1f);
            material.DisableKeyword("_SPECULAR_COLOR");
            material.SetColor("_SpecColor", Color.black);
            set(material);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}

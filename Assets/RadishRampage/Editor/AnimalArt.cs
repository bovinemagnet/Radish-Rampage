using UnityEngine;

namespace RadishRampage.EditorTools
{
    /// <summary>
    /// The animal bosses. They are one metre in radius and look along +Z, so a boss's radius scales them. Each
    /// is a handful of poses, shown one after another like a flick book.
    /// </summary>
    internal static class AnimalArt
    {
        private const float Edge = 0.03f;

        private struct DogPose
        {
            /// <summary>Degrees his front end tips down, and metres his whole body drops.</summary>
            public float Tip, Drop;
            /// <summary>Degrees each pair of legs reaches forwards.</summary>
            public float FrontLegs, BackLegs;
            public Vector3 Head, HeadTurn;
            /// <summary>Degrees his ears lift.</summary>
            public float Ears;
            public Vector3 Tail;
            public bool Asleep, Barking;
        }

        private static readonly Vector3 HeadPlace = new Vector3(0f, 1.8f, 0.85f);

        public static Mesh DogStanding() => Dog("Dog", new DogPose { Head = HeadPlace, HeadTurn = new Vector3(0f, 0f, 14f), Tail = new Vector3(-35f, 0f, 20f) });

        public static Mesh DogReaching() => Dog("DogReaching", new DogPose
        {
            Drop = 0.18f, FrontLegs = 52f, BackLegs = -48f, Head = HeadPlace + new Vector3(0f, -0.1f, 0.15f), Ears = 55f, Tail = new Vector3(-50f, 0f, 32f)
        });

        public static Mesh DogGathered() => Dog("DogGathered", new DogPose
        {
            Tip = -8f, Drop = -0.08f, FrontLegs = -34f, BackLegs = 38f, Head = HeadPlace, Ears = 15f, Tail = new Vector3(-50f, 0f, -32f)
        });

        /// <summary>Front down, bottom up: every dog's way of saying that he is about to play.</summary>
        public static Mesh DogBowing() => Dog("DogBowing", new DogPose
        {
            Tip = 30f, FrontLegs = 82f, Head = new Vector3(0f, 0.95f, 1.05f), HeadTurn = new Vector3(-8f, 0f, 0f), Ears = 10f, Tail = new Vector3(5f, 0f, 0f)
        });

        public static Mesh DogBreathingIn() => Dog("DogBreathingIn", new DogPose
        {
            Tip = -14f, FrontLegs = 6f, Head = HeadPlace + new Vector3(0f, 0.2f, -0.2f), HeadTurn = new Vector3(-32f, 0f, 0f), Tail = new Vector3(-70f, 0f, 0f)
        });

        public static Mesh DogBarking() => Dog("DogBarking", new DogPose
        {
            Tip = 6f, FrontLegs = 12f, BackLegs = -10f, Head = HeadPlace + new Vector3(0f, -0.15f, 0.2f), HeadTurn = new Vector3(-16f, 0f, 0f), Ears = 40f, Tail = new Vector3(-20f, 0f, 0f), Barking = true
        });

        public static Mesh DogNapping() => Dog("DogNapping", new DogPose
        {
            Drop = 0.42f, FrontLegs = 84f, BackLegs = 84f, Head = new Vector3(0f, 0.62f, 1.1f), HeadTurn = new Vector3(6f, 0f, 10f), Tail = new Vector3(-105f, 25f, 0f), Asleep = true
        });

        /// <summary>One of the letters that float up from somebody fast asleep. It looks along -Z.</summary>
        public static Mesh Zed() => new Sculptor()
            .Box(new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.2f, 0.16f), Swatch.White)
            .Box(new Vector3(0f, -0.4f, 0f), new Vector3(0.8f, 0.2f, 0.16f), Swatch.White)
            .At(Vector3.zero, new Vector3(0f, 0f, -45f)).Box(Vector3.zero, new Vector3(0.2f, 0.95f, 0.15f), Swatch.White)
            .Outline(0.07f)
            .Save($"{GardenArt.Folder}/Zed.asset");

        private static Mesh Dog(string file, DogPose pose)
        {
            var hips = new Vector3(0f, 0.75f, -0.6f);
            Quaternion tip = Quaternion.Euler(pose.Tip, 0f, 0f), look = Quaternion.Euler(pose.HeadTurn);
            Vector3 Body(float x, float y, float z) => hips + tip * (new Vector3(x, y, z) - hips) + Vector3.down * pose.Drop;
            Vector3 Head(float x, float y, float z) => pose.Head + look * new Vector3(x, y, z);

            Sculptor dog = new Sculptor()
                .At(Body(0f, 1.05f, -0.2f), tip.eulerAngles).Ball(Vector3.zero, new Vector3(0.72f, 0.62f, 1f), Swatch.Wood, 2)
                .At(Body(0f, 1.02f, 0.5f), tip.eulerAngles).Ball(Vector3.zero, new Vector3(0.58f, 0.6f, 0.52f), Swatch.Cream, 2);

            // The neck joins up whatever the head and the body are doing.
            Vector3 shoulders = Body(0f, 1.2f, 0.45f), neck = pose.Head - shoulders;
            Vector3 alongNeck = Quaternion.FromToRotation(Vector3.up, neck).eulerAngles;
            dog.At(shoulders, alongNeck).Cone(Vector3.zero, 0.46f, 0.38f, neck.magnitude, Swatch.Wood, 9)
                .Cone(Vector3.up * neck.magnitude * 0.35f, 0.5f, 0.48f, 0.15f, Swatch.Water, 9);

            foreach (float side in new[] { -1f, 1f })
            {
                Leg(Body(side * 0.4f, 0.75f, 0.55f), pose.FrontLegs, side);
                Leg(Body(side * 0.42f, 0.75f, -0.75f), pose.BackLegs, side);
                dog.At(Head(side * 0.5f, 0.3f, -0.05f), (look * Quaternion.Euler(0f, 0f, side * (12f + pose.Ears))).eulerAngles)
                    .Ball(new Vector3(side * 0.06f, -0.34f, 0f), new Vector3(0.13f, 0.44f, 0.27f), Swatch.Mud);
            }

            dog.At(Body(0f, 1.3f, -1.05f), pose.Tail).Cone(Vector3.zero, 0.15f, 0.08f, 0.75f, Swatch.Wood, 6).Ball(Vector3.up * 0.78f, 0.15f, Swatch.Cream)
                .At(pose.Head, pose.HeadTurn)
                .Ball(Vector3.zero, new Vector3(0.62f, 0.55f, 0.56f), Swatch.Wood, 2)
                .Ball(new Vector3(0f, -0.14f, 0.5f), new Vector3(0.36f, 0.27f, 0.42f), Swatch.Cream, 2);
            if (pose.Barking) dog.At(Head(0f, -0.58f, 0.38f), (look * Quaternion.Euler(34f, 0f, 0f)).eulerAngles).Ball(Vector3.zero, new Vector3(0.3f, 0.13f, 0.42f), Swatch.Cream, 1);
            dog.Outline(Edge);

            // The face goes on after the edge, so that it stays clean.
            dog.At(pose.Head, pose.HeadTurn)
                .Ball(new Vector3(0.27f, 0.17f, 0.36f), new Vector3(0.27f, 0.28f, 0.22f), Swatch.Mud, 1)
                .Ball(new Vector3(0f, 0.02f, 0.9f), new Vector3(0.16f, 0.12f, 0.1f), Swatch.Black, 1);
            foreach (float side in new[] { -1f, 1f })
            {
                if (pose.Asleep)
                {
                    dog.Box(new Vector3(side * 0.26f, 0.14f, 0.55f), new Vector3(0.26f, 0.05f, 0.1f), Swatch.Black);
                    continue;
                }
                dog.Ball(new Vector3(side * 0.25f, 0.2f, 0.49f), new Vector3(0.17f, 0.2f, 0.11f), Swatch.White, 1)
                    .Ball(new Vector3(side * 0.21f, 0.19f, 0.59f), new Vector3(0.09f, 0.12f, 0.05f), Swatch.Black, 1);
            }
            if (pose.Barking) dog.At(Head(0f, -0.42f, 0.46f), (look * Quaternion.Euler(22f, 0f, 0f)).eulerAngles).Ball(Vector3.zero, new Vector3(0.25f, 0.13f, 0.36f), Swatch.Pink, 1);
            else dog.At(Head(0.12f, -0.36f, 0.72f), (look * Quaternion.Euler(-14f, 0f, 6f)).eulerAngles).Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.2f, 0.34f, 0.07f), Swatch.Pink);
            return dog.Save($"{GardenArt.Folder}/{file}.asset");

            void Leg(Vector3 hip, float forwards, float side) =>
                dog.At(hip, new Vector3(-forwards, 0f, 0f))
                    .Cone(new Vector3(0f, -0.66f, 0f), 0.17f, 0.25f, 0.7f, Swatch.Wood, 7)
                    .Ball(new Vector3(0f, -0.64f, 0.07f), new Vector3(0.22f, 0.13f, 0.28f), Swatch.Cream, 1);
        }
    }
}

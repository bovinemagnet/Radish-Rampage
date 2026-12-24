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

        private struct Pose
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
            /// <summary>Tail like a bottle brush.</summary>
            public bool Bristling;
            /// <summary>Bottom on the ground and front legs straight.</summary>
            public bool Sitting;
            /// <summary>Eyes all pupil: about to pounce.</summary>
            public bool Staring;
            /// <summary>Degrees the end of the tail bends.</summary>
            public float Curl;
        }

        private static readonly Vector3 HeadPlace = new Vector3(0f, 1.8f, 0.85f);

        public static Mesh DogStanding() => Dog("Dog", new Pose { Head = HeadPlace, HeadTurn = new Vector3(0f, 0f, 14f), Tail = new Vector3(-35f, 0f, 20f) });

        public static Mesh DogReaching() => Dog("DogReaching", new Pose
        {
            Drop = 0.18f, FrontLegs = 52f, BackLegs = -48f, Head = HeadPlace + new Vector3(0f, -0.1f, 0.15f), Ears = 55f, Tail = new Vector3(-50f, 0f, 32f)
        });

        public static Mesh DogGathered() => Dog("DogGathered", new Pose
        {
            Tip = -8f, Drop = -0.08f, FrontLegs = -34f, BackLegs = 38f, Head = HeadPlace, Ears = 15f, Tail = new Vector3(-50f, 0f, -32f)
        });

        /// <summary>Front down, bottom up: every dog's way of saying that he is about to play.</summary>
        public static Mesh DogBowing() => Dog("DogBowing", new Pose
        {
            Tip = 30f, FrontLegs = 82f, Head = new Vector3(0f, 0.95f, 1.05f), HeadTurn = new Vector3(-8f, 0f, 0f), Ears = 10f, Tail = new Vector3(5f, 0f, 0f)
        });

        public static Mesh DogBreathingIn() => Dog("DogBreathingIn", new Pose
        {
            Tip = -14f, FrontLegs = 6f, Head = HeadPlace + new Vector3(0f, 0.2f, -0.2f), HeadTurn = new Vector3(-32f, 0f, 0f), Tail = new Vector3(-70f, 0f, 0f)
        });

        public static Mesh DogBarking() => Dog("DogBarking", new Pose
        {
            Tip = 6f, FrontLegs = 12f, BackLegs = -10f, Head = HeadPlace + new Vector3(0f, -0.15f, 0.2f), HeadTurn = new Vector3(-16f, 0f, 0f), Ears = 40f, Tail = new Vector3(-20f, 0f, 0f), Barking = true
        });

        public static Mesh DogNapping() => Dog("DogNapping", new Pose
        {
            Drop = 0.42f, FrontLegs = 84f, BackLegs = 84f, Head = new Vector3(0f, 0.62f, 1.1f), HeadTurn = new Vector3(6f, 0f, 10f), Tail = new Vector3(-105f, 25f, 0f), Asleep = true
        });

        private static readonly Vector3 FoxHead = new Vector3(0f, 1.5f, 0.95f);

        public static Mesh FoxStanding() => Fox("Fox", new Pose { Head = FoxHead, HeadTurn = new Vector3(4f, 0f, -10f), Tail = new Vector3(-112f, 0f, 22f) });

        public static Mesh FoxReaching() => Fox("FoxReaching", new Pose
        {
            Drop = 0.2f, FrontLegs = 62f, BackLegs = -58f, Head = FoxHead + new Vector3(0f, -0.25f, 0.2f), Ears = 40f, Tail = new Vector3(-92f, 0f, 0f)
        });

        public static Mesh FoxGathered() => Fox("FoxGathered", new Pose
        {
            Tip = -10f, FrontLegs = -40f, BackLegs = 46f, Head = FoxHead + new Vector3(0f, -0.05f, 0f), Ears = 20f, Tail = new Vector3(-70f, 0f, 0f)
        });

        /// <summary>Flat to the ground with his nose out: about to dash.</summary>
        public static Mesh FoxCrouching() => Fox("FoxCrouching", new Pose
        {
            Drop = 0.32f, Tip = 8f, FrontLegs = 70f, BackLegs = 40f, Head = new Vector3(0f, 0.85f, 1.1f), HeadTurn = new Vector3(-6f, 0f, 0f), Ears = 30f, Tail = new Vector3(-60f, 0f, 0f)
        });

        /// <summary>Looking over his shoulder with his tail wound up to one side.</summary>
        public static Mesh FoxCoiled() => Fox("FoxCoiled", new Pose
        {
            Tip = -6f, Drop = 0.1f, FrontLegs = 10f, BackLegs = 14f, Head = FoxHead + new Vector3(0.15f, 0f, -0.1f), HeadTurn = new Vector3(0f, 40f, 8f), Tail = new Vector3(-80f, 75f, 0f)
        });

        public static Mesh FoxSwishing() => Fox("FoxSwishing", new Pose
        {
            Tip = 6f, FrontLegs = 20f, BackLegs = -16f, Head = FoxHead + new Vector3(-0.15f, -0.1f, 0.05f), HeadTurn = new Vector3(0f, -30f, -8f), Ears = 30f, Tail = new Vector3(-96f, -80f, 0f)
        });

        /// <summary>Curled up with his tail for a blanket.</summary>
        public static Mesh FoxNapping() => Fox("FoxNapping", new Pose
        {
            Drop = 0.5f, FrontLegs = 84f, BackLegs = 84f, Head = new Vector3(0.1f, 0.5f, 1f), HeadTurn = new Vector3(8f, 25f, 6f), Tail = new Vector3(-94f, 128f, 0f), Asleep = true
        });

        private static readonly Vector3 FerretHead = new Vector3(0f, 1.12f, 1.12f);

        public static Mesh FerretStanding() => Ferret("Ferret", 0.3f, new Pose { Head = FerretHead + new Vector3(0f, 0.12f, -0.05f), HeadTurn = new Vector3(-4f, 0f, 9f), Tail = new Vector3(-62f, 0f, -14f) });

        /// <summary>He goes like a caterpillar in a hurry: long and flat, then all hunched up.</summary>
        public static Mesh FerretStretched() => Ferret("FerretStretched", 0.02f, new Pose
        {
            FrontLegs = 62f, BackLegs = -58f, Head = FerretHead + new Vector3(0f, -0.2f, 0.25f), Tail = new Vector3(-88f, 0f, 0f)
        });

        public static Mesh FerretHunched() => Ferret("FerretHunched", 0.62f, new Pose
        {
            FrontLegs = -34f, BackLegs = 40f, Head = FerretHead + new Vector3(0f, 0.02f, -0.12f), Tail = new Vector3(-72f, 0f, 0f)
        });

        /// <summary>Nose down and bottom up: about to dig.</summary>
        public static Mesh FerretDiving() => Ferret("FerretDiving", 0.3f, new Pose
        {
            Tip = 30f, FrontLegs = 74f, BackLegs = -26f, Head = new Vector3(0f, 0.42f, 1.02f), HeadTurn = new Vector3(48f, 0f, 0f), Tail = new Vector3(-18f, 0f, 0f)
        });

        /// <summary>Back up and tail like a bottle brush, which is how a real one says "come and play".</summary>
        public static Mesh FerretBristling() => Ferret("FerretBristling", 0.78f, new Pose
        {
            FrontLegs = 14f, BackLegs = -14f, Head = FerretHead + new Vector3(0.1f, 0.1f, -0.15f), HeadTurn = new Vector3(0f, 0f, 24f), Tail = new Vector3(-14f, 0f, 0f), Bristling = true
        });

        /// <summary>The war dance: sideways, with every foot off the ground.</summary>
        public static Mesh FerretDancing() => Ferret("FerretDancing", 0.7f, new Pose
        {
            Drop = -0.4f, Tip = -8f, FrontLegs = 48f, BackLegs = 44f, Head = FerretHead + new Vector3(-0.2f, 0.5f, -0.1f), HeadTurn = new Vector3(-16f, 0f, -26f), Tail = new Vector3(-24f, 40f, 0f), Bristling = true
        });

        /// <summary>Flat out, like a sock that somebody dropped.</summary>
        public static Mesh FerretNapping() => Ferret("FerretNapping", 0.05f, new Pose
        {
            Drop = 0.36f, FrontLegs = 86f, BackLegs = 86f, Head = new Vector3(0.12f, 0.38f, 1f), HeadTurn = new Vector3(8f, 28f, 8f), Tail = new Vector3(-92f, 120f, 0f), Asleep = true
        });

        private static readonly Vector3 CatHead = new Vector3(0f, 1.42f, 0.86f);

        /// <summary>Sitting very upright, as if nothing had happened.</summary>
        public static Mesh CatSitting() => Cat("Cat", new Pose
        {
            Sitting = true, Tip = -40f, Drop = 0.3f, BackLegs = 74f, Head = new Vector3(0f, 2.02f, 0.5f), Tail = new Vector3(-94f, 60f, 0f), Curl = 60f
        });

        public static Mesh CatReaching() => Cat("CatReaching", new Pose
        {
            Drop = 0.14f, FrontLegs = 44f, BackLegs = -40f, Head = CatHead + new Vector3(0f, -0.2f, 0.16f), Tail = new Vector3(-58f, 0f, 0f), Curl = 40f
        });

        public static Mesh CatGathered() => Cat("CatGathered", new Pose
        {
            Drop = 0.06f, FrontLegs = -30f, BackLegs = 32f, Head = CatHead + new Vector3(0f, -0.14f, 0f), Tail = new Vector3(-50f, 0f, 8f), Curl = 55f
        });

        /// <summary>Flat in front, bottom in the air, and nothing in the world but Radish.</summary>
        public static Mesh CatWiggling() => Cat("CatWiggling", new Pose
        {
            Tip = 20f, FrontLegs = 78f, BackLegs = 18f, Head = new Vector3(0f, 0.72f, 1.1f), HeadTurn = new Vector3(-6f, 0f, 0f), Tail = new Vector3(-22f, 0f, 16f), Curl = 50f, Staring = true
        });

        public static Mesh CatPouncing() => Cat("CatPouncing", new Pose
        {
            Tip = -16f, FrontLegs = 84f, BackLegs = -70f, Head = CatHead + new Vector3(0f, 0.18f, 0.14f), HeadTurn = new Vector3(8f, 0f, 0f), Tail = new Vector3(-104f, 0f, 0f), Curl = 10f, Staring = true
        });

        public static Mesh CatNapping() => Cat("CatNapping", new Pose
        {
            Drop = 0.5f, FrontLegs = 84f, BackLegs = 84f, Head = new Vector3(0.14f, 0.52f, 0.86f), HeadTurn = new Vector3(8f, 26f, 8f), Tail = new Vector3(-92f, 112f, 0f), Curl = 40f, Asleep = true
        });

        /// <summary>One of the letters that float up from somebody fast asleep. It looks along -Z.</summary>
        public static Mesh Zed() => new Sculptor()
            .Box(new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.2f, 0.16f), Swatch.White)
            .Box(new Vector3(0f, -0.4f, 0f), new Vector3(0.8f, 0.2f, 0.16f), Swatch.White)
            .At(Vector3.zero, new Vector3(0f, 0f, -45f)).Box(Vector3.zero, new Vector3(0.2f, 0.95f, 0.15f), Swatch.White)
            .Outline(0.07f)
            .Save($"{GardenArt.Folder}/Zed.asset");

        /// <summary>One of the hearts that float up from a bunny who is being gazed at. It looks along -Z. Pink, because red ones are health.</summary>
        public static Mesh Heart() => new Sculptor()
            .Ball(new Vector3(-0.22f, 0.22f, 0f), new Vector3(0.31f, 0.31f, 0.14f), Swatch.Pink)
            .Ball(new Vector3(0.22f, 0.22f, 0f), new Vector3(0.31f, 0.31f, 0.14f), Swatch.Pink)
            .At(Vector3.zero, new Vector3(0f, 0f, 45f)).Box(Vector3.zero, new Vector3(0.62f, 0.62f, 0.2f), Swatch.Pink)
            .Outline(0.07f)
            .Save($"{GardenArt.Folder}/Heart.asset");

        private static Mesh Dog(string file, Pose pose)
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

        /// <summary>Slim and low, with a long nose, black socks and more tail than fox.</summary>
        private static Mesh Fox(string file, Pose pose)
        {
            var hips = new Vector3(0f, 0.72f, -0.6f);
            Quaternion tip = Quaternion.Euler(pose.Tip, 0f, 0f), look = Quaternion.Euler(pose.HeadTurn);
            Vector3 Body(float x, float y, float z) => hips + tip * (new Vector3(x, y, z) - hips) + Vector3.down * pose.Drop;
            Vector3 Head(float x, float y, float z) => pose.Head + look * new Vector3(x, y, z);

            Sculptor fox = new Sculptor()
                .At(Body(0f, 0.95f, -0.15f), tip.eulerAngles).Ball(Vector3.zero, new Vector3(0.46f, 0.45f, 0.95f), Swatch.Carrot, 2)
                .At(Body(0f, 0.88f, 0.55f), tip.eulerAngles).Ball(Vector3.zero, new Vector3(0.4f, 0.44f, 0.4f), Swatch.Cream, 2);

            Vector3 shoulders = Body(0f, 1.05f, 0.5f), neck = pose.Head - shoulders;
            fox.At(shoulders, Quaternion.FromToRotation(Vector3.up, neck).eulerAngles).Cone(Vector3.zero, 0.34f, 0.27f, neck.magnitude, Swatch.Carrot, 8);

            foreach (float side in new[] { -1f, 1f })
            {
                Leg(Body(side * 0.27f, 0.75f, 0.55f), pose.FrontLegs);
                Leg(Body(side * 0.29f, 0.75f, -0.7f), pose.BackLegs);
                fox.At(Head(side * 0.27f, 0.24f, -0.06f), (look * Quaternion.Euler(-pose.Ears, 0f, -side * 14f)).eulerAngles)
                    .Cone(Vector3.zero, 0.2f, 0.08f, 0.34f, Swatch.Carrot, 4).Cone(Vector3.up * 0.34f, 0.08f, 0f, 0.18f, Swatch.Black, 4);
            }

            fox.At(Body(0f, 1.02f, -0.95f), pose.Tail)
                .Cone(Vector3.zero, 0.12f, 0.26f, 0.4f, Swatch.Carrot, 7)
                .Ball(new Vector3(0f, 0.85f, 0f), new Vector3(0.34f, 0.62f, 0.34f), Swatch.Carrot, 2)
                .Ball(new Vector3(0f, 1.42f, 0f), new Vector3(0.24f, 0.36f, 0.24f), Swatch.Cream, 1)
                .At(pose.Head, pose.HeadTurn)
                .Ball(Vector3.zero, new Vector3(0.46f, 0.4f, 0.42f), Swatch.Carrot, 2)
                .Ball(new Vector3(0f, -0.16f, 0.14f), new Vector3(0.4f, 0.24f, 0.34f), Swatch.Cream, 2)
                .At(Head(0f, -0.08f, 0.28f), (look * Quaternion.Euler(94f, 0f, 0f)).eulerAngles).Cone(Vector3.zero, 0.25f, 0.08f, 0.56f, Swatch.Carrot, 7)
                .Outline(Edge);

            // The face goes on after the edge, so that it stays clean.
            fox.At(pose.Head, pose.HeadTurn).Ball(new Vector3(0f, -0.09f, 0.86f), new Vector3(0.11f, 0.1f, 0.09f), Swatch.Black, 1);
            foreach (float side in new[] { -1f, 1f })
            {
                if (pose.Asleep)
                {
                    fox.Box(new Vector3(side * 0.2f, 0.1f, 0.42f), new Vector3(0.2f, 0.05f, 0.08f), Swatch.Black);
                    continue;
                }
                fox.Ball(new Vector3(side * 0.2f, 0.12f, 0.35f), new Vector3(0.14f, 0.15f, 0.1f), Swatch.White, 1)
                    .Ball(new Vector3(side * 0.17f, 0.1f, 0.44f), new Vector3(0.07f, 0.09f, 0.04f), Swatch.Black, 1);
                // Half shut, because he is up to something.
                fox.At(Head(side * 0.2f, 0.215f, 0.36f), (look * Quaternion.Euler(0f, 0f, side * 14f)).eulerAngles).Ball(Vector3.zero, new Vector3(0.17f, 0.085f, 0.13f), Swatch.Carrot)
                    .At(pose.Head, pose.HeadTurn);
            }
            return fox.Save($"{GardenArt.Folder}/{file}.asset");

            void Leg(Vector3 hip, float forwards) =>
                fox.At(hip, new Vector3(-forwards, 0f, 0f))
                    .Cone(new Vector3(0f, -0.4f, 0f), 0.11f, 0.19f, 0.45f, Swatch.Carrot, 6)
                    .Cone(new Vector3(0f, -0.68f, 0f), 0.1f, 0.115f, 0.3f, Swatch.Black, 6)
                    .Ball(new Vector3(0f, -0.66f, 0.06f), new Vector3(0.14f, 0.1f, 0.2f), Swatch.Black, 1);
        }

        /// <summary>A sock with a face. The back bends up in the middle by as much as he is told to.</summary>
        private static Mesh Ferret(string file, float hunch, Pose pose)
        {
            var hips = new Vector3(0f, 0.5f, -0.7f);
            Quaternion tip = Quaternion.Euler(pose.Tip, 0f, 0f), look = Quaternion.Euler(pose.HeadTurn);
            Vector3 Body(float x, float y, float z) => hips + tip * (new Vector3(x, y, z) - hips) + Vector3.down * pose.Drop;

            var ferret = new Sculptor();
            for (int i = 0; i <= 4; i++)
            {
                float along = i / 4f, up = Mathf.Sin(along * Mathf.PI) * hunch;
                ferret.At(Body(0f, 0.62f + up, Mathf.Lerp(-0.78f, 0.66f, along)), tip.eulerAngles).Ball(Vector3.zero, new Vector3(0.38f, 0.38f, 0.4f), Swatch.Cream, 2);
            }
            Vector3 shoulders = Body(0f, 0.7f, 0.62f), neck = pose.Head - shoulders;
            ferret.At(shoulders, Quaternion.FromToRotation(Vector3.up, neck).eulerAngles).Cone(Vector3.zero, 0.34f, 0.3f, neck.magnitude, Swatch.Cream, 8);

            foreach (float side in new[] { -1f, 1f })
            {
                Leg(Body(side * 0.25f, 0.5f, 0.58f), pose.FrontLegs);
                Leg(Body(side * 0.27f, 0.5f, -0.72f), pose.BackLegs);
                ferret.At(pose.Head, pose.HeadTurn).Ball(new Vector3(side * 0.3f, 0.27f, -0.08f), new Vector3(0.14f, 0.15f, 0.08f), Swatch.Mud, 1);
            }

            float fluff = pose.Bristling ? 2f : 1f;
            ferret.At(Body(0f, 0.7f, -1.05f), pose.Tail)
                .Ball(new Vector3(0f, 0.38f, 0f), new Vector3(0.14f * fluff, 0.5f, 0.14f * fluff), Swatch.Mud, 1)
                .Ball(new Vector3(0f, 0.84f, 0f), new Vector3(0.1f * fluff, 0.24f, 0.1f * fluff), Swatch.Black, 1)
                .At(pose.Head, pose.HeadTurn)
                .Ball(Vector3.zero, new Vector3(0.38f, 0.34f, 0.4f), Swatch.Cream, 2)
                .Ball(new Vector3(0f, -0.1f, 0.32f), new Vector3(0.2f, 0.17f, 0.26f), Swatch.White, 1)
                .Outline(Edge);

            // The face goes on after the edge, so that it stays clean.
            ferret.At(pose.Head, pose.HeadTurn).Ball(new Vector3(0f, -0.04f, 0.56f), new Vector3(0.08f, 0.07f, 0.06f), Swatch.Pink, 1);
            foreach (float side in new[] { -1f, 1f })
            {
                // A burglar's mask.
                ferret.Ball(new Vector3(side * 0.17f, 0.07f, 0.24f), new Vector3(0.2f, 0.17f, 0.17f), Swatch.Mud, 1);
                if (pose.Asleep) ferret.Box(new Vector3(side * 0.17f, 0.07f, 0.42f), new Vector3(0.16f, 0.04f, 0.06f), Swatch.Black);
                else ferret.Ball(new Vector3(side * 0.17f, 0.1f, 0.36f), new Vector3(0.1f, 0.11f, 0.08f), Swatch.White, 1).Ball(new Vector3(side * 0.15f, 0.1f, 0.43f), new Vector3(0.05f, 0.07f, 0.03f), Swatch.Black, 1);
            }
            return ferret.Save($"{GardenArt.Folder}/{file}.asset");

            void Leg(Vector3 hip, float forwards) =>
                ferret.At(hip, new Vector3(-forwards, 0f, 0f))
                    .Cone(new Vector3(0f, -0.42f, 0f), 0.12f, 0.19f, 0.42f, Swatch.Mud, 6)
                    .Ball(new Vector3(0f, -0.42f, 0.07f), new Vector3(0.15f, 0.09f, 0.2f), Swatch.Mud, 1);
        }

        /// <summary>White with ginger and black patches, so that nobody takes him for the Fox, and gold eyes for the dark.</summary>
        private static Mesh Cat(string file, Pose pose)
        {
            var hips = new Vector3(0f, 0.72f, -0.55f);
            Quaternion tip = Quaternion.Euler(pose.Tip, 0f, 0f), look = Quaternion.Euler(pose.HeadTurn);
            Vector3 Body(float x, float y, float z) => hips + tip * (new Vector3(x, y, z) - hips) + Vector3.down * pose.Drop;
            Vector3 Head(float x, float y, float z) => pose.Head + look * new Vector3(x, y, z);

            Sculptor cat = new Sculptor()
                .At(Body(0f, 0.94f, -0.15f), tip.eulerAngles).Ball(Vector3.zero, new Vector3(0.42f, 0.42f, 0.86f), Swatch.White, 2)
                .At(Body(0f, 0.92f, 0.46f), tip.eulerAngles).Ball(Vector3.zero, new Vector3(0.37f, 0.4f, 0.37f), Swatch.White, 2)
                .At(Body(0.13f, 1.09f, -0.45f), tip.eulerAngles).Ball(Vector3.zero, new Vector3(0.33f, 0.29f, 0.42f), Swatch.Carrot, 2)
                .At(Body(-0.13f, 1.08f, 0.14f), tip.eulerAngles).Ball(Vector3.zero, new Vector3(0.32f, 0.29f, 0.32f), Swatch.Black, 2);

            Vector3 shoulders = Body(0f, 1.02f, 0.46f), neck = pose.Head - shoulders;
            cat.At(shoulders, Quaternion.FromToRotation(Vector3.up, neck).eulerAngles).Cone(Vector3.zero, 0.33f, 0.28f, neck.magnitude, Swatch.White, 8);

            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 shoulder = Body(side * 0.25f, 0.76f, 0.48f);
                Leg(shoulder, pose.FrontLegs, pose.Sitting ? shoulder.y : 0.7f);
                Leg(Body(side * 0.28f, 0.76f, -0.68f), pose.BackLegs, 0.7f);
                cat.At(Head(side * 0.27f, 0.24f, -0.02f), (look * Quaternion.Euler(0f, 0f, -side * 14f)).eulerAngles).Cone(Vector3.zero, 0.2f, 0f, 0.42f, side < 0f ? Swatch.Black : Swatch.Carrot, 4);
            }

            Vector3 root = Body(0f, 1f, -0.92f), bend = root + Quaternion.Euler(pose.Tail) * Vector3.up * 0.68f;
            cat.At(root, pose.Tail).Cone(Vector3.zero, 0.12f, 0.1f, 0.7f, Swatch.White, 6)
                .At(bend, (Quaternion.Euler(pose.Tail) * Quaternion.Euler(pose.Curl, 0f, 0f)).eulerAngles).Cone(Vector3.zero, 0.1f, 0.1f, 0.42f, Swatch.Carrot, 6).Ball(new Vector3(0f, 0.5f, 0f), new Vector3(0.11f, 0.2f, 0.11f), Swatch.Black, 1)
                .At(pose.Head, pose.HeadTurn)
                .Ball(Vector3.zero, new Vector3(0.48f, 0.41f, 0.41f), Swatch.White, 2)
                .Ball(new Vector3(0.21f, 0.15f, 0.06f), new Vector3(0.28f, 0.27f, 0.34f), Swatch.Carrot, 2)
                .Ball(new Vector3(0f, -0.14f, 0.3f), new Vector3(0.25f, 0.17f, 0.18f), Swatch.White, 1)
                .Outline(Edge);

            // The face goes on after the edge, so that it stays clean.
            cat.At(pose.Head, pose.HeadTurn).Ball(new Vector3(0f, -0.07f, 0.47f), new Vector3(0.07f, 0.05f, 0.05f), Swatch.Pink, 1);
            foreach (float side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 2; i++) cat.At(Head(side * 0.2f, -0.12f - i * 0.06f, 0.42f), (look * Quaternion.Euler(0f, 0f, side * (8f - i * 18f))).eulerAngles).Box(new Vector3(side * 0.2f, 0f, 0f), new Vector3(0.42f, 0.025f, 0.02f), Swatch.Black);
                cat.At(pose.Head, pose.HeadTurn);
                if (pose.Asleep)
                {
                    cat.Box(new Vector3(side * 0.2f, 0.08f, 0.4f), new Vector3(0.2f, 0.05f, 0.08f), Swatch.Black);
                    continue;
                }
                cat.Ball(new Vector3(side * 0.2f, 0.1f, 0.35f), new Vector3(0.15f, 0.16f, 0.09f), Swatch.Gold, 1)
                    .Ball(new Vector3(side * 0.19f, 0.1f, 0.42f), new Vector3(pose.Staring ? 0.11f : 0.035f, 0.13f, 0.04f), Swatch.Black, 1);
            }
            return cat.Save($"{GardenArt.Folder}/{file}.asset");

            void Leg(Vector3 hip, float forwards, float length) =>
                cat.At(hip, new Vector3(-forwards, 0f, 0f))
                    .Cone(new Vector3(0f, -length, 0f), 0.13f, 0.19f, length + 0.04f, Swatch.White, 6)
                    .Ball(new Vector3(0f, 0.06f - length, 0.07f), new Vector3(0.17f, 0.1f, 0.21f), Swatch.White, 1);
        }
    }
}

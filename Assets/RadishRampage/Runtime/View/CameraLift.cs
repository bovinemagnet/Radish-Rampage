using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>
    /// Raises the camera over whatever is about to hide Radish, and keeps it out of the ground. It does not climb
    /// all the way over a tall cliff: the hole in the cliff shows her then, and she is never seen from straight above.
    /// </summary>
    public struct CameraLift
    {
        private const float Clearance = 0.8f;
        /// <summary>How far round the camera a cliff counts, in metres. She runs that far in the time it takes to climb.</summary>
        private const float Around = 2.5f;
        private const float Most = 4f;
        // Going up may not wait when a cliff is about to be under the camera. Coming down never hurries.
        private const float UpInTime = 0.2f, Up = 0.3f, Down = 0.6f;

        private float _lift;
        private float _speed;

        /// <summary>The way to look at her with nothing in between, as near as possible to the way the camera would like to look.</summary>
        public static float ClearYaw(in HeightField ground, float3 feet, float3 focus, CameraOrbit orbit, float distance)
        {
            float wanted = orbit.Yaw, best = wanted, least = float.MaxValue;
            for (int i = 0; i < 12 && least > 0f; i++)
            {
                // To one side, to the other, and then further round.
                orbit.Yaw = wanted + (i % 2 == 0 ? -1f : 1f) * ((i + 1) / 2) * math.PI / 6f;
                float3 eye = orbit.Eye(focus, distance);
                float lift = math.max(CameraOrbit.Climb(ground, focus, eye, float2.zero), OutOfTheGround(ground, eye));
                // She stands still to be looked at, so grass on a brow should not hide her legs either.
                lift = math.max(lift, CameraOrbit.Climb(ground, feet + new float3(0f, 0.35f, 0f), eye, float2.zero, 0.3f));
                if (lift < least) (best, least) = (orbit.Yaw, lift);
            }
            return best;
        }

        /// <summary>How high the camera is in this frame.</summary>
        /// <param name="eye">Where it would be over open ground.</param>
        public float Height(in HeightField ground, float3 focus, float3 eye, float2 velocity, float dt)
        {
            float needed = OutOfTheGround(ground, eye);
            float wanted = math.max(math.min(CameraOrbit.Climb(ground, focus, eye, velocity), Most), needed);
            float time = needed > _lift ? UpInTime : wanted > _lift ? Up : Down;
            _lift = Mathf.SmoothDamp(_lift, wanted, ref _speed, time, float.PositiveInfinity, dt);
            return math.max(eye.y + _lift, ground.Height(eye.xz) + Clearance);
        }

        /// <summary>How much higher the camera must be to be clear of every cliff around it. Less than 0 when it is already.</summary>
        private static float OutOfTheGround(in HeightField ground, float3 eye)
        {
            float highest = ground.Height(eye.xz);
            for (int i = 0; i < 8; i++)
            {
                math.sincos(i * math.PI / 4f, out float along, out float across);
                highest = math.max(highest, ground.Height(eye.xz + new float2(across, along) * Around));
            }
            return highest + Clearance - eye.y;
        }
    }
}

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

        /// <summary>How high the camera is in this frame.</summary>
        /// <param name="eye">Where it would be over open ground.</param>
        public float Height(in HeightField ground, float3 focus, float3 eye, float2 velocity, float dt)
        {
            float under = ground.Height(eye.xz);
            float highest = under;
            for (int i = 0; i < 8; i++)
            {
                math.sincos(i * math.PI / 4f, out float along, out float across);
                highest = math.max(highest, ground.Height(eye.xz + new float2(across, along) * Around));
            }
            float needed = highest + Clearance - eye.y;
            float wanted = math.max(math.min(CameraOrbit.Climb(ground, focus, eye, velocity), Most), needed);
            float time = needed > _lift ? UpInTime : wanted > _lift ? Up : Down;
            _lift = Mathf.SmoothDamp(_lift, wanted, ref _speed, time, float.PositiveInfinity, dt);
            return math.max(eye.y + _lift, under + Clearance);
        }
    }
}

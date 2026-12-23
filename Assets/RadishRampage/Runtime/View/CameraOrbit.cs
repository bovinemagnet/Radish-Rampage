using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>Which way the camera looks. It drifts behind Radish unless the player has just turned it.</summary>
    public struct CameraOrbit
    {
        public const float MinPitch = 0.12f;
        public const float MaxPitch = 1.05f;
        /// <summary>How far away the camera can be, in metres. Any nearer, and the crowd round Radish would shrink out of its way.</summary>
        public const float Nearest = 6f, Usual = 8f, Furthest = 12f;
        private const float DriftRate = 1.5f;
        private const float PauseAfterDrag = 1.2f;

        public float Yaw;
        public float Pitch;
        public float Distance;
        private float _pause;

        public static CameraOrbit Default => new CameraOrbit { Pitch = 0.42f, Distance = Usual };

        /// <summary>The way the camera faces across the ground.</summary>
        public float2 Forward => new float2(math.sin(Yaw), math.cos(Yaw));
        public float2 Right => new float2(math.cos(Yaw), -math.sin(Yaw));

        /// <summary>Applies a drag, in radians.</summary>
        public void Turn(float2 radians)
        {
            if (math.lengthsq(radians) < 1e-10f) return;
            Yaw += radians.x;
            Pitch = math.clamp(Pitch - radians.y, MinPitch, MaxPitch);
            _pause = PauseAfterDrag;
        }

        /// <summary>Brings Radish this many times closer, or further away for less than 1.</summary>
        public void Zoom(float times) => Distance = math.clamp(Distance / times, Nearest, Furthest);

        public void Drift(float2 velocity, float walkSpeed, float dt)
        {
            _pause -= dt;
            float speed = math.length(velocity);
            if (_pause > 0f || speed < 0.5f) return;

            // The sideways share of movement. Zero when running at the camera, so it never spins round.
            float sideways = math.dot(velocity / speed, Right);
            Yaw += sideways * DriftRate * math.min(speed / walkSpeed, 1.5f) * dt;
        }
    }
}

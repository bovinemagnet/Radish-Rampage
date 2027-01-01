using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Which way the camera looks. It drifts behind Radish unless the player has just turned it.</summary>
    public struct CameraOrbit
    {
        public const float MinPitch = 0.12f;
        public const float MaxPitch = 1.05f;
        /// <summary>How far away the camera can be, in metres. Any nearer, and the crowd round Radish would shrink out of its way.</summary>
        public const float Nearest = 6f, Usual = 8f, Furthest = 12f;
        /// <summary>The same for a computer, which has a bigger screen, and room to spare for all that it then draws.</summary>
        public const float FurthestOnADesk = 18f;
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

        /// <summary>Where the camera is over open ground, when it looks at this from so far away.</summary>
        public float3 Eye(float3 focus, float distance)
        {
            math.sincos(Pitch, out float up, out float along);
            float2 back = -Forward * along;
            return focus + new float3(back.x, up, back.y) * distance;
        }

        /// <summary>Applies a drag, in radians.</summary>
        public void Turn(float2 radians)
        {
            if (math.lengthsq(radians) < 1e-10f) return;
            Yaw += radians.x;
            Pitch = math.clamp(Pitch - radians.y, MinPitch, MaxPitch);
            _pause = PauseAfterDrag;
        }

        /// <summary>The nearest to this distance that this device allows.</summary>
        public static float Allowed(float distance) => math.clamp(distance, Nearest, Desk.Is ? FurthestOnADesk : Furthest);

        /// <summary>Brings Radish this many times closer, or further away for less than 1.</summary>
        public void Zoom(float times) => Distance = Allowed(Distance / times);

        /// <summary>Whether the land that is drawn covers any of Radish, seen from the camera.</summary>
        public static bool Hides(in HeightField ground, float3 feet, float3 eye)
        {
            const int samples = 120;
            const float halfWidth = 0.35f;
            float2 towards = math.normalizesafe(eye.xz - feet.xz);
            var side = new float3(-towards.y, 0f, towards.x) * halfWidth;
            return Covers(ground, new float3(0f, 1.1f, 0f)) || Covers(ground, side + new float3(0f, 0.5f, 0f)) || Covers(ground, new float3(0f, 0.5f, 0f) - side);

            bool Covers(in HeightField land, float3 part)
            {
                for (int i = 1; i < samples; i++)
                {
                    float3 at = math.lerp(feet + part, eye, i / (float)samples);
                    // Rocks and turf are wide, so looking for them less often will do.
                    if ((i % 4 == 0 ? LandMesh.Top(land, at.xz) : land.Height(at.xz)) > at.y) return true;
                }
                return false;
            }
        }

        /// <summary>Whether a big thing covers any of Radish, seen from the camera.</summary>
        /// <param name="shape">The box round the thing's mesh, before it is put in its place.</param>
        public static bool Hides(in Bounds shape, in Matrix4x4 place, float3 feet, float3 eye)
        {
            Matrix4x4 back = place.inverse;
            Vector3 from = back.MultiplyPoint3x4(eye);
            for (float high = 0.5f; high < 1.2f; high += 0.6f)
            {
                Vector3 towards = back.MultiplyPoint3x4(feet + new float3(0f, high, 0f)) - from;
                if (shape.IntersectRay(new Ray(from, towards), out float distance) && distance < towards.magnitude) return true;
            }
            return false;
        }

        /// <summary>
        /// 1 while the camera is inside a big thing, or so near that it soon will be, and less further off, down to 0. The
        /// thing is taken to be as round as its box allows.
        /// </summary>
        public static float Inside(in Bounds shape, in Matrix4x4 place, float3 eye)
        {
            const float near = 1.6f, soon = 1.1f;
            float3 from = place.inverse.MultiplyPoint3x4(eye) - shape.center;
            return math.saturate(math.unlerp(near, soon, math.length(from / shape.extents)));
        }

        /// <summary>
        /// How much higher the camera must be for nothing on the ground to hide Radish, now or in a moment's
        /// time. Climbing takes a moment too, so a camera that waits for the wall is always late.
        /// </summary>
        /// <param name="margin">How far above the ground it has to look past, in metres.</param>
        public static float Climb(in HeightField ground, float3 focus, float3 eye, float2 velocity, float margin = 0.4f)
        {
            const int samples = 20;
            float needed = eye.y;
            for (float ahead = 0f; ahead < 0.46f; ahead += 0.15f)
            {
                float2 on = velocity * ahead;
                // A wall in front stops her, so she will never be there.
                if (ground.Height(focus.xz + on) > focus.y) break;
                for (int i = 3; i <= samples; i++)
                {
                    float t = i / (float)samples;
                    float top = ground.Height(math.lerp(focus.xz, eye.xz, t) + on) + margin;
                    needed = math.max(needed, focus.y + (top - focus.y) / t);
                }
            }
            return needed - eye.y;
        }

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

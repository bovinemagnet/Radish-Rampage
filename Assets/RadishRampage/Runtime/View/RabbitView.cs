using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Squash, lean, twist and floppy ears. Looks only: nothing here changes how Radish moves.</summary>
    public sealed class RabbitView : MonoBehaviour
    {
        private const float TwistSeconds = 0.45f;

        [SerializeField] private RabbitSource _rabbit;
        [SerializeField] private RunContent _content;

        private BunnyData _bunny;
        private BunnyBody _bunnyBody;
        private Transform _body;
        private float _heading;
        private float _twistLeft;
        private float _stretch;
        private float _stretchSpeed;
        private float _earSwing;
        private float _earSpeed;
        private float _hop;
        private float _flop;

        public Transform Body => _body;

        /// <summary>Gives a body to a bunny who is not in the scene from the start.</summary>
        public static void Dress(RabbitSource rabbit, RunContent content)
        {
            var view = rabbit.gameObject.AddComponent<RabbitView>();
            view._rabbit = rabbit;
            view._content = content;
        }

        private void LateUpdate()
        {
            Wear(_content.Bunnies[_rabbit.Bunny]);
            PutOn(_rabbit.Hat == null ? null : _rabbit.Hat.Mesh);
            _bunnyBody.gameObject.SetActive(_rabbit.DigDepth < 1f);
            float dt = math.min(_rabbit.DeltaTime, 0.05f);
            if (dt <= 0f) return;
            RabbitState state = _rabbit.State;
            float speed = _rabbit.IsFlopped ? 0f : math.length(state.Velocity.xz);

            RabbitEvents events = _rabbit.TakeEvents();
            if ((events & RabbitEvents.Binky) != 0) _stretchSpeed = 5f;
            if ((events & RabbitEvents.Twist) != 0) _twistLeft = TwistSeconds;
            if ((events & RabbitEvents.Landed) != 0) _stretchSpeed = -math.min(state.LandingSpeed * 0.6f, 7f);

            Spring(ref _stretch, ref _stretchSpeed, state.Sliding ? -0.3f : _rabbit.IsLoafing ? -0.38f : 0f, 260f, 18f, dt);
            Spring(ref _earSwing, ref _earSpeed, math.clamp(speed * 3f - state.Velocity.y * 3f, -40f, 70f), 120f, 9f, dt);

            if (speed > 0.3f)
            {
                float wanted = math.degrees(math.atan2(state.Velocity.x, state.Velocity.z));
                _heading = Mathf.LerpAngle(_heading, wanted, 1f - math.exp(-14f * dt));
            }
            _twistLeft = math.max(0f, _twistLeft - dt);
            float spin = 360f * math.smoothstep(0f, 1f, 1f - _twistLeft / TwistSeconds);

            bool running = state.Grounded && !state.Sliding && speed > 0.3f;
            _hop = running ? _hop + dt * (6f + speed * 1.4f) : 0f;
            float lift = running ? math.abs(math.sin(_hop)) * 0.18f : 0f;

            float tall = math.clamp(1f + _stretch, 0.45f, 1.5f);
            float wide = 1f / math.sqrt(tall);
            _body.localPosition = new Vector3(0f, lift, 0f);
            _body.localScale = new Vector3(wide, tall, wide);
            float lean = state.Sliding ? -18f : math.min(speed * 1.6f, 16f);
            // Head down, munching.
            if (_rabbit.IsGrazing) lean += 16f + math.sin(Time.time * 17f) * 5f;
            // Over on her head with her tail in the air, and then in she goes.
            float depth = _rabbit.DigDepth;
            float tip = math.smoothstep(0f, 0.45f, depth);
            if (depth > 0f) lean = math.lerp(lean, 165f, tip) + math.sin(Time.time * 50f) * 9f;
            // A dramatic flop: a spin, then flat on her back.
            _flop = _rabbit.IsFlopped ? math.min(1f, _flop + dt * 1.6f) : 0f;
            float fall = math.smoothstep(0f, 1f, _flop);
            float wobble = _rabbit.IsWobbling && !_rabbit.IsFlopped ? math.sin(Time.time * 26f) * 14f : 0f;
            _body.localPosition += new Vector3(0f, math.sin(_flop * math.PI) * 1.6f + fall * 0.35f + tip * 1.05f - math.smoothstep(0.45f, 1f, depth) * 1.9f, 0f);
            _body.localRotation = Quaternion.Euler(0f, _heading + spin + fall * 540f, 0f) * Quaternion.Euler(lean - fall * 90f, 0f, wobble);

            _bunnyBody.SwingEars(_earSwing);
        }

        private void Wear(BunnyData bunny)
        {
            if (bunny == _bunny) return;
            if (_bunnyBody != null) Destroy(_bunnyBody.gameObject);
            _bunny = bunny;
            _bunnyBody = Instantiate(bunny.Body, transform, false);
            _body = _bunnyBody.transform;
            // Arrives with a bounce.
            _stretchSpeed = 5f;
        }

        private void PutOn(Mesh hat)
        {
            if (_bunnyBody.Hat.sharedMesh == hat) return;
            _bunnyBody.Hat.sharedMesh = hat;
            _stretchSpeed = 5f;
        }

        private static void Spring(ref float value, ref float speed, float target, float stiffness, float damping, float dt)
        {
            speed += ((target - value) * stiffness - speed * damping) * dt;
            value += speed * dt;
        }
    }
}

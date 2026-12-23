using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage
{
    /// <summary>Steps the <see cref="Swarm"/> on worker threads while the frame runs, then draws it.</summary>
    public sealed class SwarmSystem : MonoBehaviour
    {
        private const float LongestStep = 0.05f;
        private const ulong Seed = 1;

        [SerializeField] private HillWorld _world;
        [SerializeField] private RabbitController _rabbit;
        [SerializeField] private Mesh _mesh;
        [SerializeField] private Material _material;
        [SerializeField] private SwarmTuning _tuning = SwarmTuning.Default;
        [SerializeField] private int _count = 300;

        private Swarm _swarm;
        private JobHandle _step;

        /// <summary>The crowd, safe to read at any point in the frame.</summary>
        public Swarm Swarm
        {
            get
            {
                _step.Complete();
                return _swarm;
            }
        }

        private void Start() => Restart(_count);

        public void Restart(int count)
        {
            _step.Complete();
            _swarm?.Dispose();
            _swarm = new Swarm(_world.Ground, _tuning, new[] { EnemyStats.Plain }, count);
            _swarm.Scatter(_world.Ground, GreyHill.Start, count, Seed);
        }

        private void Update()
        {
            float dt = math.min(Time.deltaTime, LongestStep);
            _step = _swarm.Schedule(_world.Ground, _rabbit.State.Position, 0f, 1f, dt);
            JobHandle.ScheduleBatchedJobs();
        }

        private void LateUpdate()
        {
            _step.Complete();
            var draw = new RenderParams(_material)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * _world.Ground.HalfSize * 2f),
                shadowCastingMode = ShadowCastingMode.On,
                receiveShadows = true
            };
            Graphics.RenderMeshInstanced(draw, _mesh, 0, _swarm.PosesByKind, _swarm.Count);
        }

        private void OnDisable() => _step.Complete();

        private void OnDestroy() => _swarm?.Dispose();
    }
}

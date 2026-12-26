using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Skids in under Radish when she flops, and carries her home. Looks only: the run is over by then.</summary>
    [DefaultExecutionOrder(10)]
    public sealed class Wheelbarrow : MonoBehaviour
    {
        // She is at the top of her flop when it comes, and lands in it.
        private const float ArrivesAfter = 0.6f;
        private const float LeavesAfter = 0.85f;
        private const float ComesFrom = 6f;
        private const float Speed = 7f;
        private const float Journey = 32f;
        /// <summary>It shrinks to nothing over the last few metres, as trees do.</summary>
        private const float ShrinksOver = 5f;
        private const int Ways = 16;
        private const float Step = 1.5f;
        // Room for the bank and the fence.
        private const float KeepOffEdge = 6f;

        private static readonly Vector3 Seat = new Vector3(0f, 0.62f, 0.4f);
        /// <summary>On her back with her feet in the air.</summary>
        private static readonly Quaternion Lying = Quaternion.Euler(-62f, 0f, 0f);

        [SerializeField] private RunDriver _driver;
        [SerializeField] private RabbitView _radish;
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _model;

        private float _since;
        private float2 _way;

        public bool IsHere => _model.gameObject.activeSelf;
        public Vector3 Place => _model.position;

        private void LateUpdate()
        {
            // With friends about, a flop is not the end yet.
            if (!_driver.IsFlopped || _driver.Run.Phase != RunPhase.Over)
            {
                _since = 0f;
                _model.gameObject.SetActive(false);
                return;
            }
            if (_since == 0f) _way = FlattestWay();
            _since += _driver.DeltaTime;

            float leaving = math.max(0f, _since - LeavesAfter);
            float along = math.min(Speed * leaving * leaving / (leaving + 0.45f), Journey);
            if (_since < ArrivesAfter) along = -ComesFrom * (1f - math.sin(_since / ArrivesAfter * math.PI * 0.5f));

            HeightField ground = _driver.Run.Map.Ground;
            float2 start = _driver.State.Position.xz, at = start + _way * along;
            float slope = ground.Height(at + _way * 0.7f) - ground.Height(at - _way * 0.7f);
            var forward = new Vector3(_way.x, slope / 1.4f, _way.y);
            // Handles up while it rolls, and a rattle.
            float rolling = _since < ArrivesAfter ? 1f : math.saturate(leaving * 4f);
            _model.SetPositionAndRotation(
                new Vector3(at.x, ground.Height(at) + math.abs(math.sin(along * 2.6f)) * 0.07f * rolling, at.y),
                Quaternion.LookRotation(forward) * Quaternion.Euler(7f * rolling, 0f, math.sin(along * 3.7f) * 2f * rolling));
            _model.localScale = Vector3.one * math.saturate((Journey - along) / ShrinksOver);
            _model.gameObject.SetActive(true);

            float inIt = math.smoothstep(ArrivesAfter - 0.25f, ArrivesAfter, _since);
            Transform body = _radish.Body;
            body.SetPositionAndRotation(
                Vector3.Lerp(body.position, _model.TransformPoint(Seat), inIt),
                Quaternion.Slerp(body.rotation, _model.rotation * Lying, inIt));
            body.localScale *= _model.localScale.x;
        }

        /// <summary>Walls would look silly, so it goes where the ground rises and falls least. Away from the camera is best.</summary>
        private float2 FlattestWay()
        {
            HeightField ground = _driver.Run.Map.Ground;
            float2 start = _driver.State.Position.xz;
            Vector3 view = _camera.transform.forward;
            float2 away = math.normalizesafe(new float2(view.x, view.z));
            float2 best = away;
            float least = float.MaxValue;
            for (int i = 0; i < Ways; i++)
            {
                math.sincos(i * math.PI * 2f / Ways, out float x, out float y);
                var way = new float2(x, y);
                float bumps = 2f * (1f - math.dot(way, away));
                for (float along = -ComesFrom; along < Journey; along += Step)
                {
                    float2 from = start + way * along, to = from + way * Step;
                    bumps += math.abs(ground.Height(to) - ground.Height(from));
                    if (along > 0f && math.cmax(math.abs(to)) > ground.HalfSize - KeepOffEdge) bumps += 10f;
                }
                if (bumps >= least) continue;
                least = bumps;
                best = way;
            }
            return best;
        }
    }
}

using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>Arrows at the edge of the screen: friends, the boss, his gate, leeks about to charge, and the nearest crate.</summary>
    internal sealed class ThreatArrows
    {
        private const int MostLeeks = 5;
        private const float LeekDistance = 14f;
        private const float ChestDistance = 45f;
        private const float Edge = 0.06f;
        // The clock, the hearts and what she carries are along the top.
        private const float TopEdge = 0.2f;
        /// <summary>Share of the run spent exploring before the gate is given away.</summary>
        private const float GateHint = 0.25f;

        private static readonly Color BossColour = new Color(1f, 0.3f, 0.25f);
        private static readonly Color GateColour = new Color(1f, 1f, 1f, 0.75f);
        private static readonly Color ChestColour = new Color(1f, 0.79f, 0.24f);
        private static readonly Color LeekColour = new Color(1f, 0.6f, 0.2f);
        private static readonly Color FriendColour = new Color(0.55f, 0.85f, 1f);
        /// <summary>For a friend who has flopped, and for the ring to stand in.</summary>
        public static readonly Color HelpColour = new Color(1f, 0.45f, 0.75f);

        private readonly VisualElement _layer;
        private readonly Texture2D _picture;
        private readonly List<VisualElement> _arrows = new List<VisualElement>();
        private int _used;

        public ThreatArrows(VisualElement layer, Texture2D picture)
        {
            _layer = layer;
            _picture = picture;
        }

        public void Update(RunDriver driver, Camera camera)
        {
            _used = 0;
            Run run = driver.Run;
            if (driver.Moving)
            {
                float height = run.Radish.Position.y + 1f;
                if (run.Boss != null && !run.BossBeaten) Point(camera, run.Boss.Position, height, BossColour);
                if (!run.GateOpen && run.Clock > run.Length * GateHint) Point(camera, run.Gate, height, GateColour);

                PointAtNearestChest(camera, run, height);
                foreach (RunPlayer player in run.Players)
                    if (player != run.Me && !player.HasLeft) Point(camera, player.Radish.Position.xz, height, player.IsDown ? HelpColour : FriendColour);

                int leeks = 0;
                for (int i = 0; i < run.Swarm.Count && leeks < MostLeeks; i++)
                {
                    EnemyMood mood = run.Swarm.Moods[i];
                    if (mood != EnemyMood.WindUp && mood != EnemyMood.Charge) continue;
                    if (math.distance(run.Swarm.Positions[i], run.Radish.Position.xz) > LeekDistance) continue;
                    if (Point(camera, run.Swarm.Positions[i], height, LeekColour)) leeks++;
                }
            }
            for (int i = _used; i < _arrows.Count; i++) _arrows[i].style.display = DisplayStyle.None;
        }

        private void PointAtNearestChest(Camera camera, Run run, float height)
        {
            float best = ChestDistance;
            int nearest = -1;
            for (int i = 0; i < run.Map.Chests.Length; i++)
            {
                float distance = math.distance(run.Map.Chests[i], run.Radish.Position.xz);
                if (run.IsChestOpen(i) || distance >= best) continue;
                best = distance;
                nearest = i;
            }
            if (nearest >= 0) Point(camera, run.Map.Chests[nearest], height, ChestColour);
        }

        /// <summary>Adds an arrow, unless the target can already be seen.</summary>
        private bool Point(Camera camera, float2 target, float height, Color colour)
        {
            Vector3 view = camera.WorldToViewportPoint(new Vector3(target.x, height, target.y));
            var fromCentre = new float2(view.x - 0.5f, view.y - 0.5f);
            if (view.z < 0f) fromCentre = -fromCentre;
            float furthest = math.cmax(math.abs(fromCentre));
            if (view.z > 0f && furthest < 0.5f) return false;

            float2 at = fromCentre / math.max(furthest, 1e-4f) * (0.5f - Edge) + 0.5f;
            at.y = math.min(at.y, 1f - TopEdge);
            float2 panel = new float2(_layer.resolvedStyle.width, _layer.resolvedStyle.height);
            float2 direction = fromCentre * panel;

            VisualElement arrow = NextArrow();
            arrow.style.display = DisplayStyle.Flex;
            arrow.style.left = at.x * panel.x - 23f;
            arrow.style.top = (1f - at.y) * panel.y - 23f;
            arrow.style.rotate = new Rotate(Angle.Degrees(math.degrees(math.atan2(direction.x, direction.y))));
            arrow.style.unityBackgroundImageTintColor = colour;
            return true;
        }

        private VisualElement NextArrow()
        {
            if (_used == _arrows.Count)
            {
                var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
                arrow.AddToClassList("arrow");
                arrow.style.backgroundImage = _picture;
                _layer.Add(arrow);
                _arrows.Add(arrow);
            }
            return _arrows[_used++];
        }
    }
}

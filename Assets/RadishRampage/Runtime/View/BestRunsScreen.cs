using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>The ten best runs on each map.</summary>
    public sealed class BestRunsScreen
    {
        private readonly RunDriver _driver;
        private readonly Label _where, _none;
        private readonly Button _next;
        private readonly VisualElement _runs;
        private MapData _map;

        public BestRunsScreen(VisualElement screen, RunDriver driver)
        {
            _driver = driver;
            _where = screen.Q<Label>("best-where");
            _none = screen.Q<Label>("best-none");
            _runs = screen.Q("best-runs");
            _next = screen.Q<Button>("best-next");
            _next.clicked += () => Show(Maps[(Array.IndexOf(Maps, _map) + 1) % Maps.Length]);
        }

        // Whoever has only one map is not told that there are more.
        private MapData[] Maps => _driver.Burrow.HasFullGame ? _driver.Content.Maps.ToArray() : new[] { _driver.Content.Map };

        /// <summary>Starts with the map that was played last.</summary>
        public void Show() => Show(Maps.Contains(_driver.Run.MapKind) ? _driver.Run.MapKind : _driver.Content.Map);

        private void Show(MapData map)
        {
            _map = map;
            _where.text = map.Title;
            _next.style.display = Maps.Length > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            IReadOnlyList<BestRun> runs = _driver.Burrow.BestRuns(map);
            _none.style.display = runs.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _runs.Clear();
            for (int i = 0; i < runs.Count; i++)
            {
                if (i % (Burrow.MostBestRuns / 2) == 0)
                {
                    var column = new VisualElement();
                    column.AddToClassList("best-column");
                    _runs.Add(column);
                }
                _runs[_runs.childCount - 1].Add(Row(i + 1, runs[i]));
            }
        }

        private VisualElement Row(int place, BestRun run)
        {
            BunnyData bunny = _driver.Content.Bunnies[math.min(run.Bunny, _driver.Content.Bunnies.Length - 1)];
            var row = new VisualElement();
            row.AddToClassList("best-run");
            row.EnableInClassList("best-first", place == 1);
            row.Add(RunScreens.Text(place.ToString(), "best-place"));
            var picture = new VisualElement();
            picture.AddToClassList("best-picture");
            picture.style.backgroundImage = bunny.Icon;
            row.Add(picture);
            row.Add(RunScreens.Text(bunny.Title, "best-bunny"));
            row.Add(RunScreens.Text(run.Splats == 1 ? "1 splat" : $"{run.Splats} splats", "best-splats"));
            row.Add(RunScreens.Text(RunScreens.Clock(run.Seconds), "best-clock"));
            return row;
        }
    }
}

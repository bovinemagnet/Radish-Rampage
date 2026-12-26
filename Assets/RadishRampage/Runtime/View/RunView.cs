using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage
{
    /// <summary>Draws everything in a run apart from Radish: the crowd, friends, weapons, crumbs, gate, boss and splats.</summary>
    // After the camera has moved, so what is out of sight is right for this frame.
    [DefaultExecutionOrder(60)]
    public sealed class RunView : MonoBehaviour
    {
        private const int MostSplatsPerFrame = 14;
        private const int BitsPerSplat = 9;
        private const float MoveRingSeconds = 0.35f;
        private const float RidgeFade = 1.2f;
        private const float EarthSeconds = 0.05f;
        private const float TearSeconds = 0.09f;
        private const float ThrownHeight = 4.5f;
        private const float StalkStepsPerSecond = 3.5f;
        private const float RushStepsPerSecond = 9f;
        private const int Zeds = 3;
        private const int Hearts = 3;
        // Anything this near the camera hides Radish, and it is never near enough to her to matter.
        private const float CrowdTooNear = 3f;
        private const float CrowdFullSize = 5f;
        private const float ShrineWidth = 1.2f;
        private const float ChestWidth = 0.7f;
        // How big a thrown thing may be drawn beside Radish, and how much bigger for every metre away.
        private const float ArmsLength = 0.6f;
        private const float GrowsPerMetre = 0.45f;

        private static readonly Color GrassColour = new Color(0.42f, 0.72f, 0.3f);
        private static readonly Color EarthColour = new Color(0.48f, 0.32f, 0.2f);
        private static readonly Color TearColour = new Color(0.45f, 0.78f, 1f);
        private static readonly Color PooColour = new Color(0.42f, 0.27f, 0.15f);

        [SerializeField] private RunDriver _driver;
        [SerializeField] private HillWorld _world;
        [SerializeField] private FollowCamera _camera;
        [SerializeField] private TouchOverlay _overlay;
        [SerializeField] private Material _material;
        [SerializeField] private Mesh _crumbMesh;
        [SerializeField] private Material _crumbMaterial;
        [SerializeField] private Mesh _dropping;
        [SerializeField] private Mesh _hole;
        [SerializeField] private Mesh _molehill;
        [SerializeField] private Mesh _chest;
        [SerializeField] private Mesh _openChest;
        [SerializeField] private Mesh _shrine;
        [SerializeField] private Transform _gate;
        [SerializeField] private Transform _boss;
        [SerializeField] private GroundRing _bossRing;
        [SerializeField] private Mesh _zed;
        [SerializeField] private Mesh _heart;
        [SerializeField] private GroundRing _moveRing;
        [SerializeField] private GroundRing _shrineRing;
        [SerializeField] private ParticleSystem _salad;
        [SerializeField] private ParticleSystem _dust;

        private readonly Matrix4x4[] _matrices = new Matrix4x4[1023];
        private readonly Sight _sight = new Sight();
        private Camera _eye;
        private float _roll;
        private float _nextBossEarth;
        private MeshFilter _bossShape;
        private MeshRenderer _bossSkin;
        private Material _seeThrough;
        // On the title a speck of him is drawn with and without a hole, so that neither is new to the phone in the middle of
        // a run. The camera begins with the hole. See FollowCamera.
        private int _framesToPractise = 6;
        // Seconds of play, so that nobody trots on the spot while the cards are open.
        private float _bossClock;
        private BossMood _lastMood;
        private float _heartClock;
        private Run _shownRun;
        private Bunny[] _bunnies;

        /// <summary>What there is to remember about one bunny from frame to frame.</summary>
        private sealed class Bunny
        {
            public RunPlayer Player;
            /// <summary>Null for the bunny on this phone, who is in the scene already.</summary>
            public FriendRabbit Friend;
            public RabbitView Body;
            public GroundRing Ring;
            public float RingLeft;
            public float RingReach;
            // How much is left of the earth pushed up along the last tunnel. It settles once she is out.
            public float RidgeLeft;
            public bool CavedIn;
            public float NextEarth;
            public float NextTear;
            public bool LeftEye;
            // 1 while somebody is gazing, and in between as the hearts come and go.
            public float Gazed;

            public bool IsMine => Friend == null;
        }

        private void Start()
        {
            _driver.RunStarted += Restart;
            _eye = _camera.GetComponent<Camera>();
            _bossShape = _boss.GetComponent<MeshFilter>();
            _bossSkin = _boss.GetComponent<MeshRenderer>();
            _seeThrough = _bossSkin.sharedMaterial;
        }

        private void OnDestroy() => _driver.RunStarted -= Restart;

        private void Restart()
        {
            _salad.Clear();
            _dust.Clear();
            _roll = 0f;
            if (_bunnies != null)
                foreach (Bunny gone in _bunnies)
                {
                    if (gone.IsMine) continue;
                    Destroy(gone.Friend.gameObject);
                    Destroy(gone.Ring.gameObject);
                }
            _shownRun = _driver.Run;
            var here = new List<RabbitSource> { _driver };
            _bunnies = _shownRun.Players.Select(player =>
            {
                if (player == _shownRun.Me) return new Bunny { Player = player, Ring = _moveRing };
                FriendRabbit friend = FriendRabbit.Stand(_driver, player, here.ToArray());
                here.Add(friend);
                return new Bunny { Player = player, Ring = Instantiate(_moveRing), Friend = friend };
            }).ToArray();
            foreach (Bunny bunny in _bunnies) bunny.Body = (bunny.IsMine ? _driver : (RabbitSource)bunny.Friend).GetComponent<RabbitView>();
        }

        private void LateUpdate()
        {
            Run run = _driver.Run;
            if (run != _shownRun) Restart();
            var draw = new RenderParams(_material)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * _world.Ground.HalfSize * 2f),
                shadowCastingMode = ShadowCastingMode.On,
                receiveShadows = true
            };

            _sight.Look(_eye);
            DrawCrowd(run, draw);
            DrawCrumbs(run, draw);
            DrawPatches(run, draw);
            foreach (Bunny bunny in _bunnies)
            {
                if (bunny.Player.HasLeft)
                {
                    bunny.Ring.Hide();
                    continue;
                }
                DrawProjectiles(bunny.Player, draw);
                DrawDroppings(bunny.Player, draw);
                DrawTunnel(bunny, draw);
                Weep(bunny);
                KickUp(bunny);
            }
            // As big as she is, so these have the hole that a boss has.
            RenderParams seeThrough = draw;
            seeThrough.material = _seeThrough;
            DrawChests(run, seeThrough);
            DrawShrines(run, seeThrough);
            ShowGate(run);
            ShowBoss(run);
            _heartClock += _driver.DeltaTime;
            if (_driver.Stepped) Celebrate(run);
            foreach (Bunny bunny in _bunnies)
            {
                if (bunny.Player.HasLeft) continue;
                DrawHearts(bunny);
                if (_driver.Stepped) Celebrate(bunny);
                ShowRing(run, bunny);
            }
            _overlay.ThumpCharge = run.ThumpCharge;
        }

        private void DrawCrowd(Run run, in RenderParams draw)
        {
            NativeArray<Matrix4x4> poses = run.Swarm.PosesByKind;
            for (int kind = 0; kind < _driver.Content.Enemies.Length; kind++)
            {
                (int start, int count) = run.Swarm.RangeOf(kind);
                int seen = 0;
                for (int i = start; i < start + count; i++)
                {
                    Vector3 place = poses[i].GetPosition();
                    float size = OutOfTheWay(place, 0f);
                    if (size > 0f && _sight.Sees(place)) _matrices[seen++] = size < 1f ? poses[i] * Matrix4x4.Scale(Vector3.one * size) : poses[i];
                }
                if (seen > 0) Graphics.RenderMeshInstanced(draw, _driver.Content.Enemies[kind].Mesh, 0, _matrices, seen);
            }
        }

        /// <summary>How much of its size to draw something at, so that nothing right by the camera hides Radish.</summary>
        private float OutOfTheWay(Vector3 place, float radius) =>
            math.saturate(math.unlerp(CrowdTooNear, CrowdFullSize, Vector3.Distance(place, _eye.transform.position) - radius));

        private void DrawProjectiles(RunPlayer bunny, in RenderParams draw)
        {
            for (int slot = 0; slot < bunny.Loadout.Weapons.Count; slot++)
            {
                WeaponData weapon = bunny.Weapon(slot);
                bool plants = weapon.Planted != null;
                if (plants) DrawProjectiles(bunny, draw, slot, weapon, weapon.Planted, false);
                DrawProjectiles(bunny, draw, slot, weapon, weapon.Mesh, plants);
            }
        }

        private void DrawProjectiles(RunPlayer bunny, in RenderParams draw, int slot, WeaponData weapon, Mesh mesh, bool shots)
        {
            int count = 0;
            foreach (Projectile projectile in bunny.Projectiles)
                if (projectile.Slot == slot && projectile.IsShot == shots && count < _matrices.Length) _matrices[count++] = Pose(weapon, projectile);
            if (count > 0) Graphics.RenderMeshInstanced(draw, mesh, 0, _matrices, count);
        }

        private Matrix4x4 Pose(WeaponData weapon, in Projectile projectile)
        {
            float2 p = projectile.Position;
            bool planted = weapon.Planted != null && !projectile.IsShot;
            bool print = weapon.Behaviour == WeaponBehaviour.Trail;
            float height = _world.Ground.Height(p) + (planted ? 0f : weapon.DrawHeight);
            float size = planted ? 1f : projectile.Radius;
            // A bin rolls away from Radish's feet, so with Giant Seeds it hits wider than it is drawn. Any bigger hides her.
            if (weapon.Behaviour == WeaponBehaviour.Roll) size = math.min(size, 1.05f);
            // The same goes for anything big that is right beside her. It leaves from an arm's length away, and grows as it goes.
            if (!print && !planted) size = math.min(size, GrowsPerMetre * math.max(0.02f, math.distance(p, ((float3)_driver.State.Position).xz) - ArmsLength));
            float heading = print ? p.x * 97f + p.y * 53f : math.degrees(math.atan2(projectile.Velocity.x, projectile.Velocity.y));
            Quaternion turn = Quaternion.Euler(0f, heading + (planted ? 0f : projectile.Age * weapon.Spin), 0f);

            // Things that stay put pop up, and shrink away at the end.
            if (print || planted || weapon.Behaviour == WeaponBehaviour.Strike)
                size *= math.max(0.01f, math.saturate((projectile.Stats.Lifetime - projectile.Age) * 2.5f) * math.saturate(projectile.Age * 10f));
            if (print || weapon.Behaviour == WeaponBehaviour.Roll) turn = Lean(p, print ? projectile.Radius : 0.5f) * turn;
            var place = new Vector3(p.x, height, p.y);
            return Matrix4x4.TRS(place, turn, Vector3.one * (size * math.max(0.01f, OutOfTheWay(place, size))));
        }

        private void DrawCrumbs(Run run, RenderParams draw)
        {
            draw.material = _crumbMaterial;
            IReadOnlyList<Crumb> crumbs = run.Crumbs;
            int count = 0;
            for (int i = 0; i < crumbs.Count && count < _matrices.Length; i++)
            {
                Crumb crumb = crumbs[i];
                var place = new Vector3(crumb.Position.x, crumb.Height, crumb.Position.y);
                if (!_sight.Sees(place)) continue;
                float bob = crumb.Pull > 0f ? 0f : math.sin(Time.time * 4f + i) * 0.08f;
                float size = math.min(1f + 0.15f * (crumb.Worth - 1), 2.2f);
                _matrices[count++] = Matrix4x4.TRS(place + Vector3.up * bob, Quaternion.Euler(0f, Time.time * 120f + i * 40f, 0f), Vector3.one * size);
            }
            if (count > 0) Graphics.RenderMeshInstanced(draw, _crumbMesh, 0, _matrices, count);
        }

        private void DrawDroppings(RunPlayer bunny, in RenderParams draw)
        {
            int count = bunny.Droppings.Count;
            for (int i = 0; i < count; i++)
            {
                float2 p = bunny.Droppings[i];
                // A little throb, to say that these are not just for show.
                float size = 1f + 0.12f * math.sin(Time.time * 7f + i * 1.3f);
                _matrices[i] = Matrix4x4.TRS(new Vector3(p.x, _world.Ground.Height(p), p.y), Quaternion.Euler(0f, p.x * 97f + p.y * 53f, 0f), Vector3.one * size);
            }
            if (count > 0) Graphics.RenderMeshInstanced(draw, _dropping, 0, _matrices, count);
        }

        private void DrawPatches(Run run, in RenderParams draw)
        {
            for (int kind = 0; kind < _driver.Content.Enemies.Length; kind++)
            {
                PatchStats leaves = _driver.Content.Enemies[kind].Leaves;
                int count = 0;
                foreach (Patch patch in run.Patches)
                {
                    if (patch.Kind != kind || run.Flown(patch) < 1f || !_sight.Sees(OnGround(patch.Place))) continue;
                    if (leaves.Flight > 0f && patch.Age < leaves.Flight + _driver.DeltaTime) Burst(patch.Place, _driver.Content.Enemies[kind].Salad, BitsPerSplat, 1f);
                    // Fire licks, and a cloud breathes.
                    float height = leaves.Hurts ? 1f + 0.3f * math.sin(patch.Age * 19f + patch.Place.x * 5f) : 1f + 0.15f * math.sin(patch.Age * 4f);
                    float size = leaves.Radius * math.max(0.01f, run.Grown(patch) * OutOfTheWay(OnGround(patch.Place), leaves.Radius));
                    _matrices[count++] = Lying(patch.Place, size) * Matrix4x4.Scale(new Vector3(1f, height, 1f));
                }
                if (count > 0) Graphics.RenderMeshInstanced(draw, leaves.Mesh, 0, _matrices, count);
                if (leaves.Flight > 0f) DrawThrown(run, draw, kind, leaves);
            }
        }

        /// <summary>A ring where it will land, a second that has filled the first by the time it does, and the thing itself.</summary>
        private void DrawThrown(Run run, in RenderParams draw, int kind, in PatchStats leaves)
        {
            int marks = 0;
            foreach (Patch patch in run.Patches)
            {
                float flown = run.Flown(patch);
                if (patch.Kind != kind || flown >= 1f) continue;
                _matrices[marks++] = Lying(patch.Place, leaves.Radius);
                _matrices[marks++] = Lying(patch.Place, leaves.Radius * math.max(0.05f, flown));
                Vector3 place = Vector3.Lerp(OnGround(patch.From) + Vector3.up, OnGround(patch.Place), flown) + Vector3.up * (ThrownHeight * 4f * flown * (1f - flown));
                Graphics.RenderMesh(draw, leaves.Thrown, 0, Matrix4x4.TRS(place, Quaternion.Euler(patch.Age * 420f, patch.From.x * 90f, 0f), Vector3.one));
            }
            if (marks > 0) Graphics.RenderMeshInstanced(draw, leaves.Mark, 0, _matrices, marks);
        }

        /// <summary>A puff or two wherever paws come down, and a ring of them under a jump.</summary>
        private void KickUp(Bunny bunny)
        {
            float hard = bunny.Body.TakeFootfall();
            if (bunny.Player.Radish.Sliding && _driver.Moving) hard = math.max(hard, 0.6f);
            if (hard == 0f || bunny.Player.DigDepth > 0f) return;
            RabbitState radish = bunny.Player.Radish;
            var back = new Vector3(-radish.Velocity.x, 0f, -radish.Velocity.z);
            int puffs = hard > 1.5f ? 11 : hard < 1f ? 1 : 3;
            for (int i = 0; i < puffs; i++)
            {
                Vector3 round = Quaternion.Euler(0f, (i + UnityEngine.Random.value) * 360f / puffs, 0f) * Vector3.forward;
                float size = UnityEngine.Random.Range(0.75f, 1.2f) * math.min(0.8f + hard * 0.2f, 1.7f);
                _dust.Emit(new ParticleSystem.EmitParams
                {
                    position = bunny.Body.transform.position + round * (0.12f * hard) + Vector3.up * 0.04f,
                    velocity = round * (0.38f * hard) + back * 0.08f + Vector3.up * (0.35f + UnityEngine.Random.value * 0.4f),
                    startColor = _driver.Run.MapKind.Look.Dust,
                    startSize = 0.36f * size,
                    startLifetime = 0.36f * size
                }, 1);
            }
        }

        /// <summary>When her eyes are watering, a tear from each eye, one after the other.</summary>
        private void Weep(Bunny bunny)
        {
            bunny.NextTear -= _driver.DeltaTime;
            if (!bunny.Player.IsSlowed || bunny.NextTear > 0f || !_driver.Moving) return;
            bunny.NextTear = TearSeconds;
            bunny.LeftEye = !bunny.LeftEye;
            _salad.Emit(new ParticleSystem.EmitParams
            {
                position = (Vector3)bunny.Player.Radish.Position + Vector3.up * 1.15f + _eye.transform.right * (bunny.LeftEye ? -0.3f : 0.3f),
                velocity = _eye.transform.right * (bunny.LeftEye ? -2.2f : 2.2f) + Vector3.up * 2.6f,
                startColor = TearColour,
                startSize = 0.2f,
                startLifetime = 0.5f
            }, 1);
        }

        private void DrawTunnel(Bunny bunny, in RenderParams draw)
        {
            RunPlayer player = bunny.Player;
            float2 radish = player.Radish.Position.xz;
            bunny.NextEarth -= _driver.DeltaTime;
            if (player.DigDepth > 0f && bunny.NextEarth <= 0f && _driver.Moving)
            {
                bunny.NextEarth = EarthSeconds;
                Burst(radish, EarthColour, player.IsUnder ? 2 : 5, player.IsUnder ? 0.5f : 0.9f);
            }

            if (player.DigDepth > 0f && !player.IsUnder)
            {
                bunny.RidgeLeft = 0f;
                Graphics.RenderMesh(draw, _hole, 0, Lying(radish, player.DigDepth));
                return;
            }
            if (player.IsUnder)
            {
                bunny.RidgeLeft = 1f;
                bunny.CavedIn = false;
                Graphics.RenderMesh(draw, _molehill, 0, Lying(radish, 1.25f + 0.15f * math.sin(Time.time * 30f)));
            }
            else
            {
                bunny.RidgeLeft -= _driver.DeltaTime / RidgeFade;
                if (bunny.RidgeLeft <= 0f) return;
            }

            Graphics.RenderMesh(draw, _hole, 0, Lying(player.Hole, math.sqrt(bunny.RidgeLeft)));
            // A tunnel that has fallen in is a row of holes. One that has not is a row of little hills.
            float size = bunny.CavedIn ? 0.75f * math.sqrt(bunny.RidgeLeft) : 0.6f * bunny.RidgeLeft;
            for (int i = 0; i < player.Tunnel.Count; i++) _matrices[i] = Lying(player.Tunnel[i], size);
            Graphics.RenderMeshInstanced(draw, bunny.CavedIn ? _hole : _molehill, 0, _matrices, player.Tunnel.Count);
        }

        /// <summary>Flat on the ground, slope and all, and turned a different way in each place.</summary>
        private Matrix4x4 Lying(float2 place, float size)
        {
            Quaternion turn = Lean(place, 1f) * Quaternion.Euler(0f, place.x * 97f + place.y * 53f, 0f);
            return Matrix4x4.TRS(new Vector3(place.x, _world.Ground.Height(place), place.y), turn, Vector3.one * size);
        }

        /// <summary>How a flat thing lies on a slope. Beside a wall or on a ridge it goes by the side that is more level.</summary>
        private Quaternion Lean(float2 place, float reach)
        {
            return Quaternion.FromToRotation(Vector3.up, new Vector3(-Rise(new float2(reach, 0f)), reach, -Rise(new float2(0f, reach))));

            float Rise(float2 step)
            {
                float here = _world.Ground.Height(place);
                float ahead = _world.Ground.Height(place + step) - here, behind = here - _world.Ground.Height(place - step);
                return math.abs(ahead) < math.abs(behind) ? ahead : behind;
            }
        }

        private void DrawChests(Run run, in RenderParams draw)
        {
            for (int i = 0; i < run.Map.Chests.Length; i++)
            {
                Vector3 place = OnGround(run.Map.Chests[i]);
                float size = OutOfTheWay(place, ChestWidth);
                if (size == 0f || !_sight.Sees(place)) continue;
                float hop = run.IsChestOpen(i) ? 0f : math.max(0f, math.sin(Time.time * 5f + i) - 0.6f) * 0.5f;
                DrawBig(draw, run.IsChestOpen(i) ? _openChest : _chest, StandAt(run.Map.Chests[i], hop, 1f) * Matrix4x4.Scale(Vector3.one * size));
            }
        }

        private void DrawBig(in RenderParams draw, Mesh thing, in Matrix4x4 place)
        {
            Graphics.RenderMesh(draw, thing, 0, place);
            _camera.LookPast(thing, place);
        }

        private void DrawShrines(Run run, in RenderParams draw)
        {
            int nearest = 0;
            for (int i = 0; i < run.Map.Shrines.Length; i++)
            {
                if (math.distancesq(run.Map.Shrines[i], run.Radish.Position.xz) < math.distancesq(run.Map.Shrines[nearest], run.Radish.Position.xz)) nearest = i;
                float charge = run.ShrineCharge(i);
                // Shakes as it wakes, and slumps once it has been used.
                float hop = charge > 0f && charge < 1f ? math.abs(math.sin(Time.time * 30f)) * 0.2f * charge : 0f;
                Vector3 place = OnGround(run.Map.Shrines[i]);
                float size = OutOfTheWay(place, ShrineWidth);
                if (size > 0f && _sight.Sees(place)) DrawBig(draw, _shrine, StandAt(run.Map.Shrines[i], hop, charge >= 1f ? 0.65f : 1f) * Matrix4x4.Scale(Vector3.one * size));
            }

            float awake = run.ShrineCharge(nearest);
            if (awake >= 1f)
            {
                _shrineRing.Hide();
                return;
            }
            Color calm = new Color(1f, 0.79f, 0.24f, 0.8f), angry = new Color(1f, 0.3f, 0.2f, 1f);
            _shrineRing.Show(_world.Ground, run.Map.Shrines[nearest], _driver.Content.Tuning.ShrineRadius * (1f - awake * 0.7f), Color.Lerp(calm, angry, awake));
        }

        /// <summary>Stands a model on the ground, turned towards the camera's side of the map.</summary>
        private Matrix4x4 StandAt(float2 place, float hop, float height) =>
            Matrix4x4.TRS(OnGround(place) + Vector3.up * hop, Quaternion.Euler(0f, 180f + place.x * 3f, 0f), new Vector3(1f, height, 1f));

        private Vector3 OnGround(float2 place) => new Vector3(place.x, _world.Ground.Height(place), place.y);

        private void ShowGate(Run run)
        {
            _gate.gameObject.SetActive(!run.GateOpen);
            _gate.position = new Vector3(run.Gate.x, _world.Ground.Height(run.Gate), run.Gate.y);
            Vector3 towards = _driver.transform.position - _gate.position;
            _gate.rotation = Quaternion.Euler(0f, math.degrees(math.atan2(towards.x, towards.z)), 0f);
        }

        private void ShowBoss(Run run)
        {
            Boss boss = run.Boss;
            BossData kind = run.BossKind;
            bool there = boss != null && (boss.Mood != BossMood.Defeated || kind.Nap != null);
            _boss.gameObject.SetActive(there);
            if (!there)
            {
                if (_framesToPractise-- > 0)
                {
                    _boss.gameObject.SetActive(true);
                    _boss.localScale = Vector3.one * 0.001f;
                    _boss.position = _eye.transform.position + _eye.transform.forward;
                }
                _bossRing.Hide();
                return;
            }

            BossMove move = boss.Move;
            if (_lastMood == BossMood.Act && boss.Mood != BossMood.Act && (move.Trick == BossTrick.Leap || move.Trick == BossTrick.Burrow))
            {
                _camera.Shake(1f);
                if (move.Trick == BossTrick.Burrow) Burst(boss.Position, EarthColour, 40, 1.8f);
            }
            _lastMood = boss.Mood;
            if (boss.IsUnder)
            {
                ShowBurrow(boss);
                return;
            }

            // The garden stands still when she has won, but he snores on.
            _bossClock += boss.Mood == BossMood.Defeated ? Time.deltaTime : _driver.DeltaTime;
            bool rolls = kind.Steps.Length == 0;
            float lean = 0f, sway = 0f, squash = 1f + math.sin(Time.time * 6f) * 0.03f;
            Mesh pose = kind.Mesh;
            switch (boss.Mood)
            {
                case BossMood.Stalk:
                    if (!rolls) pose = Stepping(kind, StalkStepsPerSecond);
                    break;
                case BossMood.WindUp:
                    sway = math.sin(Time.time * 50f) * 3f;
                    if (move.Ready != null) pose = move.Ready;
                    else if (move.Trick == BossTrick.Rush) lean = -25f;
                    else squash = 0.7f;
                    break;
                case BossMood.Act:
                    if (move.Doing != null) pose = move.Doing;
                    else if (move.Trick == BossTrick.Rush && !rolls) pose = Stepping(kind, RushStepsPerSecond);
                    else if (move.Trick == BossTrick.Rush)
                    {
                        _roll += _driver.DeltaTime * 700f;
                        lean = _roll;
                    }
                    break;
                case BossMood.Dizzy:
                    sway = math.sin(Time.time * 7f) * 14f;
                    break;
                case BossMood.Defeated:
                    pose = kind.Nap;
                    squash = 1f + math.sin(Time.time * 1.8f) * 0.05f;
                    break;
            }
            _bossShape.sharedMesh = pose;

            float2 p = boss.Position;
            // Roll about the middle of the marrow rather than its foot.
            Quaternion turn = Quaternion.Euler(0f, math.degrees(math.atan2(boss.Heading.x, boss.Heading.y)), 0f) * Quaternion.Euler(lean, 0f, sway);
            Vector3 middle = new Vector3(0f, rolls && boss.Mood == BossMood.Act && move.Trick == BossTrick.Rush ? 1.25f * boss.Radius : 0f, 0f);
            Vector3 foot = new Vector3(p.x, _world.Ground.Height(p) + boss.Air, p.y);
            _boss.SetPositionAndRotation(foot + middle - turn * middle, turn);
            _boss.localScale = new Vector3(boss.Radius / math.sqrt(squash), boss.Radius * squash, boss.Radius / math.sqrt(squash));

            _camera.LookPast(pose, _boss.localToWorldMatrix);
            // From inside the marrow, all there is to see is the inside of his dark edge. The others do not fill their boxes.
            float inside = rolls ? CameraOrbit.Inside(pose.bounds, _boss.localToWorldMatrix, _eye.transform.position) : 0f;
            // A copy of the paint, so that the crates do not fade with him.
            FollowCamera.Fade(_bossSkin.material, inside);
            _bossSkin.shadowCastingMode = inside == 1f ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;

            if (boss.Mood == BossMood.Defeated) Snore(_boss.TransformPoint(new Vector3(0f, 1.3f, 0.9f)), boss.Radius);

            if (boss.RingRadius > 0f) _bossRing.Show(_world.Ground, boss.RingCentre, boss.RingRadius, new Color(1f, 0.35f, 0.2f, 0.95f));
            else _bossRing.Hide();
        }

        /// <summary>A molehill going along. Once it stops and shakes, the circle is where not to be.</summary>
        private void ShowBurrow(Boss boss)
        {
            _boss.gameObject.SetActive(false);
            float wobble = boss.IsSurfacing ? 0.3f * math.sin(Time.time * 45f) : 0.1f * math.sin(Time.time * 30f);
            Graphics.RenderMesh(new RenderParams(_material) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true }, _molehill, 0, Lying(boss.Position, boss.Radius * (1.4f + wobble)));
            _nextBossEarth -= _driver.DeltaTime;
            if (_nextBossEarth <= 0f && _driver.Moving)
            {
                _nextBossEarth = EarthSeconds;
                Burst(boss.Position, EarthColour, 4, boss.IsSurfacing ? 1.3f : 0.9f);
            }
            if (boss.IsSurfacing) _bossRing.Show(_world.Ground, boss.Position, boss.SurfaceReach, new Color(1f, 0.35f, 0.2f, 0.95f));
            else _bossRing.Hide();
        }

        /// <summary>Letters floating up, so that nobody thinks he is hurt.</summary>
        private void Snore(Vector3 head, float size)
        {
            for (int i = 0; i < Zeds; i++)
            {
                float t = math.frac(_bossClock * 0.35f + i / (float)Zeds);
                Vector3 place = head + (_eye.transform.right * (0.6f + t + math.sin(t * 6f) * 0.15f) + Vector3.up * t * 1.4f) * size;
                float grown = size * 0.45f * math.sin(math.PI * math.sqrt(t));
                Graphics.RenderMesh(new RenderParams(_material), _zed, 0, Matrix4x4.TRS(place, _eye.transform.rotation, Vector3.one * grown));
            }
        }

        /// <summary>Hearts floating up from the bunny, so that a player can see who has slowed down, and why.</summary>
        private void DrawHearts(Bunny bunny)
        {
            bunny.Gazed = Mathf.MoveTowards(bunny.Gazed, bunny.Player.IsGazedAt ? 1f : 0f, _driver.DeltaTime * 3f);
            if (bunny.Gazed <= 0f) return;
            Vector3 head = (Vector3)bunny.Player.Radish.Position + Vector3.up * 1.6f;
            for (int i = 0; i < Hearts; i++)
            {
                float t = math.frac(_heartClock * 0.6f + i / (float)Hearts);
                Vector3 place = head + _eye.transform.right * ((i - 1) * 0.4f + math.sin(t * 6f + i) * 0.12f) + Vector3.up * t * 0.9f;
                Graphics.RenderMesh(new RenderParams(_material), _heart, 0, Matrix4x4.TRS(place, _eye.transform.rotation, Vector3.one * (0.34f * bunny.Gazed * math.sin(math.PI * math.sqrt(t)))));
            }
        }

        /// <summary>One of the two steps, in turn.</summary>
        private Mesh Stepping(BossData kind, float perSecond) => kind.Steps[(int)(_bossClock * perSecond) % kind.Steps.Length];

        private void Celebrate(Run run)
        {
            RunEvents events = run.Events;
            if ((events & RunEvents.BossBeaten) != 0 && run.BossKind.Nap != null)
            {
                _camera.Shake(0.6f);
                Burst(run.Boss.Position, run.BossKind.Salad, 40, 1.6f);
            }
            if ((events & (RunEvents.BossWoke | RunEvents.ShrineWoke)) != 0) _camera.Shake(1f);

            int shown = 0;
            foreach (Splat splat in run.Splats)
            {
                bool boss = splat.Kind == Run.BossSplat;
                if (boss) _camera.Shake(1.3f);
                else if (++shown > MostSplatsPerFrame) continue;
                Color colour = boss ? run.BossKind.Salad : _driver.Content.Enemies[splat.Kind].Salad;
                Burst(splat.Position, colour, boss ? 160 : BitsPerSplat, boss ? 3f : 1f);
            }
        }

        /// <summary>What one bunny did, or what was done to her. Only her own player's camera shakes.</summary>
        private void Celebrate(Bunny bunny)
        {
            RunPlayer player = bunny.Player;
            RunEvents events = player.Events;
            if ((events & RunEvents.Hurt) != 0) Shake(bunny, 0.7f);
            if ((events & RunEvents.Snooze) != 0) Shake(bunny, 1f);
            if ((events & RunEvents.Thump) != 0) StartRing(bunny, player.Tuning.ThumpRadius, 0.8f);
            if ((events & RunEvents.Twist) != 0) StartRing(bunny, player.Tuning.TwistRadius, 0f);
            if ((events & RunEvents.Dug) != 0) Burst(player.Hole, EarthColour, 24, 1f);
            if ((events & RunEvents.PoppedUp) != 0)
            {
                StartRing(bunny, Run.ShoveReach, 0.4f);
                Burst(player.Radish.Position.xz, EarthColour, 32, 1.4f);
            }
            if ((events & RunEvents.CavedIn) != 0)
            {
                bunny.CavedIn = true;
                bunny.RidgeLeft = 1f;
                Shake(bunny, 0.5f);
                foreach (float2 place in player.Tunnel) Burst(place, EarthColour, 4, 0.9f);
            }
            if ((events & RunEvents.Plop) != 0) Burst(player.Radish.Position.xz, GrassColour, 5, 0.6f);
            foreach (float2 burst in player.Bursts)
            {
                Shake(bunny, 0.25f);
                Burst(burst, PooColour, 26, 1.5f);
            }
            foreach (float2 pop in player.Pops) Burst(pop, Color.white, 6, 0.6f);
        }

        private void Shake(Bunny bunny, float amount)
        {
            if (bunny.IsMine) _camera.Shake(amount);
        }

        /// <summary>Bursts a vegetable into salad.</summary>
        private void Burst(float2 position, Color colour, int bits, float size)
        {
            var origin = new Vector3(position.x, _world.Ground.Height(position) + 0.5f * size, position.y);
            for (int i = 0; i < bits; i++)
            {
                Vector3 direction = UnityEngine.Random.insideUnitSphere;
                direction.y = math.abs(direction.y) + 0.4f;
                _salad.Emit(new ParticleSystem.EmitParams
                {
                    position = origin + direction * 0.3f * size,
                    velocity = direction * (5f + 2f * size),
                    startColor = Color.Lerp(colour, i % 3 == 0 ? Color.white : colour * 0.75f, 0.35f),
                    startSize = UnityEngine.Random.Range(0.12f, 0.28f) * math.sqrt(size),
                    startLifetime = UnityEngine.Random.Range(0.45f, 0.9f) * math.sqrt(size),
                    rotation3D = UnityEngine.Random.insideUnitSphere * 180f
                }, 1);
            }
        }

        private void StartRing(Bunny bunny, float reach, float shake)
        {
            bunny.RingLeft = MoveRingSeconds;
            bunny.RingReach = reach;
            Shake(bunny, shake);
        }

        /// <summary>A ring that spreads from a thump or a twist, or one that closes round a bunny who is being helped up.</summary>
        private void ShowRing(Run run, Bunny bunny)
        {
            float2 place = bunny.Player.Radish.Position.xz;
            if (bunny.Player.IsDown && run.Phase != RunPhase.Over)
            {
                Color colour = ThreatArrows.HelpColour;
                colour.a = 0.75f + 0.25f * math.sin(Time.time * 6f);
                bunny.Ring.Show(_world.Ground, place, Run.HelpReach * (1f - 0.7f * bunny.Player.Helped), colour);
                return;
            }
            bunny.RingLeft -= _driver.DeltaTime;
            if (bunny.RingLeft <= 0f)
            {
                bunny.Ring.Hide();
                return;
            }
            float t = 1f - bunny.RingLeft / MoveRingSeconds;
            bunny.Ring.Show(_world.Ground, place, math.lerp(0.5f, bunny.RingReach, math.sqrt(t)), new Color(1f, 0.95f, 0.6f, 1f - t * t));
        }
    }
}

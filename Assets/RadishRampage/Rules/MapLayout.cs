using System;
using System.Collections.Generic;

namespace RadishRampage.Rules
{
    /// <summary>A point on the map, in whole metres from its south-west corner.</summary>
    public readonly struct MapPoint
    {
        public readonly int X;
        public readonly int Z;

        public MapPoint(int x, int z)
        {
            X = x;
            Z = z;
        }
    }

    /// <summary>
    /// A whole map, snapped together from drawn pieces. Built only from whole numbers, so one seed gives
    /// exactly the same map on every phone.
    /// </summary>
    public sealed class MapLayout
    {
        public const int SlotsPerSide = 4;
        public const int TilesPerSide = SlotsPerSide * MapPiece.Side;
        public const int MetresPerTile = 4;
        public const int PointsPerSide = TilesPerSide * MetresPerTile + 3;
        public const int ChestCount = 10;
        public const int ShrineCount = 4;

        private const ulong PieceStream = 10;
        private const ulong PlaceStream = 11;
        private const int MillimetresPerLevel = 1500;
        private const int FenceHeight = 5000;
        // Puts the middle of every tile in the middle of a square of the crowd's flow field, so a gap one
        // tile wide in a drawing is a gap the crowd can get through.
        private const int TileMiddle = 3;

        private readonly int[] _levels = new int[TilesPerSide * TilesPerSide];
        // The height of the rock on each tile, or 0.
        private readonly int[] _rocks = new int[TilesPerSide * TilesPerSide];

        private MapLayout() { }

        public MapPoint Start { get; private set; }
        public MapPoint Gate { get; private set; }
        public MapPoint[] Chests { get; private set; }
        public MapPoint[] Shrines { get; private set; }

        /// <summary>Height of every point in millimetres, row by row from the south-west corner.</summary>
        public int[] Heights { get; private set; }

        public static MapLayout Build(MapPiece start, IReadOnlyList<MapPiece> pieces, ulong seed)
        {
            if (pieces.Count == 0) throw new ArgumentException("A map needs at least one piece", nameof(pieces));

            var map = new MapLayout();
            var random = new SeededRandom(seed, PieceStream);
            int startSlot = 1 + random.NextInt(SlotsPerSide - 2);
            var chests = new List<MapPoint>();
            var shrines = new List<MapPoint>();
            var gates = new List<MapPoint>();
            var bag = new List<int>();

            for (int slot = 0; slot < SlotsPerSide * SlotsPerSide; slot++)
            {
                if (slot == startSlot)
                {
                    map.Start = map.Place(start, slot, 0, ref random)['r'][0];
                    continue;
                }

                // Every piece is used once before any comes back.
                if (bag.Count == 0)
                    for (int i = 0; i < pieces.Count; i++) bag.Add(i);
                int pick = random.NextInt(bag.Count);
                MapPiece piece = pieces[bag[pick]];
                bag.RemoveAt(pick);

                Dictionary<char, List<MapPoint>> marks = map.Place(piece, slot, random.NextInt(8), ref random);
                chests.Add(Any(marks['c'], ref random));
                shrines.Add(Any(marks['s'], ref random));
                // Only the far half, so finding the boss takes some exploring.
                if (slot / SlotsPerSide >= SlotsPerSide / 2) gates.Add(Any(marks['g'], ref random));
            }

            var places = new SeededRandom(seed, PlaceStream);
            map.Gate = Any(gates, ref places);
            map.Chests = Some(chests, ChestCount, ref places);
            map.Shrines = Some(shrines, ShrineCount, ref places);
            map.SetHeights();
            return map;
        }

        /// <summary>A number that differs if anything at all about two maps differs.</summary>
        public ulong Fingerprint()
        {
            ulong hash = 14695981039346656037UL;
            foreach (int height in Heights) Mix(height);
            foreach (MapPoint chest in Chests) MixPoint(chest);
            foreach (MapPoint shrine in Shrines) MixPoint(shrine);
            MixPoint(Start);
            MixPoint(Gate);
            return hash;

            void Mix(int value) => hash = unchecked((hash ^ (uint)value) * 1099511628211UL);

            void MixPoint(MapPoint point)
            {
                Mix(point.X);
                Mix(point.Z);
            }
        }

        /// <param name="turn">0 to 7: four quarter turns, then the same four mirrored.</param>
        private Dictionary<char, List<MapPoint>> Place(MapPiece piece, int slot, int turn, ref SeededRandom random)
        {
            var marks = new Dictionary<char, List<MapPoint>>();
            const int last = MapPiece.Side - 1;
            for (int z = 0; z < MapPiece.Side; z++)
            {
                for (int x = 0; x < MapPiece.Side; x++)
                {
                    int fromX = turn >= 4 ? last - x : x, fromZ = z;
                    for (int quarter = turn % 4; quarter > 0; quarter--) (fromX, fromZ) = (last - fromZ, fromX);

                    int tileX = slot % SlotsPerSide * MapPiece.Side + x;
                    int tileZ = slot / SlotsPerSide * MapPiece.Side + z;
                    _levels[tileZ * TilesPerSide + tileX] = piece.LevelAt(fromX, fromZ);

                    char tile = piece.TileAt(fromX, fromZ);
                    var centre = new MapPoint(tileX * MetresPerTile + TileMiddle, tileZ * MetresPerTile + TileMiddle);
                    if (tile == '#') _rocks[tileZ * TilesPerSide + tileX] = 4500 + random.NextInt(2000);
                    if (!marks.TryGetValue(tile, out List<MapPoint> same)) marks[tile] = same = new List<MapPoint>();
                    same.Add(centre);
                }
            }
            return marks;
        }

        private static MapPoint Any(List<MapPoint> from, ref SeededRandom random) => from[random.NextInt(from.Count)];

        private static MapPoint[] Some(List<MapPoint> from, int count, ref SeededRandom random)
        {
            var some = new MapPoint[count];
            for (int i = 0; i < count; i++)
            {
                int pick = random.NextInt(from.Count);
                some[i] = from[pick];
                from.RemoveAt(pick);
            }
            return some;
        }

        private void SetHeights()
        {
            // Straight slopes between tile centres first, 16 times too big, then two rounds of
            // smoothing that each add another 16 times. Dividing only once keeps the hills smooth.
            var heights = new int[PointsPerSide * PointsPerSide];
            for (int z = 0; z < PointsPerSide; z++)
            {
                for (int x = 0; x < PointsPerSide; x++)
                {
                    int alongX = Math.Max(0, x - TileMiddle), alongZ = Math.Max(0, z - TileMiddle);
                    int tileX = Math.Min(alongX / MetresPerTile, TilesPerSide - 1), tileZ = Math.Min(alongZ / MetresPerTile, TilesPerSide - 1);
                    int nextX = Math.Min(tileX + 1, TilesPerSide - 1), nextZ = Math.Min(tileZ + 1, TilesPerSide - 1);
                    int partX = alongX % MetresPerTile, partZ = alongZ % MetresPerTile;
                    int south = Level(tileX, tileZ) * (MetresPerTile - partX) + Level(nextX, tileZ) * partX;
                    int north = Level(tileX, nextZ) * (MetresPerTile - partX) + Level(nextX, nextZ) * partX;
                    heights[z * PointsPerSide + x] = MillimetresPerLevel * (south * (MetresPerTile - partZ) + north * partZ);
                }
            }
            heights = Smooth(Smooth(heights));
            for (int i = 0; i < heights.Length; i++) heights[i] /= 16 * 16 * 16;

            AddRocks(heights);

            Heights = heights;
        }

        /// <summary>
        /// Rocks that touch, even at a corner, join into one wall. The fence is a ring of them. Otherwise
        /// there would be gaps that Radish fits in and the crowd does not.
        /// </summary>
        private void AddRocks(int[] heights)
        {
            var raised = new int[heights.Length];
            for (int tileZ = 0; tileZ < TilesPerSide; tileZ++)
            {
                for (int tileX = 0; tileX < TilesPerSide; tileX++)
                {
                    int rock = Rock(tileX, tileZ);
                    if (rock == 0) continue;
                    int middleX = tileX * MetresPerTile + TileMiddle, middleZ = tileZ * MetresPerTile + TileMiddle;
                    for (int across = -1; across <= 1; across++)
                    {
                        for (int up = -1; up <= 1; up++) Raise(middleX + across, middleZ + up);
                        if (Rock(tileX + 1, tileZ) > 0) Raise(middleX + 2, middleZ + across);
                        if (Rock(tileX, tileZ + 1) > 0) Raise(middleX + across, middleZ + 2);
                    }
                    if (Rock(tileX + 1, tileZ + 1) > 0) Raise(middleX + 2, middleZ + 2);
                    if (Rock(tileX - 1, tileZ + 1) > 0) Raise(middleX - 2, middleZ + 2);

                    void Raise(int x, int z) => raised[z * PointsPerSide + x] = Math.Max(raised[z * PointsPerSide + x], rock);
                }
            }
            for (int z = 0; z < PointsPerSide; z++)
            {
                for (int x = 0; x < PointsPerSide; x++)
                {
                    // Behind the fence the bank carries on, level, to the edge of the world.
                    bool behind = Math.Min(x, z) < 2 || Math.Max(x, z) > PointsPerSide - 3;
                    heights[z * PointsPerSide + x] += behind ? FenceHeight : raised[z * PointsPerSide + x];
                }
            }
        }

        private int Rock(int tileX, int tileZ)
        {
            if (tileX < 0 || tileZ < 0 || tileX >= TilesPerSide || tileZ >= TilesPerSide) return 0;
            bool fence = tileX == 0 || tileZ == 0 || tileX == TilesPerSide - 1 || tileZ == TilesPerSide - 1;
            return fence ? FenceHeight : _rocks[tileZ * TilesPerSide + tileX];
        }

        private int Level(int tileX, int tileZ) => _levels[tileZ * TilesPerSide + tileX];

        private static int[] Smooth(int[] from)
        {
            var to = new int[from.Length];
            for (int z = 0; z < PointsPerSide; z++)
            {
                for (int x = 0; x < PointsPerSide; x++)
                {
                    int total = 0;
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nearX = Math.Min(Math.Max(x + dx, 0), PointsPerSide - 1);
                            int nearZ = Math.Min(Math.Max(z + dz, 0), PointsPerSide - 1);
                            total += from[nearZ * PointsPerSide + nearX] * (2 - Math.Abs(dx)) * (2 - Math.Abs(dz));
                        }
                    }
                    to[z * PointsPerSide + x] = total;
                }
            }
            return to;
        }
    }
}

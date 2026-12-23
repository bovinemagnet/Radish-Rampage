using System.Collections.Generic;

namespace RadishRampage.Rules
{
    /// <summary>
    /// One hand-drawn square of a map, as eight lines of eight characters with north at the top.
    /// Each character is a tile four metres wide.
    /// <code>
    /// .      flat ground        1 to 9  higher ground, 1.5 metres a step
    /// #      a tall rock        c  a chest    s  a shrine    g  the boss gate
    /// r      where Radish starts, only in a starting piece
    /// </code>
    /// Rocks that touch, even at a corner, join into one wall.
    /// Neighbouring tiles up to 2 steps apart are a slope anything can climb. 4 or more is a wall.
    /// </summary>
    public sealed class MapPiece
    {
        public const int Side = 8;
        public const int SteepestStep = 2;
        private const string Marks = "#csgr";

        private readonly char[] _tiles = new char[Side * Side];
        private readonly int[] _levels = new int[Side * Side];

        private MapPiece() { }

        public char TileAt(int x, int z) => _tiles[z * Side + x];
        public int LevelAt(int x, int z) => _levels[z * Side + x];

        /// <summary>Tiles holding a mark, as z * Side + x.</summary>
        public List<int> Find(char mark)
        {
            var found = new List<int>();
            for (int i = 0; i < _tiles.Length; i++)
                if (_tiles[i] == mark) found.Add(i);
            return found;
        }

        /// <summary>Reads a drawing, and says in plain words what is wrong with it.</summary>
        public static bool TryRead(string drawing, bool isStart, out MapPiece piece, out string problem)
        {
            piece = null;
            string[] lines = (drawing ?? "").Replace("\r", "").Trim('\n').Split('\n');
            if (lines.Length != Side)
            {
                problem = $"needs {Side} lines, but has {lines.Length}";
                return false;
            }

            var read = new MapPiece();
            for (int line = 0; line < Side; line++)
            {
                string text = lines[line].Trim();
                if (text.Length != Side)
                {
                    problem = $"line {line + 1} needs {Side} characters, but has {text.Length}";
                    return false;
                }
                for (int x = 0; x < Side; x++)
                {
                    char tile = text[x];
                    if (tile != '.' && !IsDigit(tile) && Marks.IndexOf(tile) < 0)
                    {
                        problem = $"line {line + 1} has a '{tile}', which means nothing";
                        return false;
                    }
                    bool edge = line == 0 || line == Side - 1 || x == 0 || x == Side - 1;
                    if (edge && tile != '.' && tile != '1' && tile != '2')
                    {
                        problem = $"line {line + 1} has a '{tile}' at the edge. Edges may only be . 1 or 2, so that pieces join up";
                        return false;
                    }
                    read._tiles[(Side - 1 - line) * Side + x] = tile;
                }
            }

            foreach (char mark in isStart ? "r" : "csg")
            {
                if (read.Find(mark).Count > 0) continue;
                problem = $"needs at least one '{mark}'";
                return false;
            }
            if (!isStart && read.Find('r').Count > 0)
            {
                problem = "has an 'r', which belongs only in a starting piece";
                return false;
            }

            read.SetLevels();
            int trapped = read.FirstTrappedTile(-1, -1);
            string when = "";
            // At a corner of the garden the fence stands on two of the piece's edges.
            for (int corner = 0; corner < 4 && trapped < 0; corner++)
            {
                trapped = read.FirstTrappedTile(corner % 2 * (Side - 1), corner / 2 * (Side - 1));
                when = " when the fence is beside it";
            }
            if (trapped >= 0)
            {
                problem = $"line {Side - trapped / Side}, character {trapped % Side + 1} cannot be walked to{when}";
                return false;
            }
            piece = read;
            problem = null;
            return true;
        }

        private static bool IsDigit(char tile) => tile >= '1' && tile <= '9';

        private void SetLevels()
        {
            for (int i = 0; i < _tiles.Length; i++)
                if (IsDigit(_tiles[i])) _levels[i] = _tiles[i] - '0';

            // A mark sits at the average height of the plain ground beside it. Marks are never at an edge.
            for (int i = 0; i < _tiles.Length; i++)
            {
                if (Marks.IndexOf(_tiles[i]) < 0) continue;
                int total = 0, count = 0;
                foreach (int step in new[] { -1, 1, -Side, Side })
                {
                    if (Marks.IndexOf(_tiles[i + step]) >= 0) continue;
                    total += _levels[i + step];
                    count++;
                }
                _levels[i] = count > 0 ? (total + count / 2) / count : 0;
            }
        }

        /// <param name="fenceX">The column the fence stands on, or -1.</param>
        /// <param name="fenceZ">The row the fence stands on, or -1.</param>
        private int FirstTrappedTile(int fenceX, int fenceZ)
        {
            var reached = new bool[_tiles.Length];
            var next = new Queue<int>();
            int start = (fenceZ == 0 ? Side - 1 : 0) * Side + (fenceX == 0 ? Side - 1 : 0);
            reached[start] = true;
            next.Enqueue(start);
            while (next.Count > 0)
            {
                int at = next.Dequeue();
                int x = at % Side, z = at / Side;
                Visit(at, x - 1, z);
                Visit(at, x + 1, z);
                Visit(at, x, z - 1);
                Visit(at, x, z + 1);
            }

            for (int i = 0; i < reached.Length; i++)
                if (!reached[i] && !IsShut(i % Side, i / Side)) return i;
            return -1;

            bool IsShut(int x, int z) => x == fenceX || z == fenceZ || _tiles[z * Side + x] == '#';

            void Visit(int from, int x, int z)
            {
                if (x < 0 || z < 0 || x >= Side || z >= Side) return;
                int to = z * Side + x;
                if (reached[to] || IsShut(x, z) || System.Math.Abs(_levels[to] - _levels[from]) > SteepestStep) return;
                reached[to] = true;
                next.Enqueue(to);
            }
        }
    }
}

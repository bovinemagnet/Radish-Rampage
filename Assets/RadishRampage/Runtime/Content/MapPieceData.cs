using System;
using RadishRampage.Rules;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>One square of a map, drawn with letters and numbers on squared paper.</summary>
    [CreateAssetMenu(menuName = "Radish Rampage/Map piece")]
    public sealed class MapPieceData : ScriptableObject
    {
        [Tooltip("8 lines of 8.  . flat   1-9 higher   # rock   c chest   s shrine   g boss gate   r Radish.  Up to 2 steps apart is a slope, 4 or more is a wall. Edges may only be . 1 or 2.")]
        [TextArea(8, 8)] public string Drawing;

        public MapPiece Read(bool isStart)
        {
            if (!MapPiece.TryRead(Drawing, isStart, out MapPiece piece, out string problem))
                throw new InvalidOperationException($"Map piece {name}: {problem}");
            return piece;
        }
    }
}

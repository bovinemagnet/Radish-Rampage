using System.Collections.Generic;
using RadishRampage.Rules;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>A map: a starting piece and the drawn pieces it is snapped together from.</summary>
    [CreateAssetMenu(menuName = "Radish Rampage/Map")]
    public sealed class MapData : ScriptableObject
    {
        public string Title;
        public MapPieceData Start;
        public MapPieceData[] Pieces;
        [Tooltip("What grows here, out of the vegetables in the run content.")] public EnemyData[] Enemies;
        [Tooltip("Who may be behind the gate. The seed picks one. The first must be for everybody who can play this map.")] public BossData[] Bosses;
        public MapLook Look;

        public MapLayout Lay(ulong seed)
        {
            var pieces = new List<MapPiece>();
            foreach (MapPieceData piece in Pieces) pieces.Add(piece.Read(false));
            return MapLayout.Build(Start.Read(true), pieces, seed);
        }
    }
}

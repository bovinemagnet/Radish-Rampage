using System;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>
    /// What the camera can see. Instanced meshes are not checked by Unity one at a time, so without this the
    /// phone would draw the half of the crowd that is behind the camera.
    /// </summary>
    internal sealed class Sight
    {
        // Left, right, down, up and near. Far is not worth a test: the whole garden is closer than that.
        private const int Sides = 5;
        // Room for the size of a big vegetable and the shadow it throws into view.
        private const float Margin = 3f;

        private readonly Plane[] _planes = new Plane[6];

        public void Look(Camera camera) => GeometryUtility.CalculateFrustumPlanes(camera, _planes);

        public Plane[] Planes => _planes;

        public bool Sees(Vector3 place) => Sees(_planes, place);

        public static bool Sees(ReadOnlySpan<Plane> planes, Vector3 place)
        {
            for (int i = 0; i < Sides; i++)
                if (planes[i].GetDistanceToPoint(place) < -Margin) return false;
            return true;
        }
    }
}

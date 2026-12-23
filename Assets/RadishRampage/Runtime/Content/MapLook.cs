using System;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>What a map looks like: its ground, its weather and what stands about. None of it can be bumped into.</summary>
    [Serializable]
    public struct MapLook
    {
        [Tooltip("It must stand well apart from every vegetable that grows here.")] public Material Ground;
        public Material Walls;
        public Material Sky;
        [Tooltip("What far things fade to. The same colour as the horizon.")] public Color Haze;
        public Color Sun;
        public float SunStrength;
        [Tooltip("Degrees up from the ground, and degrees round.")] public Vector2 SunPlace;
        public Color ShadeAbove, ShadeAround, ShadeBelow;
        public Mesh Tuft;
        [Tooltip("Three small things that grow in clumps.")] public Mesh[] Flowers;
        [Tooltip("Stands all round the edge, outside the fence.")] public Mesh Tree;
        [Tooltip("In place of one tree in four.")] public Mesh OtherTree;
        [Tooltip("One panel, three metres wide.")] public Mesh Fence;

        /// <summary>Changes the sky, the sun, the shade and the haze.</summary>
        public void Light()
        {
            RenderSettings.skybox = Sky;
            RenderSettings.fogColor = Haze;
            RenderSettings.ambientSkyColor = ShadeAbove;
            RenderSettings.ambientEquatorColor = ShadeAround;
            RenderSettings.ambientGroundColor = ShadeBelow;
            RenderSettings.sun.color = Sun;
            RenderSettings.sun.intensity = SunStrength;
            RenderSettings.sun.transform.rotation = Quaternion.Euler(SunPlace.x, SunPlace.y, 0f);
        }
    }
}

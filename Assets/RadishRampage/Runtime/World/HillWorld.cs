using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage
{
    /// <summary>Draws the ground: the test hill to begin with, or the map of whichever run is on.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class HillWorld : MonoBehaviour
    {
        // Along each side. What is behind the camera is not drawn.
        private const int Parts = 5;

        [SerializeField] private Material _lawn;
        [SerializeField] private Material _walls;

        private float _rough = 1f;
        private HeightField _greyHill;
        private HeightField _ground;
        private MeshFilter[] _parts;
        private Texture2D _shade;
        private bool _isDimmed;

        /// <summary>The test hill, unless somebody has shown a map. Drawing one takes a while, so not before it is asked for.</summary>
        public ref readonly HeightField Ground
        {
            get
            {
                if (_parts == null)
                {
                    _greyHill = GreyHill.Build(Allocator.Persistent);
                    Show(_greyHill);
                }
                return ref _ground;
            }
        }

        public void Show(in HeightField ground, in MapLook look)
        {
            (_lawn, _walls, _rough) = (look.Ground, look.Walls, look.Rough);
            Show(ground);
        }

        /// <param name="ground">Borrowed: show another before disposing it.</param>
        public void Show(in HeightField ground)
        {
            _ground = ground;
            Clear();
            Mesh[] meshes = LandMesh.Build(_ground, Parts, _rough);
            _parts ??= Array.ConvertAll(meshes, _ => NewPart());
            for (int i = 0; i < _parts.Length; i++)
            {
                _parts[i].sharedMesh = meshes[i];
                _parts[i].GetComponent<MeshRenderer>().sharedMaterials = new[] { _lawn, _walls };
            }
            _isDimmed = false;
            _shade = LandShade.Paint(_ground, -RenderSettings.sun.transform.forward);
        }

        /// <summary>Dims the ground under these, unless that has been done since it was last shown.</summary>
        public void Dim(IEnumerable<Matrix4x4> things)
        {
            if (_isDimmed) return;
            _isDimmed = true;
            LandShade.Dim(_shade, _ground, things);
        }

        private MeshFilter NewPart()
        {
            var part = new GameObject("Land", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(transform, false);
            part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return part.GetComponent<MeshFilter>();
        }

        private void Clear()
        {
            Destroy(_shade);
            if (_parts == null) return;
            foreach (MeshFilter part in _parts) Destroy(part.sharedMesh);
        }

        private void OnDestroy()
        {
            if (_greyHill.Heights.IsCreated) _greyHill.Dispose();
            Clear();
        }
    }
}

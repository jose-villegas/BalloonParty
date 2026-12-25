using System;
using System.Collections.Generic;
using Baiyuandian.BounceLight;
using BalloonParty.Balloon.Reward;
using BalloonParty.Configuration;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Shared.Rendering;
using UnityEngine;
using VContainer;

namespace BalloonParty.Balloon.View
{
    internal interface IGoldenSpiralView
    {
        void Show(Vector3 center, float angle);
        bool Advance(float seconds);
        void Stop();
    }

    internal sealed class GoldenSpiralView : MonoBehaviour, IGoldenSpiralView
    {
        private static readonly int FlightId = Shader.PropertyToID("_Flight");
        private static readonly int SmokeId = Shader.PropertyToID("_Smoke");

        private readonly FibonacciSpiral _path = new();

        private GoldenSpiralSettings _settings;
        private IGameDisplayConfiguration _display;
        private LightField _field;
        private Mesh _mesh;
        private MaterialPropertyBlock _block;
        private Arm[] _arms;
        private Vector2 _viewSize;
        private int _segment;
        private float _elapsed;

        private void OnDestroy()
        {
            Stop();
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        [Inject]
        internal void Construct(IBalloonsConfiguration balloons, IGameDisplayConfiguration display, LightField field)
        {
            _settings = balloons.GoldenSpiral;
            _display = display;
            _field = field;
        }

        public void Show(Vector3 center, float angle)
        {
            Prepare();
            transform.position = center;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            foreach (var arm in _arms)
            {
                arm.Renderer.enabled = true;
                arm.ExitTime = ExitTime(arm.Renderer.transform);
                arm.Registration = _field.RegisterLight(arm.Light);
            }

            _elapsed = 0f;
            _segment = 0;
            Advance(0f);
        }

        public bool Advance(float seconds)
        {
            _elapsed += seconds;
            var playing = false;
            var tip = _path.PositionAt(_elapsed, ref _segment);
            foreach (var arm in _arms)
            {
                if (_elapsed >= arm.ExitTime)
                {
                    arm.Release();
                }
                else
                {
                    arm.Light.Position = arm.Light.EndPosition = arm.Renderer.transform.TransformPoint(tip);
                }

                if (_elapsed >= arm.ExitTime + _settings.SmokeSeconds)
                {
                    arm.Renderer.enabled = false;
                    continue;
                }

                playing = true;
                _block.SetVector(FlightId, new Vector4(tip.x, tip.y, _elapsed, arm.ExitTime));
                _block.SetVector(SmokeId, new Vector4(_settings.SmokeSeconds, _settings.SmokeWidth, _settings.TipRadius, 0f));
                arm.Renderer.SetPropertyBlock(_block);
            }

            return playing;
        }

        public void Stop()
        {
            if (_arms == null)
            {
                return;
            }

            foreach (var arm in _arms)
            {
                arm.Release();
                if (arm.Renderer != null)
                {
                    arm.Renderer.enabled = false;
                }
            }
        }

        private void Prepare()
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "GoldenSpiral" };
                _block = new MaterialPropertyBlock();
                _arms = new Arm[_settings.Tips];
                var layer = LayerMask.NameToLayer("Effects");
                for (var i = 0; i < _arms.Length; i++)
                {
                    var child = new GameObject("Smoke") { layer = layer };
                    child.transform.SetParent(transform, false);
                    child.transform.localRotation = Quaternion.Euler(0f, 0f, 360f * i / _arms.Length);
                    child.AddComponent<MeshFilter>().sharedMesh = _mesh;
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = _settings.Material;
                    renderer.sortingLayerName = _settings.SortingLayerName;
                    renderer.sortingOrder = _settings.SortingOrder;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    LayerPresence.Watch(renderer);
                    _arms[i] = new Arm(renderer, _settings);
                }
            }

            var size = _display.ViewSize();
            if (_viewSize != size)
            {
                _viewSize = size;
                _path.Build(_settings.FirstRadius, size.magnitude + Margin(), _settings.FlightSeconds);
                BuildMesh(_path.Points);
            }
        }

        private float Margin()
        {
            return Mathf.Max(_settings.LightRadius, _settings.TipRadius * 5f);
        }

        private float ExitTime(Transform arm)
        {
            // Retire each tip independently on its first exit. An off-centre spiral could
            // otherwise swing back into view from a different side of the screen.
            var bounds = _viewSize * 0.5f + Vector2.one * Margin();
            var points = _path.Points;
            for (var i = 0; i < points.Count; i++)
            {
                var world = arm.TransformPoint(points[i].Position);
                if (Mathf.Abs(world.x) > bounds.x || Mathf.Abs(world.y) > bounds.y)
                {
                    return points[i].Time;
                }
            }

            return _settings.FlightSeconds;
        }

        private void BuildMesh(IReadOnlyList<FibonacciSpiral.Sample> points)
        {
            // One static strip and one quad, shared by every arm. The birth time on the strip
            // lets smoke linger on the actual curve even when the frame rate drops.
            var vertices = new Vector3[points.Count * 2 + 4];
            var uv = new Vector4[vertices.Length];
            var indices = new int[points.Count * 6];
            for (var i = 0; i < points.Count; i++)
            {
                var p = points[i];
                vertices[i * 2] = vertices[i * 2 + 1] = p.Position;
                uv[i * 2] = new Vector4(p.Normal.x, p.Normal.y, p.Time, -1f);
                uv[i * 2 + 1] = new Vector4(p.Normal.x, p.Normal.y, p.Time, 1f);
                var start = i == points.Count - 1 ? points.Count * 2 : i * 2;
                indices[i * 6] = start;
                indices[i * 6 + 1] = start + 1;
                indices[i * 6 + 2] = start + 2;
                indices[i * 6 + 3] = start + 2;
                indices[i * 6 + 4] = start + 1;
                indices[i * 6 + 5] = start + 3;
            }

            for (var i = 0; i < 4; i++)
            {
                uv[points.Count * 2 + i] = new Vector4(i % 2 * 2 - 1, i / 2 * 2 - 1, -1f, 0f);
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.SetUVs(0, uv);
            _mesh.triangles = indices;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * ((_viewSize.magnitude + Margin()) * 2f));
        }

        private sealed class Arm
        {
            internal readonly MeshRenderer Renderer;
            internal readonly FieldLight Light;
            internal IDisposable Registration;
            internal float ExitTime;

            internal Arm(MeshRenderer renderer, GoldenSpiralSettings settings)
            {
                Renderer = renderer;
                Light = new FieldLight(Vector3.zero, settings.LightRadius, settings.Intensity, new LightTint(Color.white));
            }

            internal void Release()
            {
                Registration?.Dispose();
                Registration = null;
            }
        }
    }
}

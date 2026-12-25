using Baiyuandian.BounceLight;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Display;
using BalloonParty.Slots.Actor;
using UnityEngine;
using VContainer;

namespace BalloonParty.Balloon.View
{
    internal interface ILuckyWrapView
    {
        void Show(Vector3 center, bool gold);
        void Draw(float time, float radius, float echo, float reach);
        void Hide();
    }

    internal sealed class LuckyWrapView : MonoBehaviour, ILuckyWrapView
    {
        private const int Strands = 16;
        private const int RingHalves = 2;
        private const int Steps = 48;

        private static readonly int FrontId = Shader.PropertyToID("_Front");
        private static readonly int PeelId = Shader.PropertyToID("_Peel");
        private static readonly int RingColorId = Shader.PropertyToID("_RingColor");

        [Inject] private SpeckField _specks;
        [Inject] private LightField _lightField;

        private MaterialPropertyBlock _block;
        private ILuckyWrapSettings _settings;
        private SpriteRenderer _gift;
        private MeshRenderer _ribbons;
        private Mesh _mesh;
        private RingLight _ring;
        private Color _tint;
        private bool _gold;
        private float _radius;
        private float _echo;

        private void OnDestroy()
        {
            _ring?.Dispose();
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        [Inject]
        internal void Construct(IBalloonsConfiguration balloons)
        {
            _settings = balloons.LuckyWrap;
            _block = new MaterialPropertyBlock();
            _mesh = BuildMesh();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _ribbons = gameObject.AddComponent<MeshRenderer>();
            _ribbons.sharedMaterial = _settings.Streamer;
            _ribbons.sortingLayerName = balloons.DiscoWave.SortingLayerName;
            _ribbons.sortingOrder = balloons.DiscoWave.SortingOrder;
            var clasp = new GameObject("Clasp");
            clasp.transform.SetParent(transform, false);
            _gift = clasp.AddComponent<SpriteRenderer>();
            _gift.sprite = _settings.Gift;
            _gift.sharedMaterial = _settings.GiftMaterial;
            _gift.sortingLayerID = _ribbons.sortingLayerID;
            _gift.sortingOrder = short.MaxValue;
            Hide();
        }

        public void Show(Vector3 center, bool gold)
        {
            transform.position = center;
            _gold = gold;
            _tint = gold ? _settings.GoldLight : _settings.SilverLight;
            _echo = _radius = 0f;
            Draw(0f, 0f, 0f, 1f);
        }

        public void Draw(float time, float radius, float echo, float reach)
        {
            var catchTime = _gold ? _settings.CatchSeconds : 0f;
            var after = time - _settings.ReleaseSeconds - catchTime;
            var snap = Mathf.Clamp01(time / _settings.ReleaseSeconds);
            var held = catchTime > 0f ? Mathf.Clamp01(1f + after / catchTime) : 0f;
            var open = Mathf.Clamp01(after / _settings.WindSeconds);
            var peel = _gold ? snap * 0.44f - held * 0.16f + open * 0.72f : snap;
            _gift.enabled = open < 1f;
            if (_gift.enabled)
            {
                _gift.transform.localScale = Vector3.one * (1f + snap * 0.18f - held * 0.34f + open * 0.75f);
                _gift.transform.localRotation = Quaternion.Euler(0f, 0f, 28f * snap - 47f * held + 80f * open);
                _block.SetVector(PeelId, new Vector4(peel, open, _gold ? held : 0f, 0f));
                _gift.SetPropertyBlock(_block);
            }

            // Loose ends spring out before release, then cinch around the clasp on the gold catch.
            var loose = (0.62f * snap - 0.29f * held) * (1f - open);
            _ribbons.enabled = radius + loose > 0f;
            _block.SetVector(FrontId, new Vector4(Mathf.Max(radius, loose), echo, reach, _gold ? 1f : 0f));
            // The loose ends pull free before the roll is revealed. Only the scoring front carries light.
            _block.SetColor(RingColorId, _tint);
            var fade = Mathf.Clamp01((reach - radius) / _settings.RingLight.HalfWidth);
            RingLight.Draw(ref _ring, _lightField, _settings.RingLight, transform.position, _tint, radius, fade, _block);
            _ribbons.SetPropertyBlock(_block);
            if (radius > _radius || echo > _echo)
            {
                var fronts = new Vector4(_radius, radius, _echo, echo);
                var count = _settings.RingLight.SpeckCount * (_gold ? 1.4f : 1f);
                var fresh = Mathf.FloorToInt(count * radius / reach) - Mathf.FloorToInt(count * _radius / reach);
                _specks.Sweep(transform.position, fronts, _settings.RingLight.SpeckImpulse, _tint, fresh);
            }

            _radius = radius;
            _echo = echo;
        }

        public void Hide()
        {
            _ring?.Dispose();
            _ring = null;
            _gift.enabled = false;
            _ribbons.enabled = false;
        }

        // Two half circles share the slivers' draw. LuckyStreamer treats indices from Strands on as rim.
        private static Mesh BuildMesh()
        {
            var vertices = new Vector3[(Strands + RingHalves) * (Steps + 1) * 2];
            var indices = new int[(Strands + RingHalves) * Steps * 6];
            var cursor = 0;
            for (var strand = 0; strand < Strands + RingHalves; strand++)
            {
                for (var step = 0; step <= Steps; step++)
                {
                    var index = 2 * (strand * (Steps + 1) + step);
                    vertices[index] = new Vector3(step / (float)Steps, -1f, strand);
                    vertices[index + 1] = new Vector3(step / (float)Steps, 1f, strand);
                    if (step < Steps)
                    {
                        indices[cursor++] = index;
                        indices[cursor++] = index + 1;
                        indices[cursor++] = index + 2;
                        indices[cursor++] = index + 2;
                        indices[cursor++] = index + 1;
                        indices[cursor++] = index + 3;
                    }
                }
            }

            return new Mesh
            {
                name = "LuckyWrap",
                vertices = vertices,
                triangles = indices,
                bounds = new Bounds(Vector3.zero, Vector3.one * 100f)
            };
        }
    }
}

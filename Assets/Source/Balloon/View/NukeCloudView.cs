using BalloonParty.Configuration;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Slots.Actor;
using UnityEngine;
using VContainer;

namespace BalloonParty.Balloon.View
{
    /// <summary>
    ///     The nuke's mushroom cloud (PLAN-NukeBalloon) on the <c>BalloonParty/Sprite/NukeCloud</c> material, seen from
    ///     above as the board is: a square quad and a spray of sparks in one mesh, its shader drawing the cap, its
    ///     shadow and the dust ring from the progress pushed here (0 at the blast, 1 when it has eroded away) over
    ///     <see cref="INukeBlastSettings.CloudSeconds" />. It runs on scaled time, so a pause holds it, and outlives
    ///     the blast that started it.
    /// </summary>
    internal sealed class NukeCloudView : MonoBehaviour, INukeCloudView
    {
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ChargeId = Shader.PropertyToID("_Charge");
        private static readonly int FireCoolId = Shader.PropertyToID("_FireCool");
        private static readonly int SparkSeedId = Shader.PropertyToID("_SparkSeed");

        private INukeBlastSettings _settings;
        private INukeFuseSettings _fuse;
        private IGameDisplayConfiguration _display;
        private SpeckField _specks;
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private float _elapsed;
        private bool _playing;
        private bool _charging;

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            var progress = Mathf.Clamp01(_elapsed / _settings.CloudSeconds);
            SetProgress(progress);
            if (progress >= 1f)
            {
                Stop();
            }
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        // Built here, not in Awake: the settings arrive after AddComponent's Awake.
        [Inject]
        internal void Construct(IBalloonsConfiguration balloons, IGameDisplayConfiguration display, SpeckField specks)
        {
            _settings = balloons.NukeBlast;
            _fuse = balloons.NukeFuse;
            _display = display;
            _specks = specks;
            _mesh = BuildMesh(_settings.CloudReach, _settings.Embers);
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _settings.CloudMaterial;
            if (_settings.CloudMaterial == null)
            {
                Log.Warn(nameof(NukeCloudView), "No cloud material on BalloonsConfiguration: no mushroom cloud rises.");
            }

            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sortingLayerName = _settings.SortingLayerName;
            _renderer.sortingOrder = _settings.CloudSortingOrder;
            var layer = LayerMask.NameToLayer(_settings.CloudLayerName);
            if (layer < 0)
            {
                Log.Warn(nameof(NukeCloudView), $"No physics layer '{_settings.CloudLayerName}': the cloud draws on " +
                                                "Default, where the glass over a ball can't clear it.");
            }
            else
            {
                gameObject.layer = layer;
            }

            _renderer.enabled = false;
            _block = new MaterialPropertyBlock();
        }

        public void Charge(Vector3 center, float progress)
        {
            if (!_charging)
            {
                _charging = true;
                _playing = false;
                _renderer.enabled = true;
                // Keep the same spray through detonation without consuming any gameplay randomness.
                _block.SetFloat(SparkSeedId, Time.frameCount % 8192);
                // Give nearby ambient specks one impulse. The mesh carries the faster sparks past the field's speed cap.
                _specks.Sweep(center, new Vector4(0f, _fuse.ImplodeRadius, 0f, 0f), -_fuse.ImplodeStrength, Color.white, 0);
            }

            transform.position = center;
            var extent = _display.ViewSize().magnitude / _settings.CloudReach;
            _block.SetVector(ChargeId, new Vector4(progress, extent, _fuse.ImplodeRadius, 0f));
            SetProgress(0f);
        }

        public void Play(Vector3 center)
        {
            transform.position = center;
            _elapsed = 0f;
            _charging = false;
            _playing = true;
            _block.SetVector(ChargeId, Vector4.zero);
            _specks.Sweep(center, new Vector4(0f, _fuse.ImplodeRadius, 0f, 0f), _settings.PushStrength,
                _settings.CloudMaterial != null ? _settings.CloudMaterial.GetColor(FireCoolId) : Color.yellow, 0);
            SetProgress(0f);
            _renderer.enabled = true;
        }

        public void Stop()
        {
            _charging = false;
            _playing = false;
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }

        private void SetProgress(float progress)
        {
            _block.SetFloat(ProgressId, progress);
            _renderer.SetPropertyBlock(_block);
        }

        private static Mesh BuildMesh(float reach, int embers)
        {
            // Draw the cloud first. All four vertices of a spark carry the same seed so the shader can
            // run its whole flight from the cloud clock, including pauses and low frame rates.
            var vertices = new Vector3[(embers + 1) * 4];
            var uv = new Vector3[vertices.Length];
            var indices = new int[(embers + 1) * 6];
            for (var i = 0; i <= embers; i++)
            {
                var start = i * 4;
                for (var j = 0; j < 4; j++)
                {
                    var corner = new Vector2(j % 2 * 2 - 1, j / 2 * 2 - 1);
                    vertices[start + j] = corner * reach;
                    uv[start + j] = new Vector3(corner.x, corner.y, i);
                }

                indices[i * 6] = start;
                indices[i * 6 + 1] = start + 2;
                indices[i * 6 + 2] = start + 1;
                indices[i * 6 + 3] = start + 2;
                indices[i * 6 + 4] = start + 3;
                indices[i * 6 + 5] = start + 1;
            }

            var mesh = new Mesh { name = "NukeCloud", vertices = vertices, triangles = indices };
            mesh.SetUVs(0, uv);
            return mesh;
        }
    }
}

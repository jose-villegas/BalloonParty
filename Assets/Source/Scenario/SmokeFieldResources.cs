using BalloonParty.Configuration.Effects;
using BalloonParty.Shared.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace BalloonParty.Scenario
{
    /// <summary>Holds the smoke field's GPU resources: ping-pong RTs and blit-and-swap,
    /// separate from <see cref="SmokeFieldService"/>'s stamp/decay logic. The paper's ink field is a second set,
    /// published under its own global name.</summary>
    internal sealed class SmokeFieldResources
    {
        private readonly int _globalTextureId;

        private RenderTexture _fieldA;
        private RenderTexture _fieldB;
        private bool _readFromA = true;
        private Material _stampMaterial;
        private Material _decayMaterial;

        public RenderTexture ReadTexture => _readFromA ? _fieldA : _fieldB;
        public Material StampMaterial => _stampMaterial;
        public Material DecayMaterial => _decayMaterial;
        public bool IsReady => _fieldA != null && _stampMaterial != null;

        private RenderTexture WriteTexture => _readFromA ? _fieldB : _fieldA;

        public SmokeFieldResources(string globalTextureName = "_SmokeTex")
        {
            _globalTextureId = Shader.PropertyToID(globalTextureName);
        }

        public void Initialize(ISmokeFieldSettings settings, int width, int height)
        {
            _stampMaterial = CreateMaterial(settings.StampShader, "StampShader");
            _decayMaterial = CreateMaterial(settings.DecayShader, "DecayShader");
            Resize(width, height);
        }

        /// <summary>Takes the field to another size, what is painted staying where it is in the world: ink lasts the
        /// whole level. Both sizes are centred on the origin at the same texels to a unit, so it is copied across
        /// middle to middle.</summary>
        public void Resize(int width, int height)
        {
            var painted = ReadTexture;
            var unpainted = WriteTexture;
            _fieldA = CreateRT(width, height);
            _fieldB = CreateRT(width, height);
            ClearToEmpty(_fieldA);
            ClearToEmpty(_fieldB);
            _readFromA = true;

            if (painted != null && SystemInfo.copyTextureSupport != CopyTextureSupport.None)
            {
                var sharedWidth = Mathf.Min(width, painted.width);
                var sharedHeight = Mathf.Min(height, painted.height);
                Graphics.CopyTexture(
                    painted, 0, 0, (painted.width - sharedWidth) / 2, (painted.height - sharedHeight) / 2,
                    sharedWidth, sharedHeight,
                    _fieldA, 0, 0, (width - sharedWidth) / 2, (height - sharedHeight) / 2);
            }

            ReleaseRT(ref painted);
            ReleaseRT(ref unpainted);
            PushGlobalTexture();
        }

        public void BlitAndSwap(Material material)
        {
            Graphics.Blit(ReadTexture, WriteTexture, material);
            _readFromA = !_readFromA;
            PushGlobalTexture();
        }

        public void Clear()
        {
            if (_fieldA != null)
            {
                ClearToEmpty(_fieldA);
            }

            if (_fieldB != null)
            {
                ClearToEmpty(_fieldB);
            }
        }

        public void Dispose()
        {
            ReleaseRT(ref _fieldA);
            ReleaseRT(ref _fieldB);
            DestroyMaterial(ref _stampMaterial);
            DestroyMaterial(ref _decayMaterial);
        }

        private void PushGlobalTexture()
        {
            var tex = ReadTexture;
            if (tex != null)
            {
                Shader.SetGlobalTexture(_globalTextureId, tex);
            }
        }

        private static Material CreateMaterial(Shader shader, string settingName)
        {
            if (shader == null)
            {
                Log.Error("SmokeField", $"{settingName} not assigned on ISmokeFieldSettings.");
                return null;
            }

            return new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        private static RenderTexture CreateRT(int width, int height)
        {
            var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                ? RenderTextureFormat.ARGBHalf
                : RenderTextureFormat.ARGB32;

            var rt = new RenderTexture(width, height, 0, format)
            {
                name = "SmokeField",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            rt.Create();
            return rt;
        }

        // Empty = (0, 0, 0, 0): R=0 means untagged, G=0 means invisible.
        private static void ClearToEmpty(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = prev;
        }

        private static void ReleaseRT(ref RenderTexture rt)
        {
            if (rt != null)
            {
                rt.Release();
                Object.Destroy(rt);
                rt = null;
            }
        }

        private static void DestroyMaterial(ref Material mat)
        {
            if (mat != null)
            {
                Object.Destroy(mat);
                mat = null;
            }
        }
    }
}
